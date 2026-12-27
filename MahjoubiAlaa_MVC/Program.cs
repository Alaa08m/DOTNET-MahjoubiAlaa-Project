using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MahjoubiAlaa_MVC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using MahjoubiAlaa_MVC.ViewModels;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Ne pas recopier les valeurs saisies dans les erreurs de conversion.
    var messages = options.ModelBindingMessageProvider;
    messages.SetMissingBindRequiredValueAccessor(_ => "Renseignez ce champ.");
    messages.SetMissingKeyOrValueAccessor(() => "Une information est manquante.");
    messages.SetValueMustNotBeNullAccessor(_ => "Renseignez ce champ.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Vérifiez le format de ce champ.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "La valeur saisie est invalide.");
    messages.SetValueIsInvalidAccessor(_ => "La valeur saisie est invalide.");
    messages.SetValueMustBeANumberAccessor(_ => "Saisissez un nombre valide.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "Vérifiez le format de la valeur.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "La valeur saisie est invalide.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Saisissez un nombre valide.");

    options.Filters.Add(new AuthorizeFilter());
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add(new ResponseCacheAttribute { NoStore = true, Location = ResponseCacheLocation.None });
});

var connexion = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connexion))
    throw new InvalidOperationException("Connexion SQL absente. Consultez CONFIGURATION.md pour configurer Synapse.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connexion));

builder.Services.AddScoped<RendezVousService>();
builder.Services.AddScoped<EvaluationService>();
builder.Services.AddScoped<OrdonnanceService>();
builder.Services.AddScoped<FactureService>();
builder.Services.AddScoped<UtilisateurService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<DossierPatientService>();

// Identity : comptes utilisateurs et rôles
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Invalider les anciennes sessions dès la requête suivant un changement d'accès.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// Cookie de session : pages de connexion, accès refusé, expiration après inactivité
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccesRefuse";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Cookie.Name = "__Host-Synapse.Session";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Ne pas recopier les recherches de patients dans les URL de connexion ou de refus.
    options.Events.OnRedirectToLogin = contexte =>
    {
        contexte.Response.Redirect((contexte.Request.PathBase + options.LoginPath).ToString());
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = contexte =>
    {
        contexte.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
    var validerIdentite = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async contexte =>
    {
        // Conserver la validation native d'Identity avant les règles du cabinet.
        await validerIdentite(contexte);
        var user = contexte.Principal;
        if (user?.Identity?.IsAuthenticated != true) return;
        var comptes = contexte.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var compte = await comptes.GetUserAsync(user);
        var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToArray();
        if (compte?.Actif != true || roles.Length != 1 || !RolesCabinet.Connu(roles[0]))
        {
            contexte.RejectPrincipal();
            await contexte.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-Synapse.Antiforgery";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.Configure<CookieTempDataProviderOptions>(options =>
{
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

app.Use(async (contexte, suivant) =>
{
    contexte.Response.OnStarting(() =>
    {
        var entetes = contexte.Response.Headers;
        entetes["X-Content-Type-Options"] = "nosniff";
        entetes["X-Frame-Options"] = "DENY";
        entetes["Referrer-Policy"] = "no-referrer";
        entetes["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'; form-action 'self'";
        return Task.CompletedTask;
    });
    await suivant();
});

// Ne jamais présenter de données de formulaire ni de trace technique sur la page d'erreur.
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();

app.UseHttpsRedirection();
// Conserver le statut HTTP et réserver la page illustrée aux navigations HTML.
app.UseWhen(ctx => ctx.Request.Headers.Accept.ToString()
    .Contains("text/html", StringComparison.OrdinalIgnoreCase),
    pages => pages.UseStatusCodePagesWithReExecute("/Home/Error/{0}"));
app.UseRouting();

app.UseAuthentication();   // qui es-tu ? (doit venir avant UseAuthorization)
app.UseAuthorization();    // as-tu le droit ?

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

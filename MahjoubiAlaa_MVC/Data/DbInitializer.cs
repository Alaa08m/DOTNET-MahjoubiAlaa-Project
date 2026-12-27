using MahjoubiAlaa_MVC.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var configuration = services.GetRequiredService<IConfiguration>();
        bool demonstration = services.GetRequiredService<IHostEnvironment>().IsDevelopment();
        string Parametre(string cle) => !string.IsNullOrWhiteSpace(configuration[cle])
            ? configuration[cle]!
            : throw new InvalidOperationException($"Paramètre d’initialisation manquant : {cle}. Voir CONFIGURATION.md.");

        await context.Database.MigrateAsync();

        // 1. Rôles
        foreach (var role in new[] { "Administrateur", "Psychiatre", "Secretaire" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var creation = await roleManager.CreateAsync(new IdentityRole(role));
                if (!creation.Succeeded) throw new InvalidOperationException("Création du rôle impossible.");
            }
        }

        // Ne pas recréer un compte supprimé ou renommé par un administrateur.
        ApplicationUser? userPsy = null;
        if (!await context.Users.AnyAsync())
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            if (demonstration)
            {
                await CreerUtilisateurAsync(userManager, "admin@cabinet.test",
                    "Administrateur du cabinet", Parametre("Demonstration:Administrateur"), "Administrateur");
                userPsy = await CreerUtilisateurAsync(userManager, "psychiatre@cabinet.test",
                    "Dr Fictif Psychiatre", Parametre("Demonstration:Psychiatre"), "Psychiatre");
                await CreerUtilisateurAsync(userManager, "secretaire@cabinet.test",
                    "Secrétaire du cabinet", Parametre("Demonstration:Secretaire"), "Secretaire");
            }
            else
            {
                await CreerUtilisateurAsync(userManager, Parametre("Initialisation:EmailAdmin"),
                    "Administrateur du cabinet", Parametre("Initialisation:MotDePasseAdmin"), "Administrateur");
            }
            await transaction.CommitAsync();
        }

        // 3. Spécialités
        if (!context.Specialites.Any())
        {
            context.Specialites.AddRange(
                new Specialite { Nom = "Psychiatrie de l'adulte", Description = "Prise en charge des adultes" },
                new Specialite { Nom = "Pédopsychiatrie", Description = "Enfants et adolescents" },
                new Specialite { Nom = "Addictologie", Description = "Troubles liés aux addictions" },
                new Specialite { Nom = "Psychogériatrie", Description = "Personnes âgées" });
            await context.SaveChangesAsync();
        }

        // 4. Psychiatre (lié au compte Psychiatre)
        if (userPsy != null && !context.Psychiatres.Any())
        {
            var specialite = await context.Specialites.FirstAsync();
            context.Psychiatres.Add(new Psychiatre
            {
                Nom = "Fictif",
                Prenom = "Docteur",
                Telephone = "0600000000",
                TarifSeance = 500,
                Horaires = "Lun-Ven 09:00-17:00",
                SpecialiteId = specialite.SpecialiteId,
                UserId = userPsy.Id
            });
            await context.SaveChangesAsync();
        }

        // 5. Patients fictifs
        if (demonstration && !context.Patients.Any() && context.Psychiatres.Any())
        {
            var psy = await context.Psychiatres.FirstAsync();
            context.Patients.AddRange(
                new Patient
                {
                    Nom = "Patient1",
                    Prenom = "Test",
                    Cin = "AA111111",
                    DateNaissance = new DateTime(1990, 5, 10),
                    Sexe = "Homme",
                    Telephone = "0611111111",
                    ConsentementDonnees = true,
                    PsychiatreId = psy.PsychiatreId
                },
                new Patient
                {
                    Nom = "Patient2",
                    Prenom = "Test",
                    Cin = "BB222222",
                    DateNaissance = new DateTime(1985, 3, 22),
                    Sexe = "Femme",
                    Telephone = "0622222222",
                    ConsentementDonnees = true,
                    PsychiatreId = psy.PsychiatreId
                },
                new Patient
                {
                    Nom = "Patient3",
                    Prenom = "Test",
                    Cin = "CC333333",
                    DateNaissance = new DateTime(2001, 11, 2),
                    Sexe = "Femme",
                    Telephone = "0633333333",
                    ConsentementDonnees = true,
                    PsychiatreId = psy.PsychiatreId
                });
            await context.SaveChangesAsync();
        }

        // 6. Échelles d'évaluation
        if (!context.Echelles.Any())
        {
            context.Echelles.AddRange(
                new Echelle { Nom = "PHQ-9", Description = "Dépression", ScoreMin = 0, ScoreMax = 27 },
                new Echelle { Nom = "GAD-7", Description = "Anxiété généralisée", ScoreMin = 0, ScoreMax = 21 },
                new Echelle { Nom = "Hamilton", Description = "Dépression (HAM-D)", ScoreMin = 0, ScoreMax = 52 });
            await context.SaveChangesAsync();
        }

        // 7. Diagnostics courants
        if (!context.Diagnostics.Any())
        {
            context.Diagnostics.AddRange(
                new Diagnostic { Code = "F32", Libelle = "Épisode dépressif", Categorie = "Troubles de l'humeur" },
                new Diagnostic { Code = "F41.1", Libelle = "Anxiété généralisée", Categorie = "Troubles anxieux" },
                new Diagnostic { Code = "F43.1", Libelle = "État de stress post-traumatique", Categorie = "Troubles anxieux" },
                new Diagnostic { Code = "F31", Libelle = "Trouble bipolaire", Categorie = "Troubles de l'humeur" });
            await context.SaveChangesAsync();
        }

        // 8. Médicaments
        if (!context.Medicaments.Any())
        {
            context.Medicaments.AddRange(
                new Medicament { Nom = "Sertraline", ClasseTherapeutique = "Antidépresseur ISRS", Forme = "Comprimé", Dosage = "50 mg" },
                new Medicament { Nom = "Escitalopram", ClasseTherapeutique = "Antidépresseur ISRS", Forme = "Comprimé", Dosage = "10 mg" },
                new Medicament { Nom = "Alprazolam", ClasseTherapeutique = "Anxiolytique", Forme = "Comprimé", Dosage = "0,5 mg" },
                new Medicament { Nom = "Lithium", ClasseTherapeutique = "Thymorégulateur", Forme = "Comprimé", Dosage = "400 mg" });
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> CreerUtilisateurAsync(
        UserManager<ApplicationUser> userManager, string email, string nomComplet, string motDePasse, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NomComplet = nomComplet,
                Actif = true
            };
            var creation = await userManager.CreateAsync(user, motDePasse);
            if (!creation.Succeeded) throw new InvalidOperationException("Création du compte impossible.");
            var attribution = await userManager.AddToRoleAsync(user, role);
            if (!attribution.Succeeded) throw new InvalidOperationException("Attribution du rôle impossible.");
        }
        return user;
    }
}

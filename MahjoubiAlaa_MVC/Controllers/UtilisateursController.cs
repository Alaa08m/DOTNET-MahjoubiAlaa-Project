using System.Globalization;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = RolesCabinet.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class UtilisateursController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> connexion, UtilisateurService service) : Controller
{
    private string Acteur => users.GetUserId(User) ?? "";

    [HttpGet]
    public async Task<IActionResult> Index(string? recherche, string? role, string? etat, int numero = 1)
        => View(await service.ListerAsync(Acteur, recherche, role, etat, numero));

    private async Task PreparerAsync(UtilisateurFormViewModel model, string? id)
    {
        model.Id = id;
        model.Moi = id == Acteur;
        if (id != null)
            model.FicheId = await db.Psychiatres.Where(p => p.UserId == id)
                .Select(p => (int?)p.PsychiatreId).SingleOrDefaultAsync();

        var liste = await db.Specialites.AsNoTracking().OrderBy(s => s.Nom)
            .Select(s => new { s.SpecialiteId, s.Nom }).ToListAsync();
        model.Specialites = liste.Select(s => new SelectListItem(s.Nom, s.SpecialiteId.ToString())).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string? id)
    {
        var model = new UtilisateurFormViewModel { Role = RolesCabinet.Accueil };
        if (id != null)
        {
            var compte = await users.FindByIdAsync(id);
            if (compte == null) return NotFound();
            model.NomComplet = compte.NomComplet;
            model.Email = compte.Email ?? "";
            model.Role = (await users.GetRolesAsync(compte)).FirstOrDefault() ?? "";
            model.Version = compte.ConcurrencyStamp;
            var fiche = await db.Psychiatres.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == id);
            if (fiche != null)
            {
                model.Nom = fiche.Nom;
                model.Prenom = fiche.Prenom;
                model.Telephone = fiche.Telephone;
                model.SpecialiteId = fiche.SpecialiteId;
                model.Tarif = fiche.TarifSeance.ToString("0.00", CultureInfo.InvariantCulture);
                model.Horaires = fiche.Horaires;
            }
        }
        await PreparerAsync(model, id);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string? id, UtilisateurFormViewModel model)
    {
        await PreparerAsync(model, id);
        if (id == null && string.IsNullOrWhiteSpace(model.MotDePasse))
            ModelState.AddModelError(nameof(model.MotDePasse), "Indiquez le mot de passe initial.");
        if (model.Role == RolesCabinet.Psy)
        {
            if (string.IsNullOrWhiteSpace(model.Prenom))
                ModelState.AddModelError(nameof(model.Prenom), "Indiquez le prénom.");
            if (string.IsNullOrWhiteSpace(model.Nom))
                ModelState.AddModelError(nameof(model.Nom), "Indiquez le nom.");
            if (!model.SpecialiteId.HasValue || !model.Specialites.Any(s => s.Value == model.SpecialiteId.Value.ToString()))
                ModelState.AddModelError(nameof(model.SpecialiteId), "Choisissez une spécialité disponible.");
            if (!FactureService.LireMontant(model.Tarif, out var tarif) || tarif > 10000m)
                ModelState.AddModelError(nameof(model.Tarif), ReglesFormulaires.AideTarif);
        }
        else if (!RolesCabinet.Connu(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Choisissez un rôle du cabinet.");
        else if (string.IsNullOrWhiteSpace(model.NomComplet))
            ModelState.AddModelError(nameof(model.NomComplet), "Indiquez le nom complet.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            var resultat = await service.EnregistrerAsync(Acteur, model);
            if (!resultat.Succeeded)
            {
                ModelState.AddModelError("", UtilisateurService.Message(resultat));
                return View(model);
            }
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Enregistrement impossible. Vérifiez l’adresse et la spécialité sélectionnée.");
            return View(model);
        }

        if (model.Moi)
        {
            await connexion.SignOutAsync();
            TempData["CompteModifie"] = "Votre compte a été modifié. Reconnectez-vous avec votre adresse actuelle.";
            return RedirectToAction("Login", "Account");
        }
        TempData["Succes"] = id == null ? "Compte créé." : "Compte modifié. Une nouvelle connexion sera nécessaire.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Etat(string id, string version, bool? actif)
    {
        if (!ModelState.IsValid || !actif.HasValue) return BadRequest();
        return await ExecuterAsync(() => service.ChangerEtatAsync(Acteur, id, version, actif.Value),
            actif.Value ? "Compte réactivé." : "Compte désactivé.");
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        if (id == Acteur) return Forbid();
        var compte = await users.FindByIdAsync(id);
        if (compte == null) return NotFound();
        return View(new SuppressionUtilisateur(id, compte.NomComplet, compte.Email ?? "",
            compte.ConcurrencyStamp, await db.Psychiatres.AnyAsync(p => p.UserId == id)));
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmerSuppression(string id, string version)
    {
        if (!ModelState.IsValid) return BadRequest();
        return await ExecuterAsync(() => service.SupprimerAsync(Acteur, id, version), "Compte supprimé.");
    }

    private async Task<IActionResult> ExecuterAsync(Func<Task<IdentityResult>> operation, string message)
    {
        try
        {
            var resultat = await operation();
            if (resultat.Succeeded) TempData["Succes"] = message;
            else TempData["Erreur"] = UtilisateurService.Message(resultat);
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Opération impossible. Le compte a changé ou possède encore des données liées.";
        }
        return RedirectToAction(nameof(Index));
    }
}

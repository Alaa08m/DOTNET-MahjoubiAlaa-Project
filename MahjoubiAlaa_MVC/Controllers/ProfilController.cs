using System.Security.Claims;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre,Secretaire")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ProfilController(ApplicationDbContext db, UserManager<ApplicationUser> comptes,
    SignInManager<ApplicationUser> connexion) : Controller
{
    private Task<Psychiatre?> PraticienAsync(string id) =>
        db.Psychiatres.Include(p => p.Specialite).SingleOrDefaultAsync(p => p.UserId == id);

    private async Task<IActionResult> AfficherAsync(ApplicationUser compte, string? onglet, string? dialogue = null)
    {
        var role = User.IsInRole(RolesCabinet.Psy) ? RolesCabinet.Psy :
            User.IsInRole(RolesCabinet.Admin) ? RolesCabinet.Admin : RolesCabinet.Accueil;
        var praticien = role == RolesCabinet.Psy ? await PraticienAsync(compte.Id) : null;
        var telephone = praticien != null ? praticien.Telephone : compte.PhoneNumber;
        return View("Index", new ProfilViewModel
        {
            Nom = string.IsNullOrWhiteSpace(compte.NomComplet) ? compte.Email ?? "Mon compte" : compte.NomComplet,
            Email = compte.Email ?? "",
            Role = role,
            Praticien = praticien,
            Telephone = telephone,
            Contact = new CoordonneesProfil { Telephone = telephone },
            Onglet = onglet is "activite" or "securite" ? onglet : "coordonnees",
            Dialogue = dialogue
        });
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? onglet)
    {
        var compte = await comptes.GetUserAsync(User);
        if (compte == null || !compte.Actif) return Forbid();
        return await AfficherAsync(compte, onglet);
    }

    [HttpPost]
    public async Task<IActionResult> Modifier([Bind(Prefix = "Contact")] CoordonneesProfil saisie)
    {
        var compte = await comptes.GetUserAsync(User);
        if (compte == null || !compte.Actif) return Forbid();
        if (!ModelState.IsValid) return await AfficherAsync(compte, null, "contact");

        // L’annuaire et le profil du psychiatre utilisent la même fiche.
        var praticien = User.IsInRole(RolesCabinet.Psy) ? await PraticienAsync(compte.Id) : null;
        var telephone = saisie.Telephone?.Trim();
        if (praticien != null)
        {
            praticien.Telephone = telephone;
            await db.SaveChangesAsync();
        }
        else if (telephone != compte.PhoneNumber)
        {
            var resultat = await comptes.SetPhoneNumberAsync(compte, telephone);
            if (!resultat.Succeeded)
            {
                ModelState.AddModelError("", "Modification impossible. Rechargez la page et réessayez.");
                return await AfficherAsync(compte, null, "contact");
            }
            await connexion.RefreshSignInAsync(compte);
        }
        TempData["ProfilSucces"] = "Coordonnées enregistrées.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Avatar(string? style)
    {
        var compte = await comptes.GetUserAsync(User);
        if (compte == null || !compte.Actif) return Forbid();
        if (style == null || !ProfilViewModel.Avatars.ContainsKey(style)) return BadRequest();

        var ancien = (await comptes.GetClaimsAsync(compte)).FirstOrDefault(c => c.Type == ProfilViewModel.ClaimAvatar);
        if (ancien?.Value != style)
        {
            var choix = new Claim(ProfilViewModel.ClaimAvatar, style);
            var resultat = ancien == null ? await comptes.AddClaimAsync(compte, choix)
                : await comptes.ReplaceClaimAsync(compte, ancien, choix);
            if (!resultat.Succeeded)
            {
                ModelState.AddModelError("", "Impossible d’enregistrer l’avatar. Rechargez la page et réessayez.");
                return await AfficherAsync(compte, null, "avatar");
            }
            await connexion.RefreshSignInAsync(compte);
        }
        TempData["ProfilSucces"] = "Avatar enregistré.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MotDePasse([Bind(Prefix = "Securite")] MotDePasseProfil saisie)
    {
        var compte = await comptes.GetUserAsync(User);
        if (compte == null || !compte.Actif) return Forbid();
        if (ModelState.IsValid && saisie.Nouveau == saisie.Actuel)
            ModelState.AddModelError("Securite.Nouveau", "Choisissez un mot de passe différent du précédent.");
        if (ModelState.IsValid)
        {
            var resultat = await comptes.ChangePasswordAsync(compte, saisie.Actuel, saisie.Nouveau);
            if (resultat.Succeeded)
            {
                await connexion.RefreshSignInAsync(compte);
                TempData["ProfilSucces"] = "Mot de passe modifié.";
                return RedirectToAction(nameof(Index), new { onglet = "securite" });
            }
            if (resultat.Errors.Any(e => e.Code == "PasswordMismatch"))
                ModelState.AddModelError("Securite.Actuel", "Le mot de passe actuel est incorrect.");
            else if (resultat.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal)))
                ModelState.AddModelError("Securite.Nouveau", "Respectez les critères indiqués sous le champ.");
            else
                ModelState.AddModelError("", "Modification impossible. Rechargez la page et réessayez.");
        }
        return await AfficherAsync(compte, "securite", "securite");
    }
}

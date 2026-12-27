using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur")]
public class PsychiatresController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PsychiatresController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Remplit la liste déroulante des spécialités
    private async Task ChargerSpecialitesAsync(int? selection = null)
    {
        var specialites = await _context.Specialites.OrderBy(s => s.Nom).ToListAsync();
        ViewBag.Specialites = new SelectList(specialites, "SpecialiteId", "Nom", selection);
    }

    // Liste
    public async Task<IActionResult> Index()
    {
        var psychiatres = await _context.Psychiatres
            .Include(p => p.Specialite)
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom)
            .ToListAsync();
        return View(psychiatres);
    }

    // Création
    public async Task<IActionResult> Create()
    {
        await ChargerSpecialitesAsync();
        return View(new PsychiatreCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PsychiatreCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await ChargerSpecialitesAsync(model.SpecialiteId);
            return View(model);
        }

        // 1. Compte de connexion
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            NomComplet = $"Dr {model.Prenom} {model.Nom}",
            Actif = true
        };

        var result = await _userManager.CreateAsync(user, model.MotDePasse);
        if (!result.Succeeded)
        {
            foreach (var erreur in result.Errors)
                ModelState.AddModelError(string.Empty, erreur.Description);
            await ChargerSpecialitesAsync(model.SpecialiteId);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Psychiatre");

        // 2. Fiche du psychiatre, liée au compte
        var psychiatre = new Psychiatre
        {
            Nom = model.Nom,
            Prenom = model.Prenom,
            Telephone = model.Telephone,
            TarifSeance = model.TarifSeance,
            Horaires = model.Horaires,
            SpecialiteId = model.SpecialiteId!.Value,
            UserId = user.Id
        };

        _context.Psychiatres.Add(psychiatre);
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Psychiatre ajouté avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var psychiatre = await _context.Psychiatres.FindAsync(id);
        if (psychiatre == null) return NotFound();

        var model = new PsychiatreEditViewModel
        {
            PsychiatreId = psychiatre.PsychiatreId,
            Nom = psychiatre.Nom,
            Prenom = psychiatre.Prenom,
            Telephone = psychiatre.Telephone,
            TarifSeance = psychiatre.TarifSeance,
            Horaires = psychiatre.Horaires,
            SpecialiteId = psychiatre.SpecialiteId
        };

        await ChargerSpecialitesAsync(model.SpecialiteId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PsychiatreEditViewModel model)
    {
        if (id != model.PsychiatreId) return NotFound();

        if (!ModelState.IsValid)
        {
            await ChargerSpecialitesAsync(model.SpecialiteId);
            return View(model);
        }

        var psychiatre = await _context.Psychiatres.FindAsync(id);
        if (psychiatre == null) return NotFound();

        psychiatre.Nom = model.Nom;
        psychiatre.Prenom = model.Prenom;
        psychiatre.Telephone = model.Telephone;
        psychiatre.TarifSeance = model.TarifSeance;
        psychiatre.Horaires = model.Horaires;
        psychiatre.SpecialiteId = model.SpecialiteId!.Value;

        // On garde le nom affiché du compte synchronisé
        if (psychiatre.UserId != null)
        {
            var user = await _userManager.FindByIdAsync(psychiatre.UserId);
            if (user != null)
            {
                user.NomComplet = $"Dr {model.Prenom} {model.Nom}";
                await _userManager.UpdateAsync(user);
            }
        }

        await _context.SaveChangesAsync();
        TempData["Succes"] = "Psychiatre modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Suppression (avec page de confirmation)
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var psychiatre = await _context.Psychiatres
            .Include(p => p.Specialite)
            .FirstOrDefaultAsync(p => p.PsychiatreId == id);
        if (psychiatre == null) return NotFound();

        return View(psychiatre);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // On ne supprime pas un psychiatre qui a des patients ou des rendez-vous
        bool utilise = await _context.Patients.AnyAsync(p => p.PsychiatreId == id)
                    || await _context.RendezVous.AnyAsync(r => r.PsychiatreId == id);
        if (utilise)
        {
            TempData["Erreur"] = "Impossible de supprimer : ce psychiatre a des patients ou des rendez-vous.";
            return RedirectToAction(nameof(Index));
        }

        var psychiatre = await _context.Psychiatres.FindAsync(id);
        if (psychiatre != null)
        {
            var userId = psychiatre.UserId;

            _context.Psychiatres.Remove(psychiatre);
            await _context.SaveChangesAsync();

            // On supprime aussi son compte de connexion
            if (userId != null)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null) await _userManager.DeleteAsync(user);
            }

            TempData["Succes"] = "Psychiatre supprimé.";
        }
        return RedirectToAction(nameof(Index));
    }
}
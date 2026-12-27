using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using MahjoubiAlaa_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre,Secretaire")]
public class PsychiatresController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    private readonly UtilisateurService _comptes;

    public PsychiatresController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
        UtilisateurService comptes)
    {
        _context = context;
        _userManager = userManager;
        _comptes = comptes;
    }

    // Remplit la liste déroulante des spécialités
    private async Task ChargerSpecialitesAsync(int? selection = null)
    {
        var specialites = await _context.Specialites.OrderBy(s => s.Nom).ToListAsync();
        ViewBag.Specialites = new SelectList(specialites, "SpecialiteId", "Nom", selection);
    }

    // Liste
    public async Task<IActionResult> Index(string? recherche, int? filtre, int numero = 1)
    {
        var query = _context.Psychiatres.AsNoTracking();
        var specialites = await query.Select(p => new { p.SpecialiteId, p.Specialite.Nom })
            .Distinct().OrderBy(s => s.Nom).ThenBy(s => s.SpecialiteId).ToListAsync();
        if (filtre.HasValue) query = query.Where(p => p.SpecialiteId == filtre.Value);

        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
            query = query.Where(p => EF.Functions.Collate("Dr " + p.Prenom + " " + p.Nom + " "
                + p.Specialite.Nom + " " + (p.Telephone ?? ""), ListesHorizon.Collation).Contains(mot));

        var choix = specialites.Select(s => new SelectListItem(s.Nom, s.SpecialiteId.ToString()));
        var barre = new RechercheHorizon(recherche, "Nom, spécialité ou téléphone",
            filtre?.ToString(), "Toutes les spécialités", choix);
        return View(await query.Include(p => p.Specialite)
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom).ThenBy(p => p.PsychiatreId)
            .PaginerAsync(numero, 9, barre));
    }

    // Création
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Create()
    {
        await ChargerSpecialitesAsync();
        return View(new PsychiatreCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Create(PsychiatreCreateViewModel model)
    {
        await ValiderFicheAsync(model.SpecialiteId, model.TarifSeance);
        if (!ModelState.IsValid)
        {
            await ChargerSpecialitesAsync(model.SpecialiteId);
            return View(model);
        }

        // Le formulaire dédié et le menu Utilisateurs suivent les mêmes règles.
        var compte = new UtilisateurFormViewModel
        {
            Role = RolesCabinet.Psy, Email = model.Email,
            MotDePasse = model.MotDePasse, Confirmation = model.ConfirmerMotDePasse,
            Nom = model.Nom, Prenom = model.Prenom, Telephone = model.Telephone,
            SpecialiteId = model.SpecialiteId, Horaires = model.Horaires,
            Tarif = model.TarifSeance
        };
        try
        {
            var resultat = await _comptes.EnregistrerAsync(_userManager.GetUserId(User) ?? "", compte);
            if (!resultat.Succeeded)
                ModelState.AddModelError("", UtilisateurService.Message(resultat));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Impossible d’enregistrer le compte et la fiche du psychiatre.");
        }
        if (!ModelState.IsValid)
        {
            await ChargerSpecialitesAsync(model.SpecialiteId);
            return View(model);
        }

        TempData["Succes"] = "Psychiatre ajouté avec succès.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<decimal> ValiderFicheAsync(int? specialiteId, string? tarif)
    {
        if (specialiteId.HasValue && !await _context.Specialites.AnyAsync(s => s.SpecialiteId == specialiteId))
            ModelState.AddModelError("SpecialiteId", "Choisissez une spécialité disponible.");

        if (string.IsNullOrWhiteSpace(tarif)) return 0m; // Champ obligatoire contrôlé par le modèle.
        if (!FactureService.LireMontant(tarif, out var montant) || montant > 10000m)
            ModelState.AddModelError("TarifSeance", ReglesFormulaires.AideTarif);
        return montant;
    }

    // Modification
    [Authorize(Roles = "Administrateur")]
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
            TarifSeance = psychiatre.TarifSeance.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            Horaires = psychiatre.Horaires,
            SpecialiteId = psychiatre.SpecialiteId
        };

        await ChargerSpecialitesAsync(model.SpecialiteId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id, PsychiatreEditViewModel model)
    {
        if (id != model.PsychiatreId) return NotFound();
        var tarif = await ValiderFicheAsync(model.SpecialiteId, model.TarifSeance);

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
        psychiatre.TarifSeance = tarif;
        psychiatre.Horaires = model.Horaires;
        psychiatre.SpecialiteId = model.SpecialiteId!.Value;

        // On garde le nom affiché du compte synchronisé
        if (psychiatre.UserId != null)
        {
            var user = await _userManager.FindByIdAsync(psychiatre.UserId);
            if (user != null)
            {
                user.NomComplet = $"Dr {model.Prenom} {model.Nom}";
                if (user.NomComplet.Length > 150)
                    ModelState.AddModelError("", "Le nom complet avec le titre dépasse 150 caractères.");
                else
                {
                    var resultat = await _userManager.UpdateAsync(user);
                    if (!resultat.Succeeded) ModelState.AddModelError("", UtilisateurService.Message(resultat));
                }
                if (!ModelState.IsValid)
                {
                    await ChargerSpecialitesAsync(model.SpecialiteId);
                    return View(model);
                }
            }
        }

        await _context.SaveChangesAsync();
        TempData["Succes"] = "Psychiatre modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Suppression (avec page de confirmation)
    [Authorize(Roles = "Administrateur")]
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
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var psychiatre = await _context.Psychiatres.AsNoTracking()
            .SingleOrDefaultAsync(p => p.PsychiatreId == id);
        if (psychiatre == null) return NotFound();
        try
        {
            if (psychiatre.UserId != null)
            {
                var compte = await _userManager.FindByIdAsync(psychiatre.UserId);
                if (compte == null) return NotFound();
                var resultat = await _comptes.SupprimerAsync(_userManager.GetUserId(User) ?? "",
                    compte.Id, compte.ConcurrencyStamp);
                if (!resultat.Succeeded)
                {
                    TempData["Erreur"] = UtilisateurService.Message(resultat);
                    return RedirectToAction(nameof(Index));
                }
            }
            else
            {
                if (await _context.Patients.AnyAsync(p => p.PsychiatreId == id)
                    || await _context.RendezVous.AnyAsync(r => r.PsychiatreId == id))
                {
                    TempData["Erreur"] = "Cette fiche possède des patients ou des rendez-vous.";
                    return RedirectToAction(nameof(Index));
                }
                _context.Psychiatres.Remove(psychiatre);
                await _context.SaveChangesAsync();
            }
            TempData["Succes"] = "Psychiatre supprimé.";
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Suppression impossible. Des données sont liées à cette fiche.";
        }
        return RedirectToAction(nameof(Index));
    }
}

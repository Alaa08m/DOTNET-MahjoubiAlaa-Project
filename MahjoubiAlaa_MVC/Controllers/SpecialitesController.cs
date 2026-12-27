using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre")]
public class SpecialitesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SpecialitesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Liste
    public async Task<IActionResult> Index(string? recherche, string? filtre, int numero = 1)
    {
        var query = _context.Specialites.AsNoTracking();
        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
            query = query.Where(s => EF.Functions.Collate(s.Nom + " " + (s.Description ?? ""),
                ListesHorizon.Collation).Contains(mot));

        var barre = new RechercheHorizon(recherche, "Nom ou description");
        bool admin = User.IsInRole("Administrateur");
        if (admin)
        {
            if (filtre is "oui" or "non")
            {
                bool attribuee = filtre == "oui";
                query = query.Where(s => _context.Psychiatres.Any(p => p.SpecialiteId == s.SpecialiteId) == attribuee);
            }
            barre = new RechercheHorizon(recherche, barre.Indice, filtre, "Toutes les spécialités",
                [new SelectListItem("Attribuées", "oui"), new SelectListItem("Non attribuées", "non")]);
        }
        var liste = await query.OrderBy(s => s.Nom).ThenBy(s => s.SpecialiteId).PaginerAsync(numero, 9, barre);
        if (admin && liste.Lignes.Count > 0)
        {
            var ids = liste.Lignes.Select(s => s.SpecialiteId).ToArray();
            ViewData["Effectifs"] = await _context.Psychiatres.AsNoTracking()
                .Where(p => ids.Contains(p.SpecialiteId)).GroupBy(p => p.SpecialiteId)
                .Select(g => new { Id = g.Key, Nombre = g.Count() })
                .ToDictionaryAsync(g => g.Id, g => g.Nombre);
        }
        return View(liste);
    }

    private async Task ValiderNomAsync(Specialite specialite)
    {
        if (string.IsNullOrWhiteSpace(specialite.Nom)) return;
        specialite.Nom = specialite.Nom.Trim();
        if (await _context.Specialites.AnyAsync(s =>
            s.SpecialiteId != specialite.SpecialiteId && s.Nom == specialite.Nom))
            ModelState.AddModelError(nameof(specialite.Nom), "Cette spécialité existe déjà.");
    }

    // Création
    [Authorize(Roles = "Administrateur")]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Create([Bind("Nom,Description")] Specialite specialite)
    {
        await ValiderNomAsync(specialite);
        if (!ModelState.IsValid)
            return View(specialite);

        _context.Add(specialite);
        await _context.SaveChangesAsync();
        TempData["Succes"] = "Spécialité ajoutée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Modification
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var specialite = await _context.Specialites.FindAsync(id);
        if (specialite == null) return NotFound();

        return View(specialite);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id, [Bind("SpecialiteId,Nom,Description")] Specialite specialite)
    {
        if (id != specialite.SpecialiteId) return NotFound();

        await ValiderNomAsync(specialite);
        if (!ModelState.IsValid)
            return View(specialite);

        _context.Update(specialite);
        await _context.SaveChangesAsync();
        TempData["Succes"] = "Spécialité modifiée avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Suppression (avec page de confirmation)
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var specialite = await _context.Specialites.FirstOrDefaultAsync(s => s.SpecialiteId == id);
        if (specialite == null) return NotFound();

        return View(specialite);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        // On refuse de supprimer une spécialité utilisée par des psychiatres
        bool utilisee = await _context.Psychiatres.AnyAsync(p => p.SpecialiteId == id);
        if (utilisee)
        {
            TempData["Erreur"] = "Impossible de supprimer : cette spécialité est utilisée par un ou plusieurs psychiatres.";
            return RedirectToAction(nameof(Index));
        }

        var specialite = await _context.Specialites.FindAsync(id);
        if (specialite != null)
        {
            _context.Specialites.Remove(specialite);
            await _context.SaveChangesAsync();
            TempData["Succes"] = "Spécialité supprimée.";
        }
        return RedirectToAction(nameof(Index));
    }
}

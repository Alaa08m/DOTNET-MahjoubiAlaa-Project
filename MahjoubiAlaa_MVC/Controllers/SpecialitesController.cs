using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
    public async Task<IActionResult> Index()
    {
        var specialites = await _context.Specialites.OrderBy(s => s.Nom).ToListAsync();
        return View(specialites);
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

using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre")]
public class EchellesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var lignes = await db.Echelles.AsNoTracking().OrderBy(e => e.Nom)
            .Select(e => new LigneEchelle(e.EchelleId, e.Nom, e.Description, e.ScoreMin, e.ScoreMax,
                db.Evaluations.Any(v => v.EchelleId == e.EchelleId))).ToListAsync();
        return View(lignes);
    }

    [Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return View(new EchelleFormViewModel { ScoreMin = 0 });
        var e = await db.Echelles.FindAsync(id);
        if (e == null) return NotFound();
        if (await db.Evaluations.AnyAsync(v => v.EchelleId == id)) return Utilisee();

        return View(new EchelleFormViewModel
        {
            EchelleId = id, Nom = e.Nom, Description = e.Description,
            ScoreMin = e.ScoreMin, ScoreMax = e.ScoreMax
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id, EchelleFormViewModel model)
    {
        if (id != model.EchelleId) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var nom = model.Nom.Trim();
        if (EvaluationService.MaximumStandard(nom) is int max &&
            (model.ScoreMin != 0 || model.ScoreMax != max))
            ModelState.AddModelError(nameof(model.ScoreMax), $"Pour {nom}, la plage doit aller de 0 à {max}.");

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var e = id == 0 ? new Echelle() : await db.Echelles.FindAsync(id);
        if (e == null) return NotFound();
        if (id != 0 && await db.Evaluations.AnyAsync(v => v.EchelleId == id)) return Utilisee();

        var cle = nom.ToUpperInvariant();
        if (await db.Echelles.AnyAsync(x => x.EchelleId != id && x.Nom.ToUpper() == cle))
            ModelState.AddModelError(nameof(model.Nom), "Ce nom est déjà utilisé.");
        if (!ModelState.IsValid) return View(model);

        e.Nom = nom;
        e.Description = model.Description?.Trim();
        e.ScoreMin = model.ScoreMin!.Value;
        e.ScoreMax = model.ScoreMax!.Value;
        if (id == 0) db.Echelles.Add(e);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Succes"] = "Échelle enregistrée.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await db.Echelles.FindAsync(id);
        if (e == null) return NotFound();
        if (await db.Evaluations.AnyAsync(v => v.EchelleId == id)) return Utilisee();
        db.Echelles.Remove(e);
        try
        {
            await db.SaveChangesAsync();
            TempData["Succes"] = "Échelle supprimée.";
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Suppression impossible. Actualisez le catalogue.";
        }
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Utilisee()
    {
        TempData["Erreur"] = "Cette échelle a déjà servi. Pour préserver l’historique, créez une nouvelle version.";
        return RedirectToAction(nameof(Index));
    }
}

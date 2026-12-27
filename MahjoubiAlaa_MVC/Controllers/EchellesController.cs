using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre")]
public class EchellesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? recherche, string? filtre, int numero = 1)
    {
        var query = db.Echelles.AsNoTracking();
        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
        {
            var compact = mot.Replace("-", "").Replace(" ", "");
            query = query.Where(e => EF.Functions.Collate(e.Nom + " " + (e.Description ?? ""),
                    ListesHorizon.Collation).Contains(mot)
                || (compact != "" && EF.Functions.Collate(e.Nom.Replace("-", "").Replace(" ", ""),
                    ListesHorizon.Collation).Contains(compact)));
        }
        var barre = new RechercheHorizon(recherche, "Nom ou description");
        bool admin = User.IsInRole("Administrateur");
        if (admin)
        {
            if (filtre is "oui" or "non")
            {
                bool utilisee = filtre == "oui";
                query = query.Where(e => db.Evaluations.Any(v => v.EchelleId == e.EchelleId) == utilisee);
            }
            barre = new RechercheHorizon(recherche, barre.Indice, filtre, "Toutes les échelles",
                [new SelectListItem("Déjà utilisées", "oui"), new SelectListItem("Modifiables", "non")]);
        }
        return View(await query.OrderBy(e => e.Nom).ThenBy(e => e.EchelleId)
            .Select(e => new LigneEchelle(e.EchelleId, e.Nom, e.Description, e.ScoreMin, e.ScoreMax,
                admin && db.Evaluations.Any(v => v.EchelleId == e.EchelleId)))
            .PaginerAsync(numero, 9, barre));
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

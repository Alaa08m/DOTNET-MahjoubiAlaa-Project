using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre")]
public class MedicamentsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? recherche, int numero = 1)
    {
        const int taille = 15;
        var query = db.Medicaments.AsNoTracking();
        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
            query = query.Where(m => EF.Functions.Collate(m.Nom + " " + m.ClasseTherapeutique
                    + " " + (m.Dosage ?? "") + " " + (m.Forme ?? ""), ListesHorizon.Collation).Contains(mot)
                || (m.Dosage != null && EF.Functions.Collate(m.Dosage.Replace(" ", ""),
                    ListesHorizon.Collation).Contains(mot)));

        int total = await query.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        numero = Math.Clamp(numero, 1, pages);
        bool admin = User.IsInRole("Administrateur");
        var lignes = await query.OrderBy(m => m.Nom).ThenBy(m => m.Dosage).ThenBy(m => m.MedicamentId)
            .Skip((numero - 1) * taille).Take(taille)
            .Select(m => new MedicamentCatalogue(m.MedicamentId, m.Nom, m.ClasseTherapeutique, m.Forme,
                m.Dosage, admin && db.OrdonnanceMedicaments.Any(l => l.MedicamentId == m.MedicamentId)))
            .ToListAsync();

        return View(new CatalogueMedicaments(lignes, recherche, numero, pages, total));
    }

    [HttpGet, Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return View(new MedicamentFormViewModel());
        var m = await db.Medicaments.FindAsync(id);
        if (m == null) return NotFound();
        if (await EstUtiliseAsync(id)) return Utilise();

        return View(new MedicamentFormViewModel
        {
            MedicamentId = id, Nom = m.Nom, ClasseTherapeutique = m.ClasseTherapeutique,
            Forme = m.Forme, Dosage = m.Dosage ?? ""
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Edit(int id, MedicamentFormViewModel model)
    {
        if (id != model.MedicamentId) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var nom = model.Nom.Trim();
        var forme = model.Forme?.Trim() ?? "";
        var dosage = model.Dosage.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var item = id == 0 ? new Medicament() : await db.Medicaments.FindAsync(id);
        if (item == null) return NotFound();
        if (id != 0 && await EstUtiliseAsync(id)) return Utilise();

        // Deux présentations du même médicament peuvent avoir des dosages différents.
        if (await db.Medicaments.AnyAsync(m => m.MedicamentId != id &&
            m.Nom.ToUpper() == nom.ToUpper() && (m.Forme ?? "").ToUpper() == forme.ToUpper() &&
            (m.Dosage ?? "").ToUpper() == dosage.ToUpper()))
        {
            ModelState.AddModelError("", "Un médicament de même nom, forme et dosage existe déjà.");
            return View(model);
        }

        item.Nom = nom;
        item.ClasseTherapeutique = model.ClasseTherapeutique.Trim();
        item.Forme = forme.Length == 0 ? null : forme;
        item.Dosage = dosage;
        if (id == 0) db.Medicaments.Add(item);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Succes"] = "Médicament enregistré.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrateur")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Medicaments.FindAsync(id);
        if (item == null) return NotFound();
        if (await EstUtiliseAsync(id)) return Utilise();
        db.Medicaments.Remove(item);
        try
        {
            await db.SaveChangesAsync();
            TempData["Succes"] = "Médicament supprimé.";
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Suppression impossible. Actualisez le catalogue.";
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> EstUtiliseAsync(int id) =>
        db.OrdonnanceMedicaments.AnyAsync(l => l.MedicamentId == id);

    private IActionResult Utilise()
    {
        TempData["Erreur"] = "Ce médicament figure sur une ordonnance. Ajoutez une autre présentation pour conserver l’historique.";
        return RedirectToAction(nameof(Index));
    }
}

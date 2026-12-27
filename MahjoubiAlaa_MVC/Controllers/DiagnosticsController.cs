using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre")]
public class DiagnosticsController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    private const string Admin = "Administrateur";
    private const string Psy = "Psychiatre";

    private Task<List<Diagnostic>> CatalogueAsync() =>
        db.Diagnostics.AsNoTracking().OrderBy(d => d.Code).ThenBy(d => d.DiagnosticId).ToListAsync();

    public async Task<IActionResult> Index() => View(await CatalogueAsync());

    [Authorize(Roles = Admin)]
    public async Task<IActionResult> Edit(int id = 0)
    {
        if (id == 0) return View(new Diagnostic());
        var diagnostic = await db.Diagnostics.FindAsync(id);
        if (diagnostic == null) return NotFound();
        return View(diagnostic);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Admin)]
    public async Task<IActionResult> Edit(int id, [Bind("DiagnosticId,Code,Libelle,Categorie")] Diagnostic model)
    {
        if (id != model.DiagnosticId) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var code = model.Code.Trim().ToUpperInvariant();
        if (await db.Diagnostics.AnyAsync(d => d.DiagnosticId != id && d.Code == code))
        {
            ModelState.AddModelError(nameof(model.Code), "Ce code figure déjà dans le catalogue.");
            return View(model);
        }

        var item = id == 0 ? new Diagnostic() : await db.Diagnostics.FindAsync(id);
        if (item == null) return NotFound();
        if (id == 0) db.Diagnostics.Add(item);
        else if (await db.ConsultationDiagnostics.AnyAsync(d => d.DiagnosticId == id))
        {
            ModelState.AddModelError("", "Diagnostic déjà utilisé. Créez une nouvelle entrée pour préserver les séances passées.");
            return View(model);
        }
        item.Code = code;
        item.Libelle = model.Libelle.Trim();
        item.Categorie = model.Categorie?.Trim();
        await db.SaveChangesAsync();
        TempData["Succes"] = "Diagnostic enregistré.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Diagnostics.FindAsync(id);
        if (item == null) return NotFound();
        if (await db.ConsultationDiagnostics.AnyAsync(d => d.DiagnosticId == id))
            TempData["Erreur"] = "Ce diagnostic est utilisé et ne peut pas être supprimé.";
        else
        {
            db.Diagnostics.Remove(item);
            try
            {
                await db.SaveChangesAsync();
                TempData["Succes"] = "Diagnostic supprimé.";
            }
            catch (DbUpdateException)
            {
                TempData["Erreur"] = "Suppression impossible. Actualisez le catalogue.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    // Vérifier le propriétaire sur chaque lecture et chaque écriture.
    private async Task<bool> ChargerSeanceAsync(DiagnosticsSeanceViewModel model)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return false;
        var seance = await db.Consultations
            .Where(c => c.ConsultationId == model.ConsultationId && c.RendezVous.Psychiatre.UserId == userId)
            .Select(c => new { c.Date, c.RendezVous.Patient.Nom, c.RendezVous.Patient.Prenom })
            .SingleOrDefaultAsync();
        if (seance == null) return false;

        model.Patient = $"{seance.Prenom} {seance.Nom}";
        model.Date = seance.Date;
        model.Catalogue = await CatalogueAsync();
        return true;
    }

    [Authorize(Roles = Psy)]
    public async Task<IActionResult> Seance(int id)
    {
        var model = new DiagnosticsSeanceViewModel { ConsultationId = id };
        if (!await ChargerSeanceAsync(model)) return NotFound();
        var actuels = await db.ConsultationDiagnostics.AsNoTracking()
            .Where(d => d.ConsultationId == id).ToDictionaryAsync(d => d.DiagnosticId);
        model.PrincipalId = actuels.Values.FirstOrDefault(d => d.Principal)?.DiagnosticId;
        foreach (var item in model.Catalogue)
        {
            actuels.TryGetValue(item.DiagnosticId, out var lien);
            model.Choix.Add(new ChoixDiagnostic {
                DiagnosticId = item.DiagnosticId, Retenu = lien != null, Remarque = lien?.Remarque
            });
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Psy)]
    public async Task<IActionResult> Seance(int id,
        [Bind("ConsultationId,Choix,PrincipalId")] DiagnosticsSeanceViewModel model)
    {
        if (id != model.ConsultationId || !await ChargerSeanceAsync(model)) return NotFound();

        // Éviter toute dissociation accidentelle si le catalogue a changé entre les deux requêtes.
        if (!model.Choix.Select(d => d.DiagnosticId).SequenceEqual(model.Catalogue.Select(d => d.DiagnosticId)))
        {
            TempData["Erreur"] = "La liste a changé. Vérifiez à nouveau votre sélection.";
            return RedirectToAction(nameof(Seance), new { id });
        }
        var retenus = model.Choix.Where(c => c.Retenu).ToDictionary(c => c.DiagnosticId);
        if (retenus.Count > 0 && (!model.PrincipalId.HasValue || !retenus.ContainsKey(model.PrincipalId.Value)))
            ModelState.AddModelError("", "Choisissez un diagnostic principal parmi les diagnostics cochés.");
        if (!ModelState.IsValid) return View(model);

        var liens = await db.ConsultationDiagnostics.Where(d => d.ConsultationId == id)
            .ToDictionaryAsync(d => d.DiagnosticId);
        foreach (var lien in liens.Values)
            if (!retenus.ContainsKey(lien.DiagnosticId)) db.ConsultationDiagnostics.Remove(lien);

        foreach (var choix in retenus.Values)
        {
            if (!liens.TryGetValue(choix.DiagnosticId, out var lien))
            {
                lien = new ConsultationDiagnostic { ConsultationId = id, DiagnosticId = choix.DiagnosticId };
                db.ConsultationDiagnostics.Add(lien);
            }
            lien.Principal = model.PrincipalId == choix.DiagnosticId;
            lien.Remarque = choix.Remarque?.Trim();
        }
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Les données ont changé. Vérifiez à nouveau votre sélection.";
            return RedirectToAction(nameof(Seance), new { id });
        }
        TempData["Succes"] = "Diagnostics de la séance enregistrés.";
        return RedirectToAction("Details", "Consultations", new { id });
    }
}

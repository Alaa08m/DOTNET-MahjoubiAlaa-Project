using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Psychiatre,Secretaire")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdonnancesController(ApplicationDbContext db, OrdonnanceService service, AuditService audit) : Controller
{
    public async Task<IActionResult> Index(int? patientId, string? recherche, int numero = 1, bool semaine = false)
    {
        const int taille = 15;
        var query = service.Accessibles(User);
        if (patientId.HasValue)
            query = query.Where(o => o.Consultation.RendezVous.PatientId == patientId.Value);

        recherche = recherche?.Trim();
        if (User.IsInRole("Secretaire") && semaine)
        {
            var jour = DateTime.Today;
            var lundi = jour.AddDays(-(((int)jour.DayOfWeek + 6) % 7));
            var fin = lundi.AddDays(7);
            query = query.Where(o => o.Date >= lundi && o.Date < fin);
            ViewData["Semaine"] = true;
        }

        var accueil = User.IsInRole("Secretaire");
        foreach (var mot in ListesHorizon.Mots(recherche))
        {
            var reference = mot.StartsWith("ORD-", StringComparison.OrdinalIgnoreCase) ? mot[4..] : mot;
            int.TryParse(reference.TrimStart('#'), out int id);
            query = query.Where(o => o.OrdonnanceId == id
                || EF.Functions.Collate(o.Consultation.RendezVous.Patient.Prenom + " "
                    + o.Consultation.RendezVous.Patient.Nom + " " + o.Consultation.RendezVous.Patient.Cin,
                    ListesHorizon.Collation).Contains(mot)
                || (accueil && EF.Functions.Collate("Dr " + o.Consultation.RendezVous.Psychiatre.Prenom
                    + " " + o.Consultation.RendezVous.Psychiatre.Nom, ListesHorizon.Collation).Contains(mot)));
        }

        int total = await query.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        numero = Math.Clamp(numero, 1, pages);
        var lignes = await query.OrderByDescending(o => o.Date).ThenByDescending(o => o.OrdonnanceId)
            .Skip((numero - 1) * taille).Take(taille).Select(OrdonnanceService.Resume).ToListAsync();
        if (patientId.HasValue && lignes.Count > 0)
            await audit.LireAsync(patientId.Value, "Historique des ordonnances");
        return View(new ListeOrdonnances(lignes, patientId, recherche, numero, pages, total));
    }

    public async Task<IActionResult> Details(int id)
    {
        // Projection limitée aux informations destinées à l'impression.
        var fiche = await service.Accessibles(User).Where(o => o.OrdonnanceId == id)
            .Select(o => new OrdonnanceImpression(o.OrdonnanceId, o.ConsultationId, o.Date,
                o.Consultation.RendezVous.Patient.Prenom + " " + o.Consultation.RendezVous.Patient.Nom,
                o.Consultation.RendezVous.Patient.DateNaissance,
                o.Consultation.RendezVous.Psychiatre.Prenom + " " + o.Consultation.RendezVous.Psychiatre.Nom,
                o.Consultation.RendezVous.Psychiatre.Specialite.Nom, o.Remarques,
                o.OrdonnanceMedicaments.OrderBy(l => l.Medicament.Nom).ThenBy(l => l.MedicamentId)
                    .Select(l => new LigneOrdonnanceImpression(l.Medicament.Nom, l.Medicament.Forme,
                        l.Medicament.Dosage, l.Posologie, l.Duree, l.Instructions)).ToList()))
            .SingleOrDefaultAsync();
        if (fiche == null) return NotFound();
        await audit.LireSeanceAsync(fiche.ConsultationId, "Ordonnance");
        return View(fiche);
    }

    [HttpGet, Authorize(Roles = "Psychiatre")]
    public async Task<IActionResult> Rediger(int consultationId, int? id)
    {
        if (!ModelState.IsValid) return BadRequest();
        var model = new OrdonnanceFormViewModel { ConsultationId = consultationId, OrdonnanceId = id };
        if (!await service.ChargerFormulaireAsync(User, model)) return NotFound();

        if (id.HasValue)
        {
            var ordonnance = await service.Accessibles(User).AsNoTracking()
                .Include(o => o.OrdonnanceMedicaments)
                .SingleOrDefaultAsync(o => o.OrdonnanceId == id.Value && o.ConsultationId == consultationId);
            if (ordonnance == null) return NotFound();
            model.Remarques = ordonnance.Remarques;
            model.Lignes = ordonnance.OrdonnanceMedicaments.OrderBy(l => l.MedicamentId)
                .Select(l => new LigneOrdonnanceForm
                {
                    MedicamentId = l.MedicamentId, Posologie = l.Posologie ?? "",
                    Duree = l.Duree ?? "", Instructions = l.Instructions
                }).ToList();
        }
        if (model.Lignes.Count == 0) model.Lignes.Add(new LigneOrdonnanceForm());
        await audit.LireSeanceAsync(consultationId, id.HasValue ? "Ordonnance" : "Séance");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Psychiatre")]
    public async Task<IActionResult> Rediger(OrdonnanceFormViewModel model, string? confirmation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        if (!await service.ChargerFormulaireAsync(User, model)) return NotFound();

        Ordonnance ordonnance;
        if (model.OrdonnanceId.HasValue)
        {
            var actuelle = await service.Accessibles(User).Include(o => o.OrdonnanceMedicaments)
                .SingleOrDefaultAsync(o => o.OrdonnanceId == model.OrdonnanceId.Value &&
                    o.ConsultationId == model.ConsultationId);
            if (actuelle == null) return NotFound();
            ordonnance = actuelle;
        }
        else
        {
            ordonnance = new Ordonnance { ConsultationId = model.ConsultationId, Date = DateTime.Now };
        }

        var catalogue = model.Catalogue.Select(m => m.Id).ToHashSet();
        var retenus = new HashSet<int>();
        for (int i = 0; i < model.Lignes.Count; i++)
        {
            var cle = $"Lignes[{i}].MedicamentId";
            if (model.Lignes[i].MedicamentId is not int id || !catalogue.Contains(id))
                ModelState.AddModelError(cle, "Choisissez un médicament du catalogue.");
            else if (!retenus.Add(id))
                ModelState.AddModelError(cle, "Ce médicament figure déjà sur cette ordonnance.");
        }

        if (model.Lignes.Count == 0)
        {
            ModelState.AddModelError("", "L’ordonnance doit contenir au moins un médicament.");
            model.Lignes.Add(new LigneOrdonnanceForm());
        }
        if (!ModelState.IsValid) return View(model);

        OrdonnanceService.DetecterClassesCommunes(model);
        if (model.Alertes.Count > 0 && confirmation != model.SelectionAConfirmer)
            return View(model);

        service.Appliquer(ordonnance, model);
        if (!model.OrdonnanceId.HasValue) db.Ordonnances.Add(ordonnance);
        try
        {
            if (db.ChangeTracker.HasChanges())
                await audit.AjouterPourSeanceAsync(model.ConsultationId,
                    model.OrdonnanceId.HasValue ? "Modification" : "Création", "Ordonnance");
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Enregistrement impossible. Rouvrez l’ordonnance et vérifiez les lignes.");
            return View(model);
        }
        TempData["Succes"] = "Ordonnance enregistrée.";
        return RedirectToAction(nameof(Details), new { id = ordonnance.OrdonnanceId });
    }
}

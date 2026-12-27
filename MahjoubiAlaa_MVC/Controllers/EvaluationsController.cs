using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Psychiatre")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class EvaluationsController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    EvaluationService service, AuditService audit) : Controller
{
    private async Task<Echelle?> ChargerAsync(EvaluationFormViewModel model)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return null;
        var seance = await service.Seances(userId)
            .Where(c => c.ConsultationId == model.ConsultationId)
            .Select(c => new { c.Date, c.RendezVous.Patient.Nom, c.RendezVous.Patient.Prenom })
            .SingleOrDefaultAsync();
        if (seance == null) return null;
        var e = await db.Echelles.AsNoTracking().SingleOrDefaultAsync(x => x.EchelleId == model.EchelleId);
        if (e == null) return null;

        model.Patient = $"{seance.Prenom} {seance.Nom}";
        model.Date = seance.Date;
        model.Nom = e.Nom;
        model.Minimum = e.ScoreMin;
        model.Maximum = e.ScoreMax;
        model.Automatique = EvaluationService.AvecBareme(e);
        return e;
    }

    [HttpGet]
    public async Task<IActionResult> Saisie(int consultationId, int echelleId)
    {
        var model = new EvaluationFormViewModel { ConsultationId = consultationId, EchelleId = echelleId };
        if (await ChargerAsync(model) == null) return NotFound();
        var valeur = await db.Evaluations.AsNoTracking()
            .FirstOrDefaultAsync(v => v.ConsultationId == consultationId && v.EchelleId == echelleId);
        model.EvaluationId = valeur?.EvaluationId;
        model.Score = valeur?.Score;
        model.Interpretation = valeur?.Interpretation;
        await audit.LireSeanceAsync(consultationId, "Évaluation");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Saisie(EvaluationFormViewModel model)
    {
        // Un seul résultat par échelle et par séance, même en cas de double envoi.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT ConsultationId FROM [Consultations] WITH (UPDLOCK) WHERE ConsultationId = {model.ConsultationId}");
        var e = await ChargerAsync(model);
        if (e == null) return NotFound();
        if (model.Score < e.ScoreMin || model.Score > e.ScoreMax)
            ModelState.AddModelError(nameof(model.Score), $"Saisissez un score entre {e.ScoreMin} et {e.ScoreMax} inclus.");
        if (!ModelState.IsValid) return View(model);

        var valeur = await db.Evaluations.FirstOrDefaultAsync(v =>
            v.ConsultationId == model.ConsultationId && v.EchelleId == model.EchelleId);
        if (valeur?.EvaluationId != model.EvaluationId)
        {
            TempData["ErreurEvaluation"] = "Cette évaluation a changé. Rouvrez la séance avant de modifier le score.";
            return RedirectToAction("Details", "Consultations", new { id = model.ConsultationId });
        }

        if (valeur == null)
        {
            valeur = new Evaluation
            {
                ConsultationId = model.ConsultationId, EchelleId = e.EchelleId, Date = model.Date
            };
            db.Evaluations.Add(valeur);
        }
        valeur.Score = model.Score!.Value;
        valeur.Interpretation = EvaluationService.Interpreter(e, valeur.Score, model.Interpretation);
        if (db.ChangeTracker.HasChanges())
            await audit.AjouterPourSeanceAsync(model.ConsultationId,
                model.EvaluationId.HasValue ? "Modification" : "Création", "Évaluation");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Succes"] = "Évaluation enregistrée.";
        return RedirectToAction("Details", "Consultations", new { id = model.ConsultationId });
    }

    [HttpGet]
    public async Task<IActionResult> Evolution(int patientId, int? echelleId)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var modele = await service.EvolutionAsync(userId, patientId, echelleId);
        if (modele == null) return NotFound();
        await audit.LireAsync(patientId, "Évolution des scores");
        return View(modele);
    }

    public async Task<IActionResult> Historique(int patientId, int? echelleId, int numero = 1)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var patient = await db.Patients
            .Where(p => p.PatientId == patientId && p.Psychiatre.UserId == userId)
            .Select(p => new { p.Nom, p.Prenom }).SingleOrDefaultAsync();
        if (patient == null) return NotFound();

        var query = service.Evaluations(userId).Where(v => v.Consultation.RendezVous.PatientId == patientId);
        var options = await query.Select(v => new { v.EchelleId, v.Echelle.Nom }).Distinct()
            .OrderBy(e => e.Nom).ToListAsync();
        var echelles = options.Select(e => new SelectListItem(e.Nom, e.EchelleId.ToString(), echelleId == e.EchelleId)).ToList();

        if (echelleId.HasValue) query = query.Where(v => v.EchelleId == echelleId.Value);
        const int taille = 15;
        int total = await query.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        var page = Math.Clamp(numero, 1, pages);
        var lignes = await query.OrderByDescending(v => v.Date).ThenByDescending(v => v.EvaluationId)
            .Skip((page - 1) * taille).Take(taille).Select(EvaluationService.Ligne).ToListAsync();
        await audit.LireAsync(patientId, "Historique des évaluations");
        return View(new HistoriqueEvaluations(patientId, $"{patient.Prenom} {patient.Nom}", echelleId,
            echelles, lignes, page, pages, total));
    }
}

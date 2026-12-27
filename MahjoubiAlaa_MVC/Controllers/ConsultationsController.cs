using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Models;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Psychiatre")]
public class ConsultationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ConsultationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Seules les séances des rendez-vous du psychiatre connecté sont accessibles
    private IQueryable<Consultation> ConsultationsAccessibles()
    {
        var userId = _userManager.GetUserId(User);
        return _context.Consultations
            .Include(c => c.RendezVous).ThenInclude(r => r.Patient)
            .Include(c => c.RendezVous).ThenInclude(r => r.Psychiatre)
            .Where(c => c.RendezVous.Psychiatre.UserId == userId);
    }

    private async Task<RendezVous?> RendezVousDuPsychiatreAsync(int id)
    {
        var userId = _userManager.GetUserId(User);
        return await _context.RendezVous
            .Include(r => r.Patient)
            .Include(r => r.Psychiatre)
            .FirstOrDefaultAsync(r => r.RendezVousId == id && r.Psychiatre.UserId == userId);
    }

    private void RemplirEntete(RendezVous rdv)
    {
        ViewBag.Patient = $"{rdv.Patient.Prenom} {rdv.Patient.Nom}";
        ViewBag.DateRdv = rdv.DateHeure;
        ViewBag.TypeSeance = rdv.TypeSeance.Libelle();
    }

    private static bool RendezVousSansSeance(RendezVous rdv) =>
        rdv.Statut == StatutRendezVous.Annule || rdv.Statut == StatutRendezVous.Absent;

    // Liste des séances
    public async Task<IActionResult> Index(int? patientId)
    {
        var query = ConsultationsAccessibles();

        if (patientId.HasValue)
            query = query.Where(c => c.RendezVous.PatientId == patientId.Value);

        var seances = await query.OrderByDescending(c => c.Date).Take(100).ToListAsync();
        return View(seances);
    }

    // Détail d'une séance
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var seance = await ConsultationsAccessibles().FirstOrDefaultAsync(c => c.ConsultationId == id);
        if (seance == null) return NotFound();

        return View(seance);
    }

    // Saisie d'une séance pour un rendez-vous
    public async Task<IActionResult> Create(int? rendezVousId)
    {
        if (rendezVousId == null) return NotFound();

        var rdv = await RendezVousDuPsychiatreAsync(rendezVousId.Value);
        if (rdv == null) return NotFound();

        // Si la séance existe déjà, on ouvre sa modification
        var existante = await _context.Consultations.FirstOrDefaultAsync(c => c.RendezVousId == rdv.RendezVousId);
        if (existante != null)
            return RedirectToAction(nameof(Edit), new { id = existante.ConsultationId });

        if (RendezVousSansSeance(rdv))
        {
            TempData["Erreur"] = "Impossible d'enregistrer une séance pour un rendez-vous annulé ou absent.";
            return RedirectToAction("Index", "RendezVous", new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });
        }

        RemplirEntete(rdv);
        return View(new ConsultationFormViewModel
        {
            RendezVousId = rdv.RendezVousId, PatientId = rdv.PatientId, Motif = rdv.Motif
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ConsultationFormViewModel model)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.VerrouillerRendezVousAsync(model.RendezVousId);
        var rdv = await RendezVousDuPsychiatreAsync(model.RendezVousId);
        if (rdv == null) return NotFound();
        if (rdv.PatientId != model.PatientId)
        {
            TempData["Erreur"] = "Le patient de ce rendez-vous a changé. Vérifiez le planning.";
            return RedirectToAction("Index", "RendezVous", new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });
        }

        if (await _context.Consultations.AnyAsync(c => c.RendezVousId == rdv.RendezVousId))
        {
            TempData["Erreur"] = "Une séance existe déjà pour ce rendez-vous.";
            return RedirectToAction(nameof(Index));
        }

        if (RendezVousSansSeance(rdv))
            return RedirectToAction("Index", "RendezVous", new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });

        if (!ModelState.IsValid)
        {
            RemplirEntete(rdv);
            return View(model);
        }

        var seance = new Consultation
        {
            RendezVousId = rdv.RendezVousId,
            Date = rdv.DateHeure,
            Motif = model.Motif,
            Observations = model.Observations,
            Humeur = model.Humeur,
            NiveauRisque = model.NiveauRisque,
            PlanSuite = model.PlanSuite,
            NotesPrivees = model.NotesPrivees
        };

        _context.Consultations.Add(seance);

        // La séance étant enregistrée, le rendez-vous est terminé
        if (rdv.Statut != StatutRendezVous.Termine)
            rdv.Statut = StatutRendezVous.Termine;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Succes"] = "Séance enregistrée avec succès.";
        return RedirectToAction(nameof(Details), new { id = seance.ConsultationId });
    }

    // Modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var seance = await ConsultationsAccessibles().FirstOrDefaultAsync(c => c.ConsultationId == id);
        if (seance == null) return NotFound();

        RemplirEntete(seance.RendezVous);

        return View(new ConsultationFormViewModel
        {
            ConsultationId = seance.ConsultationId,
            RendezVousId = seance.RendezVousId,
            Motif = seance.Motif,
            Observations = seance.Observations ?? string.Empty,
            Humeur = seance.Humeur,
            NiveauRisque = seance.NiveauRisque,
            PlanSuite = seance.PlanSuite,
            NotesPrivees = seance.NotesPrivees
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ConsultationFormViewModel model)
    {
        if (id != model.ConsultationId) return NotFound();

        var seance = await ConsultationsAccessibles().FirstOrDefaultAsync(c => c.ConsultationId == id);
        if (seance == null) return NotFound();

        if (!ModelState.IsValid)
        {
            RemplirEntete(seance.RendezVous);
            return View(model);
        }

        seance.Motif = model.Motif;
        seance.Observations = model.Observations;
        seance.Humeur = model.Humeur;
        seance.NiveauRisque = model.NiveauRisque;
        seance.PlanSuite = model.PlanSuite;
        seance.NotesPrivees = model.NotesPrivees;

        await _context.SaveChangesAsync();

        TempData["Succes"] = "Séance modifiée avec succès.";
        return RedirectToAction(nameof(Details), new { id = seance.ConsultationId });
    }
}

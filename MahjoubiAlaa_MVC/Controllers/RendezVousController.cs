using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Models;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Psychiatre,Secretaire")]
public class RendezVousController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RendezVousService _service;

    public RendezVousController(ApplicationDbContext context,
                                UserManager<ApplicationUser> userManager,
                                RendezVousService service)
    {
        _context = context;
        _userManager = userManager;
        _service = service;
    }

    // Un psychiatre ne voit que SON planning ; les autres rôles voient tout
    private IQueryable<RendezVous> RendezVousAccessibles()
    {
        var query = _context.RendezVous
            .Include(r => r.Patient)
            .Include(r => r.Psychiatre)
            .AsQueryable();

        if (User.IsInRole("Psychiatre"))
        {
            var userId = _userManager.GetUserId(User);
            query = query.Where(r => r.Psychiatre.UserId == userId);
        }
        return query;
    }

    private async Task ChargerPsychiatresAsync(int? selection = null)
    {
        var psychiatres = await _context.Psychiatres
            .OrderBy(p => p.Nom)
            .Select(p => new { p.PsychiatreId, NomComplet = p.Prenom + " " + p.Nom })
            .ToListAsync();
        ViewBag.Psychiatres = new SelectList(psychiatres, "PsychiatreId", "NomComplet", selection);
    }

    private async Task ChargerPatientsAsync(int? selection = null)
    {
        var patients = await _context.Patients
            .Where(p => !p.Archive)
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom)
            .Select(p => new { p.PatientId, Libelle = p.Nom + " " + p.Prenom + " (" + p.Cin + ")" })
            .ToListAsync();
        ViewBag.Patients = new SelectList(patients, "PatientId", "Libelle", selection);
    }

    private async Task ValiderAsync(RendezVousFormViewModel model, DateTime? ancienneDate = null)
    {
        if (model.DateHeure.HasValue && model.DateHeure.Value < DateTime.Now && model.DateHeure != ancienneDate)
            ModelState.AddModelError(nameof(model.DateHeure), "Le rendez-vous ne peut pas être dans le passé.");

        if (model.PatientId.HasValue)
        {
            var patient = await _context.Patients.FindAsync(model.PatientId.Value);
            if (patient == null || (patient.Archive && model.RendezVousId == 0))
                ModelState.AddModelError(nameof(model.PatientId), "Patient introuvable ou archivé.");
        }

        if (model.PsychiatreId.HasValue &&
            !await _context.Psychiatres.AnyAsync(p => p.PsychiatreId == model.PsychiatreId.Value))
            ModelState.AddModelError(nameof(model.PsychiatreId), "Psychiatre introuvable.");

        // Contrôle des conflits seulement si le reste est valide
        if (ModelState.IsValid && model.DateHeure.HasValue && model.PsychiatreId.HasValue
            && model.Statut != StatutRendezVous.Annule)
        {
            int duree = RendezVousService.DureePourType(model.TypeSeance);
            var conflit = await _service.TrouverConflitAsync(
                model.PsychiatreId.Value, model.DateHeure.Value, duree,
                model.RendezVousId == 0 ? null : model.RendezVousId);

            if (conflit != null)
            {
                var finConflit = conflit.DateHeure.AddMinutes(conflit.DureeMinutes);
                ModelState.AddModelError(nameof(model.DateHeure),
                    $"Conflit : ce psychiatre a déjà un rendez-vous de {conflit.DateHeure:HH:mm} à {finConflit:HH:mm}.");
            }
        }
    }

    // Planning du jour, par psychiatre
    public async Task<IActionResult> Index(DateTime? date, int? psychiatreId)
    {
        var jour = (date ?? DateTime.Today).Date;
        var lendemain = jour.AddDays(1);
        bool estPsychiatre = User.IsInRole("Psychiatre");

        var query = RendezVousAccessibles().Where(r => r.DateHeure >= jour && r.DateHeure < lendemain);

        if (psychiatreId.HasValue && !estPsychiatre)
            query = query.Where(r => r.PsychiatreId == psychiatreId.Value);

        var rendezVous = await query.OrderBy(r => r.DateHeure).ToListAsync();

        if (!estPsychiatre)
            await ChargerPsychiatresAsync(psychiatreId);

        return View(new PlanningViewModel
        {
            Date = jour,
            PsychiatreId = estPsychiatre ? null : psychiatreId,
            RendezVous = rendezVous
        });
    }

    // Création : Administrateur et Secrétaire
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Create()
    {
        await ChargerPatientsAsync();
        await ChargerPsychiatresAsync();
        return View(new RendezVousFormViewModel { DateHeure = DateTime.Today.AddDays(1).AddHours(9) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Create(RendezVousFormViewModel model)
    {
        await ValiderAsync(model);

        if (!ModelState.IsValid)
        {
            await ChargerPatientsAsync(model.PatientId);
            await ChargerPsychiatresAsync(model.PsychiatreId);
            return View(model);
        }

        var rdv = new RendezVous
        {
            PatientId = model.PatientId!.Value,
            PsychiatreId = model.PsychiatreId!.Value,
            DateHeure = model.DateHeure!.Value,
            TypeSeance = model.TypeSeance,
            DureeMinutes = RendezVousService.DureePourType(model.TypeSeance),
            Motif = model.Motif,
            Statut = StatutRendezVous.Planifie
        };

        _context.RendezVous.Add(rdv);
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Rendez-vous créé avec succès.";
        return RedirectToAction(nameof(Index), new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });
    }

    // Modification : Administrateur et Secrétaire
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();

        await ChargerPatientsAsync(rdv.PatientId);
        await ChargerPsychiatresAsync(rdv.PsychiatreId);

        return View(new RendezVousFormViewModel
        {
            RendezVousId = rdv.RendezVousId,
            PatientId = rdv.PatientId,
            PsychiatreId = rdv.PsychiatreId,
            DateHeure = rdv.DateHeure,
            TypeSeance = rdv.TypeSeance,
            Motif = rdv.Motif,
            Statut = rdv.Statut
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Edit(int id, RendezVousFormViewModel model)
    {
        if (id != model.RendezVousId) return NotFound();

        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();

        await ValiderAsync(model, rdv.DateHeure);

        if (!ModelState.IsValid)
        {
            await ChargerPatientsAsync(model.PatientId);
            await ChargerPsychiatresAsync(model.PsychiatreId);
            return View(model);
        }

        rdv.PatientId = model.PatientId!.Value;
        rdv.PsychiatreId = model.PsychiatreId!.Value;
        rdv.DateHeure = model.DateHeure!.Value;
        rdv.TypeSeance = model.TypeSeance;
        rdv.DureeMinutes = RendezVousService.DureePourType(model.TypeSeance);
        rdv.Motif = model.Motif;
        rdv.Statut = model.Statut;

        await _context.SaveChangesAsync();

        TempData["Succes"] = "Rendez-vous modifié avec succès.";
        return RedirectToAction(nameof(Index), new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });
    }

    // Changement de statut : tous les rôles (le psychiatre, uniquement sur ses rendez-vous)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatut(int id, StatutRendezVous statut, int? psychiatreId)
    {
        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();

        if (!RendezVousService.StatutsSuivants(rdv.Statut).Contains(statut))
        {
            TempData["Erreur"] = "Ce changement de statut n'est pas autorisé.";
        }
        else
        {
            rdv.Statut = statut;
            await _context.SaveChangesAsync();
            TempData["Succes"] = $"Statut mis à jour : {statut.Libelle()}.";
        }

        return RedirectToAction(nameof(Index), new { date = rdv.DateHeure.ToString("yyyy-MM-dd"), psychiatreId });
    }
}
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
    private readonly AuditService _audit;
    private readonly RendezVousService _service;

    public RendezVousController(ApplicationDbContext context,
                                UserManager<ApplicationUser> userManager,
                                RendezVousService service, AuditService audit)
    {
        _context = context;
        _userManager = userManager;
        _audit = audit;
        _service = service;
    }

    // Un psychiatre ne voit que SON planning ; les autres rôles voient tout
    private IQueryable<RendezVous> RendezVousAccessibles()
    {
        var query = _context.RendezVous.AsQueryable();

        if (User.IsInRole("Psychiatre"))
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return query.Where(r => false);
            query = query.Where(r => r.Psychiatre.UserId == userId);
        }
        return query;
    }

    private async Task ChargerPsychiatresAsync(int? selection = null, bool historique = false)
    {
        var liste = historique ? _context.Psychiatres.AsQueryable() : _context.PsychiatresActifs();
        var psychiatres = await liste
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
        if (model.DateHeure?.Date == DateTime.MaxValue.Date)
            ModelState.AddModelError(nameof(model.DateHeure), "Choisissez une date au plus tard le 30 décembre 9999.");

        if (model.DateHeure.HasValue && model.DateHeure.Value < DateTime.Now && model.DateHeure != ancienneDate)
            ModelState.AddModelError(nameof(model.DateHeure), "Le rendez-vous ne peut pas être dans le passé.");

        if (model.PatientId.HasValue)
        {
            var patient = await _context.Patients.FindAsync(model.PatientId.Value);
            if (patient == null || patient.Archive)
                ModelState.AddModelError(nameof(model.PatientId), "Patient introuvable ou archivé.");
        }

        if (model.PsychiatreId.HasValue &&
            !await _context.PsychiatresActifs().AnyAsync(p => p.PsychiatreId == model.PsychiatreId.Value))
            ModelState.AddModelError(nameof(model.PsychiatreId), "Choisissez un psychiatre actif.");

        // Contrôle des conflits seulement si le reste est valide
        if (ModelState.IsValid && model.DateHeure.HasValue && model.PsychiatreId.HasValue)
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

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(DateTime? date, int? psychiatreId,
        StatutRendezVous? filtre = null)
    {
        var jour = (date ?? DateTime.Today).Date;
        if (jour == DateTime.MaxValue.Date) return BadRequest();
        bool estPsychiatre = User.IsInRole("Psychiatre");
        var planning = new PlanningViewModel
        {
            Date = jour,
            Filtre = filtre,
            PsychiatreId = estPsychiatre ? null : psychiatreId
        };

        var accessibles = RendezVousAccessibles().AsNoTracking();
        if (planning.PsychiatreId is int praticien)
            accessibles = accessibles.Where(r => r.PsychiatreId == praticien);
        if (!estPsychiatre)
            await ChargerPsychiatresAsync(psychiatreId, historique: true);

        var debut = planning.Lundi;
        var fin = planning.FinSemaineExclusive;
        var query = accessibles.Where(r => r.DateHeure >= debut && r.DateHeure < fin);
        if (debut > DateTime.MinValue)
        {
            // Inclure la fin d'un éventuel rendez-vous du dimanche qui dépasse minuit.
            var veille = debut.AddDays(-1);
            query = accessibles.Where(r => r.DateHeure >= veille && r.DateHeure < fin
                && (r.DateHeure >= debut || r.DateHeure.AddMinutes(r.DureeMinutes) > debut));
        }
        var semaineComplete = query;
        if (planning.Filtre is StatutRendezVous statut)
            query = query.Where(r => r.Statut == statut);

        planning.RendezVous = await query.OrderBy(r => r.DateHeure)
            .ThenBy(r => r.PsychiatreId).ThenBy(r => r.RendezVousId)
            .Select(r => new RendezVousPlanning(r.RendezVousId, r.DateHeure, r.DureeMinutes, r.TypeSeance,
                r.Statut, r.Patient.Prenom + " " + r.Patient.Nom, r.Psychiatre.Prenom + " " + r.Psychiatre.Nom, r.Motif))
            .ToListAsync();
        // Seul le psychiatre reçoit les identifiants des séances.
        planning.SeancesParRendezVous = await query.Where(r => r.Consultation != null)
            .Select(r => new
            {
                r.RendezVousId,
                SeanceId = estPsychiatre ? (int?)r.Consultation!.ConsultationId : null
            })
            .ToDictionaryAsync(r => r.RendezVousId, r => r.SeanceId);

        planning.Grille = new GrilleSemaine(debut, fin, planning.RendezVous);
        if (!estPsychiatre && (User.IsInRole("Administrateur") || User.IsInRole("Secretaire")))
        {
            var actifs = _context.PsychiatresActifs();
            planning.CreationPossible = psychiatreId is int id
                ? await actifs.AnyAsync(p => p.PsychiatreId == id)
                : await actifs.AnyAsync();

            if (planning.CreationPossible)
            {
                // Un filtre de statut ne libère pas les rendez-vous masqués.
                if (planning.Filtre is StatutRendezVous selection)
                {
                    var masques = await semaineComplete
                        .Where(r => r.Statut != selection && r.Statut != StatutRendezVous.Annule)
                        .Select(r => new { r.DateHeure, r.DureeMinutes }).ToListAsync();
                    foreach (var r in masques)
                        planning.Grille.Reserver(r.DateHeure, r.DureeMinutes);
                }
                planning.Grille.ProposerDeparts(DateTime.Now);
            }
        }
        return View(planning);
    }

    // Création : Administrateur et Secrétaire
    [Authorize(Roles = "Administrateur,Secretaire")]
    [HttpGet]
    public async Task<IActionResult> Create(DateTime? date, int? minute = null, int? praticien = null,
        StatutRendezVous? filtre = null)
    {
        if (!ModelState.IsValid || date?.Date == DateTime.MaxValue.Date ||
            (minute.HasValue && (!date.HasValue || minute is < 0 or >= 1440)))
            return BadRequest();

        var jour = date?.Date ?? DateTime.Today.AddDays(1);
        var debut = jour.AddMinutes(minute ?? 9 * 60);
        if (minute.HasValue)
        {
            // Une grille restée ouverte peut être périmée. Ne jamais décaler le créneau choisi.
            var indisponible = debut < DateTime.Now;
            if (!indisponible && praticien is int id)
            {
                indisponible = !await _context.PsychiatresActifs().AnyAsync(p => p.PsychiatreId == id)
                    || await _service.TrouverConflitAsync(id, debut, RendezVousService.DureePourType(TypeSeance.Suivi)) != null;
            }
            if (indisponible)
            {
                TempData["Erreur"] = "Ce créneau n’est plus disponible. Choisissez un autre horaire.";
                return RedirectToAction(nameof(Index), new { date = jour.ToString("yyyy-MM-dd"), psychiatreId = praticien, filtre });
            }
        }
        else if (debut < DateTime.Now)
        {
            var prochaineHeure = DateTime.Today.AddHours(DateTime.Now.Hour + 1);
            debut = jour == DateTime.Today && prochaineHeure.Date == jour
                ? prochaineHeure : DateTime.Today.AddDays(1).AddHours(9);
        }
        await ChargerPatientsAsync();
        await ChargerPsychiatresAsync(praticien);
        return View(new RendezVousFormViewModel
        {
            TypeSeance = minute.HasValue ? TypeSeance.Suivi : TypeSeance.PremiereConsultation,
            DatePlanning = date,
            Praticien = praticien,
            Filtre = filtre,
            DateHeure = debut,
            PsychiatreId = praticien
        });
    }

    private IActionResult AfficherRendezVous(RendezVous rdv, RendezVousFormViewModel model)
    {
        // Garder les filtres uniquement si le rendez-vous reste visible après enregistrement.
        model.DatePlanning = rdv.DateHeure.Date;
        if (model.Praticien != rdv.PsychiatreId) model.Praticien = null;
        if (model.Filtre != rdv.Statut) model.Filtre = null;
        return RedirectToAction(nameof(Index), model.RetourAuPlanning());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Create(RendezVousFormViewModel model)
    {
        model.RendezVousId = 0;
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
        _audit.Ajouter(rdv.PatientId, "Création", "Rendez-vous");
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Rendez-vous créé avec succès.";
        return AfficherRendezVous(rdv, model);
    }

    private async Task<bool> EstVerrouilleAsync(RendezVous rdv) =>
        RendezVousService.StatutsSuivants(rdv.Statut).Length == 0 ||
        await _context.Consultations.AnyAsync(c => c.RendezVousId == rdv.RendezVousId);

    private IActionResult RetourPlanning(RendezVous rdv)
    {
        TempData["Erreur"] = "Ce rendez-vous est clôturé ou possède déjà une séance. Modification impossible.";
        return RedirectToAction(nameof(Index), new { date = rdv.DateHeure.ToString("yyyy-MM-dd") });
    }

    // Modification : Administrateur et Secrétaire
    [Authorize(Roles = "Administrateur,Secretaire")]
    [HttpGet]
    public async Task<IActionResult> Edit(int? id, DateTime? date = null,
        int? praticien = null, StatutRendezVous? filtre = null)
    {
        if (id == null) return NotFound();

        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();
        if (await EstVerrouilleAsync(rdv)) return RetourPlanning(rdv);

        await ChargerPatientsAsync(rdv.PatientId);
        await ChargerPsychiatresAsync(rdv.PsychiatreId);

        await _audit.LireAsync(rdv.PatientId, "Rendez-vous");
        return View(new RendezVousFormViewModel
        {
            DatePlanning = date ?? rdv.DateHeure.Date,
            Praticien = praticien,
            Filtre = filtre,
            RendezVousId = rdv.RendezVousId,
            PatientId = rdv.PatientId,
            PsychiatreId = rdv.PsychiatreId,
            DateHeure = rdv.DateHeure,
            TypeSeance = rdv.TypeSeance,
            Motif = rdv.Motif
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Edit(int id, RendezVousFormViewModel model)
    {
        if (id != model.RendezVousId) return NotFound();

        // Garder le verrou SQL jusqu'à la sauvegarde, même si le formulaire était déjà ouvert.
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.VerrouillerRendezVousAsync(id);
        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();
        if (await EstVerrouilleAsync(rdv)) return RetourPlanning(rdv);

        await ValiderAsync(model, rdv.DateHeure);

        if (!ModelState.IsValid)
        {
            await ChargerPatientsAsync(model.PatientId);
            await ChargerPsychiatresAsync(model.PsychiatreId);
            return View(model);
        }

        int ancienPatientId = rdv.PatientId;
        rdv.PatientId = model.PatientId!.Value;
        rdv.PsychiatreId = model.PsychiatreId!.Value;
        rdv.DateHeure = model.DateHeure!.Value;
        rdv.TypeSeance = model.TypeSeance;
        rdv.DureeMinutes = RendezVousService.DureePourType(model.TypeSeance);
        rdv.Motif = model.Motif;

        if (ancienPatientId != rdv.PatientId)
            _audit.Ajouter(ancienPatientId, "Modification", "Rendez-vous");
        if (_context.ChangeTracker.HasChanges())
            _audit.Ajouter(rdv.PatientId, "Modification", "Rendez-vous");
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Succes"] = "Rendez-vous modifié avec succès.";
        return AfficherRendezVous(rdv, model);
    }

    // Changement de statut : tous les rôles (le psychiatre, uniquement sur ses rendez-vous)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerStatut(int id, StatutRendezVous statut, int? psychiatreId,
        StatutRendezVous? filtre = null, DateTime? datePlanning = null)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.VerrouillerRendezVousAsync(id);
        var rdv = await RendezVousAccessibles().FirstOrDefaultAsync(r => r.RendezVousId == id);
        if (rdv == null) return NotFound();
        if (await EstVerrouilleAsync(rdv)) return RetourPlanning(rdv);

        if (!ModelState.IsValid || !RendezVousService.StatutsSuivants(rdv.Statut).Contains(statut))
        {
            TempData["Erreur"] = "Ce changement de statut n'est pas autorisé.";
        }
        else
        {
            rdv.Statut = statut;
            _audit.Ajouter(rdv.PatientId, "Modification", "Rendez-vous");
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Succes"] = $"Statut mis à jour : {statut.Libelle()}.";
        }

        var retour = datePlanning ?? rdv.DateHeure;
        return RedirectToAction(nameof(Index), new { date = retour.ToString("yyyy-MM-dd"), psychiatreId, filtre });
    }
}

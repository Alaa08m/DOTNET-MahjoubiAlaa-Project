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

[Authorize(Roles = "Administrateur,Psychiatre,Secretaire")]
public class PatientsController : Controller
{
    private const int TaillePage = 10;

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditService _audit;

    public PatientsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, AuditService audit)
    {
        _context = context;
        _userManager = userManager;
        _audit = audit;
    }

    // Un psychiatre ne voit que SES patients ; les autres rôles voient tout
    private IQueryable<Patient> PatientsAccessibles()
    {
        var query = _context.Patients.AsQueryable();

        if (User.IsInRole("Psychiatre"))
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return query.Where(p => false);
            query = query.Where(p => p.Psychiatre.UserId == userId);
        }
        return query;
    }

    private async Task ChargerPsychiatresAsync(int? selection = null, int? referentActuel = null)
    {
        var psychiatres = await _context.PsychiatresActifs(referentActuel)
            .OrderBy(p => p.Nom)
            .Select(p => new { p.PsychiatreId, NomComplet = p.Prenom + " " + p.Nom })
            .ToListAsync();
        ViewBag.Psychiatres = new SelectList(psychiatres, "PsychiatreId", "NomComplet", selection);
    }

    private async Task ValiderReglesAsync(PatientFormViewModel model, int? referentActuel = null)
    {
        if (!User.IsInRole("Psychiatre") && model.PsychiatreId.HasValue &&
            !await _context.PsychiatresActifs(referentActuel).AnyAsync(p => p.PsychiatreId == model.PsychiatreId.Value))
            ModelState.AddModelError(nameof(model.PsychiatreId), "Choisissez un psychiatre actif.");


        if (model.DateNaissance.HasValue && model.DateNaissance.Value.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DateNaissance), "La date de naissance ne peut pas être dans le futur.");

        var cin = model.Cin?.Trim().ToUpper();
        if (!string.IsNullOrEmpty(cin) &&
            await _context.Patients.AnyAsync(p => p.Cin == cin && p.PatientId != model.PatientId))
            ModelState.AddModelError(nameof(model.Cin), "Ce CIN existe déjà.");
    }

    private static void AppliquerFicheAdministrative(Patient patient, PatientFormViewModel model)
    {
        patient.Nom = model.Nom.Trim();
        patient.Prenom = model.Prenom.Trim();
        patient.Cin = model.Cin.Trim().ToUpper();
        patient.DateNaissance = model.DateNaissance!.Value;
        patient.Sexe = model.Sexe;
        patient.Telephone = model.Telephone;
        patient.Adresse = model.Adresse;
        patient.PersonneAContacter = model.PersonneAContacter;
        patient.ConsentementDonnees = model.ConsentementDonnees;
    }

    // Liste, recherche et pagination
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index(string? recherche, bool archives = false, int page = 1, int? psychiatreId = null)
    {
        var query = PatientsAccessibles().AsNoTracking().Where(p => p.Archive == archives);
        var referents = new List<SelectListItem>();
        if (!User.IsInRole("Psychiatre"))
        {
            var praticiens = await _context.Psychiatres.AsNoTracking().OrderBy(p => p.Nom)
                .ThenBy(p => p.Prenom).ThenBy(p => p.PsychiatreId)
                .Select(p => new { p.PsychiatreId, Nom = p.Prenom + " " + p.Nom }).ToListAsync();
            referents = praticiens.Select(p => new SelectListItem("Dr " + p.Nom,
                p.PsychiatreId.ToString(), p.PsychiatreId == psychiatreId)).ToList();
            if (psychiatreId.HasValue) query = query.Where(p => p.PsychiatreId == psychiatreId.Value);
        }
        else psychiatreId = null;

        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
        {
            int.TryParse(mot.TrimStart('#'), out int dossier);
            var chiffres = mot.Replace("-", "").Replace(".", "").Replace("(", "").Replace(")", "");
            query = query.Where(p => p.PatientId == dossier
                || EF.Functions.Collate(p.Prenom + " " + p.Nom + " " + p.Cin, ListesHorizon.Collation).Contains(mot)
                || (chiffres != "" && p.Telephone != null && p.Telephone.Replace(" ", "").Replace("-", "")
                    .Replace(".", "").Replace("(", "").Replace(")", "").Contains(chiffres)));
        }

        int total = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        page = Math.Clamp(page, 1, totalPages);

        var patients = await query
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom).ThenBy(p => p.PatientId)
            .Skip((page - 1) * TaillePage)
            .Take(TaillePage)
            .Select(p => new PatientAnnuaire(p.PatientId, p.Nom, p.Prenom, p.Cin,
                p.DateNaissance, p.Telephone, p.Archive, p.Psychiatre.Prenom + " " + p.Psychiatre.Nom))
            .ToListAsync();

        return View(new PatientListViewModel
        {
            Patients = patients,
            Recherche = recherche,
            AfficherArchives = archives,
            Page = page,
            TotalPages = totalPages,
            PsychiatreId = psychiatreId,
            Referents = referents,
            TotalPatients = total
        });
    }

    // Dossier du patient
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Details(int? id, [FromServices] DossierPatientService dossiers,
        RubriqueDossier? onglet = null, int numero = 1, bool? passes = null)
    {
        if (id == null) return NotFound();
        var psy = User.IsInRole("Psychiatre");
        var rubrique = onglet ?? (psy ? RubriqueDossier.Chronologie : RubriqueDossier.Fiche);
        if (!psy && rubrique is not (RubriqueDossier.Fiche or RubriqueDossier.RendezVous))
            return Forbid();

        var dossier = await dossiers.ChargerAsync(User, id.Value, rubrique, numero, passes);
        if (dossier == null) return NotFound();

        await _audit.LireAsync(id.Value, "Dossier patient");
        return View(dossier);
    }

    // Création : Administrateur et Secrétaire
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Create()
    {
        await ChargerPsychiatresAsync();
        return View(new PatientFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {
        await ValiderReglesAsync(model);

        if (!ModelState.IsValid)
        {
            await ChargerPsychiatresAsync(model.PsychiatreId);
            return View(model);
        }

        var patient = new Patient { PsychiatreId = model.PsychiatreId!.Value };
        AppliquerFicheAdministrative(patient, model);

        _context.Patients.Add(patient);
        _audit.CreationPatient(patient);
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Patient ajouté avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        bool psy = User.IsInRole("Psychiatre");
        var model = await PatientsAccessibles().AsNoTracking()
            .Where(p => p.PatientId == id)
            .Select(p => new PatientFormViewModel
            {
                PatientId = p.PatientId, Nom = p.Nom, Prenom = p.Prenom, Cin = p.Cin,
                DateNaissance = p.DateNaissance, Sexe = p.Sexe, Telephone = p.Telephone,
                Adresse = p.Adresse, PersonneAContacter = p.PersonneAContacter,
                PsychiatreId = p.PsychiatreId, ConsentementDonnees = p.ConsentementDonnees,
                AntecedentsPersonnels = psy ? p.AntecedentsPersonnels : null,
                AntecedentsFamiliaux = psy ? p.AntecedentsFamiliaux : null,
                Allergies = psy ? p.Allergies : null
            }).SingleOrDefaultAsync();
        if (model == null) return NotFound();

        if (!psy) await ChargerPsychiatresAsync(model.PsychiatreId, model.PsychiatreId);
        await _audit.LireAsync(model.PatientId, "Dossier patient");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientFormViewModel model)
    {
        if (id != model.PatientId) return NotFound();

        var patient = await PatientsAccessibles().FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient == null) return NotFound();

        bool estPsychiatre = User.IsInRole("Psychiatre");
        if (estPsychiatre)
            ModelState.Remove(nameof(model.PsychiatreId));   // un psychiatre ne change pas le référent

        await ValiderReglesAsync(model, patient.PsychiatreId);

        if (!ModelState.IsValid)
        {
            if (!estPsychiatre) await ChargerPsychiatresAsync(model.PsychiatreId, patient.PsychiatreId);
            return View(model);
        }

        AppliquerFicheAdministrative(patient, model);

        if (estPsychiatre)
        {
            patient.AntecedentsPersonnels = model.AntecedentsPersonnels;
            patient.AntecedentsFamiliaux = model.AntecedentsFamiliaux;
            patient.Allergies = model.Allergies;
        }
        else
        {
            patient.PsychiatreId = model.PsychiatreId!.Value;
        }

        if (_context.ChangeTracker.HasChanges())
            _audit.Ajouter(patient.PatientId, "Modification", "Dossier patient");
        await _context.SaveChangesAsync();
        TempData["Succes"] = "Patient modifié avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Archivage logique (pas de suppression)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrateur,Secretaire")]
    public async Task<IActionResult> ChangerArchivage(int id, bool archiver)
    {
        var patient = await PatientsAccessibles().FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient == null) return NotFound();

        if (patient.Archive != archiver)
            _audit.Ajouter(patient.PatientId, archiver ? "Archivage" : "Restauration", "Dossier patient");
        patient.Archive = archiver;
        await _context.SaveChangesAsync();

        TempData["Succes"] = archiver ? "Patient archivé." : "Patient restauré.";
        return RedirectToAction(nameof(Index), new { archives = !archiver });
    }
}

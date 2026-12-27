using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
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

    public PatientsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Un psychiatre ne voit que SES patients ; les autres rôles voient tout
    private IQueryable<Patient> PatientsAccessibles()
    {
        var query = _context.Patients.Include(p => p.Psychiatre).AsQueryable();

        if (User.IsInRole("Psychiatre"))
        {
            var userId = _userManager.GetUserId(User);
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
    public async Task<IActionResult> Index(string? recherche, bool archives = false, int page = 1)
    {
        var query = PatientsAccessibles().Where(p => p.Archive == archives);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();
            query = query.Where(p => p.Nom.Contains(terme)
                                  || p.Prenom.Contains(terme)
                                  || p.Cin.Contains(terme)
                                  || (p.Telephone != null && p.Telephone.Contains(terme)));
        }

        int total = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)TaillePage));
        page = Math.Clamp(page, 1, totalPages);

        var patients = await query
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom)
            .Skip((page - 1) * TaillePage)
            .Take(TaillePage)
            .ToListAsync();

        return View(new PatientListViewModel
        {
            Patients = patients,
            Recherche = recherche,
            AfficherArchives = archives,
            Page = page,
            TotalPages = totalPages,
            TotalPatients = total
        });
    }

    // Dossier du patient
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var patient = await PatientsAccessibles().FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient == null) return NotFound();

        return View(patient);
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
        await _context.SaveChangesAsync();

        TempData["Succes"] = "Patient ajouté avec succès.";
        return RedirectToAction(nameof(Index));
    }

    // Modification
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var patient = await PatientsAccessibles().FirstOrDefaultAsync(p => p.PatientId == id);
        if (patient == null) return NotFound();

        var model = new PatientFormViewModel
        {
            PatientId = patient.PatientId,
            Nom = patient.Nom,
            Prenom = patient.Prenom,
            Cin = patient.Cin,
            DateNaissance = patient.DateNaissance,
            Sexe = patient.Sexe,
            Telephone = patient.Telephone,
            Adresse = patient.Adresse,
            PersonneAContacter = patient.PersonneAContacter,
            PsychiatreId = patient.PsychiatreId,
            ConsentementDonnees = patient.ConsentementDonnees
        };

        // Les données cliniques ne sont envoyées qu'au psychiatre
        if (User.IsInRole("Psychiatre"))
        {
            model.AntecedentsPersonnels = patient.AntecedentsPersonnels;
            model.AntecedentsFamiliaux = patient.AntecedentsFamiliaux;
            model.Allergies = patient.Allergies;
        }

        await ChargerPsychiatresAsync(model.PsychiatreId, patient.PsychiatreId);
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
            await ChargerPsychiatresAsync(model.PsychiatreId, patient.PsychiatreId);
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

        patient.Archive = archiver;
        await _context.SaveChangesAsync();

        TempData["Succes"] = archiver ? "Patient archivé." : "Patient restauré.";
        return RedirectToAction(nameof(Index), new { archives = !archiver });
    }
}

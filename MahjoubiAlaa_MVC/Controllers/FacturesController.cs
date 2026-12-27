using System.Globalization;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = "Administrateur,Secretaire,Psychiatre")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class FacturesController(FactureService service, AuditService audit) : Controller
{
    private const string Gestion = "Administrateur,Secretaire";

    [HttpGet]
    public Task<IActionResult> Index([FromQuery] FiltreFactures filtre) => AfficherAsync(filtre, false);

    [HttpGet, Authorize(Roles = Gestion)]
    public Task<IActionResult> AFacturer([FromQuery] FiltreFactures filtre) => AfficherAsync(filtre, true);

    private async Task<IActionResult> AfficherAsync(FiltreFactures filtre, bool aFacturer)
    {
        if (!ModelState.IsValid)
            return View("Index", new JournalFactures(filtre, aFacturer, 1, 0, [], []));
        return View("Index", await service.JournalAsync(User, filtre, aFacturer));
    }

    [HttpGet, Authorize(Roles = Gestion)]
    public async Task<IActionResult> DepuisRendezVous(int id)
    {
        var seanceId = await service.SeanceDuRendezVousAsync(id);
        if (!seanceId.HasValue) return NotFound();
        return RedirectToAction(nameof(Create), new { id = seanceId.Value });
    }

    [HttpGet, Authorize(Roles = Gestion)]
    public async Task<IActionResult> Create(int id)
    {
        var seance = await service.ChargerSeanceAsync(id);
        if (seance == null) return NotFound();
        var existante = await service.FactureExistanteAsync(id);
        if (existante.HasValue) return RedirectToAction(nameof(Details), new { id = existante.Value });

        await audit.LireAsync(seance.PatientId, "Facturation");
        return View(new CreationFacture
        {
            Seance = seance, Remise = "0", TarifAffiche = seance.Tarif.ToString("0.00", CultureInfo.InvariantCulture)
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Gestion)]
    public async Task<IActionResult> Create(int id, CreationFacture model)
    {
        var seance = await service.ChargerSeanceAsync(id);
        if (seance == null) return NotFound();
        model.Seance = seance;
        if (!FactureService.LireMontant(model.TarifAffiche, out var tarif) || tarif != seance.Tarif)
        {
            TempData["Erreur"] = "Le tarif a changé. Vérifiez le nouveau montant avant de confirmer.";
            return RedirectToAction(nameof(Create), new { id });
        }
        if (!FactureService.LireMontant(model.Remise, out var remise))
            ModelState.AddModelError(nameof(model.Remise), "Utilisez un montant positif ou nul, avec deux décimales au maximum.");
        else if (remise > seance.Tarif)
            ModelState.AddModelError(nameof(model.Remise), "La remise ne peut pas dépasser le montant de la séance.");

        if (!ModelState.IsValid) return View(model);
        try
        {
            var resultat = await service.EmettreAsync(id, tarif, remise);
            if (resultat.Id.HasValue)
            {
                TempData["Info"] = resultat.Erreur ?? "Facture créée.";
                return RedirectToAction(nameof(Details), new { id = resultat.Id.Value });
            }
            ModelState.AddModelError("", resultat.Erreur ?? "La facture n’a pas pu être créée.");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Échec de la sauvegarde. Vérifiez la liste des factures avant de recommencer.");
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await service.DetailsAsync(User, id);
        if (model == null) return NotFound();
        await audit.LireAsync(model.Facture.PatientId, "Facture");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Gestion)]
    public async Task<IActionResult> Encaisser(int id, SaisiePaiement saisie)
    {
        if (!FactureService.LireMontant(saisie.Montant, out var montant) || montant <= 0m)
            ModelState.AddModelError(nameof(saisie.Montant), "Saisissez un montant supérieur à 0, avec deux décimales au maximum.");

        if (!ModelState.IsValid)
        {
            var details = await service.DetailsAsync(User, id, saisie);
            if (details == null) return NotFound();
            return View("Details", details);
        }

        try
        {
            var erreur = await service.EncaisserAsync(id, montant, saisie.Mode!.Value, saisie.NombrePaiements!.Value);
            if (erreur == null) TempData["Info"] = "Paiement enregistré.";
            else TempData["Erreur"] = erreur;
        }
        catch (DbUpdateException)
        {
            TempData["Erreur"] = "Échec de l’enregistrement. Consultez les paiements avant de recommencer.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize(Roles = RolesCabinet.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuditController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] FiltreAudit filtre)
    {
        const int taille = 20;
        var journal = db.AuditLogs.AsNoTracking();
        var rubriques = await journal.Where(a => a.Entite != null)
            .Select(a => a.Entite!).Distinct().OrderBy(n => n).ToListAsync();

        var debut = filtre.Debut?.Date;
        var fin = filtre.Fin?.Date;
        if (debut > fin)
            ModelState.AddModelError("", "La date de début doit précéder ou égaler la date de fin.");
        if (!ModelState.IsValid)
        {
            filtre.Numero = 1;
            return View(new ListeAudit(filtre, [], rubriques, 0, 1));
        }

        if (debut.HasValue) journal = journal.Where(a => a.Date >= debut.Value);
        if (fin.HasValue && fin.Value < DateTime.MaxValue.Date)
        {
            var lendemain = fin.Value.AddDays(1);
            journal = journal.Where(a => a.Date < lendemain);
        }
        if (!string.IsNullOrEmpty(filtre.Role))
            journal = journal.Where(a => a.RoleUtilisateur == filtre.Role);
        if (!string.IsNullOrEmpty(filtre.Operation))
            journal = journal.Where(a => a.Action == filtre.Operation);
        if (!string.IsNullOrEmpty(filtre.Rubrique))
            journal = journal.Where(a => a.Entite == filtre.Rubrique);

        filtre.Recherche = filtre.Recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(filtre.Recherche))
        {
            int.TryParse(mot.TrimStart('#'), out var id);
            journal = journal.Where(a => a.PatientId == id
                || EF.Functions.Collate((a.Compte ?? a.UserId) + " " + (a.AdresseIp ?? "")
                    + " " + (a.Entite ?? "") + " " + a.Action, ListesHorizon.Collation).Contains(mot)
                || (a.Patient != null && EF.Functions.Collate(a.Patient.Prenom + " " + a.Patient.Nom,
                    ListesHorizon.Collation).Contains(mot)));
        }

        var total = await journal.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        filtre.Numero = Math.Clamp(filtre.Numero, 1, pages);
        var lignes = await journal.OrderByDescending(a => a.Date).ThenByDescending(a => a.AuditLogId)
            .Skip((filtre.Numero - 1) * taille).Take(taille)
            .Select(a => new LigneAudit(a.Date, a.Compte ?? a.UserId, a.RoleUtilisateur, a.Action,
                a.Entite, a.PatientId, a.Patient == null ? null : a.Patient.Prenom + " " + a.Patient.Nom,
                a.AdresseIp)).ToListAsync();
        return View(new ListeAudit(filtre, lignes, rubriques, total, pages));
    }
}

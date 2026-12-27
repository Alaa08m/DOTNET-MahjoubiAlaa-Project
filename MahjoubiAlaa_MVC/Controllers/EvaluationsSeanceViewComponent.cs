using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

public class EvaluationsSeanceViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> users,
    EvaluationService service) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int id)
    {
        var userId = users.GetUserId(HttpContext.User);
        if (string.IsNullOrEmpty(userId) || !HttpContext.User.IsInRole("Psychiatre")) return Content("");

        var patient = await service.Seances(userId).Where(c => c.ConsultationId == id)
            .Select(c => new { c.RendezVous.PatientId, EstReferent = c.RendezVous.Patient.Psychiatre.UserId == userId })
            .SingleOrDefaultAsync();
        if (patient == null) return Content("");

        var lignes = await service.Evaluations(userId).Where(v => v.ConsultationId == id)
            .OrderBy(v => v.Echelle.Nom).Select(EvaluationService.Ligne).ToListAsync();
        var disponibles = await db.Echelles.AsNoTracking()
            .Where(e => !db.Evaluations.Any(v => v.ConsultationId == id && v.EchelleId == e.EchelleId))
            .OrderBy(e => e.Nom).ToListAsync();
        var choix = disponibles.Select(e => new SelectListItem(
            $"{e.Nom} ({e.ScoreMin} à {e.ScoreMax})", e.EchelleId.ToString())).ToList();

        return View("~/Views/Shared/_EvaluationsSeance.cshtml",
            new EvaluationsSeance(id, patient.PatientId, patient.EstReferent, lignes, choix));
    }
}

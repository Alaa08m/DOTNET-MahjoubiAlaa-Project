using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

public class DiagnosticsSeanceViewComponent(ApplicationDbContext db, UserManager<ApplicationUser> users)
    : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int id)
    {
        var userId = users.GetUserId(HttpContext.User);
        if (userId == null || !HttpContext.User.IsInRole("Psychiatre")) return Content("");
        var lignes = await db.ConsultationDiagnostics
            .Where(d => d.ConsultationId == id && d.Consultation.RendezVous.Psychiatre.UserId == userId)
            .OrderByDescending(d => d.Principal).ThenBy(d => d.Diagnostic.Code)
            .Select(d => new LigneDiagnostic(d.Principal, d.Diagnostic.Code, d.Diagnostic.Libelle, d.Remarque))
            .ToListAsync();
        return View("~/Views/Shared/_DiagnosticsSeance.cshtml", new ResumeDiagnostics(id, lignes));
    }
}

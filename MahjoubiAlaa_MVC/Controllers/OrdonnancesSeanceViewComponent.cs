using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Controllers;

public class OrdonnancesSeanceViewComponent(OrdonnanceService service) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int id)
    {
        var user = HttpContext.User;
        if (!await service.SeancesDuPraticien(user).AnyAsync(c => c.ConsultationId == id))
            return Content("");

        var lignes = await service.Accessibles(user).Where(o => o.ConsultationId == id)
            .OrderByDescending(o => o.Date).ThenByDescending(o => o.OrdonnanceId)
            .Select(OrdonnanceService.Resume).ToListAsync();
        return View("~/Views/Shared/_OrdonnancesSeance.cshtml", new OrdonnancesSeance(id, lignes));
    }
}

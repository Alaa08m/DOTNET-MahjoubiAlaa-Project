using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.Services;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MahjoubiAlaa_MVC.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController(DashboardService service, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (User.IsInRole(RolesCabinet.Admin)) return RedirectToAction(nameof(Administrateur));
        if (User.IsInRole(RolesCabinet.Psy)) return RedirectToAction(nameof(Psychiatre));
        if (User.IsInRole(RolesCabinet.Accueil)) return RedirectToAction(nameof(Secretaire));
        return View("~/Views/Home/Index.cshtml");
    }

    [HttpGet, Authorize(Roles = RolesCabinet.Admin)]
    public async Task<IActionResult> Administrateur() =>
        View(await service.AdministrationAsync(DateTime.Today));

    [HttpGet, Authorize(Roles = RolesCabinet.Psy)]
    public async Task<IActionResult> Psychiatre(int pageSuivi = 1)
    {
        var id = users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(id)) return Forbid();
        return View(await service.PsychiatreAsync(id, DateTime.Today, pageSuivi));
    }

    [HttpGet, Authorize(Roles = RolesCabinet.Psy)]
    public async Task<IActionResult> Suivi(string? recherche, int pageSuivi = 1)
    {
        var id = users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(id)) return Forbid();
        return View(await service.SuiviAsync(id, pageSuivi, recherche));
    }

    [HttpGet, Authorize(Roles = RolesCabinet.Accueil)]
    public async Task<IActionResult> Secretaire() =>
        View(await service.AccueilAsync(DateTime.Today));
}

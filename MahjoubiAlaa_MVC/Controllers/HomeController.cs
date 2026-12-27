using MahjoubiAlaa_MVC.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;

namespace MahjoubiAlaa_MVC.Controllers
{
    public class HomeController : Controller
    {
        [Authorize]
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Dashboard");
        }

        [AllowAnonymous, HttpGet]
        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous, IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            // Le statut vient du middleware, jamais d'une valeur soumise par le navigateur.
            var code = HttpContext.Features.Get<IStatusCodeReExecuteFeature>() is null
                ? StatusCodes.Status500InternalServerError
                : Response.StatusCode;
            Response.StatusCode = code;
            return View(new ErrorViewModel
            {
                Code = code,
                RequestId = code >= 500 ? Activity.Current?.Id ?? HttpContext.TraceIdentifier : null
            });
        }
    }
}

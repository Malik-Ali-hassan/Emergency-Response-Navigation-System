using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using AIEmergencyNavigation.Models;
using AIEmergencyNavigation.Areas.Identity.Data;

namespace AIEmergencyNavigation.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<AIEmergencyNavigationUser> _userManager;
        private readonly SignInManager<AIEmergencyNavigationUser> _signInManager;

        public HomeController(ILogger<HomeController> logger,
                              UserManager<AIEmergencyNavigationUser> userManager,
                              SignInManager<AIEmergencyNavigationUser> signInManager)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // 🚀 This is the landing action. It will redirect to role-based dashboards.
        public async Task<IActionResult> Index()
        {
            if (_signInManager.IsSignedIn(User))
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    var roles = await _userManager.GetRolesAsync(user);

                    if (roles.Contains("Admin"))
                    {
                        return RedirectToAction("Index", "Dashboard"); // Admin dashboard controller
                    }
                    else if (roles.Contains("User"))
                    {
                        return RedirectToAction("UserPanel", "Home"); // User panel
                    }
                    else if (roles.Contains("Police"))
                    {
                        return RedirectToAction("PolicePanel", "Police"); // ✅ Corrected!
                    }
                    else if (roles.Contains("Ambulance"))
                    {
                        return RedirectToAction("AmbulancePanel", "Ambulance"); // Make sure this controller and view exist
                    }
                    else if (roles.Contains("FireBrigade"))
                    {
                        return RedirectToAction("FireBrigadePanel", "FireBrigade"); // Same here
                    }
                }

                // fallback if user is null
                return RedirectToAction("Error");
            }

            // Not logged in
            return View();
        }

        // ✅ This is the professional User Panel (must have View at /Views/Home/UserPanel.cshtml)
        [Authorize(Roles = "User")]
        public IActionResult UserPanel()
        {
            return View();
        }

        // Static Privacy View
        public IActionResult Privacy()
        {
            return View();
        }

        // Default Error Page
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}

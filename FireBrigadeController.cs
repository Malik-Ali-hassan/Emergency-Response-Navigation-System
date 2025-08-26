using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;

namespace EmergencyNavigationSystemAI.Controllers
{
    [Authorize(Roles = "Admin,FireBrigade")]
    public class FireBrigadeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FireBrigadeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var totalReports = _context.EmergencyReports.Count(r => r.EmergencyType == "Fire");

            var latestReports = _context.EmergencyReports
                .Where(r => r.EmergencyType == "Fire")
                .OrderByDescending(r => r.CreatedAt)
                .Take(5)
                .ToList();

            var latestRoutes = _context.RouteSuggestions
                .Where(r => r.EmergencyType == "Fire")
                .OrderByDescending(r => r.SuggestedAt)
                .Take(5)
                .ToList();

            var suggestedHistory = _context.RouteSuggestions
                .Where(r => r.EmergencyType == "Fire")
                .OrderByDescending(r => r.SuggestedAt)
                .ToList();

            var model = new DashboardViewModel
            {
                TotalReports = totalReports,
                TotalRoutes = latestRoutes.Count,
                LatestReports = latestReports,
                LatestRoutes = latestRoutes,
                SuggestedRoutesHistory = suggestedHistory
            };

            ViewBag.AmbulanceCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Ambulance");
            ViewBag.FireCount = totalReports;
            ViewBag.PoliceCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Police");

            return View(model);
        }
    }
}

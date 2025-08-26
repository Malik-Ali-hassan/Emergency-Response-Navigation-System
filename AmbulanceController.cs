using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AIEmergencyNavigation.Data;

namespace EmergencyNavigationSystemAI.Controllers
{
    [Authorize(Roles = "Admin,Ambulance")]
    public class AmbulanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AmbulanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            var reports = _context.EmergencyReports.OrderByDescending(r => r.ReportedAt).ToList();
            return View(reports);
        }
    }
}

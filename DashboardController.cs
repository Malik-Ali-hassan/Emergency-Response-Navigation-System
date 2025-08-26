using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rotativa.AspNetCore; // ✅ Step 58: Add this
using System.Globalization;

namespace AIEmergencyNavigation.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var ambulanceCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Ambulance");
            var fireCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Fire");
            var policeCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Police");

            ViewBag.AmbulanceCount = ambulanceCount;
            ViewBag.FireCount = fireCount;
            ViewBag.PoliceCount = policeCount;

            var monthlyData = _context.EmergencyReports
                .GroupBy(r => new { r.ReportedAt.Year, r.ReportedAt.Month })
                .Select(g => new
                {
                    MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month),
                    MonthNumber = g.Key.Month,
                    Count = g.Count()
                })
                .OrderBy(m => m.MonthNumber)
                .ToList();

            ViewBag.Months = string.Join(",", monthlyData.Select(m => $"'{m.MonthName}'"));
            ViewBag.MonthlyCounts = string.Join(",", monthlyData.Select(m => m.Count));

            var reportMarkers = _context.EmergencyReports
                .Select(r => new
                {
                    r.Title,
                    r.EmergencyType,
                    r.Latitude,
                    r.Longitude
                })
                .ToList();

            ViewBag.ReportMarkers = System.Text.Json.JsonSerializer.Serialize(reportMarkers);

            var viewModel = new DashboardViewModel
            {
                TotalReports = _context.EmergencyReports.Count(),
                TotalRoutes = _context.RouteSuggestions.Count(),
                LatestReports = _context.EmergencyReports
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .ToList(),
                LatestRoutes = _context.RouteSuggestions
                    .OrderByDescending(r => r.SuggestedAt)
                    .Take(5)
                    .ToList(),
                SuggestedRoutesHistory = _context.RouteSuggestions
                    .OrderByDescending(r => r.SuggestedAt)
                    .Take(5)
                    .ToList()
            };

            return View(viewModel);
        }

        // ✅ Step 58: Export Admin Dashboard as PDF
        [HttpGet]
        public IActionResult ExportPdf()
        {
            var viewModel = new DashboardViewModel
            {
                TotalReports = _context.EmergencyReports.Count(),
                TotalRoutes = _context.RouteSuggestions.Count(),
                LatestReports = _context.EmergencyReports
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .ToList(),
                LatestRoutes = _context.RouteSuggestions
                    .OrderByDescending(r => r.SuggestedAt)
                    .Take(5)
                    .ToList(),
                SuggestedRoutesHistory = _context.RouteSuggestions
                    .OrderByDescending(r => r.SuggestedAt)
                    .Take(5)
                    .ToList()
            };

            return new ViewAsPdf("DashboardPdf", viewModel)
            {
                FileName = $"AdminDashboard_{DateTime.Now:yyyyMMdd}.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4,
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait
            };
        }
    }
}

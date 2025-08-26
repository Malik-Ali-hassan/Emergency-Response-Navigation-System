using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;
using AIEmergencyNavigation.Services;
using AIEmergencyNavigation.Helpers;   // ✅ Added for Nominatim
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rotativa.AspNetCore;
using ClosedXML.Excel;
using System.IO;

namespace EmergencyNavigationSystemAI.Controllers
{
    [Authorize]
    public class EmergencyReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ICustomEmailSender _emailSender;
        private readonly RazorViewToStringRenderer _razorRenderer;

        public EmergencyReportController(ApplicationDbContext context, ICustomEmailSender emailSender, RazorViewToStringRenderer razorRenderer)
        {
            _context = context;
            _emailSender = emailSender;
            _razorRenderer = razorRenderer;
        }

        // ---------- NEW: Quick Accident (Anonymous) ----------
        public class QuickAccidentDto
        {
            public double Latitude { get; set; }
            public double Longitude { get; set; }
            public double Accuracy { get; set; }
            public string? Address { get; set; } // From frontend (optional)
        }

        // ✅ Emergency Reports List
        public IActionResult List()
        {
            var reports = _context.EmergencyReports.ToList();
            return View(reports);
        }

        [HttpPost]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> QuickAccident([FromBody] QuickAccidentDto dto)
        {
            try
            {
                if (dto == null)
                    return BadRequest(new { success = false, message = "Invalid payload." });

                // ✅ Always try reverse geocode if no address given
                string locationText = !string.IsNullOrEmpty(dto.Address)
                    ? dto.Address
                    : await NominatimHelper.GetAddressFromCoordinates(dto.Latitude, dto.Longitude);

                var report = new EmergencyReports
                {
                    Title = "Accident (Quick Report)",
                    Description = $"Anonymous quick accident alert. GPS accuracy ~{Math.Round(dto.Accuracy)}m.",
                    Location = locationText,
                    Latitude = dto.Latitude,
                    Longitude = dto.Longitude,
                    ReportedAt = DateTime.Now,
                    CreatedAt = DateTime.Now,
                    Status = "Pending",
                    EmergencyType = "Accident",
                    UserId = "Anonymous",
                };

                report.ResponderType = SuggestResponderType(report.Title, report.Description);
                if (report.ResponderType == "Not Assigned")
                    report.ResponderType = "Ambulance";

                _context.EmergencyReports.Add(report);
                await _context.SaveChangesAsync();

                try
                {
                    string subject = "🚨 URGENT: Quick Accident Alert";
                    string htmlMessage = await _razorRenderer.RenderViewAsync(
                        ControllerContext,
                        "~/Views/Shared/EmailTemplates/AdminEmergencyNotification.cshtml",
                        report,
                        true);
                    await _emailSender.SendEmailAsync(subject, htmlMessage);
                }
                catch { }

                return Json(new { success = true, id = report.Id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
        // ---------- /NEW ----------

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmergencyReports report)
        {
            if (ModelState.IsValid)
            {
                // ✅ Add accurate address here too
                report.Location = await NominatimHelper.GetAddressFromCoordinates(report.Latitude, report.Longitude);

                report.ReportedAt = DateTime.Now;
                report.UserId = User.Identity?.Name ?? Guid.NewGuid().ToString();
                report.Status = "Pending";
                report.ResponderType = SuggestResponderType(report.Title, report.Description);
                report.EmergencyType = "General";

                _context.EmergencyReports.Add(report);
                await _context.SaveChangesAsync();

                TempData["success"] = "✅ Emergency Report Submitted Successfully!";

                string subject = "🚨 New Emergency Report Submitted";
                string htmlMessage = await _razorRenderer.RenderViewAsync(
                    ControllerContext,
                    "~/Views/Shared/EmailTemplates/AdminEmergencyNotification.cshtml",
                    report,
                    true);

                await _emailSender.SendEmailAsync(subject, htmlMessage);

                return RedirectToAction("Create");
            }

            return View(report);
        }

        private string SuggestResponderType(string title, string description)
        {
            var text = (title + " " + description).ToLower();

            if (text.Contains("fire") || text.Contains("smoke") || text.Contains("burn")) return "Fire Brigade";
            if (text.Contains("injury") || text.Contains("medical") || text.Contains("unconscious") || text.Contains("ambulance")) return "Ambulance";
            if (text.Contains("theft") || text.Contains("robbery") || text.Contains("crime") || text.Contains("gun") || text.Contains("blast")) return "Police";

            return "Not Assigned";
        }
    }
}

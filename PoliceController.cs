using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;

[Authorize(Roles = "Admin,Police")]
public class PoliceController : Controller
{
    private readonly ApplicationDbContext _context;

    public PoliceController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Dashboard()
    {
        return RedirectToAction("PolicePanel");
    }



    //new  alrm

    public async Task<IActionResult> PolicePanel()
    {
        var alerts = await _context.EmergencyReports
                        .Where(r => r.Status == "Critical")
                        .OrderByDescending(r => r.ReportedAt)
                        .Take(5)
                        .ToListAsync();

        var model = new DashboardViewModel
        {
            LatestAlerts = alerts,
            LatestReports = new List<EmergencyReports>(),
            LatestRoutes = new List<RouteSuggestion>(),
            // ✅ Correct class name
            TotalReports = 0,
            TotalRoutes = 0
        };


        return View(model);
    }




    public async Task<IActionResult> ViewReports()
    {
        var reports = await _context.EmergencyReports
            .Where(r => r.Status == "Pending")
            .ToListAsync();

        return View(reports);
    }

    public async Task<IActionResult> ViewResponses()
    {
        var responded = await _context.EmergencyReports
            .Where(r => r.Status == "Responded")
            .ToListAsync();

        return View(responded);
    }

    public async Task<IActionResult> SeeAlerts()
    {
        var alerts = await _context.EmergencyReports
            .Where(r => r.Status == "Critical")
            .ToListAsync();

        return View(alerts);
    }

    public async Task<IActionResult> UpdateStatus(int? id)
    {
        if (id == null) return NotFound();

        var report = await _context.EmergencyReports.FindAsync(id);
        if (report == null) return NotFound();

        return View(report);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var report = await _context.EmergencyReports.FindAsync(id);
        if (report == null) return NotFound();

        report.Status = status;
        _context.Update(report);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(ViewReports));
    }

    public async Task<IActionResult> ViewLocation(int? id)
    {
        if (id == null) return NotFound();

        var report = await _context.EmergencyReports.FindAsync(id);
        if (report == null) return NotFound();

        return View(report);
    }
}

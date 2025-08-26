using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace AIEmergencyNavigation.Controllers
{
    [Authorize]
    public class EmergencyNavigationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmergencyNavigationController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Main page for AI route input
        public IActionResult Index() => View();

        // POST: Get route suggestion
        [HttpPost]
        public IActionResult GetRoute(string emergencyType, string currentLocation)
        {
            if (string.IsNullOrWhiteSpace(currentLocation))
            {
                TempData["error"] = "⚠️ Please provide a valid current location.";
                return RedirectToAction("Index");
            }

            string route = emergencyType switch
            {
                "Ambulance" => "Use Main Road → 3rd Avenue → City Hospital",
                "Fire Brigade" => "Take Highway Route → Fire Station Zone 2",
                "Police" => "Route through Sector 11 → Law Enforcement Zone",
                "Rescue" => "Emergency Bypass → Rescue Hub",
                _ => "Default emergency route not found"
            };

            var history = new RouteSuggestion
            {
                EmergencyType = emergencyType,
                CurrentLocation = currentLocation,
                SuggestedRoute = route,
                SuggestedAt = DateTime.Now
            };

            _context.RouteSuggestions.Add(history);
            _context.SaveChanges();

            TempData["success"] = "✅ Route generated and saved successfully!";
            return RedirectToAction("Index");
        }

        // Admin view: Route history
        [Authorize(Roles = "Admin")]
        public IActionResult RouteHistory()
        {
            var history = _context.RouteSuggestions
                .OrderByDescending(r => r.SuggestedAt)
                .Select(r => new RouteHistory
                {
                    UserId = "N/A", // Replace with actual UserId if needed
                    CurrentLocation = r.CurrentLocation,
                    ToLocation = r.ToLocation ?? "N/A",
                    EmergencyType = r.EmergencyType,
                    SuggestedRoute = r.SuggestedRoute ?? "N/A",
                    SuggestedAt = r.SuggestedAt
                })
                .ToList();

            return View(history);
        }
    }
}

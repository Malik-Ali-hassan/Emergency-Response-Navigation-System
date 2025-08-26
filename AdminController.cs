using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models;
using AIEmergencyNavigation.Models.ViewModels;
using AIEmergencyNavigation.Areas.Identity.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Emergency_Navigation_System.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<AIEmergencyNavigationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<AIEmergencyNavigationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult Dashboard()
        {
            if (!_context.EmergencyReports.Any())
            {
                _context.EmergencyReports.AddRange(
                    new EmergencyReports
                    {
                        Title = "Fire in building",
                        Description = "Fire broke out at Mall Road.",
                        Location = "Mall Road",
                        EmergencyType = "Fire",
                        CreatedAt = DateTime.Now.AddMonths(-2),
                        Latitude = 30.1575,
                        Longitude = 71.5249
                    },
                    new EmergencyReports
                    {
                        Title = "Ambulance needed",
                        Description = "Accident on highway",
                        Location = "Highway 5",
                        EmergencyType = "Ambulance",
                        CreatedAt = DateTime.Now.AddMonths(-1),
                        Latitude = 30.1575,
                        Longitude = 71.5240
                    },
                    new EmergencyReports
                    {
                        Title = "Robbery in progress",
                        Description = "Robbery at Sadar Bazaar",
                        Location = "Sadar Bazaar",
                        EmergencyType = "Police",
                        CreatedAt = DateTime.Now,
                        Latitude = 30.1580,
                        Longitude = 71.5250
                    }
                );
                _context.SaveChanges();
            }

            var totalReports = _context.EmergencyReports.Count();

            ViewBag.AmbulanceCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Ambulance");
            ViewBag.FireCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Fire");
            ViewBag.PoliceCount = _context.EmergencyReports.Count(r => r.EmergencyType == "Police");

            var groupedReports = _context.EmergencyReports
                .GroupBy(r => r.CreatedAt.Month)
                .Select(g => new {
                    Month = g.Key,
                    Count = g.Count()
                })
                .OrderBy(g => g.Month)
                .ToList();

            ViewBag.Months = string.Join(", ", groupedReports.Select(g => $"'{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Month)}'"));
            ViewBag.MonthlyCounts = string.Join(", ", groupedReports.Select(g => g.Count));

            var model = new DashboardViewModel
            {
                TotalReports = totalReports,
                TotalRoutes = _context.RouteSuggestions.Count(),
                LatestReports = _context.EmergencyReports.OrderByDescending(r => r.CreatedAt).Take(5).ToList(),
                LatestRoutes = _context.RouteSuggestions.OrderByDescending(r => r.SuggestedAt).Take(5).ToList(),
                SuggestedRoutesHistory = _context.RouteSuggestions.OrderByDescending(r => r.SuggestedAt).Take(10).ToList()
            };

            var markers = _context.EmergencyReports.Select(r => new
            {
                latitude = r.Latitude,
                longitude = r.Longitude,
                title = r.Title,
                emergencyType = r.EmergencyType
            }).ToList();

            ViewBag.ReportMarkers = System.Text.Json.JsonSerializer.Serialize(markers);

            return View(model);
        }

        public async Task<IActionResult> ManageReports(string search, string status, string type)
        {
            var reports = await _context.EmergencyReports.ToListAsync();

            if (!string.IsNullOrEmpty(search))
            {
                reports = reports.Where(r =>
                    r.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    r.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    r.Location.Contains(search, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            if (!string.IsNullOrEmpty(status))
            {
                reports = reports.Where(r => r.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (!string.IsNullOrEmpty(type))
            {
                reports = reports.Where(r => r.EmergencyType.Equals(type, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return View(reports);
        }

        public async Task<IActionResult> AssignTask()
        {
            var users = await _context.Users
                .Select(u => new AIEmergencyNavigationUser
                {
                    Id = u.Id,
                    FullName = u.FullName
                }).ToListAsync();

            var viewModel = new AssignTaskViewModel
            {
                Users = users,
                DueDate = DateTime.Now.AddDays(1)
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> AssignTask(AssignTaskViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Users = await _context.Users
                    .Select(u => new AIEmergencyNavigationUser
                    {
                        Id = u.Id,
                        FullName = u.FullName
                    }).ToListAsync();

                return View(model);
            }

            var task = new TaskModel
            {
                Title = model.Title,
                Description = model.Description,
                DueDate = model.DueDate,
                UserId = model.UserId
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            TempData["success"] = "Task assigned successfully!";
            return RedirectToAction("AssignTask");
        }

        public async Task<IActionResult> AllTasks()
        {
            var tasks = await _context.Tasks
                .Include(t => t.User)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(tasks);
        }

        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new List<(AIEmergencyNavigationUser User, IList<string> Roles)>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles.Add((user, roles));
            }

            return View(userRoles);
        }

        public async Task<IActionResult> ChangeRole(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = new[] { "Admin", "Ambulance", "FireBrigade", "Police", "User" };
            ViewBag.RoleList = new SelectList(roles);

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(string id, string role)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);

            TempData["success"] = "User role updated successfully!";
            return RedirectToAction("Users");
        }
    }
}

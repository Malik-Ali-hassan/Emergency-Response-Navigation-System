using AIEmergencyNavigation.Areas.Identity.Data;
using AIEmergencyNavigation.Data;
using AIEmergencyNavigation.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIEmergencyNavigation.Controllers
{
    public class ProfileController : Controller
    {
        private readonly UserManager<AIEmergencyNavigationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ProfileController(UserManager<AIEmergencyNavigationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(AIEmergencyNavigationUser model, IFormFile ProfileImage)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.Address = model.Address;

            if (ProfileImage != null && ProfileImage.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(ProfileImage.FileName)}";
                var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/profiles");

                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                var filePath = Path.Combine(uploadPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ProfileImage.CopyToAsync(stream);
                }

                user.ProfileImagePath = "/images/profiles/" + fileName;
            }

            await _userManager.UpdateAsync(user);
            TempData["success"] = "Profile updated successfully!";
            return RedirectToAction("Edit");
        }

        [HttpGet]
        public async Task<IActionResult> UserPanel()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var totalTasks = await _context.Tasks.CountAsync(t => t.UserId == user.Id);
            var completedTasks = await _context.Tasks.CountAsync(t => t.UserId == user.Id && t.IsCompleted);
            var pendingTasks = totalTasks - completedTasks;

            var model = new UserDashboardViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                ProfileImagePath = user.ProfileImagePath,
                TotalTasks = totalTasks,
                CompletedTasks = completedTasks,
                PendingTasks = pendingTasks
            };

            return View(model);
        }
    }
}

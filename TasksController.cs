using AIEmergencyNavigation.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using AIEmergencyNavigation.Areas.Identity.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AIEmergencyNavigation.Data;
using Microsoft.AspNetCore.Authorization;

[Authorize]
public class TasksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AIEmergencyNavigationUser> _userManager;

    public TasksController(ApplicationDbContext context, UserManager<AIEmergencyNavigationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // ✅ Logged-in user's own tasks
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var tasks = await _context.Tasks
            .Where(t => t.UserId == userId)
            .ToListAsync();

        return View(tasks);
    }

    // ✅ GET: Create Task (for user themselves)
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // ✅ POST: Save new task
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskModel task)
    {
        if (!ModelState.IsValid)
            return View(task);

        task.UserId = _userManager.GetUserId(User); // Set owner of task
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        TempData["success"] = "Task added successfully!";
        return RedirectToAction(nameof(Index));
    }

    // ✅ Admin: Assign Task to Any User
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Assign()
    {
        var users = await _userManager.Users.ToListAsync();
        ViewBag.Users = new SelectList(users, "Id", "Email");
        return View();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(TaskModel task)
    {
        if (!ModelState.IsValid)
        {
            var users = await _userManager.Users.ToListAsync();
            ViewBag.Users = new SelectList(users, "Id", "Email");
            return View(task);
        }

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        TempData["success"] = "Task assigned successfully!";
        return RedirectToAction(nameof(AllTasks));
    }

    // ✅ Admin: View All Tasks
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AllTasks()
    {
        var tasks = await _context.Tasks.Include(t => t.User).ToListAsync();
        return View(tasks);
    }

    // ✅ View Task Details
    public async Task<IActionResult> Details(int id)
    {
        var task = await _context.Tasks
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound();
        return View(task);
    }

    // ✅ Mark Task Completed
    [HttpGet]
    public async Task<IActionResult> Complete(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null) return NotFound();

        task.IsCompleted = true;
        _context.Update(task);
        await _context.SaveChangesAsync();

        TempData["success"] = "Task marked as completed!";
        return RedirectToAction(nameof(Index));
    }
}

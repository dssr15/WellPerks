using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Models;

namespace WellPerks.Controllers
{
    public record DemoUserRow(string Id, string Name, string? Email,
        string? Department, int Points, bool IsAdmin, bool IsLocked);

    public class DemoController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWebHostEnvironment _env;

        public DemoController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            if (!_env.IsDevelopment()) return NotFound();

            var adminIds = (await _userManager.GetUsersInRoleAsync("Admin"))
                .Select(u => u.Id).ToList();

            var users = await _userManager.Users
                .OrderBy(u => u.FullName ?? u.Email)
                .ToListAsync();

            var rows = users.Select(u => new DemoUserRow(
                u.Id,
                !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName! : (u.Email ?? "Unnamed"),
                u.Email,
                u.Department,
                u.PointsBalance,
                adminIds.Contains(u.Id),
                u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.UtcNow
            )).ToList();

            return View(rows);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginAs(string id)
        {
            if (!_env.IsDevelopment()) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                TempData["Error"] = "That account is deactivated. Reactivate it from the Employees page first.";
                return RedirectToAction(nameof(Index));
            }

            await _signInManager.SignOutAsync();
            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }
    }
}
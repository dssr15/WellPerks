using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;

namespace WellPerks.Controllers
{
    [Authorize(Policy = "EmployeeOnly")]
    public class CheckInController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CheckInController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var week = WeekHelper.StartOfWeek(DateTime.Today);

            ViewBag.Done = await _context.CheckIns.AnyAsync(c => c.UserId == user!.Id && c.WeekStart == week);
            ViewBag.Recent = await _context.CheckIns
                .Where(c => c.UserId == user!.Id)
                .OrderByDescending(c => c.WeekStart)
                .Take(6).ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(int mood, int stress, string[]? factors)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (mood < 1 || mood > 5 || stress < 1 || stress > 5)
            {
                TempData["Error"] = "Please choose a mood and a stress level.";
                return RedirectToAction(nameof(Index));
            }

            var week = WeekHelper.StartOfWeek(DateTime.Today);
            if (await _context.CheckIns.AnyAsync(c => c.UserId == user.Id && c.WeekStart == week))
            {
                TempData["Error"] = "You've already checked in this week.";
                return RedirectToAction(nameof(Index));
            }

            var clean = (factors ?? Array.Empty<string>())
                .Where(f => CheckInOptions.Factors.Contains(f)).Distinct().ToArray();

            _context.CheckIns.Add(new WellbeingCheckIn
            {
                UserId = user.Id,
                Date = DateTime.Now,
                WeekStart = week,
                Mood = mood,
                Stress = stress,
                Factors = string.Join(",", clean)
            });
            await _context.SaveChangesAsync();

            await AchievementService.AwardAsync(_context, user,
                "CHECKIN_" + week.ToString("yyyyMMdd"), "Weekly check-in", 25);
            await AchievementService.AwardBadgeAsync(_context, user, "FIRST_CHECKIN");

            TempData["Success"] = "Thanks for checking in! +25 points";
            return RedirectToAction(nameof(Index));
        }
    }
}
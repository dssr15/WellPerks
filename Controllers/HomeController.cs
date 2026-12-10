using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;

namespace WellPerks.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");
            var model = new DashboardViewModel();

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                model.Name = user?.FullName ?? user?.Email ?? "";
                model.Points = user?.PointsBalance ?? 0;

                var today = DateTime.Today;

                var joinedIds = await _context.Enrollments
                    .Where(e => e.UserId == user!.Id)
                    .Select(e => e.ChallengeId)
                    .ToListAsync();

                // ===== was missing =====
                model.ActiveChallenges = await _context.Challenges
                    .Where(c => joinedIds.Contains(c.Id) && c.StartDate <= today && c.EndDate >= today)
                    .OrderBy(c => c.EndDate)
                    .ToListAsync();

                // ===== Step 4.1 block: start =====
                model.LifetimePoints = await _context.ActivityLogs
                    .Where(a => a.UserId == user!.Id)
                    .SumAsync(a => a.PointsEarned);

                var level = LevelHelper.Get(model.LifetimePoints);
                model.LevelName = level.Name;
                model.LevelPercent = level.Percent;
                model.PointsToNext = level.PointsToNext;
                model.NextLevelName = level.NextName;

                var totals = await _context.ActivityLogs
                    .Where(a => a.UserId == user!.Id && a.Status == "Approved")
                    .GroupBy(a => a.ChallengeId)
                    .Select(g => new { ChallengeId = g.Key, Total = g.Sum(a => a.Amount) })
                    .ToListAsync();
                model.Progress = totals.ToDictionary(t => t.ChallengeId, t => t.Total);
                var teamTotals = await TeamHelper.TotalsAsync(_context, _userManager, user!.Department);
                foreach (var t in teamTotals) model.Progress[t.Key] = t.Value;
                // ===== Step 4.1 block: end =====

                model.Department = string.IsNullOrEmpty(user?.Department) ? null : user!.Department;

                var board = await LeaderboardHelper.BuildAsync(_context, _userManager, true);
                model.DepartmentCount = board.Count;

                if (model.Department != null)
                {
                    var index = board.FindIndex(r => r.Department == model.Department);
                    if (index >= 0) model.DepartmentRank = index + 1;
                }

                var thisWeek = WeekHelper.StartOfWeek(DateTime.Today);
                model.CheckedInThisWeek = await _context.CheckIns
                    .AnyAsync(c => c.UserId == user!.Id && c.WeekStart == thisWeek);
            }

            return View(model);
        }

        public IActionResult Error()
        {
            Response.StatusCode = 500;
            return View("StatusPage", 500);
        }

        public IActionResult StatusPage(int code = 500)
        {
            return View("StatusPage", code);
        }

        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;
            return View("StatusPage", 403);
        }
    }
}

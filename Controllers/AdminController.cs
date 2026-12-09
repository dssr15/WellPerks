using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;
using Microsoft.AspNetCore.Identity;

namespace WellPerks.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public AdminController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            // Admins are managers, so they are left out of every employee figure
            var adminIds = (await _userManager.GetUsersInRoleAsync("Admin"))
                .Select(u => u.Id).ToList();

            var employees = _userManager.Users.Where(u => !adminIds.Contains(u.Id));
            var totalEmployees = await employees.CountAsync();
            var unassigned = await employees.CountAsync(u => u.Department == null || u.Department == "");

            var participants = await _context.Enrollments
                .Where(e => !adminIds.Contains(e.UserId))
                .Select(e => e.UserId)
                .Distinct()
                .CountAsync();

            var pointsIssued = await _context.ActivityLogs.SumAsync(a => a.PointsEarned)
                 + await _context.Achievements.SumAsync(a => a.Points);
            var pointsRedeemed = await _context.Redemptions.SumAsync(r => r.PointsSpent);

            var averageMood = await _context.CheckIns
                .Select(c => (double?)c.Mood)
                .AverageAsync() ?? 0;

            var pendingQuery = _context.ActivityLogs.Where(a => a.Status == "Pending");
            var pendingCount = await pendingQuery.CountAsync();
            var recent = await pendingQuery
                .Include(a => a.Challenge)
                .OrderBy(a => a.Date)
                .Take(5)
                .ToListAsync();

            var ids = recent.Select(r => r.UserId).Distinct().ToList();
            var people = await _userManager.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
            ViewBag.Names = people.ToDictionary(u => u.Id, u => u.FullName ?? u.Email ?? u.Id);

            var challengeStats = await _context.Challenges
                .OrderByDescending(c => c.EndDate)
                .Take(5)
                .Select(c => new ChallengeStat
                {
                    Name = c.Name,
                    Enrolled = _context.Enrollments.Count(e => e.ChallengeId == c.Id),
                    Completed = _context.ActivityLogs.Count(a => a.ChallengeId == c.Id && a.PointsEarned > 0)
                })
                .ToListAsync();

            var topPerks = await _context.Redemptions
                .GroupBy(r => r.Perk!.Name)
                .Select(g => new PerkStat { Name = g.Key, Count = g.Count() })
                .OrderByDescending(p => p.Count)
                .Take(4)
                .ToListAsync();

            var model = new AdminDashboardViewModel
            {
                TotalEmployees = totalEmployees,
                Participants = participants,
                ParticipationRate = totalEmployees == 0 ? 0 : participants * 100 / totalEmployees,
                PointsIssued = pointsIssued,
                PointsRedeemed = pointsRedeemed,
                AverageMood = Math.Round(averageMood, 1),
                PendingCount = pendingCount,
                UnassignedEmployees = unassigned,
                RecentPending = recent,
                ChallengeStats = challengeStats,
                TopPerks = topPerks
            };

            return View(model);
        }

        public async Task<IActionResult> Employees(string? q, string? dept)
        {
            var adminIds = (await _userManager.GetUsersInRoleAsync("Admin"))
                .Select(u => u.Id).ToList();

            var query = _userManager.Users.Where(u => !adminIds.Contains(u.Id));

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(u =>
                    (u.FullName != null && u.FullName.Contains(q)) ||
                    (u.Email != null && u.Email.Contains(q)));
            }

            if (dept == "none")
                query = query.Where(u => u.Department == null || u.Department == "");
            else if (!string.IsNullOrWhiteSpace(dept))
                query = query.Where(u => u.Department == dept);

            var users = await query.OrderBy(u => u.FullName ?? u.Email).ToListAsync();
            var ids = users.Select(u => u.Id).ToList();

            var earned = (await _context.ActivityLogs
                .Where(a => ids.Contains(a.UserId) && a.PointsEarned > 0)
                .GroupBy(a => a.UserId)
                .Select(g => new { g.Key, Total = g.Sum(a => a.PointsEarned) })
                .ToListAsync()).ToDictionary(x => x.Key, x => x.Total);

            var joined = (await _context.Enrollments
                .Where(e => ids.Contains(e.UserId))
                .GroupBy(e => e.UserId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync()).ToDictionary(x => x.Key, x => x.Count);

            var last = (await _context.ActivityLogs
                .Where(a => ids.Contains(a.UserId))
                .GroupBy(a => a.UserId)
                .Select(g => new { g.Key, Last = g.Max(a => a.Date) })
                .ToListAsync()).ToDictionary(x => x.Key, x => x.Last);

            var rows = users.Select(u => new EmployeeRow
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Department = u.Department,
                PointsBalance = u.PointsBalance,
                LifetimePoints = earned.ContainsKey(u.Id) ? earned[u.Id] : 0,
                Joined = joined.ContainsKey(u.Id) ? joined[u.Id] : 0,
                LastActive = last.ContainsKey(u.Id) ? last[u.Id] : null,
                IsLocked = u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.UtcNow
            }).ToList();

            ViewBag.Departments = DepartmentList.All;
            ViewBag.Q = q;
            ViewBag.Dept = dept;
            return View(rows);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            ViewBag.Departments = DepartmentList.All;
            return View(ToEditModel(user));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmployeeEditViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            ViewBag.Departments = DepartmentList.All;

            if (!string.IsNullOrEmpty(model.Department) && !DepartmentList.All.Contains(model.Department))
                return BadRequest();

            if (!ModelState.IsValid)
            {
                model.Email = user.Email;
                model.IsLocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow;
                model.PointsBalance = user.PointsBalance;
                return View(model);
            }

            user.FullName = string.IsNullOrWhiteSpace(model.FullName) ? null : model.FullName.Trim();
            user.Department = string.IsNullOrWhiteSpace(model.Department) ? null : model.Department;
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Saved changes for " + (user.FullName ?? user.Email) + ".";
            return RedirectToAction(nameof(Employees));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword ?? "");

            if (result.Succeeded)
                TempData["Success"] = "Password reset. Give the temporary password to " + (user.FullName ?? user.Email) + " and ask them to change it after logging in.";
            else
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            await _userManager.SetLockoutEnabledAsync(user, true);
            var locked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow;

            if (locked)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                TempData["Success"] = "Account reactivated.";
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
                await _userManager.UpdateSecurityStampAsync(user);   // signs them out soon
                TempData["Success"] = "Account deactivated. They can no longer log in.";
            }

            return RedirectToAction(nameof(Edit), new { id });
        }

        private static EmployeeEditViewModel ToEditModel(ApplicationUser user) => new()
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Department = user.Department,
            PhoneNumber = user.PhoneNumber,
            PointsBalance = user.PointsBalance,
            IsLocked = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow
        };

        [HttpPost]
        public async Task<IActionResult> AssignDepartment(string id, string? department)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (string.IsNullOrWhiteSpace(department))
                user.Department = null;
            else if (DepartmentList.All.Contains(department))
                user.Department = department;
            else
                return BadRequest();

            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Updated " + (user.FullName ?? user.Email) + ".";
            return RedirectToAction(nameof(Employees));
        }

        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            ViewBag.Logs = await _context.ActivityLogs.CountAsync(a => a.UserId == id);
            ViewBag.Enrollments = await _context.Enrollments.CountAsync(e => e.UserId == id);
            ViewBag.Redemptions = await _context.Redemptions.CountAsync(r => r.UserId == id);
            ViewBag.CheckIns = await _context.CheckIns.CountAsync(c => c.UserId == id);

            return View(user);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || await _userManager.IsInRoleAsync(user, "Admin")) return NotFound();

            var name = user.FullName ?? user.Email;
            var result = await AccountCleanup.DeleteUserAsync(_context, _userManager, _env, user);

            if (!result.Succeeded)
            {
                TempData["Error"] = "Could not delete the account. " +
                    string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["Success"] = "Deleted the account for " + name + ".";
            return RedirectToAction(nameof(Employees));
        }
    }
}
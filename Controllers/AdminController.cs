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

        public async Task<IActionResult> Wellbeing()
        {
            const int MinGroup = 3;   // groups smaller than this are hidden to protect anonymity

            var adminIds = (await _userManager.GetUsersInRoleAsync("Admin")).Select(u => u.Id).ToList();
            var staff = await _userManager.Users.Where(u => !adminIds.Contains(u.Id)).ToListAsync();
            var staffIds = staff.Select(s => s.Id).ToList();

            var thisWeek = WeekHelper.StartOfWeek(DateTime.Today);
            var sixWeeksAgo = thisWeek.AddDays(-35);

            var rows = await _context.CheckIns
                .Where(c => staffIds.Contains(c.UserId) && c.WeekStart >= sixWeeksAgo)
                .ToListAsync();

            double? AvgMood(List<WellbeingCheckIn> l) => l.Count >= MinGroup ? Math.Round(l.Average(c => c.Mood), 1) : null;
            double? AvgStress(List<WellbeingCheckIn> l) => l.Count >= MinGroup ? Math.Round(l.Average(c => c.Stress), 1) : null;

            var cur = rows.Where(c => c.WeekStart == thisWeek).ToList();
            var prev = rows.Where(c => c.WeekStart == thisWeek.AddDays(-7)).ToList();

            var model = new WellbeingViewModel
            {
                MinGroup = MinGroup,
                Employees = staff.Count,
                RespondedThisWeek = cur.Select(c => c.UserId).Distinct().Count(),
                MoodThisWeek = AvgMood(cur),
                MoodLastWeek = AvgMood(prev),
                StressThisWeek = AvgStress(cur),
                Trend = Enumerable.Range(0, 6).Select(i =>
                {
                    var wk = sixWeeksAgo.AddDays(7 * i);
                    var l = rows.Where(c => c.WeekStart == wk).ToList();
                    return new WeekPoint { Week = wk, Count = l.Count, Mood = AvgMood(l) };
                }).ToList()
            };
            model.ResponseRate = model.Employees == 0 ? 0 : model.RespondedThisWeek * 100 / model.Employees;

            if (rows.Count >= MinGroup)
            {
                foreach (var r in rows)
                    if (r.Mood is >= 1 and <= 5) model.MoodCounts[r.Mood - 1]++;

                model.Factors = rows.Where(r => !string.IsNullOrEmpty(r.Factors))
                    .SelectMany(r => r.Factors!.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    .GroupBy(f => f)
                    .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                    .OrderByDescending(k => k.Value).Take(6).ToList();
            }

            var deptOf = staff.ToDictionary(s => s.Id, s => s.Department ?? "");
            var recent = rows.Where(c => c.WeekStart >= thisWeek.AddDays(-21)).ToList();
            foreach (var g in recent.GroupBy(c => deptOf.ContainsKey(c.UserId) ? deptOf[c.UserId] : ""))
            {
                if (string.IsNullOrEmpty(g.Key)) continue;
                if (g.Count() < MinGroup) { model.HiddenDepartments++; continue; }
                model.Departments.Add(new DeptMood
                {
                    Department = g.Key,
                    Responses = g.Count(),
                    Mood = Math.Round(g.Average(c => c.Mood), 1),
                    Stress = Math.Round(g.Average(c => c.Stress), 1)
                });
            }
            model.Departments = model.Departments.OrderByDescending(d => d.Mood).ToList();

            return View(model);
        }

        // Works from the search box and from links (?code=WP-XXXX-XXXX)
        public async Task<IActionResult> Voucher(string? code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            ViewBag.Code = code;

            if (code.Length == 0) return View();

            var r = await _context.Redemptions.Include(x => x.Perk)
                .FirstOrDefaultAsync(x => x.Code == code);

            if (r == null) { ViewBag.NotFound = true; return View(); }

            var owner = await _userManager.FindByIdAsync(r.UserId);
            ViewBag.Owner = owner?.FullName ?? owner?.Email ?? "Unknown";
            ViewBag.Dept = owner?.Department;
            ViewBag.Redemption = r;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkUsed(int id)
        {
            var r = await _context.Redemptions.FindAsync(id);
            if (r == null) return NotFound();

            if (r.Status == "Used")
            {
                TempData["Error"] = "That voucher was already used on " + r.UsedDate?.ToString("dd MMM yyyy h:mm tt") + ".";
            }
            else
            {
                r.Status = "Used";
                r.UsedDate = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Voucher " + r.Code + " marked as used.";
            }
            return RedirectToAction(nameof(Voucher), new { code = r.Code });
        }

        public async Task<IActionResult> Vouchers(string? q, string? status, int? perk, int page = 1)
        {
            const int PageSize = 15;
            var cutoff = DateTime.Today.AddDays(-30);

            var joined = from r in _context.Redemptions
                         join u in _context.Users on r.UserId equals u.Id
                         select new { r, u };

            // Counts always cover everything, whatever the filters say
            var total = await joined.CountAsync();
            var used = await joined.CountAsync(x => x.r.Status == "Used");
            var old = await joined.CountAsync(x => x.r.Status != "Used" && x.r.Date < cutoff);

            var filtered = joined;

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                filtered = filtered.Where(x =>
                    x.r.Code.Contains(q) ||
                    x.r.Perk!.Name.Contains(q) ||
                    (x.u.FullName != null && x.u.FullName.Contains(q)) ||
                    (x.u.Email != null && x.u.Email.Contains(q)));
            }

            if (status == "ready") filtered = filtered.Where(x => x.r.Status != "Used");
            else if (status == "used") filtered = filtered.Where(x => x.r.Status == "Used");
            else if (status == "old") filtered = filtered.Where(x => x.r.Status != "Used" && x.r.Date < cutoff);
            else status = null;

            if (perk.HasValue) filtered = filtered.Where(x => x.r.PerkId == perk.Value);

            var matches = await filtered.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(matches / (double)PageSize));
            page = Math.Clamp(page, 1, pages);

            var rows = await filtered
                .OrderByDescending(x => x.r.Date)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(x => new VoucherRow
                {
                    Id = x.r.Id,
                    Code = x.r.Code,
                    PerkName = x.r.Perk!.Name,
                    Employee = x.u.FullName ?? x.u.Email ?? "Unknown",
                    Department = x.u.Department,
                    Date = x.r.Date,
                    IsUsed = x.r.Status == "Used",
                    UsedDate = x.r.UsedDate
                })
                .ToListAsync();

            return View(new VoucherListViewModel
            {
                Total = total,
                Used = used,
                Ready = total - used,
                Old = old,
                Q = q,
                Status = status,
                PerkId = perk,
                Page = page,
                Pages = pages,
                Matches = matches,
                Rows = rows,
                Perks = await _context.Perks.OrderBy(p => p.Name).ToListAsync()
            });
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Models;
using WellPerks.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

[Authorize]
public class ChallengesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChallengesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: CHALLENGES
    public async Task<IActionResult> Index(string? category)
    {
        var userId = _userManager.GetUserId(User);

        ViewBag.JoinedIds = await _context.Enrollments
            .Where(e => e.UserId == userId)
            .Select(e => e.ChallengeId)
            .ToListAsync();

        var totals = await _context.ActivityLogs
            .Where(a => a.UserId == userId && a.Status == "Approved")
            .GroupBy(a => a.ChallengeId)
            .Select(g => new { ChallengeId = g.Key, Total = g.Sum(a => a.Amount) })
            .ToListAsync();
        ViewBag.Progress = totals.ToDictionary(t => t.ChallengeId, t => t.Total);

        var all = await _context.Challenges.OrderBy(c => c.StartDate).ToListAsync();

        string Name(Challenge c) => string.IsNullOrWhiteSpace(c.Category) ? "General" : c.Category;

        ViewBag.Counts = all.GroupBy(Name).ToDictionary(g => g.Key, g => g.Count());
        ViewBag.Total = all.Count;
        ViewBag.Category = category;

        var shown = string.IsNullOrWhiteSpace(category)
            ? all
            : all.Where(c => Name(c) == category).ToList();

        var me = await _userManager.GetUserAsync(User);
        ViewBag.TeamTotals = await TeamHelper.TotalsAsync(_context, _userManager, me?.Department);

        return View(shown);
    }

    // GET: CHALLENGES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var challenge = await _context.Challenges
            .FirstOrDefaultAsync(m => m.Id == id);
        if (challenge == null)
        {
            return NotFound();
        }

        return View(challenge);
    }

    // GET: CHALLENGES/Join
    [HttpPost]
    [Authorize(Policy = "EmployeeOnly")]
    public async Task<IActionResult> Join(int id)
    {
        var userId = _userManager.GetUserId(User);
        var today = DateTime.Today;

        var challenge = await _context.Challenges
            .FirstOrDefaultAsync(c => c.Id == id && c.EndDate >= today);

        if (challenge == null)
        {
            TempData["Error"] = "This challenge is no longer open.";
            return RedirectToAction(nameof(Index));
        }

        var alreadyJoined = await _context.Enrollments
            .AnyAsync(e => e.UserId == userId && e.ChallengeId == id);

        if (!alreadyJoined)
        {
            _context.Enrollments.Add(new Enrollment
            {
                UserId = userId!,
                ChallengeId = id,
                JoinedDate = DateTime.Now
            });
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = "You joined " + challenge.Name + ".";
        return RedirectToAction(nameof(Index));
    }

    // GET: CHALLENGES/Create
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: CHALLENGES/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Category,StartDate,EndDate,RewardPoints,TargetAmount,Unit,IsTeam")] Challenge challenge)
    {
        if (ModelState.IsValid)
        {
            _context.Add(challenge);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(challenge);
    }

    // GET: CHALLENGES/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit([Bind("Id,Name,StartDate,EndDate,RewardPoints,TargetAmount,Unit")]int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var challenge = await _context.Challenges.FindAsync(id);
        if (challenge == null)
        {
            return NotFound();
        }
        return View(challenge);
    }

    // POST: CHALLENGES/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Name,Category,StartDate,EndDate,RewardPoints,TargetAmount,Unit,IsTeam")] Challenge challenge)
    {
        if (id != challenge.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(challenge);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ChallengeExists(challenge.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(challenge);
    }

    // GET: CHALLENGES/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var challenge = await _context.Challenges
            .FirstOrDefaultAsync(m => m.Id == id);
        if (challenge == null)
        {
            return NotFound();
        }

        return View(challenge);
    }

    // POST: CHALLENGES/Delete/5
    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var challenge = await _context.Challenges.FindAsync(id);
        if (challenge != null)
        {
            _context.Challenges.Remove(challenge);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET :

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Participants(int id)
    {
        var challenge = await _context.Challenges.FindAsync(id);
        if (challenge == null) return NotFound();

        var adminIds = (await _userManager.GetUsersInRoleAsync("Admin"))
            .Select(u => u.Id).ToList();

        var enrollments = await _context.Enrollments
            .Where(e => e.ChallengeId == id).ToListAsync();
        var enrolledIds = enrollments.Select(e => e.UserId).ToList();

        var users = await _userManager.Users
            .Where(u => enrolledIds.Contains(u.Id))
            .ToListAsync();

        var logs = await _context.ActivityLogs
            .Where(a => a.ChallengeId == id)
            .ToListAsync();

        var rows = enrollments.Select(e =>
        {
            var u = users.FirstOrDefault(x => x.Id == e.UserId);
            var mine = logs.Where(l => l.UserId == e.UserId).ToList();
            return new ParticipantRow
            {
                UserId = e.UserId,
                Name = !string.IsNullOrWhiteSpace(u?.FullName) ? u!.FullName! : (u?.Email ?? "Unknown"),
                Email = u?.Email,
                Department = u?.Department,
                JoinedDate = e.JoinedDate,
                Done = mine.Where(l => l.Status == "Approved").Sum(l => l.Amount),
                Completed = mine.Any(l => l.PointsEarned > 0),
                HasEntries = mine.Any(l => l.Status == "Approved" || l.Status == "Pending")
            };
        })
        .OrderBy(r => r.Name)
        .ToList();

        var available = await _userManager.Users
            .Where(u => !adminIds.Contains(u.Id) && !enrolledIds.Contains(u.Id))
            .OrderBy(u => u.FullName ?? u.Email)
            .ToListAsync();

        ViewBag.Departments = DepartmentList.All;

        return View(new ParticipantsViewModel
        {
            Challenge = challenge,
            Enrolled = rows,
            Available = available,
            Ended = challenge.EndDate < DateTime.Today
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Assign(int id, string[]? userIds)
    {
        var challenge = await _context.Challenges.FindAsync(id);
        if (challenge == null) return NotFound();

        if (challenge.EndDate < DateTime.Today)
        {
            TempData["Error"] = "This challenge has ended, so nobody can be assigned.";
            return RedirectToAction(nameof(Participants), new { id });
        }

        if (userIds == null || userIds.Length == 0)
        {
            TempData["Error"] = "Tick at least one employee.";
            return RedirectToAction(nameof(Participants), new { id });
        }

        var added = await AddEnrollments(id, userIds);
        TempData["Success"] = added == 0
            ? "Nobody new was added."
            : "Assigned " + added + " employee" + (added == 1 ? "" : "s") + ".";
        return RedirectToAction(nameof(Participants), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignDepartment(int id, string department)
    {
        var challenge = await _context.Challenges.FindAsync(id);
        if (challenge == null) return NotFound();

        if (challenge.EndDate < DateTime.Today)
        {
            TempData["Error"] = "This challenge has ended, so nobody can be assigned.";
            return RedirectToAction(nameof(Participants), new { id });
        }

        if (string.IsNullOrWhiteSpace(department) || !DepartmentList.All.Contains(department))
        {
            TempData["Error"] = "Choose a department.";
            return RedirectToAction(nameof(Participants), new { id });
        }

        var ids = await _userManager.Users
            .Where(u => u.Department == department)
            .Select(u => u.Id)
            .ToListAsync();

        var added = await AddEnrollments(id, ids);
        TempData["Success"] = added == 0
            ? "Everyone in " + department + " is already enrolled."
            : "Assigned " + added + " from " + department + ".";
        return RedirectToAction(nameof(Participants), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Unassign(int id, string userId)
    {
        var enrollment = await _context.Enrollments
            .FirstOrDefaultAsync(e => e.ChallengeId == id && e.UserId == userId);
        if (enrollment == null) return RedirectToAction(nameof(Participants), new { id });

        var hasEntries = await _context.ActivityLogs.AnyAsync(a =>
            a.ChallengeId == id && a.UserId == userId &&
            (a.Status == "Approved" || a.Status == "Pending"));

        if (hasEntries)
        {
            TempData["Error"] = "This employee has pending or approved entries, so they can't be removed. Review or reject those entries first.";
            return RedirectToAction(nameof(Participants), new { id });
        }

        _context.Enrollments.Remove(enrollment);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Employee removed from the challenge.";
        return RedirectToAction(nameof(Participants), new { id });
    }

    // Shared helper: skips admins, duplicates and unknown ids
    private async Task<int> AddEnrollments(int challengeId, IEnumerable<string> userIds)
    {
        var adminIds = (await _userManager.GetUsersInRoleAsync("Admin"))
            .Select(u => u.Id).ToList();

        var already = await _context.Enrollments
            .Where(e => e.ChallengeId == challengeId)
            .Select(e => e.UserId)
            .ToListAsync();

        var wanted = userIds.Distinct()
            .Where(u => !adminIds.Contains(u) && !already.Contains(u))
            .ToList();

        var valid = await _userManager.Users
            .Where(u => wanted.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();

        foreach (var uid in valid)
        {
            _context.Enrollments.Add(new Enrollment
            {
                UserId = uid,
                ChallengeId = challengeId,
                JoinedDate = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        return valid.Count;
    }

    private bool ChallengeExists(int? id)
    {
        return _context.Challenges.Any(e => e.Id == id);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Duplicate(int id)
    {
        var source = await _context.Challenges.FindAsync(id);
        if (source == null) return NotFound();

        var length = (source.EndDate.Date - source.StartDate.Date).Days;
        if (length < 0) length = 6;   // repairs challenges whose dates were entered the wrong way round

        var copy = new Challenge
        {
            Name = source.Name + " (copy)",
            Category = source.Category,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddDays(length),
            RewardPoints = source.RewardPoints,
            TargetAmount = source.TargetAmount,
            Unit = source.Unit,
            IsTeam = source.IsTeam
        };

        _context.Challenges.Add(copy);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Duplicated. Update the name and dates, then save.";
        return RedirectToAction(nameof(Edit), new { id = copy.Id });
    }
}

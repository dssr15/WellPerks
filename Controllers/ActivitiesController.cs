using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;

namespace WellPerks.Controllers
{
    [Authorize]
    public class ActivitiesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public ActivitiesController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // Employee: list my submissions
        [Authorize(Policy = "EmployeeOnly")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var logs = await _context.ActivityLogs
                .Include(a => a.Challenge)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.Date)
                .ToListAsync();
            return View(logs);
        }

        // Employee: submission form
        [Authorize(Policy = "EmployeeOnly")]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            var today = DateTime.Today;

            var joinedIds = await _context.Enrollments
                .Where(e => e.UserId == userId)
                .Select(e => e.ChallengeId)
                .ToListAsync();

            var completedIds = await _context.ActivityLogs
                .Where(a => a.UserId == userId && a.PointsEarned > 0)
                .Select(a => a.ChallengeId)
                .ToListAsync();

            var available = await _context.Challenges
                .Where(c => joinedIds.Contains(c.Id) && !completedIds.Contains(c.Id)
                            && c.StartDate <= today && c.EndDate >= today)
                .ToListAsync();

            var items = available.Select(c => new
            {
                c.Id,
                Label = c.Name + " (target " + c.TargetAmount.ToString("N0") + " " + c.Unit + ")"
            });
            ViewBag.Challenges = new SelectList(items, "Id", "Label");
            return View();
        }

        // Employee: save submission as Pending
        [HttpPost]
        [Authorize(Policy = "EmployeeOnly")]
        public async Task<IActionResult> Create(int challengeId, int amount, string? notes, IFormFile? proof)
        {
            var userId = _userManager.GetUserId(User);
            var today = DateTime.Today;

            var challenge = await _context.Challenges.FirstOrDefaultAsync(c =>
                c.Id == challengeId && c.StartDate <= today && c.EndDate >= today);

            if (challenge == null)
            {
                TempData["Error"] = "Please choose a challenge that is currently active.";
                return RedirectToAction(nameof(Create));
            }

            if (challenge.IsTeam)
            {
                var me = await _userManager.GetUserAsync(User);
                if (string.IsNullOrEmpty(me?.Department))
                {
                    TempData["Error"] = "Team challenges need a department. Ask HR to assign yours.";
                    return RedirectToAction("Index", "Challenges");
                }
            }

            var enrolled = await _context.Enrollments
                .AnyAsync(e => e.UserId == userId && e.ChallengeId == challengeId);

            if (!enrolled)
            {
                TempData["Error"] = "Join this challenge before submitting.";
                return RedirectToAction("Index", "Challenges");
            }

            var completed = await _context.ActivityLogs.AnyAsync(a =>
                a.UserId == userId && a.ChallengeId == challengeId && a.PointsEarned > 0);

            if (completed)
            {
                TempData["Error"] = "You have already completed this challenge.";
                return RedirectToAction(nameof(Index));
            }

            if (amount <= 0)
            {
                TempData["Error"] = "Enter an amount greater than zero.";
                return RedirectToAction(nameof(Create));
            }

            // ===== upload block (this defines savedName) =====
            string? savedName = null;

            if (proof != null && proof.Length > 0)
            {
                var allowed = new[] { ".png", ".jpg", ".jpeg" };
                var ext = Path.GetExtension(proof.FileName).ToLowerInvariant();

                if (!allowed.Contains(ext) || proof.Length > 5 * 1024 * 1024)
                {
                    TempData["Error"] = "Please upload a PNG or JPG image under 5 MB.";
                    return RedirectToAction(nameof(Create));
                }

                var folder = Path.Combine(_env.ContentRootPath, "UploadedProofs");
                Directory.CreateDirectory(folder);

                savedName = Guid.NewGuid().ToString("N") + ext;
                using var stream = new FileStream(Path.Combine(folder, savedName), FileMode.Create);
                await proof.CopyToAsync(stream);
            }
            // ===== end upload block =====

            _context.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId!,
                ChallengeId = challengeId,
                Date = DateTime.Now,
                Amount = amount,
                Notes = notes,
                ProofFileName = savedName,
                Status = "Pending",
                PointsEarned = 0
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Submitted. An admin will verify it soon.";
            return RedirectToAction(nameof(Index));
        }

        // Admin: pending submissions
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review()
        {
            var pending = await _context.ActivityLogs
                .Include(a => a.Challenge)
                .Where(a => a.Status == "Pending")
                .OrderBy(a => a.Date)
                .ToListAsync();

            var ids = pending.Select(p => p.UserId).Distinct().ToList();
            var users = await _userManager.Users.Where(u => ids.Contains(u.Id)).ToListAsync();
            ViewBag.Names = users.ToDictionary(u => u.Id, u => u.FullName ?? u.Email ?? u.Id);

            return View(pending);
        }

        // Admin: approve and award points
        [HttpPost, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var log = await _context.ActivityLogs.Include(a => a.Challenge)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (log == null || log.Status != "Pending")
                return RedirectToAction(nameof(Review));

            var user = await _userManager.FindByIdAsync(log.UserId);
            if (user == null || log.Challenge == null) return NotFound();

            var approvedBefore = await _context.ActivityLogs
                .Where(a => a.UserId == log.UserId && a.ChallengeId == log.ChallengeId && a.Status == "Approved")
                .SumAsync(a => a.Amount);

            var alreadyRewarded = await _context.ActivityLogs
                .AnyAsync(a => a.UserId == log.UserId && a.ChallengeId == log.ChallengeId && a.PointsEarned > 0);

            var target = Math.Max(log.Challenge.TargetAmount, 1);

            log.Status = "Approved";
            log.ReviewedDate = DateTime.Now;

            if (!log.Challenge.IsTeam && !alreadyRewarded && approvedBefore + log.Amount >= target)
            {
                log.PointsEarned = log.Challenge.RewardPoints;
                user.PointsBalance += log.PointsEarned;
            }

            await _context.SaveChangesAsync();
            await AchievementService.AfterApprovalAsync(_context, _userManager, log, user);
            return RedirectToAction(nameof(Review));
        }

        // Admin: reject (no points)
        [HttpPost, Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id, string? comment)
        {
            var log = await _context.ActivityLogs.FirstOrDefaultAsync(a => a.Id == id);
            if (log == null || log.Status != "Pending")
                return RedirectToAction(nameof(Review));

            log.Status = "Rejected";
            log.AdminComment = comment;
            log.ReviewedDate = DateTime.Now;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Review));
        }

        // Action that serves the image
        public async Task<IActionResult> Proof(int id)
        {
            var log = await _context.ActivityLogs.FindAsync(id);
            if (log == null || log.ProofFileName == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (log.UserId != userId && !User.IsInRole("Admin")) return Forbid();

            var path = Path.Combine(_env.ContentRootPath, "UploadedProofs", log.ProofFileName);
            if (!System.IO.File.Exists(path)) return NotFound();

            var type = Path.GetExtension(path).ToLowerInvariant() == ".png" ? "image/png" : "image/jpeg";
            return PhysicalFile(path, type);
        }
    }
}
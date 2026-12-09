using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;

namespace WellPerks.Models
{
    public static class AchievementService
    {
        // Awards once per person per code. Returns true if it was new.
        public static async Task<bool> AwardAsync(ApplicationDbContext context,
            ApplicationUser user, string code, string title, int points)
        {
            if (await context.Achievements.AnyAsync(a => a.UserId == user.Id && a.Code == code))
                return false;

            context.Achievements.Add(new Achievement
            {
                UserId = user.Id,
                Code = code,
                Title = title,
                Points = points,
                AwardedDate = DateTime.Now
            });
            user.PointsBalance += points;
            await context.SaveChangesAsync();
            return true;
        }

        public static async Task AwardBadgeAsync(ApplicationDbContext context,
            ApplicationUser user, string code)
        {
            var def = AchievementCatalog.Find(code);
            if (def != null) await AwardAsync(context, user, def.Code, def.Title, def.Points);
        }

        public static int LongestStreak(IEnumerable<DateTime> dates)
        {
            var days = dates.Select(d => d.Date).Distinct().OrderBy(d => d).ToList();
            int best = 0, run = 0;
            DateTime? prev = null;
            foreach (var d in days)
            {
                run = prev.HasValue && (d - prev.Value).Days == 1 ? run + 1 : 1;
                best = Math.Max(best, run);
                prev = d;
            }
            return best;
        }

        public static int CurrentStreak(IEnumerable<DateTime> dates)
        {
            var set = dates.Select(d => d.Date).ToHashSet();
            var day = DateTime.Today;
            if (!set.Contains(day)) day = day.AddDays(-1);   // a streak stays alive until the day ends
            int count = 0;
            while (set.Contains(day)) { count++; day = day.AddDays(-1); }
            return count;
        }

        // Call after an entry has been approved and saved
        public static async Task AfterApprovalAsync(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager, ActivityLog log, ApplicationUser user)
        {
            await AwardBadgeAsync(context, user, "FIRST_STEP");

            var dates = await context.ActivityLogs
                .Where(a => a.UserId == user.Id && a.Status == "Approved")
                .Select(a => a.Date)
                .ToListAsync();

            var best = LongestStreak(dates);
            if (best >= 3) await AwardBadgeAsync(context, user, "STREAK_3");
            if (best >= 7) await AwardBadgeAsync(context, user, "STREAK_7");
            if (best >= 14) await AwardBadgeAsync(context, user, "STREAK_14");

            if (log.PointsEarned > 0 && log.Challenge != null && !log.Challenge.IsTeam)
                await AwardBadgeAsync(context, user, "CHALLENGE_DONE");
            
            if (log.Challenge != null && log.Challenge.IsTeam)
                await TeamRewardsAsync(context, userManager, log.Challenge, user);
        }

        public static async Task TeamRewardsAsync(ApplicationDbContext context,
    UserManager<ApplicationUser> userManager, Challenge challenge, ApplicationUser user)
        {
            var dept = user.Department;
            if (string.IsNullOrEmpty(dept)) return;

            var totals = await TeamHelper.TotalsAsync(context, userManager, dept);
            var total = totals.ContainsKey(challenge.Id) ? totals[challenge.Id] : 0;
            if (total < Math.Max(challenge.TargetAmount, 1)) return;

            var memberIds = await userManager.Users
                .Where(u => u.Department == dept).Select(u => u.Id).ToListAsync();

            var contributorIds = await context.ActivityLogs
                .Where(a => a.ChallengeId == challenge.Id && a.Status == "Approved" && memberIds.Contains(a.UserId))
                .Select(a => a.UserId).Distinct().ToListAsync();

            var contributors = await userManager.Users
                .Where(u => contributorIds.Contains(u.Id)).ToListAsync();

            foreach (var c in contributors)
            {
                await AwardAsync(context, c, "TEAM_" + challenge.Id,
                    "Team goal: " + challenge.Name, challenge.RewardPoints);
                await AwardBadgeAsync(context, c, "TEAM_PLAYER");
            }
        }
    }
}
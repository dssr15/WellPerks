using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;

namespace WellPerks.Models
{
    public static class LeaderboardHelper
    {
        public static async Task<List<LeaderboardRow>> BuildAsync(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    bool thisMonthOnly)
        {
            var adminIds = (await userManager.GetUsersInRoleAsync("Admin"))
                .Select(u => u.Id).ToList();

            var members = await userManager.Users
                .Where(u => u.Department != null && u.Department != "" && !adminIds.Contains(u.Id))
                .ToListAsync();

            var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            var logQuery = context.ActivityLogs.Where(a => a.PointsEarned > 0);
            var bonusQuery = context.Achievements.AsQueryable();
            if (thisMonthOnly)
            {
                logQuery = logQuery.Where(a => a.ReviewedDate >= start);
                bonusQuery = bonusQuery.Where(a => a.AwardedDate >= start);
            }

            var earned = await logQuery.GroupBy(a => a.UserId)
                .Select(g => new { UserId = g.Key, Total = g.Sum(a => a.PointsEarned) })
                .ToListAsync();
            var bonus = await bonusQuery.GroupBy(a => a.UserId)
                .Select(g => new { UserId = g.Key, Total = g.Sum(a => a.Points) })
                .ToListAsync();

            var byUser = earned.ToDictionary(e => e.UserId, e => e.Total);
            foreach (var b in bonus)
                byUser[b.UserId] = (byUser.ContainsKey(b.UserId) ? byUser[b.UserId] : 0) + b.Total;

            return members
                .GroupBy(u => u.Department!)
                .Select(g => new LeaderboardRow
                {
                    Department = g.Key,
                    Members = g.Count(),
                    TotalPoints = g.Sum(u => byUser.ContainsKey(u.Id) ? byUser[u.Id] : 0)
                })
                .OrderByDescending(r => r.PointsPerMember)
                .ThenByDescending(r => r.TotalPoints)
                .ToList();
        }
    }
}
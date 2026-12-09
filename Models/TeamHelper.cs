using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;

namespace WellPerks.Models
{
    public static class TeamHelper
    {
        // Total approved amount per team challenge for one department
        public static async Task<Dictionary<int, int>> TotalsAsync(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager, string? department)
        {
            if (string.IsNullOrEmpty(department)) return new Dictionary<int, int>();

            var memberIds = await userManager.Users
                .Where(u => u.Department == department)
                .Select(u => u.Id).ToListAsync();

            var teamIds = await context.Challenges
                .Where(c => c.IsTeam).Select(c => c.Id).ToListAsync();

            var totals = await context.ActivityLogs
                .Where(a => a.Status == "Approved" && teamIds.Contains(a.ChallengeId) && memberIds.Contains(a.UserId))
                .GroupBy(a => a.ChallengeId)
                .Select(g => new { g.Key, Total = g.Sum(a => a.Amount) })
                .ToListAsync();

            return totals.ToDictionary(x => x.Key, x => x.Total);
        }
    }
}
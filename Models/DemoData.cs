using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;

namespace WellPerks.Models
{
    public static class DemoData
    {
        // Name, email, department, points already earned (0 = none)
        private static readonly (string Name, string Email, string Dept, int Points)[] People =
        {
            ("Aisyah Rahman",   "aisyahrahman.admin@wellperks.com",  "Marketing",   2000),
            ("Hakim Abdullah",  "hakimabdullah.finance@wellperks.com",   "Finance",     3000),
            ("Nurul Izzati",    "nurulizzati.engineering@wellperks.com",   "Engineering", 1650),
            ("Danial Haji",     "danialhaji.sales@wellperks.com",  "Sales",       3200),
            ("Sofea Lim",       "sofealim.operations@wellperks.com",   "Operations",  3150),
            ("Irfan Yusof",     "irfanyusof.marketing@wellperks.com",   "Marketing",   3000),
            ("Mei Ling Tan",    "meilingtan.engineering@wellperks.com", "Engineering", 3500),
            ("Amirul Hakeem",   "amirulhakeem.finance@wellperks.com",  "Finance",     1600),
            ("Amy Lee", "amylee.hr@wellperks.com", "HR", 2300),
            ("Zara Iskandar",   "zaraiskandar.engineering@wellperks.com", "Engineering",    2400),
            ("Faris Rahman", "farisrahman.marketing@wellperks.com", "Marketing", 1800),
        };

        public const string Password = "Demo#12345";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var context = services.GetRequiredService<ApplicationDbContext>();

            // Use the first challenge as the one the demo people took part in
            var challenge = await context.Challenges
                .OrderBy(c => c.StartDate)
                .FirstOrDefaultAsync();

            foreach (var p in People)
            {
                // Skip anyone who already exists, so this is safe to run every time
                if (await users.FindByEmailAsync(p.Email) != null) continue;

                var user = new ApplicationUser
                {
                    UserName = p.Email,
                    Email = p.Email,
                    FullName = p.Name,
                    Department = p.Dept,
                    EmailConfirmed = true,
                    PointsBalance = p.Points
                };

                var result = await users.CreateAsync(user, Password);
                if (!result.Succeeded) continue;

                // Give them some history so the leaderboard and dashboards have data
                // Demo history: added whenever an account is missing it, so old accounts get repaired too
                if (challenge != null)
                {
                    var enrolled = await context.Enrollments
                        .AnyAsync(e => e.UserId == user!.Id && e.ChallengeId == challenge.Id);
                    if (!enrolled)
                    {
                        context.Enrollments.Add(new Enrollment
                        {
                            UserId = user!.Id,
                            ChallengeId = challenge.Id,
                            JoinedDate = DateTime.Now.AddDays(-7)
                        });
                    }

                    var hasEarned = await context.ActivityLogs
                        .AnyAsync(a => a.UserId == user!.Id && a.PointsEarned > 0);

                    if (p.Points > 0 && !hasEarned)
                    {
                        context.ActivityLogs.Add(new ActivityLog
                        {
                            UserId = user!.Id,
                            ChallengeId = challenge.Id,
                            Date = DateTime.Now.AddDays(-3),
                            Amount = challenge.TargetAmount,
                            Notes = "Demo entry",
                            Status = "Approved",
                            PointsEarned = p.Points,
                            ReviewedDate = DateTime.Now.AddDays(-2)
                        });
                    }

                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
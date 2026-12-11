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
            var log = services.GetRequiredService<ILoggerFactory>().CreateLogger("DemoData");

            var challenge = await context.Challenges.OrderBy(c => c.StartDate).FirstOrDefaultAsync();

            for (int i = 0; i < People.Length; i++)
            {
                var p = People[i];
                var user = await users.FindByEmailAsync(p.Email);
                var isNew = user == null;

                if (isNew)
                {
                    user = new ApplicationUser
                    {
                        UserName = p.Email,
                        Email = p.Email,
                        FullName = p.Name,
                        Department = p.Dept,
                        PointsBalance = p.Points,
                        EmailConfirmed = true
                    };

                    var created = await users.CreateAsync(user, Password);
                    if (!created.Succeeded)
                    {
                        log.LogError("Demo account {Email} was NOT created: {Errors}",
                            p.Email, string.Join("; ", created.Errors.Select(e => e.Description)));
                        continue;
                    }
                }
                else
                {
                    // Repair an existing demo account so it can always log in
                    user!.EmailConfirmed = true;
                    user.UserName = p.Email;
                    await users.UpdateAsync(user);
                    await users.SetLockoutEndDateAsync(user, null);
                    await users.ResetAccessFailedCountAsync(user);

                    var token = await users.GeneratePasswordResetTokenAsync(user);
                    var reset = await users.ResetPasswordAsync(user, token, Password);
                    if (!reset.Succeeded)
                        log.LogError("Could not reset the password for {Email}: {Errors}",
                            p.Email, string.Join("; ", reset.Errors.Select(e => e.Description)));
                }

                // Enrolment and one approved entry, so the leaderboard has earned points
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

                // Weekly check-ins so the Wellbeing page has data.
                // Every third account (and any account with 0 points) skips THIS week,
                // so you can do a live check-in with it during the demo.
                if (!await context.CheckIns.AnyAsync(c => c.UserId == user!.Id))
                {
                    var rnd = new Random(p.Email.Sum(ch => (int)ch));
                    var thisWeek = WeekHelper.StartOfWeek(DateTime.Today);
                    var skipCurrent = p.Points == 0 || i % 3 == 2;

                    for (int w = 5; w >= (skipCurrent ? 1 : 0); w--)
                    {
                        if (w > 0 && rnd.Next(10) == 0) continue;

                        var mood = Math.Clamp(3 + rnd.Next(-1, 3) + (5 - w) / 3, 1, 5);
                        var stress = Math.Clamp(3 + rnd.Next(-2, 2) - (5 - w) / 4, 1, 5);
                        var picked = Enumerable.Range(0, rnd.Next(1, 3))
                            .Select(_ => CheckInOptions.Factors[rnd.Next(CheckInOptions.Factors.Length)])
                            .Distinct();

                        context.CheckIns.Add(new WellbeingCheckIn
                        {
                            UserId = user!.Id,
                            WeekStart = thisWeek.AddDays(-7 * w),
                            Date = thisWeek.AddDays(-7 * w + 2),
                            Mood = mood,
                            Stress = stress,
                            Factors = string.Join(",", picked)
                        });
                    }
                    await context.SaveChangesAsync();
                }

                // Demo vouchers: a mix of ready, used and old, on every second account
                if (p.Points > 0 && i % 2 == 0 && !await context.Redemptions.AnyAsync(r => r.UserId == user!.Id))
                {
                    var demoPerks = await context.Perks.OrderBy(x => x.Id).Take(4).ToListAsync();
                    if (demoPerks.Count > 0)
                    {
                        var vr = new Random(i * 31 + 7);
                        int n = vr.Next(1, 3);
                        for (int k = 0; k < n; k++)
                        {
                            var perk = demoPerks[vr.Next(demoPerks.Count)];
                            var daysAgo = vr.Next(2, 45);
                            var isUsed = vr.Next(3) == 0;

                            context.Redemptions.Add(new Redemption
                            {
                                UserId = user!.Id,
                                PerkId = perk.Id,
                                Date = DateTime.Now.AddDays(-daysAgo),
                                PointsSpent = perk.PointsCost,
                                Code = VoucherHelper.NewCode(),
                                Status = isUsed ? "Used" : "Ready",
                                UsedDate = isUsed ? DateTime.Now.AddDays(-daysAgo + 1) : null
                            });
                        }
                        await context.SaveChangesAsync();
                    }
                }

                log.LogInformation("Demo account ready: {Email}", p.Email);
            }
        }
    }
}
 
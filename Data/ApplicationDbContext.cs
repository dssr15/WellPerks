using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WellPerks.Models;

namespace WellPerks.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Perks> Perks { get; set; }
        public DbSet<Challenge> Challenges { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Redemption> Redemptions { get; set; }
        public DbSet<WellbeingCheckIn> CheckIns { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Achievement> Achievements { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Achievement>()
                .HasIndex(a => new { a.UserId, a.Code })
                .IsUnique();
        }
    }
}
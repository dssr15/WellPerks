using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;

namespace WellPerks.Models
{
    public static class AccountCleanup
    {
        public static async Task<IdentityResult> DeleteUserAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env,
            ApplicationUser user)
        {
            using var tx = await context.Database.BeginTransactionAsync();

            var logs = await context.ActivityLogs.Where(a => a.UserId == user.Id).ToListAsync();
            var proofFiles = logs
                .Where(l => !string.IsNullOrEmpty(l.ProofFileName))
                .Select(l => Path.GetFileName(l.ProofFileName!))
                .ToList();

            context.ActivityLogs.RemoveRange(logs);
            context.Enrollments.RemoveRange(context.Enrollments.Where(e => e.UserId == user.Id));
            context.Redemptions.RemoveRange(context.Redemptions.Where(r => r.UserId == user.Id));
            context.CheckIns.RemoveRange(context.CheckIns.Where(c => c.UserId == user.Id));
            context.Achievements.RemoveRange(context.Achievements.Where(a => a.UserId == user.Id));
            await context.SaveChangesAsync();

            var result = await userManager.DeleteAsync(user);

            if (!result.Succeeded)
            {
                await tx.RollbackAsync();
                return result;
            }

            await tx.CommitAsync();

            // Delete the image files only after the database work succeeded
            var folder = Path.Combine(env.ContentRootPath, "UploadedProofs");
            foreach (var name in proofFiles)
            {
                var path = Path.Combine(folder, name);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }

            return result;
        }
    }
}
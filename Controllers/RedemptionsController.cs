using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Models;
using WellPerks.Data;

[Authorize(Policy = "EmployeeOnly")]
public class RedemptionsController : Controller
{   private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public RedemptionsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: REDEMPTIONS
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        var userId = user?.Id;

        ViewBag.Balance = user?.PointsBalance ?? 0;

        var items = await _context.Redemptions
            .Include(r => r.Perk)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Date)
            .ToListAsync();

        var missing = items.Where(r => string.IsNullOrEmpty(r.Code)).ToList();
        foreach (var r in missing)
        {
            string c;
            do { c = VoucherHelper.NewCode(); }
            while (await _context.Redemptions.AnyAsync(x => x.Code == c));
            r.Code = c;
            r.Status = "Ready";
        }
        if (missing.Count > 0) await _context.SaveChangesAsync();

        return View(items);
    }

    // GET: REDEMPTIONS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var redemption = await _context.Redemptions
            .FirstOrDefaultAsync(m => m.Id == id);
        if (redemption == null)
        {
            return NotFound();
        }

        return View(redemption);
    }

    private bool RedemptionExists(int? id)
    {
        return _context.Redemptions.Any(e => e.Id == id);
    }
}

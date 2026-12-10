
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;

[Authorize]
public class PerksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PerksController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: PERKSS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Perks.ToListAsync());
    }

    // GET: PERKSS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var perks = await _context.Perks
            .FirstOrDefaultAsync(m => m.Id == id);
        if (perks == null)
        {
            return NotFound();
        }

        return View(perks);
    }

    // GET: PERKSS/Create
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: PERKSS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Category,Description,PointsCost,Stock,ExpiryDate")] Perks perks)
    {
        if (ModelState.IsValid)
        {
            _context.Add(perks);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(perks);
    }

    // GET: PERKSS/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var perks = await _context.Perks.FindAsync(id);
        if (perks == null)
        {
            return NotFound();
        }
        return View(perks);
    }

    // POST: PERKSS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Name,Category,Description,PointsCost,Stock,ExpiryDate")] Perks perks)
    {
        if (id != perks.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(perks);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!PerksExists(perks.Id))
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
        return View(perks);
    }

    // GET: PERKSS/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var perks = await _context.Perks
            .FirstOrDefaultAsync(m => m.Id == id);
        if (perks == null)
        {
            return NotFound();
        }

        return View(perks);
    }

    // POST: PERKSS/Delete/5
    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var perks = await _context.Perks.FindAsync(id);
        if (perks != null)
        {
            _context.Perks.Remove(perks);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool PerksExists(int? id)
    {
        return _context.Perks.Any(e => e.Id == id);
    }

    [HttpPost, Authorize(Policy = "EmployeeOnly")]
    [HttpPost, Authorize(Policy = "EmployeeOnly")]
    public async Task<IActionResult> Redeem(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        var perk = await _context.Perks.FindAsync(id);
        if (user == null || perk == null) return NotFound();

        if (perk.ExpiryDate.HasValue && perk.ExpiryDate.Value.Date < DateTime.Today)
        {
            TempData["Error"] = "This perk has expired.";
            return RedirectToAction(nameof(Index));
        }

        if (perk.Stock.HasValue && perk.Stock.Value <= 0)
        {
            TempData["Error"] = "Sorry, this perk is sold out.";
            return RedirectToAction(nameof(Index));
        }

        if (user.PointsBalance < perk.PointsCost)
        {
            TempData["Error"] = "Not enough points.";
            return RedirectToAction(nameof(Index));
        }

        user.PointsBalance -= perk.PointsCost;
        if (perk.Stock.HasValue) perk.Stock -= 1;

        string code;
        do { code = VoucherHelper.NewCode(); }
        while (await _context.Redemptions.AnyAsync(r => r.Code == code));

        _context.Redemptions.Add(new Redemption
        {
            UserId = user.Id,
            PerkId = perk.Id,
            Date = DateTime.Now,
            PointsSpent = perk.PointsCost,
            Code = code,
            Status = "Ready"
        });

        await _context.SaveChangesAsync();
        await AchievementService.AwardBadgeAsync(_context, user, "TREAT_YOURSELF");

        TempData["Success"] = "You redeemed " + perk.Name + " for " + perk.PointsCost.ToString("N0") + " points.";
        return RedirectToAction("Index", "Redemptions");
    }
}


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WellPerks.Data;
using WellPerks.Models;

public class CheckInController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckInController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: WELLBEINGCHECKINS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.CheckIns.ToListAsync());
    }

    // GET: WELLBEINGCHECKINS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var wellbeingcheckin = await _context.CheckIns
            .FirstOrDefaultAsync(m => m.Id == id);
        if (wellbeingcheckin == null)
        {
            return NotFound();
        }

        return View(wellbeingcheckin);
    }

    // GET: WELLBEINGCHECKINS/Create
    [HttpPost, Authorize]
    public async Task<IActionResult> Create(ActivityLog log)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        log.UserId = user.Id;
        log.Date = DateTime.Now;
        log.PointsEarned = 10;              // keep it simple: 10 points per log
        user.PointsBalance += log.PointsEarned;

        _context.ActivityLogs.Add(log);
        await _context.SaveChangesAsync();
        return RedirectToAction("Index", "Home");
    }

    // POST: WELLBEINGCHECKINS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,UserId,Date,Mood,Stress,Comment")] WellbeingCheckIn wellbeingcheckin)
    {
        if (ModelState.IsValid)
        {
            _context.Add(wellbeingcheckin);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(wellbeingcheckin);
    }

    // GET: WELLBEINGCHECKINS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var wellbeingcheckin = await _context.CheckIns.FindAsync(id);
        if (wellbeingcheckin == null)
        {
            return NotFound();
        }
        return View(wellbeingcheckin);
    }

    // POST: WELLBEINGCHECKINS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,UserId,Date,Mood,Stress,Comment")] WellbeingCheckIn wellbeingcheckin)
    {
        if (id != wellbeingcheckin.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(wellbeingcheckin);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!WellbeingCheckInExists(wellbeingcheckin.Id))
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
        return View(wellbeingcheckin);
    }

    // GET: WELLBEINGCHECKINS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var wellbeingcheckin = await _context.CheckIns
            .FirstOrDefaultAsync(m => m.Id == id);
        if (wellbeingcheckin == null)
        {
            return NotFound();
        }

        return View(wellbeingcheckin);
    }

    // POST: WELLBEINGCHECKINS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var wellbeingcheckin = await _context.CheckIns.FindAsync(id);
        if (wellbeingcheckin != null)
        {
            _context.CheckIns.Remove(wellbeingcheckin);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool WellbeingCheckInExists(int? id)
    {
        return _context.CheckIns.Any(e => e.Id == id);
    }
}

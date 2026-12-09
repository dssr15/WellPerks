using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WellPerks.Data;
using WellPerks.Models;

namespace WellPerks.Controllers
{
    [Authorize]
    public class LeaderboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public LeaderboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string period = "month")
        {
            var monthOnly = period != "all";
            ViewBag.Period = monthOnly ? "month" : "all";

            var user = await _userManager.GetUserAsync(User);
            ViewBag.MyDepartment = user?.Department;

            var rows = await LeaderboardHelper.BuildAsync(_context, _userManager, monthOnly);
            return View(rows);
        }
    }
}
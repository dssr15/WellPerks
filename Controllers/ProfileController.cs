using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WellPerks.Models;
using WellPerks.Data;

namespace WellPerks.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProfileController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            return View(new ProfileViewModel
            {
                FullName = user.FullName ?? "",
                PhoneNumber = user.PhoneNumber,
                Email = user.Email,
                Department = user.Department
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            model.Email = user.Email;
            model.Department = user.Department;

            if (!ModelState.IsValid) return View(model);

            user.FullName = model.FullName.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Profile updated.";
            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> Delete()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (User.IsInRole("Admin"))
            {
                TempData["Error"] = "Admin accounts can't be deleted from here.";
                return RedirectToAction(nameof(Index));
            }
            return View();
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string? password)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (User.IsInRole("Admin"))
                return RedirectToAction(nameof(Index));

            if (string.IsNullOrEmpty(password) || !await _userManager.CheckPasswordAsync(user, password))
            {
                TempData["Error"] = "That password is incorrect.";
                return View();
            }

            var result = await AccountCleanup.DeleteUserAsync(_context, _userManager, _env, user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Your account could not be deleted. Please contact HR.";
                return View();
            }

            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
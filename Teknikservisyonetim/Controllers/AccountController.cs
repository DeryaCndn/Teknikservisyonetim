using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;
using Teknikservisyonetim.ViewModels;

namespace Teknikservisyonetim.Controllers
{
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // İlk kurulum: Yalnızca hiç hesap yoksa açılır.
        [HttpGet]
        public async Task<IActionResult> Setup()
        {
            if (await _userManager.Users.AnyAsync())
                return RedirectToAction(nameof(Login));

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Setup(AdminSetupViewModel model)
        {
            if (await _userManager.Users.AnyAsync())
                return RedirectToAction(nameof(Login));

            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
               
                EmailConfirmed = false,
               
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            // İlk yöneticiye Admin rolü verilir.
            var roleManager = HttpContext.RequestServices
                .GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole("Admin"));

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }
            }

            var addRoleResult = await _userManager.AddToRoleAsync(user, "Admin");

            if (!addRoleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in addRoleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Şifre doğru ama giriş türü yanlışsa içeri alma
            var account = await _userManager.FindByEmailAsync(model.Email);
            if (account != null &&
                await _userManager.CheckPasswordAsync(account, model.Password) &&
                await _userManager.IsInRoleAsync(account, "Admin") != (model.LoginType == "Admin"))
            {
                ModelState.AddModelError("", "Bu hesap seçtiğiniz giriş türüne ait değil.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                isPersistent: false,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError("", "Çok fazla hatalı giriş yapıldı. Bir süre sonra tekrar deneyin.");
            else
                ModelState.AddModelError("", "E-posta veya şifre hatalı.");

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
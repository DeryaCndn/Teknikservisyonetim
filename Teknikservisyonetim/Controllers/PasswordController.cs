using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;
using Teknikservisyonetim.Services;
using Teknikservisyonetim.ViewModels;

namespace Teknikservisyonetim.Controllers
{
    [AllowAnonymous]
    public class PasswordController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly ApplicationDbContext _context;
        private readonly EmailService _email;

        public PasswordController(UserManager<ApplicationUser> users, ApplicationDbContext context, EmailService email)
        {
            _users = users;
            _context = context;
            _email = email;
        }

        [HttpGet]
        public IActionResult Forgot() => View(new ForgotPasswordViewModel { Method = "Email" });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Forgot(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (model.Method != "Email")
            {
                ModelState.AddModelError("", "SMS ile doğrulama henüz hazır değil. E-posta kodunu kullanın.");
                return View(model);
            }

            var user = await _users.FindByEmailAsync(model.Email);
            if (user != null)
            {
                var now = DateTime.UtcNow;
                var old = _context.PasswordResetCodes.Where(c => c.UserId == user.Id).ToList();

                // Dakikada en fazla 1, saatte en fazla 5 kod
                if (!old.Any(c => c.CreatedAt > now.AddMinutes(-1)) &&
                    old.Count(c => c.CreatedAt > now.AddHours(-1)) < 5)
                {
                    foreach (var c in old) c.IsUsed = true;

                    var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
                    _context.PasswordResetCodes.Add(new PasswordResetCode
                    {
                        UserId = user.Id,
                        CodeHash = _users.PasswordHasher.HashPassword(user, code),
                        DeliveryMethod = "Email",
                        CreatedAt = now,
                        ExpiresAt = now.AddMinutes(10)
                    });
                    await _context.SaveChangesAsync();
                    await _email.SendResetCodeAsync(user.Email!, code);
                }
            }

            // Hesap olsun olmasın aynı ekran gösterilir.
            return RedirectToAction(nameof(Verify), new { email = model.Email });
        }

        [HttpGet]
        public IActionResult Verify(string email) => View(new VerifyResetCodeViewModel { Email = email });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Verify(VerifyResetCodeViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _users.FindByEmailAsync(model.Email);
            if (user != null)
            {
                var now = DateTime.UtcNow;
                var record = _context.PasswordResetCodes
                    .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > now && c.FailedAttempts < 5)
                    .OrderByDescending(c => c.CreatedAt)
                    .FirstOrDefault();

                if (record != null)
                {
                    var check = _users.PasswordHasher.VerifyHashedPassword(user, record.CodeHash, model.Code);
                    if (check != PasswordVerificationResult.Failed)
                    {
                        record.IsUsed = true;
                        await _context.SaveChangesAsync();
                        TempData["ResetUser"] = user.Id;
                        TempData["ResetUntil"] = now.AddMinutes(10).Ticks.ToString();
                        return RedirectToAction(nameof(Reset));
                    }

                    record.FailedAttempts++;
                    await _context.SaveChangesAsync();
                }
            }

            ModelState.AddModelError("", "Kod hatalı veya süresi dolmuş.");
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Reset()
        {
            var user = await VerifiedUser();
            if (user == null) return RedirectToAction(nameof(Forgot));
            return View(new ResetPasswordViewModel { Email = user.Email! });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset(ResetPasswordViewModel model)
        {
            // Kimin şifresi değişeceği formdan değil, doğrulanmış koddan gelir.
            var user = await VerifiedUser();
            if (user == null) return RedirectToAction(nameof(Forgot));
            if (!ModelState.IsValid) return View(model);

            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var result = await _users.ResetPasswordAsync(user, token, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return View(model);
            }

            await _users.SetLockoutEndDateAsync(user, null);
            await _users.ResetAccessFailedCountAsync(user);
            TempData.Remove("ResetUser");
            TempData.Remove("ResetUntil");
            return RedirectToAction("Login", "Account");
        }

        private async Task<ApplicationUser?> VerifiedUser()
        {
            var id = TempData.Peek("ResetUser")?.ToString();
            var until = TempData.Peek("ResetUntil") as string;
            if (id == null || !long.TryParse(until, out var ticks) || ticks < DateTime.UtcNow.Ticks)
                return null;
            return await _users.FindByIdAsync(id);
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Teknikservisyonetim.Models;
using Teknikservisyonetim.ViewModels;

namespace Teknikservisyonetim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PersonnelController : Controller
    {
        private const string Role = "Personel";
        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<IdentityRole> _roles;

        public PersonnelController(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
        {
            _users = users;
            _roles = roles;
        }

        [HttpGet]
        public async Task<IActionResult> Index() => await Page(new PersonnelViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(PersonnelViewModel model)
        {
            if (!ModelState.IsValid) return await Page(model);

            var email = model.Email.Trim();
            if (await _users.FindByEmailAsync(email) != null)
            {
                ModelState.AddModelError("", "Bu e-posta ile zaten bir hesap var.");
                return await Page(model);
            }

            if (!await _roles.RoleExistsAsync(Role))
                await _roles.CreateAsync(new IdentityRole(Role));

            var user = new ApplicationUser { FullName = model.FullName.Trim(), UserName = email, Email = email };
            var result = await _users.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                result = await _users.AddToRoleAsync(user, Role);
                if (!result.Succeeded) await _users.DeleteAsync(user);
            }

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return await Page(model);
            }

            TempData["SuccessMessage"] = "Personel eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _users.FindByIdAsync(id);

            // Yalnızca personel silinebilir, yönetici hesabı silinemez
            if (user == null || !await _users.IsInRoleAsync(user, Role))
                return NotFound();

            await _users.DeleteAsync(user);
            TempData["SuccessMessage"] = "Personel silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> Page(PersonnelViewModel model)
        {
            ViewBag.Personnel = await _users.GetUsersInRoleAsync(Role);
            return View("Index", model);
        }
    }
}

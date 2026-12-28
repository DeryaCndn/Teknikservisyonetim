using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Controllers
{
    public class ExternalServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ExternalServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? state, int? recordId)
        {
            return await Page(
                new ExternalServiceViewModel { ServiceRecordId = recordId ?? 0 },
                state);
        }

        // Cihazı dış servise gönder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ExternalServiceViewModel model)
        {
            var record = await _context.ServiceRecords
                .FirstOrDefaultAsync(s => s.Id == model.ServiceRecordId);

            if (model.ServiceRecordId > 0 && record == null)
            {
                ModelState.AddModelError(nameof(model.ServiceRecordId), "Servis kaydı bulunamadı.");
            }
            else if (await _context.ExternalServices.AnyAsync(e =>
                e.ServiceRecordId == model.ServiceRecordId && e.ReturnedAt == null))
            {
                ModelState.AddModelError(nameof(model.ServiceRecordId), "Bu cihaz zaten dış serviste.");
            }

            if (model.SentAt.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.SentAt), "Gönderim tarihi ileri bir tarih olamaz.");
            }

            if (!ModelState.IsValid)
                return await Page(model, null);

            Money.TryParse(model.Cost, out var cost);

            _context.ExternalServices.Add(new ExternalService
            {
                ServiceRecordId = model.ServiceRecordId,
                CompanyName = model.CompanyName.Trim(),
                CompanyPhone = model.CompanyPhone?.Trim(),
                Reason = model.Reason.Trim(),
                SentAt = model.SentAt.Date,
                Cost = cost
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Dış servis kaydı oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        // Cihaz dış servisten geri geldi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id, DateTime? returnedAt, string? cost, string? resultNote)
        {
            var item = await _context.ExternalServices.FirstOrDefaultAsync(e => e.Id == id);

            if (item == null)
                return NotFound();

            if (returnedAt == null ||
                returnedAt.Value.Date < item.SentAt.Date ||
                returnedAt.Value.Date > DateTime.Today)
            {
                TempData["ErrorMessage"] = "Dönüş tarihi, gönderim tarihi ile bugün arasında olmalıdır.";
            }
            else if (!Money.TryParse(cost, out var value))
            {
                TempData["ErrorMessage"] = Money.PatternError;
            }
            else if (resultNote?.Length > 500)
            {
                TempData["ErrorMessage"] = "Sonuç notu en fazla 500 karakter olabilir.";
            }
            else
            {
                item.ReturnedAt = returnedAt.Value.Date;
                item.Cost = value;
                item.ResultNote = resultNote?.Trim();

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cihaz geri geldi olarak işaretlendi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.ExternalServices.FirstOrDefaultAsync(e => e.Id == id);

            if (item == null)
                return NotFound();

            _context.ExternalServices.Remove(item);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Dış servis kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> Page(ExternalServiceViewModel model, string? state)
        {
            var all = await _context.ExternalServices
                .Include(e => e.ServiceRecord)
                .ThenInclude(s => s!.Device)
                .ThenInclude(d => d!.Customer)
                .OrderByDescending(e => e.SentAt)
                .ToListAsync();

            // Tamamlanmamış ve şu an dış serviste olmayan kayıtlar gönderilebilir
            var away = all.Where(e => !e.IsReturned).Select(e => e.ServiceRecordId).ToList();

            var records = await _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Where(s => s.Status != "Tamamlandı")
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            ViewBag.Records = new SelectList(
                records.Where(s => !away.Contains(s.Id)).Select(s => new
                {
                    s.Id,
                    Name = $"{s.ServiceNo} - {s.Device?.Brand} {s.Device?.Model} - {s.Device?.Customer?.FullName}"
                }),
                "Id",
                "Name");

            ViewBag.Companies = all.Select(e => e.CompanyName).Distinct().OrderBy(n => n).ToList();
            ViewBag.AwayCount = away.Count;
            ViewBag.State = state;
            ViewBag.Items = state switch
            {
                "away" => all.Where(e => !e.IsReturned).ToList(),
                "returned" => all.Where(e => e.IsReturned).ToList(),
                _ => all
            };

            return View("Index", model);
        }
    }
}

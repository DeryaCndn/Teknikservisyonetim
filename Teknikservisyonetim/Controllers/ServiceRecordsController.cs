
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Controllers
{
    public class ServiceRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<ApplicationUser> _userManager;

        public ServiceRecordsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Servis kayıtlarını listele, ara ve filtrele
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            DateTime? startDate,
            DateTime? endDate,
            string? payment)
        {
            var query = _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Include(s => s.Payments)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                // "SRV-0008" veya "#SRV-0008" yazılırsa doğrudan o kaydı bul
                var number = System.Text.RegularExpressions.Regex.Match(
                    search, @"^#?[Ss][Rr][Vv]-?(\d{1,9})$");

                if (number.Success)
                {
                    var serviceId = int.Parse(number.Groups[1].Value);
                    query = query.Where(s => s.Id == serviceId);
                }
                else
                query = query.Where(s =>
                    (s.Device != null &&
                     (
                         s.Device.Brand.Contains(search) ||
                         s.Device.Model.Contains(search) ||
                         (s.Device.Customer != null &&
                          s.Device.Customer.FullName.Contains(search))
                     )) ||
                    s.ProblemDescription.Contains(search) ||
                    s.TechnicianName.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(s => s.Status == status);
            }

            if (startDate.HasValue)
            {
                query = query.Where(s =>
                    s.CreatedAt >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                var endExclusive = endDate.Value.Date.AddDays(1);

                query = query.Where(s =>
                    s.CreatedAt < endExclusive);
            }

            var records = await query
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            // Ödeme durumu hesaplanan bir alan olduğu için liste alındıktan sonra süzülür
            if (!string.IsNullOrWhiteSpace(payment))
            {
                records = records.Where(s => s.PaymentStatus == payment).ToList();
            }

            ViewBag.Payment = payment;
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(records);
        }

        // Servis kaydı detay sayfası
        public async Task<IActionResult> Details(int id)
        {
            var record = await _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            return View(record);
        }

        // Yeni servis kaydı sayfası
        public async Task<IActionResult> Create()
        {
            await LoadDevices();
            await LoadPersonnel();
            return View(new ServiceRecordViewModel());
        }

        // Yeni servis kaydını oluştur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceRecordViewModel record)
        {
            await ValidateRecord(record);

            if (!ModelState.IsValid)
            {
                await LoadDevices(record.DeviceId);
                await LoadPersonnel(record.TechnicianName);
                return View(record);
            }

            var newRecord = new ServiceRecord
            {
                DeviceId = record.DeviceId,
                ProblemDescription = record.ProblemDescription,
                OperationsPerformed = record.OperationsPerformed,
                TechnicianName = record.TechnicianName,
                Status = record.Status,
                Notes = record.Notes,
                LaborFee = ParseFee(record.LaborFee),
                PartsFee = ParseFee(record.PartsFee),
                CreatedAt = DateTime.Now
            };

            if (newRecord.Status == "Tamamlandı")
                newRecord.CompletedAt = DateTime.Now;

            _context.ServiceRecords.Add(newRecord);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Servis kaydı düzenleme sayfası
        public async Task<IActionResult> Edit(int id)
        {
            var record = await _context.ServiceRecords.FindAsync(id);

            if (record == null)
                return NotFound();

            await LoadDevices(record.DeviceId);
            await LoadPersonnel(record.TechnicianName);

            var model = new ServiceRecordViewModel
            {
                Id = record.Id,
                DeviceId = record.DeviceId,
                ProblemDescription = record.ProblemDescription,
                OperationsPerformed = record.OperationsPerformed,
                TechnicianName = record.TechnicianName,
                Status = record.Status,
                Notes = record.Notes,
                LaborFee = Money.ForInput(record.LaborFee),
                PartsFee = Money.ForInput(record.PartsFee)
            };

            return View(model);
        }

        // Servis kaydını güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceRecordViewModel record)
        {
            if (id != record.Id)
                return NotFound();

            await ValidateRecord(record);

            if (!ModelState.IsValid)
            {
                await LoadDevices(record.DeviceId);
                await LoadPersonnel(record.TechnicianName);
                return View(record);
            }

            var existingRecord = await _context.ServiceRecords.FindAsync(id);

            if (existingRecord == null)
                return NotFound();

            existingRecord.DeviceId = record.DeviceId;
            existingRecord.ProblemDescription = record.ProblemDescription;
            existingRecord.OperationsPerformed = record.OperationsPerformed;
            existingRecord.TechnicianName = record.TechnicianName;
            existingRecord.Status = record.Status;
            existingRecord.Notes = record.Notes;
            existingRecord.LaborFee = ParseFee(record.LaborFee);
            existingRecord.PartsFee = ParseFee(record.PartsFee);

            if (record.Status == "Tamamlandı")
                existingRecord.CompletedAt ??= DateTime.Now;
            else
                existingRecord.CompletedAt = null;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Servis kaydını sil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var record = await _context.ServiceRecords.FindAsync(id);

            if (record == null)
                return NotFound();

            _context.ServiceRecords.Remove(record);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Ödeme al (kapora veya kalan tutar)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(int id, string? amount, string? method)
        {
            var record = await _context.ServiceRecords
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            if (!Money.TryParse(amount, out var value) || value <= 0)
                TempData["ErrorMessage"] = "Geçerli bir tutar girin. " + Money.PatternError;
            else if (!Money.Methods.Contains(method))
                TempData["ErrorMessage"] = "Ödeme yöntemi seçin.";
            else if (value > record.Remaining)
                TempData["ErrorMessage"] = $"Tutar, kalan borçtan ({Money.Format(record.Remaining)}) fazla olamaz.";
            else
            {
                var user = await _userManager.GetUserAsync(User);

                _context.Payments.Add(new Payment
                {
                    ServiceRecordId = record.Id,
                    Amount = value,
                    Method = method!,
                    PaidAt = DateTime.Now,
                    ReceivedBy = string.IsNullOrWhiteSpace(user?.FullName)
                        ? user?.Email ?? string.Empty
                        : user.FullName
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{Money.Format(value)} ödeme kaydedildi.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Yanlış girilen ödemeyi sil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePayment(int id, int paymentId)
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.Id == paymentId && p.ServiceRecordId == id);

            if (payment == null)
                return NotFound();

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Ödeme kaydı silindi.";

            return RedirectToAction(nameof(Details), new { id });
        }

        private static decimal ParseFee(string? text)
        {
            Money.TryParse(text, out var value);
            return value;
        }

        // Servis kaydı doğrulama
        private async Task ValidateRecord(ServiceRecordViewModel record)
        {
            // Toplam ücret, alınmış ödemeden az olamaz
            if (record.Id > 0 &&
                Money.TryParse(record.LaborFee, out var labor) &&
                Money.TryParse(record.PartsFee, out var parts))
            {
                var paid = (await _context.Payments
                    .Where(p => p.ServiceRecordId == record.Id)
                    .ToListAsync())
                    .Sum(p => p.Amount);

                if (labor + parts < paid)
                {
                    ModelState.AddModelError(
                        nameof(record.LaborFee),
                        $"Toplam ücret, alınan ödemeden ({Money.Format(paid)}) az olamaz.");
                }
            }

            if (record.DeviceId <= 0)
            {
                ModelState.AddModelError(
                    nameof(record.DeviceId),
                    "Lütfen bir cihaz seçin."
                );
            }
            else
            {
                bool deviceExists = await _context.Devices
                    .AnyAsync(d => d.Id == record.DeviceId);

                if (!deviceExists)
                {
                    ModelState.AddModelError(
                        nameof(record.DeviceId),
                        "Seçilen cihaz bulunamadı."
                    );
                }
            }

            // Personel listeden seçilmeli (eski kayıttaki isim korunabilir)
            var existing = record.Id > 0 ? await _context.ServiceRecords.FindAsync(record.Id) : null;
            if (record.TechnicianName != existing?.TechnicianName &&
                !(await PersonnelNames()).Contains(record.TechnicianName))
            {
                ModelState.AddModelError(
                    nameof(record.TechnicianName),
                    "Lütfen listeden bir personel seçin."
                );
            }

            var allowedStatuses = new[]
            {
                "Bekliyor",
                "İşlemde",
                "Tamamlandı"
            };

            if (!allowedStatuses.Contains(record.Status))
            {
                ModelState.AddModelError(
                    nameof(record.Status),
                    "Geçersiz servis durumu."
                );
            }
        }

        // Ad soyadı olan personeller
        private async Task<List<string>> PersonnelNames()
        {
            var users = await _userManager.GetUsersInRoleAsync("Personel");

            return users
                .Where(u => !string.IsNullOrWhiteSpace(u.FullName))
                .Select(u => u.FullName!)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
        }

        private async Task LoadPersonnel(string? selected = null)
        {
            var names = await PersonnelNames();

            if (!string.IsNullOrWhiteSpace(selected) && !names.Contains(selected))
                names.Add(selected);

            ViewBag.Personnel = new SelectList(names, selected);
        }

        // Cihaz listesini yükle
        private async Task LoadDevices(int? selectedId = null)
        {
            var devices = await _context.Devices
                .Include(d => d.Customer)
                .OrderBy(d => d.Brand)
                .ToListAsync();

            ViewBag.DeviceId = new SelectList(
                devices.Select(d => new
                {
                    d.Id,
                    DisplayName = $"{d.Brand} {d.Model} - {d.Customer!.FullName}"
                }),
                "Id",
                "DisplayName",
                selectedId
            );
        }
    }
}

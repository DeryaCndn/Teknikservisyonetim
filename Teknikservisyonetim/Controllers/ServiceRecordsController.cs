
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

        private const decimal ExtraRate = 20m;

        public ServiceRecordsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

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

                var number = System.Text.RegularExpressions.Regex.Match(
                    search, @"^#?[Ss][Rr][Vv]-?(\d{1,9})$");

                if (number.Success)
                {
                    var serviceId = int.Parse(number.Groups[1].Value);
                    query = query.Where(s => s.Id == serviceId);
                }
                else
                {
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
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(s => s.Status == status);

            if (startDate.HasValue)
                query = query.Where(s => s.CreatedAt >= startDate.Value.Date);

            if (endDate.HasValue)
            {
                var endExclusive = endDate.Value.Date.AddDays(1);
                query = query.Where(s => s.CreatedAt < endExclusive);
            }

            var records = await query
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(payment))
            {
                records = records
                    .Where(s => s.PaymentStatus == payment)
                    .ToList();
            }

            ViewBag.Payment = payment;
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(records);
        }

        public async Task<IActionResult> Details(int id)
        {
            var record = await _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            ViewBag.ExternalServices = await _context.ExternalServices
                .Where(e => e.ServiceRecordId == id)
                .OrderBy(e => e.SentAt)
                .ToListAsync();

            return View(record);
        }

        // Servis formu yazdırma sayfası
        public async Task<IActionResult> Print(int id)
        {
            var record = await _context.ServiceRecords
                .AsNoTracking()
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            ViewBag.ExternalServices = await _context.ExternalServices
                .AsNoTracking()
                .Where(e => e.ServiceRecordId == id)
                .OrderBy(e => e.SentAt)
                .ToListAsync();

            return View("Print", record);
        }

        // Yeni servis formu: cihaz oluşturulduysa ID üzerinden otomatik seçer.
        public async Task<IActionResult> Create(int? deviceId)
        {
            await LoadDevices(deviceId);
            await LoadPersonnel();
            await LoadCustomers();

            return View(new ServiceRecordViewModel
            {
                DeviceId = deviceId ?? 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceRecordViewModel record)
        {
            await ValidateRecord(record);

            if (!ModelState.IsValid)
            {
                await LoadDevices(record.DeviceId);
                await LoadPersonnel(record.TechnicianName);
                await LoadCustomers();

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ServiceRecordViewModel record)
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

            var existingRecord =
                await _context.ServiceRecords.FindAsync(id);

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

        // Servis detayından işçilik ve yedek parça ücretlerini güncelleme.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateFees(
            int id,
            string? laborFee,
            string? partsFee)
        {
            var record = await _context.ServiceRecords
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            if (!Money.TryParse(laborFee, out var labor) ||
                !Money.TryParse(partsFee, out var parts) ||
                labor < 0 || parts < 0)
            {
                TempData["ErrorMessage"] =
                    "Lütfen geçerli ve sıfırdan küçük olmayan ücretler girin.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var paid = record.Payments.Sum(p => p.NetAmount);

            if (labor + parts < paid)
            {
                TempData["ErrorMessage"] =
                    $"Toplam ücret, tahsil edilen servis bedelinden ({Money.Format(paid)}) az olamaz.";

                return RedirectToAction(nameof(Details), new { id });
            }

            record.LaborFee = labor;
            record.PartsFee = parts;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Servis ücretleri güncellendi.";

            return RedirectToAction(nameof(Details), new { id });
        }

        // Ödeme alma
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(
            int id,
            string? amount,
            string? method,
            bool invoiceIssued = false)
        {
            var record = await _context.ServiceRecords
                .Include(s => s.Payments)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            if (!Money.TryParse(amount, out var value) || value <= 0)
            {
                TempData["ErrorMessage"] =
                    "Geçerli bir tutar girin. " + Money.PatternError;
            }
            else if (!Money.Methods.Contains(method))
            {
                TempData["ErrorMessage"] = "Ödeme yöntemi seçin.";
            }
            else if (value > record.Remaining)
            {
                TempData["ErrorMessage"] =
                    $"Tutar, kalan servis bedelinden ({Money.Format(record.Remaining)}) fazla olamaz.";
            }
            else
            {
                decimal taxRate = 0m;

                bool applyExtra =
                    method == "Kredi Kartı" ||
                    (method == "Nakit" && invoiceIssued);

                if (applyExtra)
                    taxRate = ExtraRate;

                decimal taxAmount = Math.Round(
                    value * taxRate / 100m,
                    2,
                    MidpointRounding.AwayFromZero);

                decimal grossAmount = value + taxAmount;

                var user = await _userManager.GetUserAsync(User);

                var newPayment = new Payment
                {
                    ServiceRecordId = record.Id,
                    Amount = grossAmount,
                    TaxAmount = taxAmount,
                    TaxRate = taxRate,
                    Method = method!,
                    InvoiceIssued = invoiceIssued,
                    PaidAt = DateTime.Now,
                    ReceivedBy = string.IsNullOrWhiteSpace(user?.FullName)
                        ? user?.Email ?? string.Empty
                        : user.FullName
                };

                _context.Payments.Add(newPayment);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    $"{Money.Format(grossAmount)} tahsil edildi. " +
                    $"Servis bedeli: {Money.Format(value)}, " +
                    $"ek tutar: {Money.Format(taxAmount)}.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePayment(
            int id,
            int paymentId)
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p =>
                    p.Id == paymentId &&
                    p.ServiceRecordId == id);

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

        private async Task ValidateRecord(
            ServiceRecordViewModel record)
        {
            if (record.Id > 0 &&
                Money.TryParse(record.LaborFee, out var labor) &&
                Money.TryParse(record.PartsFee, out var parts))
            {
                var payments = await _context.Payments
                    .Where(p => p.ServiceRecordId == record.Id)
                    .ToListAsync();

                var paid = payments.Sum(p => p.NetAmount);

                if (labor + parts < paid)
                {
                    ModelState.AddModelError(
                        nameof(record.LaborFee),
                        $"Toplam ücret, alınan servis bedelinden ({Money.Format(paid)}) az olamaz.");
                }
            }

            if (record.DeviceId <= 0)
            {
                ModelState.AddModelError(
                    nameof(record.DeviceId),
                    "Lütfen bir cihaz seçin.");
            }
            else
            {
                bool deviceExists = await _context.Devices
                    .AnyAsync(d => d.Id == record.DeviceId);

                if (!deviceExists)
                {
                    ModelState.AddModelError(
                        nameof(record.DeviceId),
                        "Seçilen cihaz bulunamadı.");
                }
            }

            var existing = record.Id > 0
                ? await _context.ServiceRecords.FindAsync(record.Id)
                : null;

            if (record.TechnicianName != existing?.TechnicianName &&
                record.TechnicianName != "Bekleniyor" &&
                !(await PersonnelNames()).Contains(record.TechnicianName))
            {
                ModelState.AddModelError(
                    nameof(record.TechnicianName),
                    "Lütfen listeden bir personel seçin.");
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
                    "Geçersiz servis durumu.");
            }
        }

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

            if (!string.IsNullOrWhiteSpace(selected) &&
                !names.Contains(selected))
            {
                names.Add(selected);
            }

            ViewBag.Personnel = new SelectList(names, selected);
        }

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
                    DisplayName =
                        $"{d.Brand} {d.Model} - {d.Customer!.FullName}"
                }),
                "Id",
                "DisplayName",
                selectedId
            );
        }

        private async Task LoadCustomers()
        {
            var customers = await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync();

            ViewBag.CustomerId = new SelectList(
                customers,
                "Id",
                "FullName"
            );
        }
    }
}

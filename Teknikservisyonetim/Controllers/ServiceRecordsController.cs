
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

        public ServiceRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Servis kayıtlarını listele, ara ve filtrele
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            DateTime? startDate,
            DateTime? endDate)
        {
            var query = _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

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
                .FirstOrDefaultAsync(s => s.Id == id);

            if (record == null)
                return NotFound();

            return View(record);
        }

        // Yeni servis kaydı sayfası
        public async Task<IActionResult> Create()
        {
            await LoadDevices();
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

            var model = new ServiceRecordViewModel
            {
                Id = record.Id,
                DeviceId = record.DeviceId,
                ProblemDescription = record.ProblemDescription,
                OperationsPerformed = record.OperationsPerformed,
                TechnicianName = record.TechnicianName,
                Status = record.Status,
                Notes = record.Notes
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

        // Servis kaydı doğrulama
        private async Task ValidateRecord(ServiceRecordViewModel record)
        {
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

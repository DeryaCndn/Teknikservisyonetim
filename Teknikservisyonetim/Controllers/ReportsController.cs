
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalCustomers = await _context.Customers.CountAsync();
            ViewBag.TotalDevices = await _context.Devices.CountAsync();

            ViewBag.TotalServices = await _context.ServiceRecords.CountAsync();
            ViewBag.PendingServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "Bekliyor");

            ViewBag.InProgressServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "İşlemde");

            ViewBag.CompletedServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "Tamamlandı");

            ViewBag.DeviceTypes = await _context.Devices
                .GroupBy(d => d.DeviceType)
                .Select(g => new
                {
                    DeviceType = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ToListAsync();

            // Dış servis bilgileri (aynı cihaz iki kez gitse de bir kez sayılır)
            var external = await _context.ExternalServices
                .Include(e => e.ServiceRecord)
                .ToListAsync();

            ViewBag.ExternalDevices = external
                .Select(e => e.ServiceRecord!.DeviceId)
                .Distinct()
                .Count();
            ViewBag.ExternalAway = external.Count(e => e.ReturnedAt == null);

            // Gelir bilgileri
            var records = await _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .Include(s => s.Payments)
                .ToListAsync();

            var payments = records.SelectMany(s => s.Payments).ToList();
            var today = DateTime.Today;
            ViewBag.TotalCollected = payments.Sum(p => p.NetAmount);
            ViewBag.MonthCollected = payments
                .Where(p => p.PaidAt.Year == today.Year && p.PaidAt.Month == today.Month)
                .Sum(p => p.NetAmount);
            ViewBag.TotalRemaining = records.Sum(s => s.Remaining);
            ViewBag.UnpaidServices = records
                .Where(s => s.Remaining > 0)
                .OrderBy(s => s.CreatedAt)
                .ToList();

            // Aylık rapor
            static DateTime Month(DateTime d) => new(d.Year, d.Month, 1);

            var months = records.Select(s => Month(s.CreatedAt))
                .Concat(records.Where(s => s.CompletedAt.HasValue).Select(s => Month(s.CompletedAt!.Value)))
                .Concat(external.Select(e => Month(e.SentAt)))
                .Concat(external.Where(e => e.ReturnedAt.HasValue).Select(e => Month(e.ReturnedAt!.Value)))
                .Concat(payments.Select(p => Month(p.PaidAt)))
                .Distinct()
                .OrderByDescending(m => m);

            ViewBag.MonthlyReport = months.Select(m => new MonthlyReportRow
            {
                Month = m,
                NewServices = records.Count(s => Month(s.CreatedAt) == m),
                Completed = records.Count(s => s.CompletedAt.HasValue && Month(s.CompletedAt.Value) == m),
                External = external.Count(e => Month(e.SentAt) == m),
                Income = payments.Where(p => Month(p.PaidAt) == m).Sum(p => p.NetAmount),
                // Dış servise ödenen, cihazın döndüğü aya (dönmediyse gönderildiği aya) yazılır
                ExternalCost = external.Where(e => Month(e.ReturnedAt ?? e.SentAt) == m).Sum(e => e.Cost)
            }).ToList();

            return View();
        }
    }
}

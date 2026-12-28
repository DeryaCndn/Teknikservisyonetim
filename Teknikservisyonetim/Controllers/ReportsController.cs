
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;

namespace Teknikservisyonetim.Controllers
{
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

            ViewBag.MonthlyServices = await _context.ServiceRecords
                .GroupBy(s => new
                {
                    s.CreatedAt.Year,
                    s.CreatedAt.Month
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Count = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToListAsync();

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

            return View();
        }
    }
}


using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;

namespace Teknikservisyonetim.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Toplam cihaz sayısı
            ViewBag.TotalDevices = await _context.Devices.CountAsync();

            // Bekleyen servis sayısı
            ViewBag.PendingServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "Bekliyor");

            // İşlemdeki servis sayısı
            ViewBag.InProgressServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "İşlemde");

            // Tamamlanan servis sayısı
            ViewBag.CompletedServices = await _context.ServiceRecords
                .CountAsync(s => s.Status == "Tamamlandı");

            // Son 5 servis kaydı
            ViewBag.RecentServices = await _context.ServiceRecords
                .Include(s => s.Device)
                .ThenInclude(d => d!.Customer)
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }
    }
}

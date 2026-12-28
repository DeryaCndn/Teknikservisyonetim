
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Data;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Controllers
{
    public class DevicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DevicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Cihazları listele
        public async Task<IActionResult> Index()
        {
            var devices = await _context.Devices
                .Include(d => d.Customer)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return View(devices);
        }

        // Yeni cihaz sayfası
        public async Task<IActionResult> Create()
        {
            await LoadCustomers();
            return View(new DeviceCreateViewModel());
        }

        // Yeni cihazı kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            DeviceCreateViewModel deviceModel,
            bool returnToService = false)
        {
            bool hasNewCustomer =
                !string.IsNullOrWhiteSpace(deviceModel.NewCustomerFullName) ||
                !string.IsNullOrWhiteSpace(deviceModel.NewCustomerPhone) ||
                !string.IsNullOrWhiteSpace(deviceModel.NewCustomerEmail) ||
                !string.IsNullOrWhiteSpace(deviceModel.NewCustomerAddress);

            if (hasNewCustomer && deviceModel.CustomerId.HasValue)
            {
                ModelState.AddModelError(
                    "",
                    "Lütfen kayıtlı müşteri seçin veya yeni müşteri bilgilerini girin. İkisini aynı anda kullanamazsınız."
                );
            }

            if (!hasNewCustomer && !deviceModel.CustomerId.HasValue)
            {
                ModelState.AddModelError(
                    "",
                    "Bir kayıtlı müşteri seçin veya yeni müşteri bilgilerini girin."
                );
            }

            if (hasNewCustomer)
            {
                if (string.IsNullOrWhiteSpace(deviceModel.NewCustomerFullName))
                {
                    ModelState.AddModelError(
                        nameof(deviceModel.NewCustomerFullName),
                        "Yeni müşteri adı zorunludur."
                    );
                }

                if (string.IsNullOrWhiteSpace(deviceModel.NewCustomerPhone))
                {
                    ModelState.AddModelError(
                        nameof(deviceModel.NewCustomerPhone),
                        "Yeni müşteri telefonu zorunludur."
                    );
                }
            }
            else if (deviceModel.CustomerId.HasValue)
            {
                bool customerExists = await _context.Customers
                    .AnyAsync(c => c.Id == deviceModel.CustomerId.Value);

                if (!customerExists)
                {
                    ModelState.AddModelError(
                        nameof(deviceModel.CustomerId),
                        "Seçilen müşteri bulunamadı."
                    );
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadCustomers(deviceModel.CustomerId);
                return View(deviceModel);
            }

            int customerId;

            if (hasNewCustomer)
            {
                var newCustomer = new Customer
                {
                    FullName = deviceModel.NewCustomerFullName!.Trim(),
                    Phone = deviceModel.NewCustomerPhone!.Trim(),
                    Email = deviceModel.NewCustomerEmail?.Trim(),
                    Address = deviceModel.NewCustomerAddress?.Trim(),
                    CreatedAt = DateTime.Now
                };

                _context.Customers.Add(newCustomer);
                await _context.SaveChangesAsync();

                customerId = newCustomer.Id;
            }
            else
            {
                customerId = deviceModel.CustomerId!.Value;
            }

            var device = new Device
            {
                DeviceType = deviceModel.DeviceType,
                Brand = deviceModel.Brand,
                Model = deviceModel.Model,
                SerialNumber = deviceModel.SerialNumber,
                CustomerId = customerId,
                CreatedAt = DateTime.Now
            };

            _context.Devices.Add(device);
            await _context.SaveChangesAsync();

            if (returnToService)
            {
                return RedirectToAction(
                    "Create",
                    "ServiceRecords",
                    new { deviceId = device.Id }
                );
            }

            return RedirectToAction(nameof(Index));
        }

        // Cihaz düzenleme sayfası
        public async Task<IActionResult> Edit(int id)
        {
            var device = await _context.Devices.FindAsync(id);

            if (device == null)
                return NotFound();

            await LoadCustomers(device.CustomerId);

            return View(device);
        }

        // Cihaz bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Device device)
        {
            if (id != device.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadCustomers(device.CustomerId);
                return View(device);
            }

            var existingDevice = await _context.Devices.FindAsync(id);

            if (existingDevice == null)
                return NotFound();

            existingDevice.DeviceType = device.DeviceType;
            existingDevice.Brand = device.Brand;
            existingDevice.Model = device.Model;
            existingDevice.SerialNumber = device.SerialNumber;
            existingDevice.CustomerId = device.CustomerId;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Cihaz sil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var device = await _context.Devices.FindAsync(id);

            if (device == null)
                return NotFound();

            bool hasServiceRecords = await _context.ServiceRecords
                .AnyAsync(s => s.DeviceId == id);

            if (hasServiceRecords)
            {
                TempData["ErrorMessage"] =
                    "Bu cihaza ait servis kayıtları bulunduğu için cihaz silinemedi. Önce servis kayıtlarını kontrol edin.";

                return RedirectToAction(nameof(Index));
            }

            _context.Devices.Remove(device);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cihaz başarıyla silindi.";

            return RedirectToAction(nameof(Index));
        }

        // Müşteri listesini yükle
        private async Task LoadCustomers(int? selectedId = null)
        {
            var customers = await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync();

            ViewBag.CustomerId = new SelectList(
                customers,
                "Id",
                "FullName",
                selectedId
            );
        }
    }
}

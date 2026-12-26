
using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class DeviceCreateViewModel
    {
        // Cihaz bilgileri
        [Required(ErrorMessage = "Cihaz türü seçilmelidir.")]
        public string DeviceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Marka zorunludur.")]
        [StringLength(50)]
        public string Brand { get; set; } = string.Empty;

        [Required(ErrorMessage = "Model zorunludur.")]
        [StringLength(100)]
        public string Model { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SerialNumber { get; set; }

        // Kayıtlı müşteri seçimi
        public int? CustomerId { get; set; }

        // Yeni müşteri bilgileri
        [StringLength(100)]
        public string? NewCustomerFullName { get; set; }

        [StringLength(20)]
        public string? NewCustomerPhone { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100)]
        public string? NewCustomerEmail { get; set; }

        [StringLength(200)]
        public string? NewCustomerAddress { get; set; }
    }
}

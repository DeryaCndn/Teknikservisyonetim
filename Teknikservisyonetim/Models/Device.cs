
using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class Device
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Cihaz türü zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Cihaz türü 2-50 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Cihaz türü boş bırakılamaz.")]
        public string DeviceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Marka zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Marka 2-50 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Marka boş bırakılamaz.")]
        public string Brand { get; set; } = string.Empty;

        [Required(ErrorMessage = "Model zorunludur.")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Model en fazla 100 karakter olabilir.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Model boş bırakılamaz.")]
        public string Model { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Seri numarası en fazla 100 karakter olabilir.")]
        public string? SerialNumber { get; set; }

        [Required(ErrorMessage = "Lütfen bir müşteri seçiniz.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir müşteri seçiniz.")]
        public int CustomerId { get; set; }

        public Customer? Customer { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}

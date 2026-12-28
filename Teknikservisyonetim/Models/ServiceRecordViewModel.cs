
using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class ServiceRecordViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Cihaz seçilmelidir.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir cihaz seçiniz.")]
        public int DeviceId { get; set; }

        [Required(ErrorMessage = "Arıza açıklaması zorunludur.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Arıza açıklaması 5-1000 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Arıza açıklaması boş bırakılamaz.")]
        public string ProblemDescription { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Yapılan işlemler en fazla 2000 karakter olabilir.")]
        public string? OperationsPerformed { get; set; }

        [Required(ErrorMessage = "İşlemi yapan personel adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Personel adı en fazla 100 karakter olabilir.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Personel adı boş bırakılamaz.")]
        public string TechnicianName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Servis durumu seçilmelidir.")]
        [RegularExpression(@"^(Bekliyor|İşlemde|Tamamlandı)$", ErrorMessage = "Geçerli bir servis durumu seçiniz.")]
        [StringLength(30)]
        public string Status { get; set; } = "Bekliyor";

        [StringLength(500, ErrorMessage = "Ek notlar en fazla 500 karakter olabilir.")]
        public string? Notes { get; set; }

        [RegularExpression(Money.Pattern, ErrorMessage = Money.PatternError)]
        public string? LaborFee { get; set; }

        [RegularExpression(Money.Pattern, ErrorMessage = Money.PatternError)]
        public string? PartsFee { get; set; }
    }
}

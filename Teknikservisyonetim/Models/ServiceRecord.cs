
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teknikservisyonetim.Models
{
    public class ServiceRecord
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Cihaz seçilmelidir.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir cihaz seçiniz.")]
        public int DeviceId { get; set; }

        public Device? Device { get; set; }

        [Required(ErrorMessage = "Arıza açıklaması zorunludur.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Arıza açıklaması 5-1000 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Arıza açıklaması boş bırakılamaz.")]
        public string ProblemDescription { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Yapılan işlemler en fazla 2000 karakter olabilir.")]
        public string? OperationsPerformed { get; set; }

        [Required(ErrorMessage = "İşlemi yapan personel adı zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Personel adı 3-100 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Personel adı boş bırakılamaz.")]
        public string TechnicianName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Servis durumu seçilmelidir.")]
        [RegularExpression(@"^(Bekliyor|İşlemde|Tamamlandı)$", ErrorMessage = "Geçerli bir servis durumu seçiniz.")]
        [StringLength(30)]
        public string Status { get; set; } = "Bekliyor";

        [StringLength(500, ErrorMessage = "Ek notlar en fazla 500 karakter olabilir.")]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? CompletedAt { get; set; }

        // Ücret bilgileri
        [Column(TypeName = "decimal(18,2)")]
        public decimal LaborFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PartsFee { get; set; }

        public List<Payment> Payments { get; set; } = new();

        // Veritabanında tutulmayan hesaplanan alanlar
        [NotMapped]
        public string ServiceNo => $"SRV-{Id:D4}";

        [NotMapped]
        public decimal TotalFee => LaborFee + PartsFee;

        // Ek tutar hariç tahsil edilen servis bedeli
        [NotMapped]
        public decimal PaidAmount => Payments.Sum(p => p.NetAmount);

        [NotMapped]
        public decimal Remaining => Math.Max(TotalFee - PaidAmount, 0);

        [NotMapped]
        public string PaymentStatus =>
            TotalFee == 0 ? "Ücret Girilmedi" :
            PaidAmount == 0 ? "Ödenmedi" :
            Remaining > 0 ? "Kısmi Ödendi" : "Ödendi";

        [NotMapped]
        public string PaymentStatusClass => PaymentStatus switch
        {
            "Ödendi" => "status-completed",
            "Kısmi Ödendi" => "status-progress",
            "Ödenmedi" => "status-pending",
            _ => "status-none"
        };
    }
}

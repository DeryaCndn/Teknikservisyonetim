using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class ExternalServiceViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Servis kaydı seçin.")]
        public int ServiceRecordId { get; set; }

        [Required(ErrorMessage = "Gönderilen servisin adını yazın.")]
        [StringLength(100, ErrorMessage = "Servis adı en fazla 100 karakter olabilir.")]
        public string CompanyName { get; set; } = string.Empty;

        [RegularExpression(@"^[0-9 ()+\-]{7,20}$", ErrorMessage = "Geçerli bir telefon yazın.")]
        public string? CompanyPhone { get; set; }

        [Required(ErrorMessage = "Gönderme nedenini yazın.")]
        [StringLength(500, ErrorMessage = "Neden en fazla 500 karakter olabilir.")]
        public string Reason { get; set; } = string.Empty;

        [RegularExpression(Money.Pattern, ErrorMessage = Money.PatternError)]
        public string? Cost { get; set; }

        [Required(ErrorMessage = "Gönderim tarihini seçin.")]
        [DataType(DataType.Date)]
        public DateTime SentAt { get; set; } = DateTime.Today;
    }
}

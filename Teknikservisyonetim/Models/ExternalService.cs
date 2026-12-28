using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teknikservisyonetim.Models
{
    // Çözülemeyip anlaşmalı servise gönderilen cihazların kaydı
    public class ExternalService
    {
        public int Id { get; set; }

        public int ServiceRecordId { get; set; }

        public ServiceRecord? ServiceRecord { get; set; }

        [StringLength(100)]
        public string CompanyName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? CompanyPhone { get; set; }

        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public DateTime SentAt { get; set; }

        public DateTime? ReturnedAt { get; set; }

        [StringLength(500)]
        public string? ResultNote { get; set; }

        // Anlaşmalı servise ödenen ücret
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        [NotMapped]
        public bool IsReturned => ReturnedAt.HasValue;
    }
}

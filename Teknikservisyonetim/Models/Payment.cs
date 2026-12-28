using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teknikservisyonetim.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int ServiceRecordId { get; set; }

        public ServiceRecord? ServiceRecord { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [StringLength(30)]
        public string Method { get; set; } = string.Empty;

        public DateTime PaidAt { get; set; } = DateTime.Now;

        [StringLength(256)]
        public string ReceivedBy { get; set; } = string.Empty;
    }
}


using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teknikservisyonetim.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int ServiceRecordId { get; set; }

        public ServiceRecord? ServiceRecord { get; set; }

        // Müşteriden tahsil edilen toplam tutar
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        // Vergi/fiyat farkı tutarı
        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }

        // İşlem sırasında kullanılan oran
        [Column(TypeName = "decimal(5,2)")]
        public decimal TaxRate { get; set; }

        [StringLength(30)]
        public string Method { get; set; } = string.Empty;

        // Belge düzenlenme durumu
        public bool InvoiceIssued { get; set; }

        public DateTime PaidAt { get; set; } = DateTime.Now;

        [StringLength(256)]
        public string ReceivedBy { get; set; } = string.Empty;

        // Vergi hariç tutar
        [NotMapped]
        public decimal NetAmount => Amount - TaxAmount;
    }
}

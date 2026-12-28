namespace Teknikservisyonetim.Models
{
    // Raporlar sayfasındaki aylık tablonun bir satırı
    public class MonthlyReportRow
    {
        public DateTime Month { get; set; }

        public int NewServices { get; set; }

        public int Completed { get; set; }

        public int External { get; set; }

        public decimal Income { get; set; }

        public decimal ExternalCost { get; set; }

        public decimal Balance => Income - ExternalCost;
    }
}

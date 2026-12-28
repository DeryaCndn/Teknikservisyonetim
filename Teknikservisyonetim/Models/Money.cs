using System.Globalization;

namespace Teknikservisyonetim.Models
{
    // Para değerlerini okuma ve yazma işlemleri
    public static class Money
    {
        public const string Pattern = @"^\s*\d{1,7}([.,]\d{1,2})?\s*$";

        public const string PatternError =
            "Tutarı binlik ayraç kullanmadan yazın. Örnek: 1500 veya 1500,50";

        public static readonly string[] Methods = { "Nakit", "Kredi Kartı", "Havale / EFT" };

        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        // 1500,50 ve 1500.50 aynı şekilde okunur (bilgisayarın dil ayarından bağımsız)
        public static bool TryParse(string? text, out decimal value)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(text))
                return true;

            if (!System.Text.RegularExpressions.Regex.IsMatch(text, Pattern))
                return false;

            value = decimal.Parse(text.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);
            return true;
        }

        public static string Format(decimal value) => value.ToString("N2", Turkish) + " ₺";

        // Form kutusuna yazılacak hâli (binlik ayraçsız)
        public static string ForInput(decimal value) => value.ToString("0.##", Turkish);
    }
}

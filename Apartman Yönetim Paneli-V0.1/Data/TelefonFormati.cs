namespace Apartman_Yönetim_Paneli_V0._1
{
    /// <summary>
    /// Cep numarası karşılaştırması: boşluk, tire ve parantez yok sayılır.
    /// Kayıt biçimi 05XX XXX XX XX.
    /// </summary>
    internal static class TelefonFormati
    {
        public static string Rakam(string? ham)
        {
            if (string.IsNullOrWhiteSpace(ham))
            {
                return "";
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char c in ham)
            {
                if (char.IsDigit(c))
                {
                    sb.Append(c);
                }
            }

            if (sb.Length == 12 && sb[0] == '9' && sb[1] == '0')
            {
                sb.Remove(0, 2);
            }

            if (sb.Length == 10 && sb[0] == '5')
            {
                sb.Insert(0, '0');
            }

            return sb.ToString();
        }

        public static bool Gecerli(string rakam) => rakam.Length == 11 && rakam.StartsWith("05", StringComparison.Ordinal);

        public static string Yaz(string rakam)
        {
            if (rakam.Length != 11)
            {
                return rakam;
            }

            return rakam.Substring(0, 4) + " " + rakam.Substring(4, 3) + " " + rakam.Substring(7, 2) + " " + rakam.Substring(9, 2);
        }

        /// <summary>Boş telefonlar için KullaniciID'den benzersiz test numarası.</summary>
        public static string Uret(int kullaniciId)
        {
            int operatorKodu = 32 + (Math.Abs(kullaniciId) % 60);
            int blok = Math.Abs(kullaniciId) % 1000;
            int orta = (Math.Abs(kullaniciId) / 10) % 100;
            int son = Math.Abs(kullaniciId) % 100;
            return $"05{operatorKodu:00} {blok:000} {orta:00} {son:00}";
        }
    }
}

using System.Data;
using MySqlConnector;

namespace Apartman_Yönetim_Paneli_V0._1
{
    /// <summary>
    /// Kullanıcı oluşturma, giriş ve listeleme — formlardaki tekrarlayan SQL'i tek yerde toplar.
    /// </summary>
    internal static class KullaniciServisi
    {
        public static IslemSonucu Olustur(
            string ad,
            string soyad,
            string kullaniciAdi,
            string telefon,
            string sifre,
            string sifreTekrar,
            string rolAdi,
            string? izinliRolSiniriMesaji = null,
            params string[] izinliRoller)
        {
            ad = ad.Trim();
            soyad = soyad.Trim();
            kullaniciAdi = kullaniciAdi.Trim();
            string telefonRakam = TelefonFormati.Rakam(telefon);

            if (string.IsNullOrWhiteSpace(ad) ||
                string.IsNullOrWhiteSpace(soyad) ||
                string.IsNullOrWhiteSpace(kullaniciAdi) ||
                string.IsNullOrWhiteSpace(sifre) ||
                string.IsNullOrWhiteSpace(sifreTekrar))
            {
                return IslemSonucu.Hata("Lütfen tüm alanları doldurunuz.");
            }

            if (telefonRakam.Length > 0 && !TelefonFormati.Gecerli(telefonRakam))
            {
                return IslemSonucu.Hata("Telefon numarası 05 ile başlayan 11 haneli bir cep numarası olmalıdır.");
            }

            if (sifre != sifreTekrar)
            {
                return IslemSonucu.Hata("Şifreler birbiriyle eşleşmiyor.");
            }

            if (string.Equals(kullaniciAdi, Veritabani.AdminKullaniciAdi, StringComparison.OrdinalIgnoreCase)
                || string.Equals(kullaniciAdi, Veritabani.GuvenlikKullaniciAdi, StringComparison.OrdinalIgnoreCase))
            {
                return IslemSonucu.Hata("Bu kullanıcı adı sistem tarafından ayrılmıştır.");
            }

            if (izinliRoller.Length > 0 &&
                !izinliRoller.Any(r => string.Equals(r, rolAdi, StringComparison.OrdinalIgnoreCase)))
            {
                return IslemSonucu.Hata(izinliRolSiniriMesaji ?? "Bu rol için hesap oluşturulamaz.");
            }

            if (Veritabani.Sayi(
                    "SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciAdi = @kullaniciAdi",
                    ("@kullaniciAdi", kullaniciAdi)) > 0)
            {
                return IslemSonucu.Hata("Bu kullanıcı adı zaten kayıtlı.");
            }

            if (telefonRakam.Length > 0 && Veritabani.Sayi(
                    @"SELECT COUNT(*) FROM Kullanicilar
                      WHERE REGEXP_REPLACE(IFNULL(Telefon, ''), '[^0-9]', '') = @telefon",
                    ("@telefon", telefonRakam)) > 0)
            {
                return IslemSonucu.Hata("Bu telefon numarası başka bir hesapta kayıtlı.");
            }

            try
            {
                Veritabani.Calistir(
                    @"INSERT INTO Kullanicilar (Ad, Soyad, Telefon, KullaniciAdi, Sifre, RolAdi)
                      VALUES (@ad, @soyad, @telefon, @kullaniciAdi, @sifre, @rolAdi)",
                    ("@ad", ad),
                    ("@soyad", soyad),
                    ("@telefon", telefonRakam.Length == 0 ? null : TelefonFormati.Yaz(telefonRakam)),
                    ("@kullaniciAdi", kullaniciAdi),
                    ("@sifre", SifreKoruma.Ozetle(sifre)),
                    ("@rolAdi", rolAdi));
                return IslemSonucu.Ok();
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                return IslemSonucu.Hata("Bu kullanıcı adı veya telefon numarası zaten kayıtlı.");
            }
        }

        public static IslemSonucu<OturumBilgisi> GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
            {
                return IslemSonucu<OturumBilgisi>.Hata("Kullanıcı adı ve şifre boş bırakılamaz.");
            }

            DataTable tablo = Veritabani.TabloGetir(
                @"SELECT KullaniciID, Ad, Soyad, RolAdi, Durum, Sifre
                  FROM Kullanicilar
                  WHERE KullaniciAdi = @kullaniciAdi
                  LIMIT 1",
                ("@kullaniciAdi", kullaniciAdi.Trim()));

            if (tablo.Rows.Count == 0)
            {
                return IslemSonucu<OturumBilgisi>.Hata("Kullanıcı adı veya şifre hatalı.");
            }

            DataRow satir = tablo.Rows[0];
            string kayitli = Convert.ToString(satir["Sifre"]) ?? "";
            if (!SifreKoruma.Dogrula(sifre, kayitli))
            {
                return IslemSonucu<OturumBilgisi>.Hata("Kullanıcı adı veya şifre hatalı.");
            }
            string durum = satir["Durum"] == DBNull.Value
                ? Veritabani.DurumAktif
                : Convert.ToString(satir["Durum"]) ?? Veritabani.DurumAktif;

            if (string.Equals(durum, Veritabani.DurumPasif, StringComparison.OrdinalIgnoreCase))
            {
                return IslemSonucu<OturumBilgisi>.Hata("Kullanıcı hesabı pasif. Sisteme girişe izin verilmez.");
            }

            OturumBilgisi oturum = new(
                Convert.ToInt32(satir["KullaniciID"]),
                $"{satir["Ad"]} {satir["Soyad"]}",
                Convert.ToString(satir["RolAdi"]) ?? string.Empty);

            return IslemSonucu<OturumBilgisi>.Ok(oturum);
        }

        public static DataTable RolleListele(params string[] roller)
        {
            if (roller.Length == 0)
            {
                return new DataTable();
            }

            if (roller.Length == 1)
            {
                return Veritabani.TabloGetir(
                    @"SELECT KullaniciID, Ad, Soyad, KullaniciAdi, Telefon, RolAdi
                      FROM Kullanicilar
                      WHERE RolAdi = @rol
                      ORDER BY KullaniciID DESC",
                    ("@rol", roller[0]));
            }

            return Veritabani.TabloGetir(
                @"SELECT KullaniciID, Ad, Soyad, KullaniciAdi, Telefon, RolAdi
                  FROM Kullanicilar
                  WHERE RolAdi IN (@rol1, @rol2)
                  ORDER BY RolAdi, KullaniciID DESC",
                ("@rol1", roller[0]),
                ("@rol2", roller[1]));
        }

        public static void KullaniciGridBasliklari(DataGridView grid)
        {
            UiTema.KolonBasliklari(grid,
                ("KullaniciID", "ID"),
                ("KullaniciAdi", "Kullanıcı Adı"),
                ("Telefon", "Telefon"),
                ("RolAdi", "Rol"));
        }
    }

    internal sealed record OturumBilgisi(int KullaniciId, string AdSoyad, string RolAdi);
}

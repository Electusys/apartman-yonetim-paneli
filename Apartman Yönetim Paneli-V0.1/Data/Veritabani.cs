using System.Configuration;
using System.Data;
using MySqlConnector;

namespace Apartman_Yönetim_Paneli_V0._1
{
    /// <summary>
    /// MySQL bağlantı bilgileri, rol adları ve ilk kurulum işlemleri.
    /// Bağlantı ve Admin bilgileri App.config üzerinden okunur.
    /// </summary>
    internal static class Veritabani
    {
        // Yerel demo varsayılanı. Gerçek şifreyi App.config içinden değiştirin.
        private const string VarsayilanBaglanti =
            "Server=127.0.0.1;Port=3306;Database=ApartmanYonetimDB;Uid=root;Pwd=;";

        public static string ConnectionString =>
            ConfigurationManager.ConnectionStrings["ApartmanDb"]?.ConnectionString
            ?? VarsayilanBaglanti;

        // Sistem yöneticisi hesabı: kayıt formundan alınamaz, yalnızca bu sınıf oluşturur/günceller.
        public static string AdminKullaniciAdi =>
            ConfigurationManager.AppSettings["AdminKullaniciAdi"] ?? "admin";

        public static string AdminSifre =>
            ConfigurationManager.AppSettings["AdminSifre"] ?? "1234";

        // Roller hiyerarşisi:
        // Admin → apartman yöneticisi oluşturur
        // Apartman Yöneticisi → muhasebeci ve teknisyen atar
        // Diğerleri kendi panellerine girer
        public const string RolAdmin = "Admin";
        public const string RolYonetici = "Apartman Yöneticisi";
        public const string RolMuhasebeci = "Muhasebeci";
        public const string RolTeknisyen = "Teknisyen";
        public const string RolSakin = "Apartman Sakini";
        public const string DurumAktif = "Aktif";
        public const string DurumPasif = "Pasif";
        public const string ArizaBeklemede = "Beklemede";
        public const string ArizaIslemde = "İşlem Yapılıyor";
        public const string ArizaTamamlandi = "Tamamlandı";
        public const string BorcOdenmedi = "Odenmedi";
        public const string BorcKismi = "KismiOdendi";
        public const string BorcOdendi = "Odendi";

        public static MySqlConnection BaglantiAc()
        {
            MySqlConnection baglanti = new MySqlConnection(ConnectionString);
            baglanti.Open();
            return baglanti;
        }

        public static DataTable TabloGetir(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            using MySqlConnection baglanti = BaglantiAc();
            using MySqlCommand komut = Komut(baglanti, sql, parametreler);
            using MySqlDataAdapter adaptor = new MySqlDataAdapter(komut);
            DataTable tablo = new DataTable();
            adaptor.Fill(tablo);
            return tablo;
        }

        public static object? Skaler(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            using MySqlConnection baglanti = BaglantiAc();
            using MySqlCommand komut = Komut(baglanti, sql, parametreler);
            return komut.ExecuteScalar();
        }

        public static int Calistir(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            using MySqlConnection baglanti = BaglantiAc();
            using MySqlCommand komut = Komut(baglanti, sql, parametreler);
            return komut.ExecuteNonQuery();
        }

        public static long EkleVeId(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            using MySqlConnection baglanti = BaglantiAc();
            using MySqlCommand komut = Komut(baglanti, sql, parametreler);
            komut.ExecuteNonQuery();
            return komut.LastInsertedId;
        }

        public static int Sayi(string sql, params (string Ad, object? Deger)[] parametreler)
        {
            return Convert.ToInt32(Skaler(sql, parametreler) ?? 0);
        }

        private static MySqlCommand Komut(MySqlConnection baglanti, string sql, (string Ad, object? Deger)[] parametreler)
        {
            MySqlCommand komut = new MySqlCommand(sql, baglanti);
            foreach ((string ad, object? deger) in parametreler)
            {
                komut.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
            }

            return komut;
        }

        public static List<ListeKalemi> DaireListesi()
        {
            DataTable tablo = TabloGetir(
                @"SELECT DaireID, CONCAT(IFNULL(Blok, '-'), ' / ', DaireNo) AS Etiket
                  FROM Daireler
                  ORDER BY Blok, DaireNo");
            List<ListeKalemi> liste = new List<ListeKalemi>();
            foreach (DataRow satir in tablo.Rows)
            {
                liste.Add(new ListeKalemi(Convert.ToInt32(satir["DaireID"]), Convert.ToString(satir["Etiket"]) ?? ""));
            }

            return liste;
        }

        public static List<ListeKalemi> KullaniciDaireleri(int kullaniciId)
        {
            DataTable tablo = TabloGetir(
                @"SELECT DISTINCT DaireID, Etiket FROM (
                      SELECT d.DaireID, CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo) AS Etiket
                      FROM Sakinler s
                      INNER JOIN Daireler d ON d.DaireID = s.DaireID
                      WHERE s.KullaniciID = @id AND s.Aktif = 1
                      UNION
                      SELECT d.DaireID, CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo) AS Etiket
                      FROM Daireler d
                      WHERE d.KullaniciID = @id
                  ) t
                  ORDER BY Etiket",
                ("@id", kullaniciId));
            List<ListeKalemi> liste = new List<ListeKalemi>();
            foreach (DataRow satir in tablo.Rows)
            {
                liste.Add(new ListeKalemi(Convert.ToInt32(satir["DaireID"]), Convert.ToString(satir["Etiket"]) ?? ""));
            }

            return liste;
        }

        public static string BorcDurumu(decimal kalan, decimal tutar)
        {
            if (kalan <= 0)
            {
                return BorcOdendi;
            }

            if (kalan < tutar)
            {
                return BorcKismi;
            }

            return BorcOdenmedi;
        }

        public static string GiderFaturaTuru(string kategori)
        {
            return kategori is "Teknik Servis" or "Bakım" or "Asansör" ? "Teknik Servis" : "Genel Harcama";
        }

        public static int SakinHesapIdBul(string ad, string soyad)
        {
            object? id = Skaler(
                @"SELECT KullaniciID FROM Kullanicilar
                  WHERE RolAdi = @rol AND Durum = @durum
                    AND LOWER(TRIM(Ad)) = LOWER(TRIM(@ad))
                    AND LOWER(TRIM(Soyad)) = LOWER(TRIM(@soyad))
                  ORDER BY KullaniciID DESC LIMIT 1",
                ("@rol", RolSakin),
                ("@durum", DurumAktif),
                ("@ad", ad ?? ""),
                ("@soyad", soyad ?? ""));
            return id is null or DBNull ? 0 : Convert.ToInt32(id);
        }

        public static void SakinHesaplariniEsle()
        {
            DataTable bagimsiz = TabloGetir(
                @"SELECT SakinID, Ad, Soyad, DaireID
                  FROM Sakinler
                  WHERE Aktif = 1 AND (KullaniciID IS NULL OR KullaniciID = 0)");
            foreach (DataRow satir in bagimsiz.Rows)
            {
                int hesapId = SakinHesapIdBul(Convert.ToString(satir["Ad"]) ?? "", Convert.ToString(satir["Soyad"]) ?? "");
                if (hesapId <= 0)
                {
                    continue;
                }

                int daireId = satir["DaireID"] is DBNull ? 0 : Convert.ToInt32(satir["DaireID"]);
                SakinDaireyeBagla(Convert.ToInt32(satir["SakinID"]), daireId, hesapId);
            }
        }

        public static (bool Tamam, string Mesaj) SakinDaireyeBagla(int sakinId, int daireId, int kullaniciId)
        {
            if (sakinId <= 0 || daireId <= 0 || kullaniciId <= 0)
            {
                return (false, "Sakin, daire ve giriş hesabı seçilmelidir.");
            }

            if (Sayi("SELECT COUNT(*) FROM Sakinler WHERE SakinID = @id AND Aktif = 1", ("@id", sakinId)) == 0)
            {
                return (false, "Seçilen sakin bulunamadı veya pasif.");
            }

            if (Sayi("SELECT COUNT(*) FROM Daireler WHERE DaireID = @id", ("@id", daireId)) == 0)
            {
                return (false, "Seçilen daire bulunmuyor.");
            }

            if (Sayi(
                    "SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciID = @id AND RolAdi = @rol",
                    ("@id", kullaniciId),
                    ("@rol", RolSakin)) == 0)
            {
                return (false, "Seçilen giriş hesabı sakin rolünde değil.");
            }

            DataTable mevcut = TabloGetir(
                "SELECT DaireID, KullaniciID FROM Sakinler WHERE SakinID = @id",
                ("@id", sakinId));
            int eskiDaireId = mevcut.Rows[0]["DaireID"] is DBNull ? 0 : Convert.ToInt32(mevcut.Rows[0]["DaireID"]);
            int eskiHesapId = mevcut.Rows[0]["KullaniciID"] is DBNull ? 0 : Convert.ToInt32(mevcut.Rows[0]["KullaniciID"]);

            // Aynı hesap başka aktif sakindeyse önce çöz.
            Calistir(
                "UPDATE Sakinler SET KullaniciID = NULL WHERE KullaniciID = @k AND SakinID <> @id AND Aktif = 1",
                ("@k", kullaniciId),
                ("@id", sakinId));

            Calistir(
                "UPDATE Sakinler SET DaireID = @daire, KullaniciID = @kullanici WHERE SakinID = @id",
                ("@daire", daireId),
                ("@kullanici", kullaniciId),
                ("@id", sakinId));

            if (eskiDaireId > 0 && eskiDaireId != daireId)
            {
                Calistir(
                    "UPDATE Daireler SET KullaniciID = NULL WHERE DaireID = @d AND KullaniciID = @k",
                    ("@d", eskiDaireId),
                    ("@k", eskiHesapId > 0 ? eskiHesapId : kullaniciId));
            }

            Calistir(
                "UPDATE Daireler SET KullaniciID = NULL WHERE KullaniciID = @k AND DaireID <> @d",
                ("@k", kullaniciId),
                ("@d", daireId));
            Calistir(
                "UPDATE Daireler SET KullaniciID = @k WHERE DaireID = @d",
                ("@k", kullaniciId),
                ("@d", daireId));

            object? daireEtiket = Skaler(
                "SELECT CONCAT(IFNULL(Blok, '-'), ' / ', DaireNo) FROM Daireler WHERE DaireID = @id",
                ("@id", daireId));
            object? hesapEtiket = Skaler(
                "SELECT KullaniciAdi FROM Kullanicilar WHERE KullaniciID = @id",
                ("@id", kullaniciId));
            return (true, $"Sakin {daireEtiket} dairesine atandı ve '{hesapEtiket}' hesabına bağlandı. Aidatlar bu hesapta görünür.");
        }

        public static void FaturaTablosunuHazirla()
        {
            using MySqlConnection baglanti = BaglantiAc();
            FaturaTablosunuHazirla(baglanti);
        }

        public static (bool Tamam, string Mesaj) OdemeKaydet(
            int borcId, decimal odeme, DateTime tarih, string yontem, int kullaniciId, bool yalnizcaKendiDairesi)
        {
            FaturaTablosunuHazirla();
            DataTable borc = TabloGetir(
                @"SELECT b.Tutar, b.KalanTutar, b.DaireID, dnm.Donem,
                         CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo) AS Daire
                  FROM AidatBorclari b
                  INNER JOIN Daireler d ON d.DaireID = b.DaireID
                  INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = b.AidatDonemID
                  WHERE b.AidatBorcID = @id",
                ("@id", borcId));
            if (borc.Rows.Count == 0)
            {
                return (false, "Kayıt bulunamadı.");
            }

            DataRow satir = borc.Rows[0];
            decimal toplam = Convert.ToDecimal(satir["Tutar"]);
            decimal kalan = Convert.ToDecimal(satir["KalanTutar"]);
            int daireId = Convert.ToInt32(satir["DaireID"]);
            if (yalnizcaKendiDairesi && Sayi(DaireSahipSql, ("@id", kullaniciId), ("@daire", daireId)) == 0)
            {
                return (false, "Bu aidat size ait değil.");
            }

            if (odeme <= 0 || kalan <= 0)
            {
                return (false, kalan <= 0 ? "Bu borcun kalan tutarı yok." : "Ödeme tutarı geçersiz.");
            }

            if (odeme > kalan)
            {
                return (false, "Ödeme tutarı kalan borçtan büyük.");
            }

            using MySqlConnection baglanti = BaglantiAc();
            using MySqlTransaction tx = baglanti.BeginTransaction();
            long odemeId;
            using (MySqlCommand ekle = new MySqlCommand(
                @"INSERT INTO Odemeler (AidatBorcID, Tutar, OdemeTarihi, OdemeYontemi, KaydedenKullaniciID)
                  VALUES (@borc, @tutar, @tarih, @yontem, @kullanici)", baglanti, tx))
            {
                ekle.Parameters.AddWithValue("@borc", borcId);
                ekle.Parameters.AddWithValue("@tutar", odeme);
                ekle.Parameters.AddWithValue("@tarih", tarih.Date);
                ekle.Parameters.AddWithValue("@yontem", yontem);
                ekle.Parameters.AddWithValue("@kullanici", kullaniciId);
                ekle.ExecuteNonQuery();
                odemeId = ekle.LastInsertedId;
            }

            decimal yeniKalan = kalan - odeme;
            using (MySqlCommand guncelle = new MySqlCommand(
                "UPDATE AidatBorclari SET KalanTutar = @kalan, Durum = @durum WHERE AidatBorcID = @id", baglanti, tx))
            {
                guncelle.Parameters.AddWithValue("@kalan", yeniKalan);
                guncelle.Parameters.AddWithValue("@durum", BorcDurumu(yeniKalan, toplam));
                guncelle.Parameters.AddWithValue("@id", borcId);
                guncelle.ExecuteNonQuery();
            }

            string faturaNo = "AID-" + odemeId.ToString("D6");
            using (MySqlCommand fatura = new MySqlCommand(
                @"INSERT INTO Faturalar
                  (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, DaireID, IlgiliOdemeID, OlusturanKullaniciID)
                  VALUES (@no, 'Aidat', @baslik, @aciklama, @tutar, @tarih, @daire, @odeme, @kullanici)", baglanti, tx))
            {
                fatura.Parameters.AddWithValue("@no", faturaNo);
                fatura.Parameters.AddWithValue("@baslik", "Aidat ödemesi · " + satir["Donem"]);
                fatura.Parameters.AddWithValue("@aciklama", satir["Daire"] + " · " + yontem);
                fatura.Parameters.AddWithValue("@tutar", odeme);
                fatura.Parameters.AddWithValue("@tarih", tarih.Date);
                fatura.Parameters.AddWithValue("@daire", daireId);
                fatura.Parameters.AddWithValue("@odeme", odemeId);
                fatura.Parameters.AddWithValue("@kullanici", kullaniciId);
                fatura.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Ödeme kaydedildi. Fatura no: " + faturaNo + ".");
        }

        public static (bool Tamam, string Mesaj) GiderKaydet(
            int kullaniciId, string? kategori, string aciklama, decimal tutar, DateTime tarih)
        {
            if (string.IsNullOrWhiteSpace(aciklama) || string.IsNullOrWhiteSpace(kategori) || tutar <= 0)
            {
                return (false, "Tutar geçersiz veya zorunlu bilgiler eksik.");
            }

            FaturaTablosunuHazirla();
            string tur = GiderFaturaTuru(kategori);
            string baslik = tur == "Teknik Servis"
                ? "Teknik servis faturası · " + kategori
                : "Apartman harcama faturası · " + kategori;

            using MySqlConnection baglanti = BaglantiAc();
            using MySqlTransaction tx = baglanti.BeginTransaction();
            long giderId;
            using (MySqlCommand ekle = new MySqlCommand(
                @"INSERT INTO Giderler (Kategori, Aciklama, Tutar, Tarih, KaydedenKullaniciID)
                  VALUES (@kat, @aciklama, @tutar, @tarih, @kullanici)", baglanti, tx))
            {
                ekle.Parameters.AddWithValue("@kat", kategori);
                ekle.Parameters.AddWithValue("@aciklama", aciklama.Trim());
                ekle.Parameters.AddWithValue("@tutar", tutar);
                ekle.Parameters.AddWithValue("@tarih", tarih.Date);
                ekle.Parameters.AddWithValue("@kullanici", kullaniciId);
                ekle.ExecuteNonQuery();
                giderId = ekle.LastInsertedId;
            }

            string faturaNo = "GDR-" + giderId.ToString("D6");
            using (MySqlCommand fatura = new MySqlCommand(
                @"INSERT INTO Faturalar
                  (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, IlgiliGiderID, OlusturanKullaniciID)
                  VALUES (@no, @tur, @baslik, @aciklama, @tutar, @tarih, @gider, @kullanici)", baglanti, tx))
            {
                fatura.Parameters.AddWithValue("@no", faturaNo);
                fatura.Parameters.AddWithValue("@tur", tur);
                fatura.Parameters.AddWithValue("@baslik", baslik);
                fatura.Parameters.AddWithValue("@aciklama", aciklama.Trim());
                fatura.Parameters.AddWithValue("@tutar", tutar);
                fatura.Parameters.AddWithValue("@tarih", tarih.Date);
                fatura.Parameters.AddWithValue("@gider", giderId);
                fatura.Parameters.AddWithValue("@kullanici", kullaniciId);
                fatura.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Gider kaydı oluşturuldu. Fatura no: " + faturaNo + ". Sakinler bu faturayı görebilir.");
        }

        public static DataTable FaturaListesi(int? sakinId, string kapsam)
        {
            FaturaTablosunuHazirla();
            string kapsamFiltresi = kapsam switch
            {
                "aidat" => " AND f.Tur = 'Aidat'",
                "harcama" => " AND f.Tur IN ('Teknik Servis', 'Genel Harcama')",
                _ => ""
            };
            string sakinFiltresi = sakinId is null
                ? ""
                : @" AND (f.Tur <> 'Aidat' OR f.DaireID IN (
                        SELECT DaireID FROM Sakinler WHERE KullaniciID = @sakin AND Aktif = 1
                        UNION
                        SELECT DaireID FROM Daireler WHERE KullaniciID = @sakin))";
            string sql =
                @"SELECT f.FaturaNo, f.Tur, f.Baslik, IFNULL(f.Aciklama, '') AS Aciklama, f.Tutar, f.Tarih,
                         IFNULL(CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo), 'Apartman') AS Daire
                  FROM Faturalar f
                  LEFT JOIN Daireler d ON d.DaireID = f.DaireID
                  WHERE 1 = 1" + kapsamFiltresi + sakinFiltresi + @"
                  ORDER BY f.Tarih DESC, f.FaturaID DESC";
            return sakinId is null ? TabloGetir(sql) : TabloGetir(sql, ("@sakin", sakinId));
        }

        private const string DaireSahipSql =
            @"SELECT COUNT(*) FROM (
                  SELECT DaireID FROM Sakinler WHERE KullaniciID = @id AND Aktif = 1
                  UNION
                  SELECT DaireID FROM Daireler WHERE KullaniciID = @id
              ) t WHERE DaireID = @daire";

        private static void FaturaTablosunuHazirla(MySqlConnection baglanti)
        {
            if (!TabloVar(baglanti, "Faturalar"))
            {
                KomutYurut(baglanti, @"
CREATE TABLE IF NOT EXISTS Faturalar (
    FaturaID INT AUTO_INCREMENT PRIMARY KEY,
    FaturaNo VARCHAR(20) NOT NULL,
    Tur VARCHAR(30) NOT NULL,
    Baslik VARCHAR(160) NOT NULL,
    Aciklama VARCHAR(255) NULL,
    Tutar DECIMAL(10,2) NOT NULL,
    Tarih DATE NOT NULL,
    DaireID INT NULL,
    IlgiliOdemeID INT NULL,
    IlgiliGiderID INT NULL,
    OlusturanKullaniciID INT NULL,
    KayitTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UK_Faturalar_No (FaturaNo),
    UNIQUE KEY UK_Faturalar_Odeme (IlgiliOdemeID),
    UNIQUE KEY UK_Faturalar_Gider (IlgiliGiderID),
    KEY IX_Faturalar_Daire (DaireID),
    KEY IX_Faturalar_Kullanici (OlusturanKullaniciID),
    CONSTRAINT FK_Faturalar_Daire FOREIGN KEY (DaireID) REFERENCES Daireler (DaireID)
        ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT FK_Faturalar_Odeme FOREIGN KEY (IlgiliOdemeID) REFERENCES Odemeler (OdemeID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_Faturalar_Gider FOREIGN KEY (IlgiliGiderID) REFERENCES Giderler (GiderID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_Faturalar_Kullanici FOREIGN KEY (OlusturanKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4");
            }

            KomutYurut(baglanti, @"
INSERT INTO Faturalar (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, DaireID, IlgiliOdemeID, OlusturanKullaniciID)
SELECT CONCAT('AID-', LPAD(o.OdemeID, 6, '0')), 'Aidat', CONCAT('Aidat ödemesi · ', dnm.Donem),
       CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo, ' · ', o.OdemeYontemi),
       o.Tutar, o.OdemeTarihi, b.DaireID, o.OdemeID, o.KaydedenKullaniciID
FROM Odemeler o
INNER JOIN AidatBorclari b ON b.AidatBorcID = o.AidatBorcID
INNER JOIN Daireler d ON d.DaireID = b.DaireID
INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = b.AidatDonemID
WHERE NOT EXISTS (SELECT 1 FROM Faturalar f WHERE f.IlgiliOdemeID = o.OdemeID)");
            KomutYurut(baglanti, @"
INSERT INTO Faturalar (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, IlgiliGiderID, OlusturanKullaniciID)
SELECT CONCAT('GDR-', LPAD(g.GiderID, 6, '0')),
       CASE WHEN g.Kategori IN ('Teknik Servis', 'Bakım', 'Asansör') THEN 'Teknik Servis' ELSE 'Genel Harcama' END,
       CASE WHEN g.Kategori IN ('Teknik Servis', 'Bakım', 'Asansör')
            THEN CONCAT('Teknik servis faturası · ', g.Kategori)
            ELSE CONCAT('Apartman harcama faturası · ', g.Kategori) END,
       g.Aciklama, g.Tutar, g.Tarih, g.GiderID, g.KaydedenKullaniciID
FROM Giderler g
WHERE NOT EXISTS (SELECT 1 FROM Faturalar f WHERE f.IlgiliGiderID = g.GiderID)");
        }

        private static bool TabloVar(MySqlConnection baglanti, string tablo)
        {
            using MySqlCommand komut = new MySqlCommand(
                @"SELECT COUNT(*) FROM information_schema.tables
                  WHERE table_schema = DATABASE() AND table_name = @tablo", baglanti);
            komut.Parameters.AddWithValue("@tablo", tablo);
            return Convert.ToInt32(komut.ExecuteScalar()) > 0;
        }

        private static void KomutYurut(MySqlConnection baglanti, string sql)
        {
            using MySqlCommand komut = new MySqlCommand(sql, baglanti);
            komut.ExecuteNonQuery();
        }

        /// <summary>
        /// Giriş ekranı açılırken çağrılır.
        /// Rolleri eksikse ekler, Admin kullanıcısı yoksa oluşturur, varsa şifre/rolünü senkronlar.
        /// Böylece veritabanı sıfırlansa bile Admin hesabı her açılışta hazır olur.
        /// </summary>
        public static void AdminHesabiniHazirla()
        {
            using MySqlConnection baglanti = new MySqlConnection(ConnectionString);
            baglanti.Open();
            DuzSifreleriOzetle(baglanti);

            // Önce rol sözlüğünü doldur; kullanıcı kaydı RolAdi metnine bağlıdır.
            RoluEkle(baglanti, RolAdmin);
            RoluEkle(baglanti, RolYonetici);
            RoluEkle(baglanti, RolMuhasebeci);
            RoluEkle(baglanti, RolTeknisyen);
            RoluEkle(baglanti, RolSakin);

            // Admin kullanıcı adı daha önce kaydedilmiş mi?
            using MySqlCommand kontrol = new MySqlCommand(
                "SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciAdi = @kullaniciAdi", baglanti);
            kontrol.Parameters.AddWithValue("@kullaniciAdi", AdminKullaniciAdi);
            int kayitSayisi = Convert.ToInt32(kontrol.ExecuteScalar());

            if (kayitSayisi == 0)
            {
                // İlk kurulum: sabit Admin hesabını ekle.
                using MySqlCommand ekle = new MySqlCommand(
                    @"INSERT INTO Kullanicilar (Ad, Soyad, KullaniciAdi, Sifre, RolAdi)
                      VALUES (@ad, @soyad, @kullaniciAdi, @sifre, @rolAdi)", baglanti);
                ekle.Parameters.AddWithValue("@ad", "Sistem");
                ekle.Parameters.AddWithValue("@soyad", "Yöneticisi");
                ekle.Parameters.AddWithValue("@kullaniciAdi", AdminKullaniciAdi);
                ekle.Parameters.AddWithValue("@sifre", SifreKoruma.Ozetle(AdminSifre));
                ekle.Parameters.AddWithValue("@rolAdi", RolAdmin);
                ekle.ExecuteNonQuery();
            }
            else
            {
                using MySqlCommand oku = new MySqlCommand(
                    "SELECT Sifre FROM Kullanicilar WHERE KullaniciAdi = @kullaniciAdi LIMIT 1", baglanti);
                oku.Parameters.AddWithValue("@kullaniciAdi", AdminKullaniciAdi);
                string kayit = Convert.ToString(oku.ExecuteScalar()) ?? "";
                if (!SifreKoruma.Dogrula(AdminSifre, kayit))
                {
                    using MySqlCommand guncelle = new MySqlCommand(
                        @"UPDATE Kullanicilar
                          SET Sifre = @sifre, RolAdi = @rolAdi, Ad = @ad, Soyad = @soyad
                          WHERE KullaniciAdi = @kullaniciAdi", baglanti);
                    guncelle.Parameters.AddWithValue("@sifre", SifreKoruma.Ozetle(AdminSifre));
                    guncelle.Parameters.AddWithValue("@rolAdi", RolAdmin);
                    guncelle.Parameters.AddWithValue("@ad", "Sistem");
                    guncelle.Parameters.AddWithValue("@soyad", "Yöneticisi");
                    guncelle.Parameters.AddWithValue("@kullaniciAdi", AdminKullaniciAdi);
                    guncelle.ExecuteNonQuery();
                }
            }

            FaturaTablosunuHazirla(baglanti);
            OrnekHarcamaFaturalari(baglanti);
            try
            {
                SakinHesaplariniEsle();
            }
            catch (MySqlException)
            {
            }
        }

        private static void DuzSifreleriOzetle(MySqlConnection baglanti)
        {
            try
            {
                using MySqlCommand genislet = new MySqlCommand(
                    "ALTER TABLE Kullanicilar MODIFY Sifre VARCHAR(255) NOT NULL", baglanti);
                genislet.ExecuteNonQuery();
            }
            catch (MySqlException)
            {
            }

            using MySqlCommand oku = new MySqlCommand(
                "SELECT KullaniciID, Sifre FROM Kullanicilar", baglanti);
            using MySqlDataReader okuyucu = oku.ExecuteReader();
            List<(int Id, string Duz)> bekleyen = new List<(int, string)>();
            while (okuyucu.Read())
            {
                string kayit = okuyucu.IsDBNull(1) ? "" : okuyucu.GetString(1);
                if (!SifreKoruma.OzetMi(kayit) && kayit.Length > 0)
                {
                    bekleyen.Add((okuyucu.GetInt32(0), kayit));
                }
            }

            okuyucu.Close();
            foreach ((int id, string duz) in bekleyen)
            {
                using MySqlCommand yaz = new MySqlCommand(
                    "UPDATE Kullanicilar SET Sifre = @sifre WHERE KullaniciID = @id", baglanti);
                yaz.Parameters.AddWithValue("@sifre", SifreKoruma.Ozetle(duz));
                yaz.Parameters.AddWithValue("@id", id);
                yaz.ExecuteNonQuery();
            }
        }

        private static void OrnekHarcamaFaturalari(MySqlConnection baglanti)
        {
            if (TabloVar(baglanti, "Giderler") && SayiBag(baglanti, "SELECT COUNT(*) FROM Giderler") == 0)
            {
                KomutYurut(baglanti, @"
INSERT INTO Giderler (Kategori, Aciklama, Tutar, Tarih, KaydedenKullaniciID)
VALUES
('Teknik Servis', 'Asansör periyodik bakım ve parça değişimi', 8500.00, CURDATE(), NULL),
('Elektrik', 'Ortak alan elektrik faturası', 3200.00, CURDATE(), NULL),
('Temizlik', 'Aylık apartman genel temizlik hizmeti', 4500.00, CURDATE(), NULL)");
            }

            FaturaTablosunuHazirla(baglanti);
        }

        private static int SayiBag(MySqlConnection baglanti, string sql)
        {
            using MySqlCommand komut = new MySqlCommand(sql, baglanti);
            return Convert.ToInt32(komut.ExecuteScalar() ?? 0);
        }

        /// <summary>
        /// Roller tablosuna aynı adı iki kez yazmamak için önce COUNT bakılır.
        /// Tablo yoksa hata yutulur; kullanıcı kaydı yine de RolAdi sütunuyla çalışır.
        /// </summary>
        private static void RoluEkle(MySqlConnection baglanti, string rolAdi)
        {
            try
            {
                using MySqlCommand kontrol = new MySqlCommand(
                    "SELECT COUNT(*) FROM Roller WHERE RolAdi = @rolAdi", baglanti);
                kontrol.Parameters.AddWithValue("@rolAdi", rolAdi);
                int sayi = Convert.ToInt32(kontrol.ExecuteScalar());
                if (sayi > 0)
                {
                    return;
                }

                using MySqlCommand ekle = new MySqlCommand(
                    "INSERT INTO Roller (RolAdi) VALUES (@rolAdi)", baglanti);
                ekle.Parameters.AddWithValue("@rolAdi", rolAdi);
                ekle.ExecuteNonQuery();
            }
            catch (MySqlException)
            {
                // Roller tablosu yoksa kullanıcı kaydı yine de RolAdi ile devam eder.
            }
        }
    }

    /// <summary>
    /// ComboBox / CheckedListBox satırı: ekranda metin, veritabanında Id.
    /// </summary>
    internal sealed class ListeKalemi
    {
        public int Id { get; }
        public string Metin { get; }

        public ListeKalemi(int id, string metin)
        {
            Id = id;
            Metin = metin;
        }

        public override string ToString() => Metin;
    }
}

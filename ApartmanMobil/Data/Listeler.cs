namespace ApartmanMobil;

public sealed class PanelVerisi
{
    public string Blok { get; init; } = "—";
    public string Daire { get; init; } = "—";
    public string Sakin { get; init; } = "—";
    public string Ariza { get; init; } = "—";
    public List<Satir> Duyurular { get; init; } = new List<Satir>();
}

public static class Listeler
{
    public static PanelVerisi Panel()
    {
        return new PanelVerisi
        {
            Blok = Veritabani.Sayi("SELECT COUNT(*) FROM Bloklar").ToString(),
            Daire = Veritabani.Sayi("SELECT COUNT(*) FROM Daireler").ToString(),
            Sakin = Veritabani.Sayi("SELECT COUNT(*) FROM Sakinler WHERE Aktif = 1").ToString(),
            Ariza = Veritabani.Sayi(
                "SELECT COUNT(*) FROM ArizaBildirimleri WHERE Durum <> @d",
                ("@d", Veritabani.ArizaTamamlandi)).ToString(),
            Duyurular = Veritabani.Satirlar(
                @"SELECT Baslik AS Gorev, DATE_FORMAT(YayimTarihi, '%d.%m.%Y') AS Tarih
                  FROM Duyurular
                  ORDER BY YayimTarihi DESC
                  LIMIT 8")
        };
    }

    public static List<Satir> Yoneticiler()
    {
        return Veritabani.Satirlar(
            @"SELECT KullaniciID, Ad, Soyad, KullaniciAdi, RolAdi
              FROM Kullanicilar
              WHERE RolAdi = @rol
              ORDER BY KullaniciID DESC",
            ("@rol", Veritabani.RolYonetici));
    }

    public static List<Satir> Personeller()
    {
        return Veritabani.Satirlar(
            @"SELECT KullaniciID, Ad, Soyad, KullaniciAdi, RolAdi
              FROM Kullanicilar
              WHERE RolAdi IN (@teknisyen, @guvenlik)
              ORDER BY RolAdi, KullaniciID DESC",
            ("@teknisyen", Veritabani.RolTeknisyen),
            ("@guvenlik", Veritabani.RolGuvenlik));
    }

    public static List<Satir> Bloklar()
    {
        return Veritabani.Satirlar(
            "SELECT BlokID, BlokAdi, KatSayisi, Aciklama FROM Bloklar ORDER BY BlokID DESC");
    }

    public static List<Satir> Daireler()
    {
        return Veritabani.Satirlar(
            @"SELECT d.DaireID, bl.BlokAdi AS Blok, d.DaireNo, d.Kat
              FROM Daireler d
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              ORDER BY bl.BlokAdi, d.DaireNo");
    }

    public static List<string> BlokAdlari()
    {
        return Veritabani.Satirlar("SELECT BlokAdi FROM Bloklar ORDER BY BlokAdi")
            .Select(s => s.Metin("BlokAdi"))
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
    }

    public static List<Satir> Sakinler()
    {
        return Veritabani.Satirlar(
            @"SELECT s.SakinID, s.Ad, s.Soyad, s.Telefon,
                     COALESCE(NULLIF(s.AcilIletisim, ''), s.Telefon, '') AS AcilIletisim,
                     " + Veritabani.DaireEtiketSql + @" AS Daire,
                     IFNULL(k.KullaniciAdi, '') AS KullaniciAdi,
                     CASE WHEN s.Aktif = 1 THEN 'Aktif' ELSE 'Pasif' END AS Durum
              FROM Sakinler s
              INNER JOIN Daireler d ON d.DaireID = s.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              LEFT JOIN Kullanicilar k ON k.KullaniciID = s.KullaniciID
              ORDER BY s.SakinID DESC");
    }

    public static List<ListeKalemi> SakinHesaplari()
    {
        List<ListeKalemi> liste = new List<ListeKalemi> { new ListeKalemi(0, "(Bağlama)") };
        liste.AddRange(Veritabani.Satirlar(
            @"SELECT KullaniciID, CONCAT(Ad, ' ', Soyad, ' (', KullaniciAdi, ')') AS Etiket
              FROM Kullanicilar
              WHERE RolAdi = @rol
              ORDER BY Ad, Soyad",
            ("@rol", Veritabani.RolSakin))
            .Select(s => new ListeKalemi(s.Tam("KullaniciID"), s.Metin("Etiket"))));
        return liste;
    }

    public static List<Satir> AidatBorclari()
    {
        return Veritabani.Satirlar(
            @"SELECT borc.AidatBorcID, dnm.Donem, " + Veritabani.DaireEtiketSql + @" AS Daire,
                     borc.Tutar, borc.KalanTutar, borc.Durum, dnm.SonOdemeTarihi
              FROM AidatBorclari borc
              INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = borc.AidatDonemID
              INNER JOIN Daireler d ON d.DaireID = borc.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              ORDER BY dnm.Donem DESC, bl.BlokAdi, d.DaireNo");
    }

    public static List<Satir> AcikBorclar(int sakinId = 0)
    {
        string sql = @"SELECT borc.AidatBorcID, " + Veritabani.DaireEtiketSql + @" AS Daire, dnm.Donem,
                     borc.Tutar, borc.KalanTutar, borc.Durum
              FROM AidatBorclari borc
              INNER JOIN Daireler d ON d.DaireID = borc.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = borc.AidatDonemID";
        if (sakinId > 0)
        {
            sql += " WHERE d.DaireID IN (SELECT DaireID FROM Sakinler WHERE KullaniciID = @id AND Aktif = 1)";
            sql += " ORDER BY borc.KalanTutar DESC, dnm.Donem DESC";
            return Veritabani.Satirlar(sql, ("@id", sakinId));
        }

        sql += " ORDER BY borc.KalanTutar DESC, dnm.Donem DESC";
        return Veritabani.Satirlar(sql);
    }

    public static List<Satir> Odemeler(int sakinId = 0)
    {
        string sql = @"SELECT o.OdemeID, " + Veritabani.DaireEtiketSql + @" AS Daire, dnm.Donem,
                     o.Tutar, o.OdemeTarihi, o.OdemeYontemi
              FROM Odemeler o
              INNER JOIN AidatBorclari borc ON borc.AidatBorcID = o.AidatBorcID
              INNER JOIN Daireler d ON d.DaireID = borc.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = borc.AidatDonemID";
        if (sakinId > 0)
        {
            sql += " WHERE d.DaireID IN (SELECT DaireID FROM Sakinler WHERE KullaniciID = @id AND Aktif = 1)";
            sql += " ORDER BY o.OdemeID DESC";
            return Veritabani.Satirlar(sql, ("@id", sakinId));
        }

        sql += " ORDER BY o.OdemeID DESC";
        return Veritabani.Satirlar(sql);
    }

    public static List<Satir> Giderler()
    {
        return Veritabani.Satirlar(
            @"SELECT GiderID, Kategori, Aciklama, Tutar, Tarih
              FROM Giderler
              ORDER BY GiderID DESC");
    }

    public static List<Satir> Duyurular(bool yonetici)
    {
        return Veritabani.Satirlar(
            @"SELECT d.DuyuruID, d.Baslik, d.Icerik,
                     CONCAT(IFNULL(k.Ad, ''), ' ', IFNULL(k.Soyad, '')) AS Yazan,
                     d.YayimTarihi,
                     (SELECT COUNT(*) FROM DuyuruYorumlari y WHERE y.DuyuruID = d.DuyuruID) AS YorumSayisi
              FROM Duyurular d
              LEFT JOIN Kullanicilar k ON k.KullaniciID = d.OlusturanKullaniciID
              WHERE d.YayimTarihi <= NOW() OR @yonetici = 1
              ORDER BY d.YayimTarihi DESC",
            ("@yonetici", yonetici ? 1 : 0));
    }

    public static List<Satir> Yorumlar(int duyuruId)
    {
        return Veritabani.Satirlar(
            @"SELECT CONCAT(k.Ad, ' ', k.Soyad) AS Yazan, k.RolAdi AS Rol, y.Yorum, y.Tarih
              FROM DuyuruYorumlari y
              INNER JOIN Kullanicilar k ON k.KullaniciID = y.KullaniciID
              WHERE y.DuyuruID = @id
              ORDER BY y.Tarih",
            ("@id", duyuruId));
    }

    public static List<Satir> Arizalar()
    {
        return Veritabani.Satirlar(
            @"SELECT a.ArizaID, " + Veritabani.DaireEtiketSql + @" AS Daire,
                     CONCAT(k.Ad, ' ', k.Soyad) AS Bildiren, a.Alan, a.Kategori, a.Aciklama,
                     a.Oncelik, a.Durum, a.CozumNotu, a.OlusturmaTarihi
              FROM ArizaBildirimleri a
              INNER JOIN Daireler d ON d.DaireID = a.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              INNER JOIN Kullanicilar k ON k.KullaniciID = a.BildirenKullaniciID
              ORDER BY a.ArizaID DESC");
    }

    public static List<Satir> Aidatlarim(int kullaniciId)
    {
        return Veritabani.Satirlar(
            @"SELECT " + Veritabani.DaireEtiketSql + @" AS Daire, dnm.Donem,
                     borc.Tutar, borc.KalanTutar, borc.Durum, dnm.SonOdemeTarihi
              FROM AidatBorclari borc
              INNER JOIN Daireler d ON d.DaireID = borc.DaireID
              INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
              INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = borc.AidatDonemID
              WHERE d.DaireID IN (
                  SELECT DaireID FROM Sakinler WHERE KullaniciID = @id AND Aktif = 1
              )
              ORDER BY dnm.Donem DESC",
            ("@id", kullaniciId));
    }
}

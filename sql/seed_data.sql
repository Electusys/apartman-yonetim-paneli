-- =============================================================================
-- Gerçekçi Türk test verisi. Önce schema_refactor.sql çalıştırın.
-- Tüm giriş şifreleri 123456789 (PBKDF2, uygulama biçimiyle aynı).
-- Admin hesabı korunur; muhasebeci rolü yok.
-- =============================================================================

USE ApartmanYonetimDB;

SET SQL_SAFE_UPDATES = 0;
SET FOREIGN_KEY_CHECKS = 0;
SET NAMES utf8mb4 COLLATE utf8mb4_turkish_ci;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Sakinler' AND column_name = 'AcilIletisim'),
    'SELECT 1',
    'ALTER TABLE Sakinler ADD COLUMN AcilIletisim VARCHAR(20) NULL AFTER Telefon'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

TRUNCATE TABLE DuyuruYorumlari;
TRUNCATE TABLE DaireBildirimleri;
TRUNCATE TABLE Kargolar;
TRUNCATE TABLE GeciciParkIzinleri;
TRUNCATE TABLE KayitliAraclar;
TRUNCATE TABLE ZiyaretKayitlari;
TRUNCATE TABLE OlayKayitlari;
TRUNCATE TABLE AcilDurumKayitlari;
TRUNCATE TABLE YonetimBiletleri;
TRUNCATE TABLE GuvenlikIslemKayitlari;
TRUNCATE TABLE ArizaBildirimleri;
TRUNCATE TABLE Odemeler;
TRUNCATE TABLE AidatBorclari;
TRUNCATE TABLE AidatDonemleri;
TRUNCATE TABLE Giderler;
TRUNCATE TABLE Duyurular;
TRUNCATE TABLE Sakinler;
TRUNCATE TABLE Daireler;
TRUNCATE TABLE Bloklar;
DELETE FROM Kullanicilar WHERE KullaniciAdi <> 'admin';
DELETE FROM Roller WHERE RolAdi NOT IN ('Admin','Apartman Yöneticisi','Teknisyen','Güvenlik','Apartman Sakini');
SET FOREIGN_KEY_CHECKS = 1;

INSERT IGNORE INTO Roller (RolAdi) VALUES
('Admin'),
('Apartman Yöneticisi'),
('Teknisyen'),
('Güvenlik'),
('Apartman Sakini');

-- Aynı tuz/özet: uygulamadaki PBKDF2 (100000, SHA256, 16+32 bayt).
SET @sifre := 'pbkdf2$100000$FLsPxjRXQdvnKudKtelZkA==$htirro3abzSb32wfz538Zasz3qT5nRPubIvTIh2lceA=';

INSERT INTO Kullanicilar (Ad, Soyad, Telefon, KullaniciAdi, Sifre, RolAdi, Durum)
SELECT 'Sistem', 'Yöneticisi', '0532 000 00 00', 'admin', @sifre, 'Admin', 'Aktif'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM Kullanicilar WHERE KullaniciAdi = 'admin');

UPDATE Kullanicilar
SET Sifre = @sifre,
    Durum = 'Aktif',
    Telefon = IF(Telefon IS NULL OR TRIM(Telefon) = '', '0532 000 00 00', Telefon)
WHERE KullaniciAdi = 'admin';

INSERT INTO Kullanicilar (Ad, Soyad, Telefon, KullaniciAdi, Sifre, RolAdi, Durum) VALUES
('Mehmet', 'Kaya', '0532 111 22 01', 'mehmet.kaya', @sifre, 'Apartman Yöneticisi', 'Aktif'),
('Elif', 'Aydın', '0532 111 22 02', 'elif.aydin', @sifre, 'Apartman Yöneticisi', 'Aktif'),
('Hasan', 'Çetinkaya', '0532 333 44 01', 'hasan.cetinkaya', @sifre, 'Güvenlik', 'Aktif'),
('Zeynep', 'Kılıç', '0532 333 44 02', 'zeynep.kilic', @sifre, 'Güvenlik', 'Aktif'),
('Burak', 'Şahin', '0532 444 55 01', 'burak.sahin', @sifre, 'Teknisyen', 'Aktif'),
('Selin', 'Arslan', '0532 444 55 02', 'selin.arslan', @sifre, 'Teknisyen', 'Aktif'),
('Ahmet', 'Yılmaz', '0532 555 10 01', 'ahmet.yilmaz', @sifre, 'Apartman Sakini', 'Aktif'),
('Ayşe', 'Demir', '0532 555 10 02', 'ayse.demir', @sifre, 'Apartman Sakini', 'Aktif'),
('Fatma', 'Çelik', '0532 555 10 03', 'fatma.celik', @sifre, 'Apartman Sakini', 'Aktif'),
('Mustafa', 'Öztürk', '0532 555 10 04', 'mustafa.ozturk', @sifre, 'Apartman Sakini', 'Aktif'),
('Emine', 'Yıldız', '0532 555 10 05', 'emine.yildiz', @sifre, 'Apartman Sakini', 'Aktif'),
('Ali', 'Koç', '0532 555 10 06', 'ali.koc', @sifre, 'Apartman Sakini', 'Aktif'),
('Merve', 'Acar', '0532 555 10 07', 'merve.acar', @sifre, 'Apartman Sakini', 'Aktif'),
('Can', 'Polat', '0532 555 10 08', 'can.polat', @sifre, 'Apartman Sakini', 'Aktif');

SET @admin     := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'admin');
SET @yon1      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'mehmet.kaya');
SET @yon2      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'elif.aydin');
SET @guv1      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'hasan.cetinkaya');
SET @guv2      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'zeynep.kilic');
SET @tek1      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'burak.sahin');
SET @tek2      := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'selin.arslan');
SET @s1        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'ahmet.yilmaz');
SET @s2        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'ayse.demir');
SET @s3        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'fatma.celik');
SET @s4        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'mustafa.ozturk');
SET @s5        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'emine.yildiz');
SET @s6        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'ali.koc');
SET @s7        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'merve.acar');
SET @s8        := (SELECT KullaniciID FROM Kullanicilar WHERE KullaniciAdi = 'can.polat');

INSERT INTO Bloklar (BlokAdi, KatSayisi, Aciklama) VALUES
('A', 4, 'Ön bahçe tarafı'),
('B', 5, 'Otopark tarafı');

SET @blokA := (SELECT BlokID FROM Bloklar WHERE BlokAdi = 'A');
SET @blokB := (SELECT BlokID FROM Bloklar WHERE BlokAdi = 'B');

INSERT INTO Daireler (BlokID, DaireNo, Kat) VALUES
(@blokA, '1', 1),
(@blokA, '2', 1),
(@blokA, '5', 2),
(@blokA, '8', 3),
(@blokB, '3', 1),
(@blokB, '4', 2),
(@blokB, '7', 3),
(@blokB, '12', 4);

SET @dA1  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokA AND DaireNo = '1');
SET @dA2  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokA AND DaireNo = '2');
SET @dA5  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokA AND DaireNo = '5');
SET @dA8  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokA AND DaireNo = '8');
SET @dB3  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokB AND DaireNo = '3');
SET @dB4  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokB AND DaireNo = '4');
SET @dB7  := (SELECT DaireID FROM Daireler WHERE BlokID = @blokB AND DaireNo = '7');
SET @dB12 := (SELECT DaireID FROM Daireler WHERE BlokID = @blokB AND DaireNo = '12');

INSERT INTO Sakinler (DaireID, KullaniciID, Ad, Soyad, Telefon, AcilIletisim, Aktif) VALUES
(@dA1,  @s1, 'Ahmet',   'Yılmaz',  '0532 555 10 01', '0532 700 10 01', 1),
(@dA2,  @s2, 'Ayşe',    'Demir',   '0532 555 10 02', '0532 700 10 02', 1),
(@dA5,  @s3, 'Fatma',   'Çelik',   '0532 555 10 03', '0532 700 10 03', 1),
(@dA8,  @s4, 'Mustafa', 'Öztürk',  '0532 555 10 04', '0532 700 10 04', 1),
(@dB3,  @s5, 'Emine',   'Yıldız',  '0532 555 10 05', '0532 700 10 05', 1),
(@dB4,  @s6, 'Ali',     'Koç',     '0532 555 10 06', '0532 700 10 06', 1),
(@dB7,  @s7, 'Merve',   'Acar',    '0532 555 10 07', '0532 700 10 07', 1),
(@dB12, @s8, 'Can',     'Polat',   '0532 555 10 08', '0532 700 10 08', 1);

INSERT INTO AidatDonemleri (Donem, Tutar, SonOdemeTarihi, OlusturanKullaniciID) VALUES
('2026-10', 850.00, '2026-10-15', @yon1),
('2026-11', 850.00, '2026-11-15', @yon1);

SET @donem10 := (SELECT AidatDonemID FROM AidatDonemleri WHERE Donem = '2026-10');
SET @donem11 := (SELECT AidatDonemID FROM AidatDonemleri WHERE Donem = '2026-11');

INSERT INTO AidatBorclari (AidatDonemID, DaireID, Tutar, KalanTutar, Durum)
SELECT @donem10, DaireID, 850.00, 0.00, 'Odendi' FROM Daireler;
INSERT INTO AidatBorclari (AidatDonemID, DaireID, Tutar, KalanTutar, Durum)
SELECT @donem11, DaireID, 850.00,
       CASE DaireNo WHEN '1' THEN 850.00 WHEN '3' THEN 400.00 ELSE 0.00 END,
       CASE DaireNo WHEN '1' THEN 'Odenmedi' WHEN '3' THEN 'KismiOdendi' ELSE 'Odendi' END
FROM Daireler;

INSERT INTO Odemeler (AidatBorcID, Tutar, OdemeTarihi, OdemeYontemi, KaydedenKullaniciID)
SELECT borc.AidatBorcID, 850.00, '2026-10-08', 'Havale', @yon1
FROM AidatBorclari borc WHERE borc.AidatDonemID = @donem10;

INSERT INTO Odemeler (AidatBorcID, Tutar, OdemeTarihi, OdemeYontemi, KaydedenKullaniciID)
SELECT borc.AidatBorcID, 850.00, '2026-11-07', 'EFT', @yon2
FROM AidatBorclari borc
INNER JOIN Daireler d ON d.DaireID = borc.DaireID
WHERE borc.AidatDonemID = @donem11 AND d.DaireNo NOT IN ('1', '3');

INSERT INTO Odemeler (AidatBorcID, Tutar, OdemeTarihi, OdemeYontemi, KaydedenKullaniciID)
SELECT borc.AidatBorcID, 450.00, '2026-11-12', 'Kredi Kartı', @s5
FROM AidatBorclari borc WHERE borc.DaireID = @dB3 AND borc.AidatDonemID = @donem11;

INSERT INTO Giderler (Kategori, Aciklama, Tutar, Tarih, KaydedenKullaniciID) VALUES
('Elektrik', 'Ortak alan elektrik faturası Kasım', 4120.50, '2026-11-05', @yon1),
('Temizlik', 'Merdiven ve asansör temizliği', 2800.00, '2026-11-10', @yon2),
('Asansor', 'A blok asansör bakım sözleşmesi', 6500.00, '2026-11-18', @yon1);

INSERT INTO Duyurular (Baslik, Icerik, YayimTarihi, OlusturanKullaniciID) VALUES
('Asansör bakımı', 'A blok asansörü 12 Aralık 10:00-12:00 bakımda olacaktır.', NOW(), @yon1),
('Su kesintisi', 'Yarın 09:00-11:00 arası şebeke çalışması nedeniyle su kesilecektir.', NOW(), @yon2);

SET @duyuru1 := (SELECT DuyuruID FROM Duyurular WHERE Baslik = 'Asansör bakımı' ORDER BY DuyuruID DESC LIMIT 1);
INSERT INTO DuyuruYorumlari (DuyuruID, KullaniciID, Yorum) VALUES
(@duyuru1, @s1, 'Bilgi için teşekkürler, o saatte evde olmayacağım.'),
(@duyuru1, @s2, 'Asansör bakımı bittikten sonra bir duyuru daha paylaşır mısınız?');

INSERT INTO ArizaBildirimleri
    (BildirenKullaniciID, DaireID, Alan, Kategori, Aciklama, Oncelik, Durum, CozumNotu, OlusturmaTarihi, GuncellemeTarihi, GuncelleyenKullaniciID)
VALUES
(@s1, @dA1, 'Daire içi', 'Tesisat', 'Mutfak lavabosu tıkanık.', 'Yüksek', 'Beklemede', NULL, DATE_SUB(NOW(), INTERVAL 2 DAY), NULL, NULL),
(@s2, @dA2, 'Daire içi', 'Elektrik', 'Salondaki prize ara sıra elektrik gelmiyor.', 'Normal', 'İşlem Yapılıyor', 'Sigorta kutusu kontrol edildi.', DATE_SUB(NOW(), INTERVAL 5 DAY), DATE_SUB(NOW(), INTERVAL 1 DAY), @tek1),
(@s5, @dB3, 'Asansör', 'Asansör', 'B blok asansörü 2. katta duruyor.', 'Yüksek', 'İşlem Yapılıyor', 'Servis randevusu alındı.', DATE_SUB(NOW(), INTERVAL 3 DAY), NOW(), @yon1),
(@s8, @dB12, 'Otopark', 'Elektrik', 'Otopark giriş sensörü çalışmıyor.', 'Yüksek', 'Beklemede', NULL, NOW(), NULL, NULL),
(@s3, @dA5, 'Merdiven', 'Diğer', 'A blok merdiven aydınlatması yanmıyor.', 'Düşük', 'Tamamlandı', 'Ampul değiştirildi.', DATE_SUB(NOW(), INTERVAL 8 DAY), DATE_SUB(NOW(), INTERVAL 6 DAY), @tek2);

INSERT INTO KayitliAraclar (DaireID, Plaka, KaydedenKullaniciID) VALUES
(@dA1, '34AYS001', @yon1),
(@dA2, '34AYS002', @yon1),
(@dB3, '34AYS005', @yon2),
(@dB12, '34AYS008', @yon2);

INSERT INTO ZiyaretKayitlari (Tur, AdSoyad, DaireID, GirisZamani, CikisZamani, Plaka, KaydedenKullaniciID) VALUES
('Misafir', 'Cem Yilmaz', @dA1, DATE_SUB(NOW(), INTERVAL 3 HOUR), NULL, '34MST123', @guv1),
('Kurye', 'Trendyol Kurye', @dA2, DATE_SUB(NOW(), INTERVAL 1 HOUR), DATE_SUB(NOW(), INTERVAL 40 MINUTE), NULL, @guv2),
('Arac', 'Misafir Araç', @dB3, DATE_SUB(NOW(), INTERVAL 5 HOUR), NULL, '06ANK456', @guv1);

INSERT INTO Kargolar (DaireID, KargoBilgisi, TeslimAlmaZamani, KaydedenKullaniciID) VALUES
(@dA1, 'Yurtiçi kargo, kutu', DATE_SUB(NOW(), INTERVAL 4 HOUR), @guv1),
(@dB4, 'Getir kurye, poşet', DATE_SUB(NOW(), INTERVAL 90 MINUTE), @guv2);

INSERT INTO DaireBildirimleri (DaireID, Baslik, Icerik, KargoID, OlusturanKullaniciID)
SELECT DaireID, 'Kargo teslim alındı', CONCAT('Güvenlik bir kargo teslim aldı: ', KargoBilgisi), KargoID, KaydedenKullaniciID
FROM Kargolar;

INSERT INTO GeciciParkIzinleri (Plaka, DaireID, ZiyaretciAdSoyad, BaslangicZamani, BitisZamani, KaydedenKullaniciID) VALUES
('06ANK456', @dB3, 'Misafir Araç', DATE_SUB(NOW(), INTERVAL 5 HOUR), DATE_ADD(NOW(), INTERVAL 3 HOUR), @guv1);

INSERT INTO OlayKayitlari (Tur, Aciklama, OlusturanKullaniciID) VALUES
('Vardiya Teslimi', 'Akşam vardiyası Hasan Cetinkaya tarafından Zeynep Kilic''e teslim edildi.', @guv1),
('Kural Ihlali', 'Otopark girişinde plakasız araç bekletildi, uyarı yapıldı.', @guv2);

INSERT INTO AcilDurumKayitlari (Tur, NotMetni, OlusturanKullaniciID) VALUES
('Polis', 'Gürültü şikayeti kağıt kaydı. Arama yapılmadı.', @guv1);

INSERT INTO YonetimBiletleri (Konu, Aciklama, SakinAdSoyad, DaireID, OlusturanKullaniciID) VALUES
('Kapı kilidi', 'A1 dairesi kapı kilidinin sıkıştığını iletti.', 'Ahmet Yilmaz', @dA1, @guv1),
('Otopark ışığı', 'B blok otopark lambası yanmıyor.', 'Can Polat', @dB12, @guv2);

INSERT INTO GuvenlikIslemKayitlari (KullaniciID, IslemTuru, Aciklama) VALUES
(@guv1, 'Oturum açıldı', 'Güvenlik oturumu açıldı.'),
(@guv1, 'Ziyaret girişi', 'Cem Yilmaz için misafir kaydı açıldı.'),
(@guv2, 'Kargo bildirimi', 'Getir kurye teslim alındı.');

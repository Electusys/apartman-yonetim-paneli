-- =============================================================================
-- Mevcut ApartmanYonetimDB şemasını formlarla hizalar.
-- TC kimlik yok. Daire BlokID ile bağlanır. Sakinlerde acil iletişim vardır.
-- ArizaTalepleri kaldırılır; tek arıza tablosu ArizaBildirimleri kalır.
-- Muhasebeci rolü silinir. Finans yalnızca Admin ve Apartman Yöneticisi'ndedir.
-- =============================================================================

USE ApartmanYonetimDB;

SET SQL_SAFE_UPDATES = 0;
SET FOREIGN_KEY_CHECKS = 0;

CREATE TABLE IF NOT EXISTS Roller (
    RolID   INT AUTO_INCREMENT PRIMARY KEY,
    RolAdi  VARCHAR(50) NOT NULL,
    UNIQUE KEY UK_Roller_RolAdi (RolAdi)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Kullanicilar (
    KullaniciID   INT AUTO_INCREMENT PRIMARY KEY,
    Ad            VARCHAR(50)  NOT NULL,
    Soyad         VARCHAR(50)  NOT NULL,
    Telefon       VARCHAR(20)  NULL,
    KullaniciAdi  VARCHAR(50)  NOT NULL,
    Sifre         VARCHAR(255) NOT NULL,
    RolAdi        VARCHAR(50)  NOT NULL,
    Durum         VARCHAR(20)  NOT NULL DEFAULT 'Aktif',
    KayitTarihi   DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UK_Kullanicilar_KullaniciAdi (KullaniciAdi),
    UNIQUE KEY UK_Kullanicilar_Telefon (Telefon)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Bloklar (
    BlokID          INT AUTO_INCREMENT PRIMARY KEY,
    BlokAdi         VARCHAR(50)  NOT NULL,
    KatSayisi       INT          NULL,
    Aciklama        VARCHAR(255) NULL,
    OlusturmaTarihi DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UK_Bloklar_BlokAdi (BlokAdi)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Daireler (
    DaireID         INT AUTO_INCREMENT PRIMARY KEY,
    BlokID          INT          NOT NULL,
    DaireNo         VARCHAR(20)  NOT NULL,
    Kat             INT          NULL,
    OlusturmaTarihi DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Daireler_Blok
        FOREIGN KEY (BlokID) REFERENCES Bloklar (BlokID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    UNIQUE KEY UK_Daireler_Blok_DaireNo (BlokID, DaireNo)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Sakinler (
    SakinID         INT AUTO_INCREMENT PRIMARY KEY,
    DaireID         INT          NOT NULL,
    KullaniciID     INT          NULL,
    Ad              VARCHAR(50)  NOT NULL,
    Soyad           VARCHAR(50)  NOT NULL,
    Telefon         VARCHAR(20)  NULL,
    AcilIletisim    VARCHAR(20)  NULL,
    Aktif           TINYINT(1)   NOT NULL DEFAULT 1,
    KayitTarihi     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Sakinler_Daire
        FOREIGN KEY (DaireID) REFERENCES Daireler (DaireID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_Sakinler_Kullanici
        FOREIGN KEY (KullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

-- Eski metin Blok / KullaniciID sütunlarından BlokID'ye geçiş.
INSERT IGNORE INTO Bloklar (BlokAdi)
SELECT DISTINCT TRIM(Blok)
FROM Daireler
WHERE EXISTS (
    SELECT 1 FROM information_schema.columns
    WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'Blok'
)
  AND Blok IS NOT NULL AND TRIM(Blok) <> '';

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'Blok')
    AND NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'BlokID'),
    'ALTER TABLE Daireler ADD COLUMN BlokID INT NULL AFTER DaireID',
    'SELECT 1'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'Blok'),
    'UPDATE Daireler d INNER JOIN Bloklar b ON b.BlokAdi = d.Blok SET d.BlokID = b.BlokID WHERE d.DaireID > 0 AND d.BlokID IS NULL',
    'SELECT 1'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT GROUP_CONCAT(CONCAT('ALTER TABLE `', kcu.table_name, '` DROP FOREIGN KEY `', kcu.constraint_name, '`') SEPARATOR '; ')
INTO @sql
FROM information_schema.key_column_usage kcu
WHERE kcu.table_schema = DATABASE()
  AND kcu.table_name = 'Daireler'
  AND kcu.column_name = 'KullaniciID'
  AND kcu.referenced_table_name IS NOT NULL;
SET @sql := IFNULL(@sql, 'SELECT 1');
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'KullaniciID'),
    'ALTER TABLE Daireler DROP COLUMN KullaniciID',
    'SELECT 1'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Daireler' AND column_name = 'Blok'),
    'ALTER TABLE Daireler DROP COLUMN Blok',
    'SELECT 1'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Sakinler' AND column_name = 'AcilIletisim'),
    'SELECT 1',
    'ALTER TABLE Sakinler ADD COLUMN AcilIletisim VARCHAR(20) NULL AFTER Telefon'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT GROUP_CONCAT(CONCAT('DROP VIEW IF EXISTS `', table_name, '`') SEPARATOR '; ')
INTO @sql
FROM information_schema.views
WHERE table_schema = DATABASE() AND table_name IN ('ArizaTalepleri', 'vw_ArizaTalepleri');
SET @sql := IFNULL(@sql, 'SELECT 1');
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

DROP TABLE IF EXISTS ArizaTalepleri;

CREATE OR REPLACE VIEW ArizaTalepleri AS
SELECT * FROM ArizaBildirimleri;

ALTER TABLE Kullanicilar MODIFY Sifre VARCHAR(255) NOT NULL;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Kullanicilar' AND column_name = 'Telefon'),
    'SELECT 1',
    'ALTER TABLE Kullanicilar ADD COLUMN Telefon VARCHAR(20) NULL AFTER Soyad'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

UPDATE Kullanicilar SET Telefon = NULL WHERE Telefon IS NOT NULL AND TRIM(Telefon) = '';

UPDATE Kullanicilar k
INNER JOIN Sakinler sk ON sk.KullaniciID = k.KullaniciID AND sk.Aktif = 1
SET k.Telefon = sk.Telefon
WHERE (k.Telefon IS NULL OR TRIM(k.Telefon) = '')
  AND sk.Telefon IS NOT NULL AND TRIM(sk.Telefon) <> '';

UPDATE Kullanicilar
SET Telefon = CONCAT(
        '05', LPAD(32 + MOD(KullaniciID, 60), 2, '0'), ' ',
        LPAD(MOD(KullaniciID, 1000), 3, '0'), ' ',
        LPAD(MOD(FLOOR(KullaniciID / 10), 100), 2, '0'), ' ',
        LPAD(MOD(KullaniciID, 100), 2, '0'))
WHERE KullaniciID > 0 AND (Telefon IS NULL OR TRIM(Telefon) = '');

SET @dup := (
    SELECT COUNT(*) FROM (
        SELECT REGEXP_REPLACE(Telefon, '[^0-9]', '') AS rakam
        FROM Kullanicilar WHERE Telefon IS NOT NULL
        GROUP BY rakam HAVING COUNT(*) > 1
    ) cift
);
SET @idx := (
    SELECT COUNT(*) FROM information_schema.statistics
    WHERE table_schema = DATABASE() AND table_name = 'Kullanicilar' AND index_name = 'UK_Kullanicilar_Telefon'
);
SET @sql := IF(@dup = 0 AND @idx = 0,
    'ALTER TABLE Kullanicilar ADD UNIQUE KEY UK_Kullanicilar_Telefon (Telefon)',
    'SELECT 1');
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'Kullanicilar' AND column_name = 'Durum'),
    'SELECT 1',
    'ALTER TABLE Kullanicilar ADD COLUMN Durum VARCHAR(20) NOT NULL DEFAULT ''Aktif'' AFTER RolAdi'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

DELETE FROM Kullanicilar WHERE RolAdi = 'Muhasebeci';
DELETE FROM Roller WHERE RolAdi = 'Muhasebeci';
INSERT IGNORE INTO Roller (RolAdi) VALUES
('Admin'),
('Apartman Yöneticisi'),
('Teknisyen'),
('Güvenlik'),
('Apartman Sakini');

CREATE TABLE IF NOT EXISTS AidatDonemleri (
    AidatDonemID    INT AUTO_INCREMENT PRIMARY KEY,
    Donem           VARCHAR(7)    NOT NULL,
    Tutar           DECIMAL(10,2) NOT NULL,
    SonOdemeTarihi  DATE          NOT NULL,
    OlusturanKullaniciID INT      NULL,
    OlusturmaTarihi DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UK_AidatDonemleri_Donem (Donem),
    CONSTRAINT FK_AidatDonemleri_Kullanici
        FOREIGN KEY (OlusturanKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS AidatBorclari (
    AidatBorcID     INT AUTO_INCREMENT PRIMARY KEY,
    AidatDonemID    INT           NOT NULL,
    DaireID         INT           NOT NULL,
    Tutar           DECIMAL(10,2) NOT NULL,
    KalanTutar      DECIMAL(10,2) NOT NULL,
    Durum           VARCHAR(20)   NOT NULL DEFAULT 'Odenmedi',
    OlusturmaTarihi DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_AidatBorclari_Donem
        FOREIGN KEY (AidatDonemID) REFERENCES AidatDonemleri (AidatDonemID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_AidatBorclari_Daire
        FOREIGN KEY (DaireID) REFERENCES Daireler (DaireID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    UNIQUE KEY UK_AidatBorclari_Donem_Daire (AidatDonemID, DaireID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Odemeler (
    OdemeID         INT AUTO_INCREMENT PRIMARY KEY,
    AidatBorcID     INT           NOT NULL,
    Tutar           DECIMAL(10,2) NOT NULL,
    OdemeTarihi     DATE          NOT NULL,
    OdemeYontemi    VARCHAR(30)   NOT NULL,
    KaydedenKullaniciID INT       NULL,
    KayitTarihi     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Odemeler_Borc
        FOREIGN KEY (AidatBorcID) REFERENCES AidatBorclari (AidatBorcID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_Odemeler_Kullanici
        FOREIGN KEY (KaydedenKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Giderler (
    GiderID         INT AUTO_INCREMENT PRIMARY KEY,
    Kategori        VARCHAR(50)   NOT NULL,
    Aciklama        VARCHAR(255)  NOT NULL,
    Tutar           DECIMAL(10,2) NOT NULL,
    Tarih           DATE          NOT NULL,
    KaydedenKullaniciID INT       NULL,
    KayitTarihi     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Giderler_Kullanici
        FOREIGN KEY (KaydedenKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS Duyurular (
    DuyuruID        INT AUTO_INCREMENT PRIMARY KEY,
    Baslik          VARCHAR(120)  NOT NULL,
    Icerik          TEXT          NOT NULL,
    YayimTarihi     DATETIME      NOT NULL,
    OlusturanKullaniciID INT      NULL,
    KayitTarihi     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Duyurular_Kullanici
        FOREIGN KEY (OlusturanKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS DuyuruYorumlari (
    YorumID     INT AUTO_INCREMENT PRIMARY KEY,
    DuyuruID    INT      NOT NULL,
    KullaniciID INT      NOT NULL,
    Yorum       TEXT     NOT NULL,
    Tarih       DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Yorum_Duyuru FOREIGN KEY (DuyuruID) REFERENCES Duyurular (DuyuruID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_Yorum_Kullanici FOREIGN KEY (KullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

CREATE TABLE IF NOT EXISTS ArizaBildirimleri (
    ArizaID         INT AUTO_INCREMENT PRIMARY KEY,
    BildirenKullaniciID INT       NOT NULL,
    DaireID         INT           NOT NULL,
    Alan            VARCHAR(80)   NOT NULL,
    Kategori        VARCHAR(50)   NOT NULL,
    Aciklama        TEXT          NOT NULL,
    Oncelik         VARCHAR(20)   NOT NULL DEFAULT 'Normal',
    Durum           VARCHAR(30)   NOT NULL DEFAULT 'Beklemede',
    CozumNotu       TEXT          NULL,
    OlusturmaTarihi DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    GuncellemeTarihi DATETIME     NULL,
    GuncelleyenKullaniciID INT    NULL,
    CONSTRAINT FK_Ariza_Bildiren
        FOREIGN KEY (BildirenKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_Ariza_Daire
        FOREIGN KEY (DaireID) REFERENCES Daireler (DaireID)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_Ariza_Guncelleyen
        FOREIGN KEY (GuncelleyenKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

SET FOREIGN_KEY_CHECKS = 1;

CREATE OR REPLACE VIEW vw_GuvenlikSakinRehberi AS
SELECT
    s.Ad,
    s.Soyad,
    CONCAT(IFNULL(b.BlokAdi, '-'), ' / ', d.DaireNo) AS Daire,
    COALESCE(NULLIF(s.AcilIletisim, ''), NULLIF(s.Telefon, ''), k.Telefon) AS AcilIletisim
FROM Sakinler s
INNER JOIN Daireler d ON d.DaireID = s.DaireID
INNER JOIN Bloklar b ON b.BlokID = d.BlokID
LEFT JOIN Kullanicilar k ON k.KullaniciID = s.KullaniciID
WHERE s.Aktif = 1;

CREATE OR REPLACE VIEW vw_GuvenlikPlaka AS
SELECT
    a.Plaka,
    CONCAT(IFNULL(b.BlokAdi, '-'), ' / ', d.DaireNo) AS Daire,
    (
        SELECT GROUP_CONCAT(CONCAT(s.Ad, ' ', s.Soyad) ORDER BY s.Ad SEPARATOR ', ')
        FROM Sakinler s
        WHERE s.DaireID = a.DaireID AND s.Aktif = 1
    ) AS Sakinler
FROM KayitliAraclar a
INNER JOIN Daireler d ON d.DaireID = a.DaireID
INNER JOIN Bloklar b ON b.BlokID = d.BlokID;

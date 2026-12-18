-- Kullanicilar.Telefon yoksa ekler, boş numaraları doldurur, sakinleri eşitler.
-- Workbench'te ApartmanYonetimDB seçiliyken çalıştırın.
USE ApartmanYonetimDB;
SET SQL_SAFE_UPDATES = 0;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'Kullanicilar' AND column_name = 'Telefon'),
    'SELECT 1',
    'ALTER TABLE Kullanicilar ADD COLUMN Telefon VARCHAR(20) NULL AFTER Soyad'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

UPDATE Kullanicilar
SET Telefon = NULL
WHERE Telefon IS NOT NULL AND TRIM(Telefon) = '';

-- Sakin kaydında telefon varsa ve hesap boşsa önce onu al.
UPDATE Kullanicilar k
INNER JOIN Sakinler sk ON sk.KullaniciID = k.KullaniciID AND sk.Aktif = 1
SET k.Telefon = sk.Telefon
WHERE (k.Telefon IS NULL OR TRIM(k.Telefon) = '')
  AND sk.Telefon IS NOT NULL
  AND TRIM(sk.Telefon) <> '';

-- Kalan boş hesaplara benzersiz test cep numarası (05XX XXX XX XX).
UPDATE Kullanicilar
SET Telefon = CONCAT(
        '05', LPAD(32 + MOD(KullaniciID, 60), 2, '0'), ' ',
        LPAD(MOD(KullaniciID, 1000), 3, '0'), ' ',
        LPAD(MOD(FLOOR(KullaniciID / 10), 100), 2, '0'), ' ',
        LPAD(MOD(KullaniciID, 100), 2, '0'))
WHERE KullaniciID > 0
  AND (Telefon IS NULL OR TRIM(Telefon) = '');

UPDATE Sakinler sk
INNER JOIN Kullanicilar k ON k.KullaniciID = sk.KullaniciID
SET sk.Telefon = k.Telefon
WHERE (sk.Telefon IS NULL OR TRIM(sk.Telefon) = '')
  AND k.Telefon IS NOT NULL
  AND TRIM(k.Telefon) <> '';

SET @dup := (
    SELECT COUNT(*) FROM (
        SELECT REGEXP_REPLACE(Telefon, '[^0-9]', '') AS rakam
        FROM Kullanicilar
        WHERE Telefon IS NOT NULL
        GROUP BY rakam
        HAVING COUNT(*) > 1
    ) cift
);
SET @idx := (
    SELECT COUNT(*) FROM information_schema.statistics
    WHERE table_schema = DATABASE()
      AND table_name = 'Kullanicilar'
      AND index_name = 'UK_Kullanicilar_Telefon'
);
SET @sql := IF(@dup = 0 AND @idx = 0,
    'ALTER TABLE Kullanicilar ADD UNIQUE KEY UK_Kullanicilar_Telefon (Telefon)',
    'SELECT 1');
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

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

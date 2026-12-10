-- Sakinler.AcilIletisim yoksa ekler. schema_refactor yarım kaldıysa bunu çalıştırın,
-- ardından seed_data.sql ile sakin ve arıza kayıtlarını doldurun.
USE ApartmanYonetimDB;
SET SQL_SAFE_UPDATES = 0;

SET @sql := NULL;
SELECT IF(
    EXISTS (SELECT 1 FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'Sakinler' AND column_name = 'AcilIletisim'),
    'SELECT 1',
    'ALTER TABLE Sakinler ADD COLUMN AcilIletisim VARCHAR(20) NULL AFTER Telefon'
) INTO @sql;
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;

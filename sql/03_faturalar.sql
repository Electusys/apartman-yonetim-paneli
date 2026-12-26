-- Faturalar tablosu: aidat ödemeleri + teknik servis / genel harcama
USE ApartmanYonetimDB;

CREATE TABLE IF NOT EXISTS Faturalar (
    FaturaID        INT AUTO_INCREMENT PRIMARY KEY,
    FaturaNo        VARCHAR(20)   NOT NULL,
    Tur             VARCHAR(30)   NOT NULL COMMENT 'Aidat / Teknik Servis / Genel Harcama',
    Baslik          VARCHAR(160)  NOT NULL,
    Aciklama        VARCHAR(255)  NULL,
    Tutar           DECIMAL(10,2) NOT NULL,
    Tarih           DATE          NOT NULL,
    DaireID         INT           NULL,
    IlgiliOdemeID   INT           NULL,
    IlgiliGiderID   INT           NULL,
    OlusturanKullaniciID INT      NULL,
    KayitTarihi     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY UK_Faturalar_No (FaturaNo),
    UNIQUE KEY UK_Faturalar_Odeme (IlgiliOdemeID),
    UNIQUE KEY UK_Faturalar_Gider (IlgiliGiderID),
    KEY IX_Faturalar_Daire (DaireID),
    KEY IX_Faturalar_Kullanici (OlusturanKullaniciID),
    CONSTRAINT FK_Faturalar_Daire
        FOREIGN KEY (DaireID) REFERENCES Daireler (DaireID)
        ON UPDATE CASCADE ON DELETE SET NULL,
    CONSTRAINT FK_Faturalar_Odeme
        FOREIGN KEY (IlgiliOdemeID) REFERENCES Odemeler (OdemeID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_Faturalar_Gider
        FOREIGN KEY (IlgiliGiderID) REFERENCES Giderler (GiderID)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT FK_Faturalar_Kullanici
        FOREIGN KEY (OlusturanKullaniciID) REFERENCES Kullanicilar (KullaniciID)
        ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT INTO Faturalar (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, DaireID, IlgiliOdemeID, OlusturanKullaniciID)
SELECT CONCAT('AID-', LPAD(o.OdemeID, 6, '0')), 'Aidat', CONCAT('Aidat ödemesi · ', dnm.Donem),
       CONCAT(IFNULL(bl.BlokAdi, '-'), ' / ', d.DaireNo, ' · ', o.OdemeYontemi),
       o.Tutar, o.OdemeTarihi, borc.DaireID, o.OdemeID, o.KaydedenKullaniciID
FROM Odemeler o
INNER JOIN AidatBorclari borc ON borc.AidatBorcID = o.AidatBorcID
INNER JOIN Daireler d ON d.DaireID = borc.DaireID
INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
INNER JOIN AidatDonemleri dnm ON dnm.AidatDonemID = b.AidatDonemID
WHERE NOT EXISTS (SELECT 1 FROM Faturalar f WHERE f.IlgiliOdemeID = o.OdemeID);

INSERT INTO Faturalar (FaturaNo, Tur, Baslik, Aciklama, Tutar, Tarih, IlgiliGiderID, OlusturanKullaniciID)
SELECT CONCAT('GDR-', LPAD(g.GiderID, 6, '0')),
       CASE WHEN g.Kategori IN ('Teknik Servis', 'Bakım', 'Asansör') THEN 'Teknik Servis' ELSE 'Genel Harcama' END,
       CASE WHEN g.Kategori IN ('Teknik Servis', 'Bakım', 'Asansör')
            THEN CONCAT('Teknik servis faturası · ', g.Kategori)
            ELSE CONCAT('Apartman harcama faturası · ', g.Kategori) END,
       g.Aciklama, g.Tutar, g.Tarih, g.GiderID, g.KaydedenKullaniciID
FROM Giderler g
WHERE NOT EXISTS (SELECT 1 FROM Faturalar f WHERE f.IlgiliGiderID = g.GiderID);

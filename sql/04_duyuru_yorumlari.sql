-- Duyuru yorum tablosu. Uygulama bunu artık CREATE etmez;
-- apartman_panel kullanıcısının REFERENCES yetkisi yoktur.
USE ApartmanYonetimDB;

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

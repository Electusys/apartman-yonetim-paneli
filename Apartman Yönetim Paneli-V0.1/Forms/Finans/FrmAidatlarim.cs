using MySqlConnector;

namespace Apartman_Yönetim_Paneli_V0._1
{

    /// <summary>
    /// Sakin: bağlı olduğu dairelerin aidat borçlarını görür.
    /// </summary>
    public class FrmAidatlarim : Form
    {
        public FrmAidatlarim(int kullaniciId, string adSoyad)
        {
            Panel govde = FormIskeleti.Olustur(this, adSoyad, "Aidat Bilgilerim", "Dairenize tanımlı aidat borçlarını ve kalan tutarı izleyin.");
            DataGridView dgv = FormIskeleti.Tablo();
            govde.Controls.Add(dgv);

            try
            {
                dgv.DataSource = Veritabani.TabloGetir(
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
                UiTema.KolonBasliklari(dgv, ("KalanTutar", "Kalan"), ("SonOdemeTarihi", "Son ödeme"));
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Aidat bilgileri yüklenemedi");
            }
        }
    }
}

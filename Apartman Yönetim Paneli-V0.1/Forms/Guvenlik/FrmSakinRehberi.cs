namespace Apartman_Yönetim_Paneli_V0._1
{
    /// <summary>
    /// Salt okunur sakin rehberi. Aidat, borç ve kimlik bilgisi sorgulanmaz.
    /// </summary>
    public class FrmSakinRehberi : Form
    {
        private readonly int _kullaniciId;
        private readonly TextBox _txtAra;
        private readonly DataGridView _dgv;

        public FrmSakinRehberi(int kullaniciId, string adSoyad)
        {
            _kullaniciId = kullaniciId;
            Panel govde = FormIskeleti.Olustur(
                this,
                adSoyad,
                "Sakin Rehberi",
                "Yalnızca ad, soyad, daire ve acil iletişim görünür. Kayıt eklenemez, düzenlenemez veya silinemez.");

            _txtAra = FormIskeleti.Metin();
            _txtAra.MaxLength = 50;
            _txtAra.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Yukle();
                }
            };
            Button btnAra = FormIskeleti.Birincil("Listele");
            btnAra.Click += (_, _) => Yukle();
            Label uyari = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = UiTema.YaziSoluk,
                Font = new Font("Segoe UI", 9F),
                Text = "Bu ekran salt okunurdur. Aidat, borç ve kimlik numarası burada yer almaz."
            };

            TableLayoutPanel form = GuvenlikOrtak.Alan();
            GuvenlikOrtak.Satir(form, "Ara", _txtAra);
            GuvenlikOrtak.Satir(form, "", btnAra);
            GuvenlikOrtak.Satir(form, "", uyari);

            _dgv = FormIskeleti.Tablo();
            _dgv.ReadOnly = true;
            _dgv.AllowUserToAddRows = false;
            _dgv.AllowUserToDeleteRows = false;
            TableLayoutPanel tablo = GuvenlikOrtak.IkiBolum();
            tablo.Controls.Add(form, 0, 0);
            tablo.Controls.Add(_dgv, 0, 1);
            govde.Controls.Add(tablo);
            Yukle();
        }

        private void Yukle()
        {
            try
            {
                string aranan = _txtAra.Text.Trim();
                string katla = LatinKatla(aranan);
                _dgv.DataSource = Veritabani.TabloGetir(
                    @"SELECT s.Ad, s.Soyad, " + Veritabani.DaireEtiketSql + @" AS Daire,
                             COALESCE(NULLIF(s.AcilIletisim, ''), NULLIF(s.Telefon, ''), k.Telefon, '') AS AcilIletisim
                      FROM Sakinler s
                      INNER JOIN Daireler d ON d.DaireID = s.DaireID
                      INNER JOIN Bloklar bl ON bl.BlokID = d.BlokID
                      LEFT JOIN Kullanicilar k ON k.KullaniciID = s.KullaniciID
                      WHERE s.Aktif = 1
                        AND (@ara = ''
                         OR s.Ad LIKE @like OR s.Soyad LIKE @like
                         OR CONCAT(s.Ad, ' ', s.Soyad) LIKE @like
                         OR s.Ad LIKE @katla OR s.Soyad LIKE @katla
                         OR CONCAT(s.Ad, ' ', s.Soyad) LIKE @katla
                         OR " + Veritabani.DaireEtiketSql + @" LIKE @like
                         OR COALESCE(NULLIF(s.AcilIletisim, ''), NULLIF(s.Telefon, ''), k.Telefon, '') LIKE @like)
                      ORDER BY bl.BlokAdi, d.DaireNo, s.Ad, s.Soyad",
                    ("@ara", aranan),
                    ("@like", "%" + aranan + "%"),
                    ("@katla", "%" + katla + "%"));
                UiTema.KolonBasliklari(_dgv, ("AcilIletisim", "Acil iletişim"));
                GuvenlikOrtak.Yaz(_kullaniciId, "Sakin rehberi", string.IsNullOrEmpty(aranan) ? "Rehber listelendi." : "Rehberde arama yapıldı.");
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Sakin rehberi yüklenemedi");
            }
        }

        private static string LatinKatla(string metin)
        {
            return metin
                .Replace("ç", "c").Replace("Ç", "C")
                .Replace("ğ", "g").Replace("Ğ", "G")
                .Replace("ı", "i").Replace("İ", "I")
                .Replace("ö", "o").Replace("Ö", "O")
                .Replace("ş", "s").Replace("Ş", "S")
                .Replace("ü", "u").Replace("Ü", "U");
        }
    }
}

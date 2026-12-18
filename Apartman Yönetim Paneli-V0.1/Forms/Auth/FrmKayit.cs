namespace Apartman_Yönetim_Paneli_V0._1
{
    /// <summary>
    /// Herkese açık kayıt ekranı. Buradan yalnızca "Apartman Sakini" hesabı açılır.
    /// </summary>
    public partial class FrmKayit : Form
    {
        private CheckBox? _kvkkOnay;

        public FrmKayit()
        {
            InitializeComponent();
            Load += FrmKayit_Load;
        }

        private void FrmKayit_Load(object? sender, EventArgs e)
        {
            UiTema.FormAyarla(this);
            tableAna.BackColor = UiTema.ArkaPlan;
            pnlSag.BackColor = UiTema.ArkaPlan;
            lblBaslik.ForeColor = UiTema.Yazi;
            lblAltBaslik.ForeColor = UiTema.YaziSoluk;
            lblAd.ForeColor = UiTema.YaziSoluk;
            lblSoyad.ForeColor = UiTema.YaziSoluk;
            lblKullaniciAdi.ForeColor = UiTema.YaziSoluk;
            lblTelefon.ForeColor = UiTema.YaziSoluk;
            lblSifre.ForeColor = UiTema.YaziSoluk;
            lblSifreTekrar.ForeColor = UiTema.YaziSoluk;
            lblRolBilgi.ForeColor = UiTema.Vurgu;
            UiTema.MetinKutusu(txtAd);
            UiTema.MetinKutusu(txtSoyad);
            UiTema.MetinKutusu(txtKullaniciAdi);
            UiTema.MetinKutusu(txtTelefon);
            UiTema.MetinKutusu(txtSifre);
            UiTema.MetinKutusu(txtSifreTekrar);
            UiTema.BirincilButon(btnKayitOl);
            UiTema.IkincilButon(btnGirisDon);

            UiTema.SolSeritKur(
                pnlSol,
                "Kayıt Ol",
                "Bu ekrandan yalnızca apartman sakini hesabı oluşturulur. Yönetici hesapları Admin panelinden açılır.");

            _kvkkOnay = new CheckBox
            {
                Text = "KVKK aydınlatma metnini okudum.",
                AutoSize = true,
                ForeColor = UiTema.Yazi,
                Location = new Point(0, 4)
            };
            Button btnKvkk = new Button
            {
                Text = "Metni oku",
                Location = new Point(0, 32),
                Size = new Size(150, 36)
            };
            UiTema.IkincilButon(btnKvkk);
            btnKvkk.Click += (_, _) =>
            {
                using FrmKvkk kvkk = new FrmKvkk();
                kvkk.ShowDialog(this);
            };
            Panel kvkkAlani = new Panel { Dock = DockStyle.Fill };
            kvkkAlani.Controls.Add(btnKvkk);
            kvkkAlani.Controls.Add(_kvkkOnay);
            tableForm.Controls.Add(kvkkAlani, 0, 11);
        }

        private void btnKayitOl_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTelefon.Text))
            {
                FormIskeleti.Uyari("Kayıt için telefon numarası zorunludur.");
                return;
            }

            if (_kvkkOnay is not { Checked: true })
            {
                FormIskeleti.Uyari("Kayıt için KVKK aydınlatma metnini okuyup onay kutusunu işaretleyin.");
                return;
            }

            try
            {
                IslemSonucu sonuc = KullaniciServisi.Olustur(
                    txtAd.Text,
                    txtSoyad.Text,
                    txtKullaniciAdi.Text,
                    txtTelefon.Text,
                    txtSifre.Text,
                    txtSifreTekrar.Text,
                    Veritabani.RolSakin);

                if (!sonuc.Basarili)
                {
                    FormIskeleti.Uyari(sonuc.Mesaj);
                    return;
                }

                FormIskeleti.Bilgi("Sakin hesabınız oluşturuldu. Giriş ekranından oturum açabilirsiniz.");
                Close();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Kayıt sırasında bir hata oluştu");
            }
        }

        private void btnGirisDon_Click(object? sender, EventArgs e)
        {
            Close();
        }
    }
}

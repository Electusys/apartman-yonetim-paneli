namespace Apartman_Yönetim_Paneli_V0._1
{

    /// <summary>
    /// Yönetici: blok ekler, ardından bloğa daire bağlar.
    /// Daireler tablosunda Blok metin olarak tutulur (mevcut şema).
    /// </summary>
    public class FrmBlokDaire : Form
    {
        private readonly TextBox _txtBlokAdi;
        private readonly NumericUpDown _nudKatSayisi;
        private readonly TextBox _txtBlokAciklama;
        private readonly ComboBox _cmbBlok;
        private readonly TextBox _txtDaireNo;
        private readonly NumericUpDown _nudKat;
        private readonly DataGridView _dgvBloklar;
        private readonly DataGridView _dgvDaireler;

        public FrmBlokDaire(string adSoyad)
        {
            Panel govde = FormIskeleti.Olustur(this, adSoyad, "Blok ve Daire Yönetimi", "Blok ekleyin, sonra o bloğa daire kaydı oluşturun.");

            TableLayoutPanel tablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6
            };
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));

            _txtBlokAdi = FormIskeleti.Metin();
            _txtBlokAdi.MaxLength = 10;
            _nudKatSayisi = new NumericUpDown { Dock = DockStyle.Fill, Maximum = 50, Minimum = 1, Value = 5 };
            _txtBlokAciklama = FormIskeleti.Metin();
            Button btnBlok = FormIskeleti.Birincil("Yeni Blok Ekle");
            btnBlok.Click += BtnBlok_Click;

            TableLayoutPanel formBlok = IkiSutun(
                FormIskeleti.Etiket("Blok adı (en fazla 10 karakter)"), _txtBlokAdi,
                FormIskeleti.Etiket("Kat sayısı"), _nudKatSayisi,
                FormIskeleti.Etiket("Açıklama"), _txtBlokAciklama,
                new Label(), btnBlok);

            _dgvBloklar = FormIskeleti.Tablo();
            _cmbBlok = FormIskeleti.Combo();
            _txtDaireNo = FormIskeleti.Metin();
            _txtDaireNo.MaxLength = 10;
            _nudKat = new NumericUpDown { Dock = DockStyle.Fill, Maximum = 50, Minimum = 0 };
            Button btnDaire = FormIskeleti.Birincil("Daire Kaydı Oluştur");
            btnDaire.Click += BtnDaire_Click;

            TableLayoutPanel formDaire = IkiSutun(
                FormIskeleti.Etiket("Blok"), _cmbBlok,
                FormIskeleti.Etiket("Daire no"), _txtDaireNo,
                FormIskeleti.Etiket("Kat"), _nudKat,
                new Label(), btnDaire);

            _dgvDaireler = FormIskeleti.Tablo();

            tablo.Controls.Add(FormIskeleti.Etiket("Yeni blok"), 0, 0);
            tablo.Controls.Add(formBlok, 0, 1);
            tablo.Controls.Add(_dgvBloklar, 0, 2);
            tablo.Controls.Add(FormIskeleti.Etiket("Yeni daire"), 0, 3);
            tablo.Controls.Add(formDaire, 0, 4);
            tablo.Controls.Add(_dgvDaireler, 0, 5);
            govde.Controls.Add(tablo);

            Yukle();
        }

        private static TableLayoutPanel IkiSutun(params Control[] kontroller)
        {
            TableLayoutPanel p = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
            for (int i = 0; i < kontroller.Length; i += 2)
            {
                p.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                p.Controls.Add(kontroller[i], 0, i / 2);
                p.Controls.Add(kontroller[i + 1], 1, i / 2);
            }

            return p;
        }

        private void Yukle()
        {
            try
            {
                _dgvBloklar.DataSource = Veritabani.TabloGetir(
                    "SELECT BlokID, BlokAdi, KatSayisi, Aciklama, OlusturmaTarihi FROM Bloklar ORDER BY BlokID DESC");
                UiTema.KolonBasliklari(_dgvBloklar, ("BlokID", "ID"), ("BlokAdi", "Blok"), ("KatSayisi", "Kat sayısı"), ("Aciklama", "Açıklama"), ("OlusturmaTarihi", "Kayıt"));

                _dgvDaireler.DataSource = Veritabani.TabloGetir(
                    "SELECT DaireID, Blok, DaireNo, Kat, KullaniciID FROM Daireler ORDER BY Blok, DaireNo");
                UiTema.KolonBasliklari(_dgvDaireler, ("DaireID", "ID"), ("DaireNo", "Daire no"), ("KullaniciID", "Kullanıcı"));

                string? secili = _cmbBlok.SelectedItem?.ToString();
                _cmbBlok.Items.Clear();
                foreach (System.Data.DataRow satir in Veritabani.TabloGetir("SELECT BlokAdi FROM Bloklar ORDER BY BlokAdi").Rows)
                {
                    _cmbBlok.Items.Add(Convert.ToString(satir["BlokAdi"]) ?? "");
                }

                if (secili != null && _cmbBlok.Items.Contains(secili))
                {
                    _cmbBlok.SelectedItem = secili;
                }
                else if (_cmbBlok.Items.Count > 0)
                {
                    _cmbBlok.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Liste yüklenemedi");
            }
        }

        private void BtnBlok_Click(object? sender, EventArgs e)
        {
            string blokAdi = _txtBlokAdi.Text.Trim();
            if (string.IsNullOrWhiteSpace(blokAdi))
            {
                FormIskeleti.Uyari("Zorunlu bilgiler eksik. Blok adı giriniz.");
                return;
            }

            try
            {
                if (Veritabani.Sayi("SELECT COUNT(*) FROM Bloklar WHERE BlokAdi = @ad", ("@ad", blokAdi)) > 0)
                {
                    FormIskeleti.Uyari("Bu blok adı zaten kayıtlı.");
                    return;
                }

                Veritabani.Calistir(
                    "INSERT INTO Bloklar (BlokAdi, KatSayisi, Aciklama) VALUES (@ad, @kat, @aciklama)",
                    ("@ad", blokAdi),
                    ("@kat", (int)_nudKatSayisi.Value),
                    ("@aciklama", string.IsNullOrWhiteSpace(_txtBlokAciklama.Text) ? null : _txtBlokAciklama.Text.Trim()));
                _txtBlokAdi.Clear();
                _txtBlokAciklama.Clear();
                FormIskeleti.Bilgi("Blok kaydı oluşturuldu.");
                Yukle();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Blok eklenirken hata oluştu");
            }
        }

        private void BtnDaire_Click(object? sender, EventArgs e)
        {
            string? blok = _cmbBlok.SelectedItem?.ToString();
            string daireNo = _txtDaireNo.Text.Trim();
            if (string.IsNullOrWhiteSpace(blok) || string.IsNullOrWhiteSpace(daireNo))
            {
                FormIskeleti.Uyari("Zorunlu bilgiler eksik. Blok ve daire numarasını giriniz.");
                return;
            }

            try
            {
                if (Veritabani.Sayi("SELECT COUNT(*) FROM Daireler WHERE Blok = @blok AND DaireNo = @no", ("@blok", blok), ("@no", daireNo)) > 0)
                {
                    FormIskeleti.Uyari("Aynı blokta bu daire numarası zaten var. Mükerrer kayıt engellendi.");
                    return;
                }

                Veritabani.Calistir(
                    "INSERT INTO Daireler (Blok, DaireNo, Kat) VALUES (@blok, @no, @kat)",
                    ("@blok", blok),
                    ("@no", daireNo),
                    ("@kat", (int)_nudKat.Value));
                _txtDaireNo.Clear();
                FormIskeleti.Bilgi("Daire kaydı oluşturuldu.");
                Yukle();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Daire eklenirken hata oluştu");
            }
        }
    }


    /// <summary>
    /// Yönetici: sakini daireye bağlar. Daire yoksa kayıt tamamlanmaz.
    /// İsteğe bağlı olarak mevcut sakin kullanıcısı seçilebilir.
    /// </summary>
    public class FrmSakinYonetimi : Form
    {
        private readonly ComboBox _cmbSakin;
        private readonly ComboBox _cmbDaire;
        private readonly TextBox _txtAd;
        private readonly TextBox _txtSoyad;
        private readonly TextBox _txtTelefon;
        private readonly ComboBox _cmbHesap;
        private readonly DataGridView _dgv;
        private readonly Label _lblOzet;
        private int _seciliSakinId;

        public FrmSakinYonetimi(string adSoyad)
        {
            Panel govde = FormIskeleti.Olustur(
                this,
                adSoyad,
                "Sakin Yönetimi",
                "Aktif sakinleri görün, blok/daire atayın veya yeni sakin kaydı oluşturun.");

            TableLayoutPanel tablo = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 5, ColumnCount = 1 };
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _cmbSakin = FormIskeleti.Combo();
            _cmbDaire = FormIskeleti.Combo();
            _cmbHesap = FormIskeleti.Combo();
            Button btnAta = FormIskeleti.Birincil("Sakini daireye ve hesaba bağla");
            btnAta.Click += BtnAta_Click;

            TableLayoutPanel atama = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            atama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            atama.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            Ekle(atama, "Aktif sakin", _cmbSakin);
            Ekle(atama, "Blok / Daire", _cmbDaire);
            Ekle(atama, "Giriş hesabı", _cmbHesap);
            Ekle(atama, "", btnAta);

            _txtAd = FormIskeleti.Metin();
            _txtSoyad = FormIskeleti.Metin();
            _txtTelefon = FormIskeleti.Metin();
            Button btnEkle = FormIskeleti.Birincil("Yeni Sakin Ekle");
            btnEkle.Click += BtnEkle_Click;

            TableLayoutPanel form = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            Ekle(form, "Ad", _txtAd);
            Ekle(form, "Soyad", _txtSoyad);
            Ekle(form, "Telefon", _txtTelefon);
            Ekle(form, "", new Label
            {
                Text = "Yeni kayıtta da üstteki giriş hesabı ve blok/daire seçilir.",
                ForeColor = UiTema.YaziSoluk,
                Dock = DockStyle.Fill
            });
            Ekle(form, "", btnEkle);

            _lblOzet = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = UiTema.Vurgu,
                Text = "Aktif sakin listesi yükleniyor..."
            };
            _dgv = FormIskeleti.Tablo();
            _dgv.SelectionChanged += (_, _) => SatirSecildi();

            tablo.Controls.Add(FormIskeleti.Etiket("Daire ataması"), 0, 0);
            tablo.Controls.Add(atama, 0, 1);
            tablo.Controls.Add(FormIskeleti.Etiket("Yeni sakin kaydı"), 0, 2);
            tablo.Controls.Add(form, 0, 3);

            TableLayoutPanel listeBolumu = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
            listeBolumu.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            listeBolumu.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            listeBolumu.Controls.Add(_lblOzet, 0, 0);
            listeBolumu.Controls.Add(_dgv, 0, 1);
            tablo.Controls.Add(listeBolumu, 0, 4);

            govde.Controls.Add(tablo);
            Yukle();
        }

        private static void Ekle(TableLayoutPanel form, string etiket, Control kontrol)
        {
            int satir = form.RowCount++;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            form.Controls.Add(string.IsNullOrEmpty(etiket) ? new Label() : FormIskeleti.Etiket(etiket), 0, satir);
            form.Controls.Add(kontrol, 1, satir);
        }

        private void Yukle()
        {
            try
            {
                Veritabani.SakinHesaplariniEsle();
                System.Data.DataTable sakinler = Veritabani.TabloGetir(
                    @"SELECT s.SakinID, s.Ad, s.Soyad, s.Telefon,
                             IFNULL(d.Blok, '-') AS Blok, d.DaireNo,
                             CONCAT(IFNULL(d.Blok, '-'), ' / ', d.DaireNo) AS Daire,
                             d.DaireID,
                             IFNULL(k.KullaniciAdi, '') AS KullaniciAdi,
                             IFNULL(s.KullaniciID, 0) AS KullaniciID,
                             CASE WHEN s.Aktif = 1 THEN 'Aktif' ELSE 'Pasif' END AS Durum,
                             s.KayitTarihi
                      FROM Sakinler s
                      LEFT JOIN Daireler d ON d.DaireID = s.DaireID
                      LEFT JOIN Kullanicilar k ON k.KullaniciID = s.KullaniciID
                      WHERE s.Aktif = 1
                      ORDER BY IFNULL(d.Blok, 'ZZZ'), d.DaireNo, s.Ad, s.Soyad");
                _dgv.DataSource = sakinler;
                if (_dgv.Columns["DaireID"] is DataGridViewColumn daireKolon)
                {
                    daireKolon.Visible = false;
                }

                if (_dgv.Columns["KullaniciID"] is DataGridViewColumn kullaniciKolon)
                {
                    kullaniciKolon.Visible = false;
                }

                UiTema.KolonBasliklari(_dgv,
                    ("SakinID", "ID"),
                    ("DaireNo", "Daire no"),
                    ("KullaniciAdi", "Kullanıcı adı"),
                    ("KayitTarihi", "Kayıt"));
                _lblOzet.Text = $"Aktif sakin sayısı: {sakinler.Rows.Count}";

                _cmbDaire.Items.Clear();
                foreach (ListeKalemi kalem in Veritabani.DaireListesi())
                {
                    _cmbDaire.Items.Add(kalem);
                }

                if (_cmbDaire.Items.Count > 0)
                {
                    _cmbDaire.SelectedIndex = 0;
                }

                _cmbSakin.Items.Clear();
                foreach (System.Data.DataRow satir in sakinler.Rows)
                {
                    string etiket = $"{satir["Ad"]} {satir["Soyad"]} · {satir["Daire"]}";
                    if (!string.IsNullOrWhiteSpace(Convert.ToString(satir["KullaniciAdi"])))
                    {
                        etiket += $" ({satir["KullaniciAdi"]})";
                    }

                    _cmbSakin.Items.Add(new ListeKalemi(Convert.ToInt32(satir["SakinID"]), etiket));
                }

                if (_cmbSakin.Items.Count > 0)
                {
                    _cmbSakin.SelectedIndex = 0;
                }

                HesapListesiniDoldur();
                SatirSecildi();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Sakin listesi yüklenemedi");
            }
        }

        private void HesapListesiniDoldur(int seciliHesapId = 0)
        {
            _cmbHesap.Items.Clear();
            _cmbHesap.Items.Add(new ListeKalemi(0, "(Giriş hesabı seçiniz)"));
            foreach (System.Data.DataRow satir in Veritabani.TabloGetir(
                @"SELECT KullaniciID, CONCAT(Ad, ' ', Soyad, ' (', KullaniciAdi, ')') AS Etiket
                  FROM Kullanicilar
                  WHERE RolAdi = @rol AND Durum = @durum
                  ORDER BY Ad, Soyad",
                ("@rol", Veritabani.RolSakin),
                ("@durum", Veritabani.DurumAktif)).Rows)
            {
                _cmbHesap.Items.Add(new ListeKalemi(Convert.ToInt32(satir["KullaniciID"]), Convert.ToString(satir["Etiket"]) ?? ""));
            }

            _cmbHesap.SelectedIndex = 0;
            if (seciliHesapId > 0)
            {
                for (int i = 0; i < _cmbHesap.Items.Count; i++)
                {
                    if (_cmbHesap.Items[i] is ListeKalemi kalem && kalem.Id == seciliHesapId)
                    {
                        _cmbHesap.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        private void SatirSecildi()
        {
            if (_dgv.CurrentRow == null || _dgv.CurrentRow.Cells["SakinID"].Value == null)
            {
                return;
            }

            _seciliSakinId = Convert.ToInt32(_dgv.CurrentRow.Cells["SakinID"].Value);
            for (int i = 0; i < _cmbSakin.Items.Count; i++)
            {
                if (_cmbSakin.Items[i] is ListeKalemi kalem && kalem.Id == _seciliSakinId)
                {
                    _cmbSakin.SelectedIndex = i;
                    break;
                }
            }

            object? daireHam = _dgv.CurrentRow.Cells["DaireID"].Value;
            int daireId = daireHam is null or DBNull ? 0 : Convert.ToInt32(daireHam);
            for (int i = 0; i < _cmbDaire.Items.Count; i++)
            {
                if (_cmbDaire.Items[i] is ListeKalemi kalem && kalem.Id == daireId)
                {
                    _cmbDaire.SelectedIndex = i;
                    break;
                }
            }

            object? hesapHam = _dgv.CurrentRow.Cells["KullaniciID"].Value;
            int hesapId = hesapHam is null or DBNull ? 0 : Convert.ToInt32(hesapHam);
            if (hesapId <= 0)
            {
                string ad = Convert.ToString(_dgv.CurrentRow.Cells["Ad"].Value) ?? "";
                string soyad = Convert.ToString(_dgv.CurrentRow.Cells["Soyad"].Value) ?? "";
                hesapId = Veritabani.SakinHesapIdBul(ad, soyad);
            }

            HesapListesiniDoldur(hesapId);
        }

        private void BtnAta_Click(object? sender, EventArgs e)
        {
            if (_cmbSakin.SelectedItem is not ListeKalemi sakin)
            {
                FormIskeleti.Uyari("Önce listeden veya kutudan bir aktif sakin seçiniz.");
                return;
            }

            if (_cmbDaire.SelectedItem is not ListeKalemi daire)
            {
                FormIskeleti.Uyari("Blok / daire seçiniz. Önce blok ve daire kaydı oluşturun.");
                return;
            }

            if (_cmbHesap.SelectedItem is not ListeKalemi hesap || hesap.Id <= 0)
            {
                FormIskeleti.Uyari("Aidatların görünmesi için giriş hesabını seçiniz (ör. yigit).");
                return;
            }

            try
            {
                (bool tamam, string mesaj) = Veritabani.SakinDaireyeBagla(sakin.Id, daire.Id, hesap.Id);
                if (!tamam)
                {
                    FormIskeleti.Uyari(mesaj);
                    return;
                }

                FormIskeleti.Bilgi(mesaj);
                Yukle();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Daire ataması yapılamadı");
            }
        }

        private void BtnEkle_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtAd.Text) || string.IsNullOrWhiteSpace(_txtSoyad.Text))
            {
                FormIskeleti.Uyari("Eksik veya hatalı bilgi var. Ad ve soyad zorunludur.");
                return;
            }

            if (_cmbDaire.SelectedItem is not ListeKalemi daire)
            {
                FormIskeleti.Uyari("Seçilen daire bulunmuyor. Önce blok ve daire kaydı oluşturun.");
                return;
            }

            if (_cmbHesap.SelectedItem is not ListeKalemi hesap || hesap.Id <= 0)
            {
                FormIskeleti.Uyari("Yeni sakin için giriş hesabı seçiniz. Aksi halde aidatlar hesapta görünmez.");
                return;
            }

            try
            {
                if (Veritabani.Sayi("SELECT COUNT(*) FROM Daireler WHERE DaireID = @id", ("@id", daire.Id)) == 0)
                {
                    FormIskeleti.Uyari("Seçilen daire bulunmuyor, kayıt tamamlanmadı.");
                    return;
                }

                long sakinId = Veritabani.EkleVeId(
                    @"INSERT INTO Sakinler (DaireID, KullaniciID, Ad, Soyad, Telefon, Aktif)
                      VALUES (@daire, @kullanici, @ad, @soyad, @telefon, 1)",
                    ("@daire", daire.Id),
                    ("@kullanici", hesap.Id),
                    ("@ad", _txtAd.Text.Trim()),
                    ("@soyad", _txtSoyad.Text.Trim()),
                    ("@telefon", string.IsNullOrWhiteSpace(_txtTelefon.Text) ? null : _txtTelefon.Text.Trim()));

                (bool tamam, string mesaj) = Veritabani.SakinDaireyeBagla((int)sakinId, daire.Id, hesap.Id);
                if (!tamam)
                {
                    FormIskeleti.Uyari(mesaj);
                    return;
                }

                _txtAd.Clear();
                _txtSoyad.Clear();
                _txtTelefon.Clear();
                FormIskeleti.Bilgi("Sakin kaydı oluşturuldu, daire ve giriş hesabına bağlandı.");
                Yukle();
            }
            catch (Exception ex)
            {
                FormIskeleti.Hata(ex, "Sakin kaydı oluşturulamadı");
            }
        }
    }

}

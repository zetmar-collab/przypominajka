namespace Przypominajka;

public class OknoUstawien : Form
{
    private readonly Ustawienia _u;
    private readonly ComboBox _motyw = new();
    private readonly NumericUpDown _interwal = new();
    private readonly NumericUpDown _maxDziennie = new();
    private readonly CheckBox _cisza = new();
    private readonly DateTimePicker _ciszaOd = new();
    private readonly DateTimePicker _ciszaDo = new();
    private readonly CheckBox _autostart = new();
    private readonly CheckBox _przyStarcie = new();
    private readonly NumericUpDown _autoZamk = new();
    private readonly NumericUpDown _maxImion = new();
    private readonly CheckBox _pokImieniny = new();
    private readonly CheckBox _pokUrodziny = new();
    private readonly CheckBox _pokRocznice = new();
    private readonly CheckBox _pokSwieta = new();
    private readonly Label _podsumowanie = new();

    public event EventHandler? Zapisano;

    public OknoUstawien(Ustawienia u, Motyw m)
    {
        _u = u;

        Text = "Ustawienia";
        Size = new Size(566, 690);
        AutoScroll = true;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.75f);
        Icon = Ikony.Aplikacji;

        int y = 16;

        // --- wyglad ---
        Controls.Add(Sekcja("Wygląd", ref y));
        Controls.Add(Etykieta("Motyw", y));
        _motyw.DropDownStyle = ComboBoxStyle.DropDownList;
        _motyw.Items.AddRange(new object[] { "Jasny", "Ciemny" });
        _motyw.SelectedIndex = (int)u.Motyw;
        _motyw.SetBounds(230, y - 3, 180, 24);
        Controls.Add(_motyw);
        y += 40;

        // --- czestotliwosc ---
        Controls.Add(Sekcja("Przypomnienia", ref y));

        Controls.Add(Etykieta("Pokazuj co (minut)", y));
        Ustaw(_interwal, 15, 720, u.CoIleMinut, y);
        Controls.Add(_interwal);
        y += 34;

        Controls.Add(Etykieta("Maksymalnie razy dziennie", y));
        Ustaw(_maxDziennie, 1, 30, u.MaxDziennie, y);
        Controls.Add(_maxDziennie);
        y += 34;

        Controls.Add(Etykieta("Okno znika po (sekund)", y));
        Ustaw(_autoZamk, 0, 600, u.AutoZamkniecieSekund, y);
        Controls.Add(_autoZamk);
        Controls.Add(new Label
        {
            Text = "0 = czeka na kliknięcie",
            Tag = "muted",
            Location = new Point(320, y),
            Width = 200,
            Height = 22
        });
        y += 34;

        _przyStarcie.Text = "Pokaż komunikat zaraz po uruchomieniu";
        _przyStarcie.Checked = u.PokazPrzyStarcie;
        _przyStarcie.SetBounds(230, y, 300, 22);
        Controls.Add(_przyStarcie);
        y += 34;

        // --- cisza ---
        Controls.Add(Sekcja("Godziny ciszy", ref y));
        _cisza.Text = "Nie pokazuj komunikatów w godzinach";
        _cisza.Checked = u.CiszaWlaczona;
        _cisza.SetBounds(20, y, 280, 22);
        _cisza.CheckedChanged += (_, _) => { OdswiezDostepnosc(); PrzeliczPodsumowanie(); };
        Controls.Add(_cisza);

        UstawGodzine(_ciszaOd, u.CiszaOdTs, 310, y - 3);
        UstawGodzine(_ciszaDo, u.CiszaDoTs, 410, y - 3);
        Controls.Add(_ciszaOd);
        Controls.Add(_ciszaDo);
        Controls.Add(new Label { Text = "–", Location = new Point(396, y), Width = 12, Height = 22 });
        y += 40;

        // --- co pokazywac ---
        Controls.Add(Sekcja("Co pokazywać", ref y));
        _pokImieniny.Text = "Imieniny"; _pokImieniny.Checked = u.PokazujImieniny;
        _pokUrodziny.Text = "Urodziny"; _pokUrodziny.Checked = u.PokazujUrodziny;
        _pokRocznice.Text = "Rocznice"; _pokRocznice.Checked = u.PokazujRocznice;
        _pokSwieta.Text = "Święta nietypowe"; _pokSwieta.Checked = u.PokazujSwieta;
        _pokImieniny.SetBounds(20, y, 140, 22);
        _pokUrodziny.SetBounds(170, y, 140, 22);
        _pokRocznice.SetBounds(300, y, 140, 22);
        _pokSwieta.SetBounds(20, y + 26, 200, 22);
        Controls.AddRange(new Control[] { _pokImieniny, _pokUrodziny, _pokRocznice, _pokSwieta });
        y += 60;

        Controls.Add(Etykieta("Ile imion pokazywać", y));
        Ustaw(_maxImion, 0, 50, u.MaxImion, y);
        Controls.Add(_maxImion);
        Controls.Add(new Label { Text = "0 = wszystkie", Tag = "muted", Location = new Point(320, y), Width = 160, Height = 22 });
        y += 40;

        // --- system ---
        Controls.Add(Sekcja("System", ref y));
        _autostart.Text = "Uruchamiaj razem z Windows";
        // stan czytamy z systemu - uzytkownik mogl go zmienic w Menedzerze zadan
        _autostart.Checked = Autostart.Wlaczony() || (!Autostart.WPakiecie && u.StartZSystemem);
        _autostart.SetBounds(20, y, 320, 22);
        Controls.Add(_autostart);
        y += 36;

        _podsumowanie.Location = new Point(20, y);
        _podsumowanie.Width = 500;
        _podsumowanie.Height = 40;
        _podsumowanie.Tag = "muted";
        Controls.Add(_podsumowanie);
        y += 46;

        var ok = new Button { Text = "Zapisz", Width = 110, Height = 34, Tag = "primary", FlatStyle = FlatStyle.Flat, Location = new Point(300, y) };
        var anuluj = new Button { Text = "Anuluj", Width = 110, Height = 34, FlatStyle = FlatStyle.Flat, Location = new Point(418, y) };
        ok.Click += (_, _) => Zapisz();
        anuluj.Click += (_, _) => Close();
        AcceptButton = ok; CancelButton = anuluj;
        Controls.AddRange(new Control[] { ok, anuluj });

        _interwal.ValueChanged += (_, _) => PrzeliczPodsumowanie();
        _maxDziennie.ValueChanged += (_, _) => PrzeliczPodsumowanie();
        _ciszaOd.ValueChanged += (_, _) => PrzeliczPodsumowanie();
        _ciszaDo.ValueChanged += (_, _) => PrzeliczPodsumowanie();

        m.Zastosuj(this);
        OdswiezDostepnosc();
        PrzeliczPodsumowanie();
    }

    private static void Ustaw(NumericUpDown n, int min, int max, int val, int y)
    {
        n.Minimum = min; n.Maximum = max; n.Value = Math.Clamp(val, min, max);
        n.SetBounds(230, y - 3, 80, 24);
    }

    private static void UstawGodzine(DateTimePicker p, TimeSpan t, int x, int y)
    {
        p.Format = DateTimePickerFormat.Custom;
        p.CustomFormat = "HH:mm";
        p.ShowUpDown = true;
        p.Value = DateTime.Today + t;
        p.SetBounds(x, y, 76, 24);
    }

    private static Label Etykieta(string t, int y) => new()
    {
        Text = t,
        Location = new Point(20, y),
        Width = 210,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private Label Sekcja(string t, ref int y)
    {
        var l = new Label
        {
            Text = t.ToUpperInvariant(),
            Font = new Font("Segoe UI Semibold", 8.5f),
            Location = new Point(20, y),
            Width = 400,
            Height = 20,
            Tag = "muted"
        };
        y += 26;
        return l;
    }

    private void OdswiezDostepnosc()
    {
        _ciszaOd.Enabled = _ciszaDo.Enabled = _cisza.Checked;
    }

    private void PrzeliczPodsumowanie()
    {
        var probne = new Ustawienia
        {
            CoIleMinut = (int)_interwal.Value,
            MaxDziennie = (int)_maxDziennie.Value,
            CiszaWlaczona = _cisza.Checked,
            CiszaOd = _ciszaOd.Value.ToString("HH:mm"),
            CiszaDo = _ciszaDo.Value.ToString("HH:mm")
        };
        int realnie = probne.RealnaLiczbaDziennie();
        var tekst = $"Przy tych ustawieniach komunikat pokaże się maksymalnie {realnie} razy dziennie";
        if (realnie < (int)_maxDziennie.Value)
            tekst += " — godziny ciszy i odstęp nie pozwalają na więcej.";
        else
            tekst += ".";
        _podsumowanie.Text = tekst;
    }

    private void Zapisz()
    {
        _u.Motyw = (MotywApp)_motyw.SelectedIndex;
        _u.CoIleMinut = (int)_interwal.Value;
        _u.MaxDziennie = (int)_maxDziennie.Value;
        _u.AutoZamkniecieSekund = (int)_autoZamk.Value;
        _u.PokazPrzyStarcie = _przyStarcie.Checked;
        _u.CiszaWlaczona = _cisza.Checked;
        _u.CiszaOd = _ciszaOd.Value.ToString("HH:mm");
        _u.CiszaDo = _ciszaDo.Value.ToString("HH:mm");
        _u.PokazujImieniny = _pokImieniny.Checked;
        _u.PokazujUrodziny = _pokUrodziny.Checked;
        _u.PokazujRocznice = _pokRocznice.Checked;
        _u.PokazujSwieta = _pokSwieta.Checked;
        _u.MaxImion = (int)_maxImion.Value;
        _u.StartZSystemem = _autostart.Checked;
        _u.Popraw();

        Magazyn.Zapisz("ustawienia.json", _u);

        var wynikAutostartu = Autostart.Ustaw(_u.StartZSystemem);
        var komunikat = Autostart.Komunikat(wynikAutostartu);
        if (_u.StartZSystemem && komunikat != null)
        {
            MessageBox.Show(this, komunikat, "Autostart", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _u.StartZSystemem = Autostart.Wlaczony();
            Magazyn.Zapisz("ustawienia.json", _u);
        }

        Zapisano?.Invoke(this, EventArgs.Empty);
        Close();
    }
}

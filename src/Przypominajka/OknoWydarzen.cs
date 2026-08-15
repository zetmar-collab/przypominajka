namespace Przypominajka;

/// <summary>Lista urodzin i rocznic dodanych przez uzytkownika.</summary>
public class OknoWydarzen : Form
{
    private readonly List<Wydarzenie> _wydarzenia;
    private readonly Motyw _m;
    private readonly ListView _lista = new();

    public event EventHandler? Zapisano;

    public OknoWydarzen(List<Wydarzenie> wydarzenia, Motyw m)
    {
        _wydarzenia = wydarzenia;
        _m = m;

        Text = "Urodziny i rocznice";
        Size = new Size(680, 460);
        MinimumSize = new Size(560, 360);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.75f);
        Icon = Ikony.Aplikacji;

        _lista.Dock = DockStyle.Fill;
        _lista.View = View.Details;
        _lista.FullRowSelect = true;
        _lista.GridLines = false;
        _lista.MultiSelect = false;
        _lista.HideSelection = false;
        _lista.Columns.Add("Typ", 90);
        _lista.Columns.Add("Kogo / czego dotyczy", 230);
        _lista.Columns.Add("Data", 110);
        _lista.Columns.Add("Wiek / lat", 90);
        _lista.Columns.Add("Za ile dni", 90);
        _lista.DoubleClick += (_, _) => Edytuj();

        var pasek = new Panel { Dock = DockStyle.Bottom, Height = 52 };
        var btnDodaj = Przycisk("Dodaj", 12, true);
        var btnEdytuj = Przycisk("Edytuj", 104, false);
        var btnUsun = Przycisk("Usuń", 196, false);
        var btnZamknij = Przycisk("Zamknij", 288, false);
        btnDodaj.Click += (_, _) => Dodaj();
        btnEdytuj.Click += (_, _) => Edytuj();
        btnUsun.Click += (_, _) => Usun();
        btnZamknij.Click += (_, _) => Close();
        pasek.Controls.AddRange(new Control[] { btnDodaj, btnEdytuj, btnUsun, btnZamknij });

        var info = new Label
        {
            Dock = DockStyle.Top,
            Height = 34,
            Text = "  Rok jest opcjonalny — bez niego program nie policzy wieku, ale i tak przypomni.",
            Tag = "muted",
            TextAlign = ContentAlignment.MiddleLeft
        };

        Controls.Add(_lista);
        Controls.Add(info);
        Controls.Add(pasek);

        m.Zastosuj(this);
        _lista.BackColor = m.Panel;
        _lista.ForeColor = m.Tekst;
        Odswiez();
    }

    private Button Przycisk(string tekst, int x, bool primary) => new()
    {
        Text = tekst,
        Width = 86,
        Height = 32,
        Location = new Point(x, 10),
        Tag = primary ? "primary" : null,
        FlatStyle = FlatStyle.Flat
    };

    private void Odswiez()
    {
        _lista.BeginUpdate();
        _lista.Items.Clear();
        var dzis = DateTime.Today;
        foreach (var w in _wydarzenia.OrderBy(w => w.Miesiac).ThenBy(w => w.Dzien))
        {
            var nast = w.NajblizszaData(dzis);
            var lat = nast.HasValue ? w.LiczbaLat(nast.Value) : null;
            var it = new ListViewItem(w.Typ == TypWydarzenia.Urodziny ? "Urodziny" : "Rocznica")
            {
                Tag = w
            };
            it.SubItems.Add(w.Nazwa);
            it.SubItems.Add($"{w.Dzien} {Polski.MiesiacDopelniacz(w.Miesiac)}" + (w.MaRok ? $" {w.Rok}" : ""));
            it.SubItems.Add(lat.HasValue ? Polski.LataZLiczba(lat.Value) : "—");
            int dni = nast.HasValue ? (int)(nast.Value - dzis).TotalDays : -1;
            it.SubItems.Add(dni == 0 ? "dziś!" : dni > 0 ? Polski.Dni(dni) : "—");
            if (dni == 0) it.Font = new Font(_lista.Font, FontStyle.Bold);
            _lista.Items.Add(it);
        }
        _lista.EndUpdate();
    }

    private void Dodaj()
    {
        using var d = new OknoEdycjiWydarzenia(new Wydarzenie(), _m);
        if (d.ShowDialog(this) == DialogResult.OK)
        {
            _wydarzenia.Add(d.Wynik);
            Zapisz();
        }
    }

    private void Edytuj()
    {
        if (_lista.SelectedItems.Count == 0) return;
        var w = (Wydarzenie)_lista.SelectedItems[0].Tag!;
        using var d = new OknoEdycjiWydarzenia(w, _m);
        if (d.ShowDialog(this) == DialogResult.OK)
        {
            var i = _wydarzenia.FindIndex(x => x.Id == w.Id);
            if (i >= 0) _wydarzenia[i] = d.Wynik;
            Zapisz();
        }
    }

    private void Usun()
    {
        if (_lista.SelectedItems.Count == 0) return;
        var w = (Wydarzenie)_lista.SelectedItems[0].Tag!;
        if (MessageBox.Show(this, $"Usunąć „{w.Nazwa}”?", "Potwierdzenie",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _wydarzenia.RemoveAll(x => x.Id == w.Id);
        Zapisz();
    }

    private void Zapisz()
    {
        Magazyn.Zapisz("wydarzenia.json", _wydarzenia);
        Odswiez();
        Zapisano?.Invoke(this, EventArgs.Empty);
    }
}

public class OknoEdycjiWydarzenia : Form
{
    public Wydarzenie Wynik { get; private set; }

    private readonly ComboBox _typ = new();
    private readonly TextBox _nazwa = new();
    private readonly DateTimePicker _data = new();
    private readonly CheckBox _bezRoku = new();
    private readonly TextBox _notatka = new();

    public OknoEdycjiWydarzenia(Wydarzenie zrodlo, Motyw m)
    {
        Wynik = zrodlo;

        Text = string.IsNullOrEmpty(zrodlo.Nazwa) ? "Nowe wydarzenie" : "Edycja wydarzenia";
        Size = new Size(430, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.75f);
        Icon = Ikony.Aplikacji;

        int y = 18;
        Controls.Add(Etykieta("Typ", y));
        _typ.DropDownStyle = ComboBoxStyle.DropDownList;
        _typ.Items.AddRange(new object[] { "Urodziny", "Rocznica" });
        _typ.SelectedIndex = (int)zrodlo.Typ;
        _typ.SetBounds(140, y - 3, 250, 24);
        Controls.Add(_typ);

        y += 38;
        Controls.Add(Etykieta("Kogo/czego dotyczy", y));
        _nazwa.Text = zrodlo.Nazwa;
        _nazwa.SetBounds(140, y - 3, 250, 24);
        Controls.Add(_nazwa);

        y += 38;
        Controls.Add(Etykieta("Data", y));
        _data.Format = DateTimePickerFormat.Custom;
        _data.CustomFormat = "d MMMM yyyy";
        _data.SetBounds(140, y - 3, 250, 24);
        _data.MinDate = new DateTime(1900, 1, 1);
        _data.MaxDate = new DateTime(2100, 12, 31);
        _data.Value = zrodlo.MaRok
            ? BezpiecznaData(zrodlo.Rok!.Value, zrodlo.Miesiac, zrodlo.Dzien)
            : BezpiecznaData(2000, zrodlo.Miesiac, zrodlo.Dzien);
        Controls.Add(_data);

        y += 34;
        _bezRoku.Text = "Nie znam roku (nie licz wieku)";
        _bezRoku.Checked = !zrodlo.MaRok && !string.IsNullOrEmpty(zrodlo.Nazwa);
        _bezRoku.SetBounds(140, y, 250, 22);
        Controls.Add(_bezRoku);

        y += 34;
        Controls.Add(Etykieta("Notatka", y));
        _notatka.Text = zrodlo.Notatka;
        _notatka.SetBounds(140, y - 3, 250, 24);
        Controls.Add(_notatka);

        var ok = new Button { Text = "Zapisz", Width = 100, Height = 32, Tag = "primary", FlatStyle = FlatStyle.Flat };
        var anuluj = new Button { Text = "Anuluj", Width = 100, Height = 32, FlatStyle = FlatStyle.Flat };
        ok.Location = new Point(180, y + 40);
        anuluj.Location = new Point(288, y + 40);
        ok.Click += (_, _) => Zatwierdz();
        anuluj.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        AcceptButton = ok;
        CancelButton = anuluj;
        Controls.AddRange(new Control[] { ok, anuluj });

        m.Zastosuj(this);
    }

    private static DateTime BezpiecznaData(int rok, int mies, int dzien)
    {
        mies = Math.Clamp(mies, 1, 12);
        dzien = Math.Clamp(dzien, 1, DateTime.DaysInMonth(rok, mies));
        return new DateTime(rok, mies, dzien);
    }

    private static Label Etykieta(string t, int y) => new()
    {
        Text = t,
        Location = new Point(18, y),
        Width = 120,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft
    };

    private void Zatwierdz()
    {
        if (string.IsNullOrWhiteSpace(_nazwa.Text))
        {
            MessageBox.Show(this, "Podaj, kogo lub czego dotyczy wydarzenie.", "Brak nazwy",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _nazwa.Focus();
            return;
        }

        Wynik = new Wydarzenie
        {
            Id = Wynik.Id,
            Typ = (TypWydarzenia)_typ.SelectedIndex,
            Nazwa = _nazwa.Text.Trim(),
            Dzien = _data.Value.Day,
            Miesiac = _data.Value.Month,
            Rok = _bezRoku.Checked ? null : _data.Value.Year,
            Notatka = _notatka.Text.Trim()
        };

        if (!_bezRoku.Checked && _data.Value.Date > DateTime.Today)
        {
            var odp = MessageBox.Show(this,
                "Data jest w przyszłości — wiek nie będzie liczony do czasu jej nadejścia. Zapisać mimo to?",
                "Data z przyszłości", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (odp != DialogResult.Yes) return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

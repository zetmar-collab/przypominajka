namespace Przypominajka;

/// <summary>Wlasny kalendarz miesieczny z podgladem dnia.</summary>
public class OknoKalendarza : Form
{
    private readonly Ustawienia _u;
    private readonly List<Wydarzenie> _wydarzenia;
    private readonly Motyw _m;

    private DateTime _biezacyMiesiac;
    private DateTime _wybranyDzien = DateTime.Today;

    private readonly Label _tytul = new();
    private readonly TableLayoutPanel _siatka = new();
    private readonly FlowLayoutPanel _szczegoly = new();

    public OknoKalendarza(Ustawienia u, List<Wydarzenie> wydarzenia, Motyw m)
    {
        _u = u;
        _wydarzenia = wydarzenia;
        _m = m;
        _biezacyMiesiac = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        Text = "Kalendarz";
        Size = new Size(1000, 660);
        MinimumSize = new Size(860, 560);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.75f);
        Icon = Ikony.Aplikacji;
        BackColor = m.Tlo;
        ForeColor = m.Tekst;

        // pasek nawigacji
        var pasek = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = m.Tlo };
        var poprz = NawPrzycisk("◀", 12);
        var nast = NawPrzycisk("▶", 52);
        var dzis = new Button
        {
            Text = "Dziś",
            Width = 70,
            Height = 30,
            Location = new Point(96, 11),
            FlatStyle = FlatStyle.Flat,
            BackColor = m.Panel,
            ForeColor = m.Tekst,
            Cursor = Cursors.Hand
        };
        dzis.FlatAppearance.BorderColor = m.Ramka;
        poprz.Click += (_, _) => { _biezacyMiesiac = _biezacyMiesiac.AddMonths(-1); Rysuj(); };
        nast.Click += (_, _) => { _biezacyMiesiac = _biezacyMiesiac.AddMonths(1); Rysuj(); };
        dzis.Click += (_, _) =>
        {
            _biezacyMiesiac = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _wybranyDzien = DateTime.Today;
            Rysuj();
        };

        _tytul.Font = new Font("Segoe UI Semibold", 13f);
        _tytul.Location = new Point(186, 14);
        _tytul.AutoSize = true;
        _tytul.ForeColor = m.Tekst;
        _tytul.BackColor = Color.Transparent;

        pasek.Controls.AddRange(new Control[] { poprz, nast, dzis, _tytul });

        // panel szczegolow po prawej
        var prawy = new Panel { Dock = DockStyle.Right, Width = 320, BackColor = m.Panel, Padding = new Padding(1) };
        _szczegoly.Dock = DockStyle.Fill;
        _szczegoly.FlowDirection = FlowDirection.TopDown;
        _szczegoly.WrapContents = false;
        _szczegoly.AutoScroll = true;
        _szczegoly.BackColor = m.Panel;
        _szczegoly.Padding = new Padding(16, 14, 8, 14);
        prawy.Controls.Add(_szczegoly);

        // siatka dni
        _siatka.Dock = DockStyle.Fill;
        _siatka.ColumnCount = 7;
        _siatka.RowCount = 7;
        _siatka.BackColor = m.Tlo;
        _siatka.Padding = new Padding(8);
        for (int i = 0; i < 7; i++) _siatka.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
        _siatka.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        for (int i = 0; i < 6; i++) _siatka.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6));

        Controls.Add(_siatka);
        Controls.Add(prawy);
        Controls.Add(pasek);

        Rysuj();
    }

    private Button NawPrzycisk(string t, int x) => new()
    {
        Text = t,
        Width = 34,
        Height = 30,
        Location = new Point(x, 11),
        FlatStyle = FlatStyle.Flat,
        BackColor = _m.Panel,
        ForeColor = _m.Tekst,
        Cursor = Cursors.Hand,
        FlatAppearance = { BorderColor = _m.Ramka }
    };

    private void Rysuj()
    {
        _tytul.Text = $"{Polski.MiesiacMianownik(_biezacyMiesiac.Month)} {_biezacyMiesiac.Year}";

        _siatka.SuspendLayout();
        _siatka.Controls.Clear();

        string[] naglowki = { "pon", "wt", "śr", "czw", "pt", "sob", "niedz" };
        for (int i = 0; i < 7; i++)
        {
            _siatka.Controls.Add(new Label
            {
                Text = naglowki[i].ToUpperInvariant(),
                Font = new Font("Segoe UI Semibold", 8f),
                ForeColor = _m.TekstSlaby,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            }, i, 0);
        }

        int przesuniecie = ((int)_biezacyMiesiac.DayOfWeek + 6) % 7;
        var start = _biezacyMiesiac.AddDays(-przesuniecie);

        for (int tydz = 0; tydz < 6; tydz++)
        {
            for (int dzn = 0; dzn < 7; dzn++)
            {
                var data = start.AddDays(tydz * 7 + dzn);
                _siatka.Controls.Add(KomorkaDnia(data), dzn, tydz + 1);
            }
        }

        _siatka.ResumeLayout();
        PokazSzczegoly(_wybranyDzien);
    }

    private Control KomorkaDnia(DateTime data)
    {
        bool wMiesiacu = data.Month == _biezacyMiesiac.Month;
        bool dzis = data.Date == DateTime.Today;
        bool wybrany = data.Date == _wybranyDzien.Date;

        var poz = Dzien.Zbierz(data, _u, _wydarzenia, respektujFiltry: false);
        bool maUrodziny = poz.Any(p => p.Sekcja is Sekcja.Urodziny or Sekcja.Rocznice);

        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(2),
            BackColor = wybrany ? _m.Podswietlenie : _m.Panel,
            Cursor = Cursors.Hand,
            Tag = data
        };

        var numer = new Label
        {
            Text = data.Day.ToString(),
            Font = new Font("Segoe UI Semibold", dzis ? 12f : 10.5f),
            ForeColor = !wMiesiacu ? _m.TekstSlaby : (dzis ? _m.Akcent : _m.Tekst),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(7, 5)
        };

        var imiona = Kalendarz.Imieniny(data);
        var podpis = new Label
        {
            Text = imiona.Count > 0 ? string.Join(", ", imiona.Take(3)) : "",
            Font = new Font("Segoe UI", 7.5f),
            ForeColor = wMiesiacu ? _m.TekstSlaby : Color.FromArgb(140, _m.TekstSlaby),
            BackColor = Color.Transparent,
            Location = new Point(7, 26),
            AutoEllipsis = true
        };

        panel.Controls.Add(numer);
        panel.Controls.Add(podpis);
        panel.Resize += (_, _) =>
        {
            podpis.Width = Math.Max(20, panel.Width - 12);
            podpis.Height = Math.Max(12, panel.Height - 32);
        };

        if (maUrodziny)
        {
            var kropka = new Label
            {
                Text = "●",
                ForeColor = Color.FromArgb(220, 38, 38),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(panel.Width - 20, 5)
            };
            panel.Controls.Add(kropka);
            kropka.BringToFront();
            panel.Resize += (_, _) => kropka.Location = new Point(panel.Width - 20, 5);
        }

        void Klik(object? s, EventArgs e)
        {
            _wybranyDzien = data;
            if (!wMiesiacu) _biezacyMiesiac = new DateTime(data.Year, data.Month, 1);
            Rysuj();
        }

        panel.Click += Klik;
        numer.Click += Klik;
        podpis.Click += Klik;
        panel.Paint += (s, e) =>
        {
            using var pen = new Pen(dzis ? _m.Akcent : _m.Ramka, dzis ? 2 : 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };

        return panel;
    }

    private void PokazSzczegoly(DateTime data)
    {
        _szczegoly.SuspendLayout();
        _szczegoly.Controls.Clear();

        _szczegoly.Controls.Add(new Label
        {
            Text = Polski.DataDluga(data),
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = _m.Tekst,
            AutoSize = true,
            MaximumSize = new Size(280, 0),
            Margin = new Padding(0, 0, 0, 10)
        });

        var poz = Dzien.Zbierz(data, _u, _wydarzenia, respektujFiltry: false);
        if (poz.Count == 0)
        {
            _szczegoly.Controls.Add(new Label
            {
                Text = "Brak wydarzeń tego dnia.",
                ForeColor = _m.TekstSlaby,
                AutoSize = true
            });
        }

        foreach (var grupa in poz.GroupBy(p => p.Sekcja).OrderBy(g => (int)g.Key))
        {
            _szczegoly.Controls.Add(new Label
            {
                Text = $"{Dzien.IkonaSekcji(grupa.Key)} {Dzien.NazwaSekcji(grupa.Key).ToUpperInvariant()}",
                Font = new Font("Segoe UI Semibold", 8.5f),
                ForeColor = Dzien.KolorSekcji(grupa.Key),
                AutoSize = true,
                Margin = new Padding(0, 12, 0, 4)
            });

            foreach (var p in grupa)
            {
                _szczegoly.Controls.Add(new Label
                {
                    Text = string.IsNullOrEmpty(p.Podtekst) ? p.Tekst : $"{p.Tekst} — {p.Podtekst}",
                    ForeColor = _m.Tekst,
                    Font = new Font("Segoe UI", 9.5f),
                    MaximumSize = new Size(276, 0),
                    AutoSize = true,
                    Margin = new Padding(0, 1, 0, 3)
                });
            }
        }

        var dodaj = new Button
        {
            Text = "Dodaj wydarzenie tego dnia",
            Width = 260,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = _m.Akcent,
            ForeColor = _m.AkcentTekst,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 18, 0, 0)
        };
        dodaj.FlatAppearance.BorderColor = _m.Akcent;
        dodaj.Click += (_, _) =>
        {
            var wzor = new Wydarzenie { Dzien = data.Day, Miesiac = data.Month, Rok = data.Year };
            using var d = new OknoEdycjiWydarzenia(wzor, _m);
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                _wydarzenia.Add(d.Wynik);
                Magazyn.Zapisz("wydarzenia.json", _wydarzenia);
                Rysuj();
            }
        };
        _szczegoly.Controls.Add(dodaj);

        _szczegoly.ResumeLayout();
    }

    public void Odswiez() => Rysuj();
}

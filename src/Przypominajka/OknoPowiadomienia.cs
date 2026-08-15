using System.Drawing.Drawing2D;

namespace Przypominajka;

/// <summary>Okno przypomnienia w prawym dolnym rogu ekranu.</summary>
public class OknoPowiadomienia : Form
{
    private const int WysNaglowka = 62;
    private const int WysStopki = 88;

    private readonly Motyw _m;
    private readonly Ustawienia _u;
    private readonly System.Windows.Forms.Timer _autoZamkniecie = new();
    private int _pozostaloSek;
    private readonly Label _lblOdliczanie = new();

    public bool WyciszDzis { get; private set; }
    public event EventHandler? OtworzKalendarz;

    public OknoPowiadomienia(DateTime data, List<Pozycja> pozycje, Ustawienia u, Motyw m)
    {
        _m = m;
        _u = u;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = m.Panel;
        ForeColor = m.Tekst;
        Font = new Font("Segoe UI", 9.75f);
        Width = 420;
        Padding = new Padding(1);
        KeyPreview = true;

        var naglowek = BudujNaglowek(data);
        var stopka = BudujStopke();
        var tresc = BudujTresc(pozycje);

        // wysokosc liczymy z realnej zawartosci - inaczej okno potrafi miec zerowa wysokosc
        int hTresc = Math.Clamp(tresc.PreferredSize.Height + 8, 70, 420);
        tresc.AutoSize = false;
        tresc.MaximumSize = Size.Empty;
        tresc.Dock = DockStyle.Fill;
        stopka.Dock = DockStyle.Bottom;
        naglowek.Dock = DockStyle.Top;

        Height = WysNaglowka + hTresc + WysStopki;

        Controls.Add(tresc);
        Controls.Add(stopka);
        Controls.Add(naglowek);

        UstawPozycje();

        if (u.AutoZamkniecieSekund > 0)
        {
            _pozostaloSek = u.AutoZamkniecieSekund;
            _autoZamkniecie.Interval = 1000;
            _autoZamkniecie.Tick += (_, _) =>
            {
                _pozostaloSek--;
                _lblOdliczanie.Text = $"zamknie się za {_pozostaloSek} s";
                if (_pozostaloSek <= 0) { _autoZamkniecie.Stop(); Close(); }
            };
            _autoZamkniecie.Start();
        }

        MouseEnter += (_, _) => _autoZamkniecie.Stop();
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
    }

    private Panel BudujNaglowek(DateTime data)
    {
        var panel = new Panel { Height = WysNaglowka, BackColor = _m.Akcent, Width = Width };

        var tytul = new Label
        {
            Text = "Przypominajka",
            Font = new Font("Segoe UI Semibold", 11f),
            ForeColor = _m.AkcentTekst,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(16, 10)
        };
        var podtytul = new Label
        {
            Text = Polski.DataDluga(data),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(220, 235, 255),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(16, 32)
        };
        var zamknij = new Label
        {
            Text = "✕",
            Font = new Font("Segoe UI", 12f),
            ForeColor = _m.AkcentTekst,
            BackColor = Color.Transparent,
            AutoSize = true,
            Cursor = Cursors.Hand,
            Location = new Point(Width - 38, 12)
        };
        zamknij.Click += (_, _) => Close();

        panel.Controls.AddRange(new Control[] { tytul, podtytul, zamknij });
        return panel;
    }

    private FlowLayoutPanel BudujTresc(List<Pozycja> pozycje)
    {
        var host = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = _m.Panel,
            Padding = new Padding(16, 12, 8, 8),
            Width = Width,
            MaximumSize = new Size(Width, 420),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        if (pozycje.Count == 0)
        {
            host.Controls.Add(new Label
            {
                Text = "Dziś nie ma nic do przypomnienia.",
                ForeColor = _m.TekstSlaby,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 12)
            });
            return host;
        }

        foreach (var grupa in pozycje.GroupBy(p => p.Sekcja).OrderBy(g => (int)g.Key))
        {
            host.Controls.Add(new Label
            {
                Text = $"{Dzien.IkonaSekcji(grupa.Key)} {Dzien.NazwaSekcji(grupa.Key).ToUpperInvariant()}",
                Font = new Font("Segoe UI Semibold", 8.5f),
                ForeColor = Dzien.KolorSekcji(grupa.Key),
                AutoSize = true,
                Margin = new Padding(0, 10, 0, 4)
            });

            foreach (var p in grupa)
            {
                var wiersz = new Label
                {
                    Text = string.IsNullOrEmpty(p.Podtekst) ? p.Tekst : $"{p.Tekst} — {p.Podtekst}",
                    Font = grupa.Key is Sekcja.Urodziny or Sekcja.Rocznice
                        ? new Font("Segoe UI Semibold", 10f)
                        : new Font("Segoe UI", 10f),
                    ForeColor = _m.Tekst,
                    MaximumSize = new Size(Width - 40, 0),
                    AutoSize = true,
                    Margin = new Padding(2, 1, 0, 2)
                };
                host.Controls.Add(wiersz);
            }
        }

        return host;
    }

    private Panel BudujStopke()
    {
        var panel = new Panel { Height = WysStopki, Width = Width, BackColor = _m.Tlo };

        var btnWycisz = new Button
        {
            Text = "Nie pokazuj więcej dziś",
            Width = 192,
            Height = 34,
            Location = new Point(16, 14),
            FlatStyle = FlatStyle.Flat,
            BackColor = _m.Akcent,
            ForeColor = _m.AkcentTekst,
            Cursor = Cursors.Hand
        };
        btnWycisz.FlatAppearance.BorderColor = _m.Akcent;
        btnWycisz.Click += (_, _) => { WyciszDzis = true; Close(); };

        var btnKalendarz = new Button
        {
            Text = "Kalendarz",
            Width = 92,
            Height = 34,
            Location = new Point(216, 14),
            FlatStyle = FlatStyle.Flat,
            BackColor = _m.Panel,
            ForeColor = _m.Tekst,
            Cursor = Cursors.Hand
        };
        btnKalendarz.FlatAppearance.BorderColor = _m.Ramka;
        btnKalendarz.Click += (_, _) => { OtworzKalendarz?.Invoke(this, EventArgs.Empty); Close(); };

        var btnZamknij = new Button
        {
            Text = "Zamknij",
            Width = 82,
            Height = 34,
            Location = new Point(316, 14),
            FlatStyle = FlatStyle.Flat,
            BackColor = _m.Panel,
            ForeColor = _m.Tekst,
            Cursor = Cursors.Hand
        };
        btnZamknij.FlatAppearance.BorderColor = _m.Ramka;
        btnZamknij.Click += (_, _) => Close();

        _lblOdliczanie.Text = _u.AutoZamkniecieSekund > 0
            ? $"zamknie się za {_u.AutoZamkniecieSekund} s"
            : "";
        _lblOdliczanie.ForeColor = _m.TekstSlaby;
        _lblOdliczanie.Font = new Font("Segoe UI", 8f);
        _lblOdliczanie.AutoSize = true;
        _lblOdliczanie.Location = new Point(18, 56);
        _lblOdliczanie.BackColor = Color.Transparent;

        panel.Controls.AddRange(new Control[] { btnWycisz, btnKalendarz, btnZamknij, _lblOdliczanie });
        return panel;
    }

    private void UstawPozycje()
    {
        var ekran = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Height = Math.Clamp(Height, 200, ekran.Height - 60);
        Location = new Point(ekran.Right - Width - 16, ekran.Bottom - Height - 16);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UstawPozycje();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(_m.Ramka);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    /// <summary>Pokaz bez kradziezy fokusu z aktywnego okna.</summary>
    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE
            cp.ExStyle |= 0x00000080;   // WS_EX_TOOLWINDOW
            return cp;
        }
    }
}

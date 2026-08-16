using Microsoft.Win32;

namespace Przypominajka;

/// <summary>Rdzen aplikacji: ikona w zasobniku + harmonogram przypomnien.</summary>
public class AplikacjaTray : ApplicationContext
{
    private readonly NotifyIcon _tray = new();
    private readonly System.Windows.Forms.Timer _tik = new();

    private Ustawienia _u;
    private Stan _stan;
    private List<Wydarzenie> _wydarzenia;

    private OknoPowiadomienia? _okno;
    private OknoKalendarza? _kalendarz;

    private Motyw M => Motyw.Dla(_u.Motyw);

    public AplikacjaTray(bool otworzKalendarz = false, bool otworzUstawienia = false)
    {
        Kalendarz.Zaladuj();

        _u = Magazyn.Wczytaj<Ustawienia>("ustawienia.json");
        _u.Popraw();
        _stan = Magazyn.Wczytaj<Stan>("stan.json");
        _wydarzenia = Magazyn.Wczytaj<List<Wydarzenie>>("wydarzenia.json") ?? new();

        _stan.ZresetujJesliNowyDzien(DateTime.Now);

        // pierwsze uruchomienie - ustaw autostart zgodnie z ustawieniem
        Autostart.Ustaw(_u.StartZSystemem);

        BudujTray();

        _tik.Interval = 20_000;               // krotki tik: przetrwa uspienie/wybudzenie
        _tik.Tick += (_, _) => Sprawdz();
        _tik.Start();

        SystemEvents.PowerModeChanged += (_, e) =>
        {
            if (e.Mode == PowerModes.Resume) Sprawdz();
        };
        SystemEvents.TimeChanged += (_, _) => Sprawdz();

        if (_u.PokazPrzyStarcie)
            _stan.NastepnePokazanie = DateTime.Now;

        Sprawdz();

        if (otworzKalendarz) OtworzKalendarz();
        if (otworzUstawienia) OtworzUstawienia();
    }

    // ---------- tray ----------

    private void BudujTray()
    {
        _tray.Icon = Ikony.Aplikacji;
        _tray.Visible = true;
        _tray.Text = App.Nazwa;
        _tray.DoubleClick += (_, _) => PokazTeraz(reczne: true);

        var menu = new ContextMenuStrip { Font = new Font("Segoe UI", 9.5f) };
        menu.Items.Add("Pokaż dzisiejsze", null, (_, _) => PokazTeraz(reczne: true));
        menu.Items.Add("Kalendarz…", null, (_, _) => OtworzKalendarz());
        menu.Items.Add("Urodziny i rocznice…", null, (_, _) => OtworzWydarzenia());
        menu.Items.Add(new ToolStripSeparator());

        var wznow = new ToolStripMenuItem("Wznów przypomnienia dziś", null, (_, _) =>
        {
            _stan.WyciszoneDzis = false;
            _stan.NastepnePokazanie = DateTime.Now;
            ZapiszStan();
            Sprawdz();
        });
        menu.Items.Add(wznow);

        menu.Items.Add("Ustawienia…", null, (_, _) => OtworzUstawienia());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("O programie", null, (_, _) => OProgramie());
        menu.Items.Add("Zakończ", null, (_, _) => Zakoncz());

        menu.Opening += (_, _) =>
        {
            wznow.Visible = _stan.WyciszoneDzis;
            _tray.Text = SkrocTooltip(Dzien.Podsumowanie(DateTime.Today, _u, _wydarzenia));
        };

        _tray.ContextMenuStrip = menu;
        _tray.Text = SkrocTooltip(Dzien.Podsumowanie(DateTime.Today, _u, _wydarzenia));
    }

    private static string SkrocTooltip(string s)
    {
        var t = App.Nazwa + " — " + s;
        return t.Length > 62 ? t[..59] + "…" : t;
    }

    // ---------- harmonogram ----------

    private void Sprawdz()
    {
        var teraz = DateTime.Now;

        bool nowyDzien = _stan.Data != teraz.ToString("yyyy-MM-dd");
        _stan.ZresetujJesliNowyDzien(teraz);
        if (nowyDzien)
        {
            _stan.NastepnePokazanie = _u.WCiszy(teraz) ? _u.KoniecCiszy(teraz) : teraz;
            _kalendarz?.Odswiez();
        }

        if (_stan.WyciszoneDzis) { ZapiszStan(); return; }
        if (_stan.PokazanDzis >= _u.MaxDziennie) { ZapiszStan(); return; }

        if (_u.WCiszy(teraz))
        {
            _stan.NastepnePokazanie = _u.KoniecCiszy(teraz);
            ZapiszStan();
            return;
        }

        _stan.NastepnePokazanie ??= teraz;

        if (teraz >= _stan.NastepnePokazanie.Value)
        {
            Pokaz();
            _stan.PokazanDzis++;
            _stan.NastepnePokazanie = teraz.AddMinutes(_u.CoIleMinut);
        }

        ZapiszStan();
    }

    private void Pokaz()
    {
        var pozycje = Dzien.Zbierz(DateTime.Today, _u, _wydarzenia);
        if (pozycje.Count == 0) return;          // nic do pokazania - nie zawracamy glowy
        PokazOkno(pozycje);
    }

    private void PokazTeraz(bool reczne)
    {
        var pozycje = Dzien.Zbierz(DateTime.Today, _u, _wydarzenia);
        PokazOkno(pozycje);
        if (!reczne) _stan.PokazanDzis++;
    }

    private void PokazOkno(List<Pozycja> pozycje)
    {
        if (_okno is { IsDisposed: false })
        {
            _okno.Close();
            _okno = null;
        }

        _okno = new OknoPowiadomienia(DateTime.Today, pozycje, _u, M);
        _okno.OtworzKalendarz += (_, _) => OtworzKalendarz();
        _okno.FormClosed += (_, _) =>
        {
            if (_okno?.WyciszDzis == true)
            {
                _stan.WyciszoneDzis = true;
                ZapiszStan();
                _tray.ShowBalloonTip(3000, App.Nazwa,
                    "Nie pokażę już nic do końca dnia. Jutro wracam.", ToolTipIcon.Info);
            }
            _okno = null;
        };
        _okno.Show();
    }

    // ---------- okna ----------

    private void OtworzKalendarz()
    {
        if (_kalendarz is { IsDisposed: false })
        {
            _kalendarz.Odswiez();
            _kalendarz.WindowState = FormWindowState.Normal;
            _kalendarz.Activate();
            return;
        }
        _kalendarz = new OknoKalendarza(_u, _wydarzenia, M);
        _kalendarz.FormClosed += (_, _) => _kalendarz = null;
        _kalendarz.Show();
    }

    private void OtworzWydarzenia()
    {
        using var f = new OknoWydarzen(_wydarzenia, M);
        f.Zapisano += (_, _) =>
        {
            _kalendarz?.Odswiez();
            _tray.Text = SkrocTooltip(Dzien.Podsumowanie(DateTime.Today, _u, _wydarzenia));
        };
        f.ShowDialog();
    }

    private void OtworzUstawienia()
    {
        using var f = new OknoUstawien(_u, M);
        f.Zapisano += (_, _) =>
        {
            // nowy interwal liczymy od teraz, zeby zmiana byla odczuwalna od razu
            _stan.NastepnePokazanie = DateTime.Now.AddMinutes(_u.CoIleMinut);
            ZapiszStan();

            if (_kalendarz is { IsDisposed: false })
            {
                _kalendarz.Close();
                _kalendarz = null;
                OtworzKalendarz();
            }
            _tray.Text = SkrocTooltip(Dzien.Podsumowanie(DateTime.Today, _u, _wydarzenia));
        };
        f.ShowDialog();
    }

    private void OProgramie()
    {
        MessageBox.Show(
            $"{App.Nazwa} {App.Wersja}\n" +
            $"{App.Wydawca}\n\n" +
            "Przypomina o imieninach, urodzinach, rocznicach i świętach nietypowych.\n\n" +
            $"Baza: {Kalendarz.DniImienin} dni imienin, {Kalendarz.DniSwiat} dni ze świętami nietypowymi.\n" +
            "Źródło danych: kalbi.pl (kalendarz imienin, kalendarz świąt nietypowych).\n\n" +
            $"Wersja: {(Autostart.WPakiecie ? "Microsoft Store (MSIX)" : "przenośna")}\n" +
            $"Ustawienia i dane: {Magazyn.Katalog}",
            "O programie", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ZapiszStan() => Magazyn.Zapisz("stan.json", _stan);

    private void Zakoncz()
    {
        _tik.Stop();
        ZapiszStan();
        _tray.Visible = false;
        _tray.Dispose();
        ExitThread();
    }
}

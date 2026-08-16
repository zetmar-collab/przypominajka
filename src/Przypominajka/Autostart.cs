using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Text;

namespace Przypominajka;

/// <summary>
/// Autostart dziala dwutorowo:
///  - wersja MSIX (Microsoft Store) - przez StartupTask zadeklarowany w manifescie,
///    bo wpisy w HKCU\...\Run sa w kontenerze MSIX wirtualizowane i Windows ich nie honoruje;
///  - wersja przenosna (.exe z GitHuba) - klasyczny wpis w rejestrze.
/// </summary>
public static class Autostart
{
    private const string Klucz = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Nazwa = "ImieninyIRocznice";
    private const string NazwaStara = "Przypominajka";
    public const string IdZadania = "ImieninyIRocznicePrzypomnienia";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int length, StringBuilder? name);

    private const int ERROR_INSUFFICIENT_BUFFER = 122;

    private static bool? _wPakiecie;

    /// <summary>Czy aplikacja dziala jako pakiet MSIX (ze Sklepu).</summary>
    public static bool WPakiecie
    {
        get
        {
            if (_wPakiecie.HasValue) return _wPakiecie.Value;
            try
            {
                int len = 0;
                int wynik = GetCurrentPackageFullName(ref len, null);
                _wPakiecie = wynik == ERROR_INSUFFICIENT_BUFFER;
            }
            catch { _wPakiecie = false; }
            return _wPakiecie.Value;
        }
    }

    public static string SciezkaExe
    {
        get
        {
            var p = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(p)) return p;
            return Path.Combine(AppContext.BaseDirectory, "Przypominajka.exe");
        }
    }

    /// <summary>Wynik proby zmiany ustawienia autostartu.</summary>
    public enum Wynik { Ok, ZablokowanePrzezUzytkownika, ZablokowanePrzezPolityke, Blad }

    public static Wynik Ustaw(bool wlacz)
    {
        return WPakiecie ? UstawWPakiecie(wlacz) : UstawWRejestrze(wlacz);
    }

    public static bool Wlaczony()
    {
        if (WPakiecie)
        {
            var stan = StanZadania();
            return stan is Windows.ApplicationModel.StartupTaskState.Enabled
                        or Windows.ApplicationModel.StartupTaskState.EnabledByPolicy;
        }

        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Klucz, false);
            return k?.GetValue(Nazwa) != null;
        }
        catch { return false; }
    }

    // ---------- MSIX ----------

    private static Windows.ApplicationModel.StartupTask? Zadanie()
    {
        try
        {
            return Windows.ApplicationModel.StartupTask.GetAsync(IdZadania)
                .AsTask().GetAwaiter().GetResult();
        }
        catch { return null; }
    }

    private static Windows.ApplicationModel.StartupTaskState? StanZadania()
    {
        try { return Zadanie()?.State; }
        catch { return null; }
    }

    private static Wynik UstawWPakiecie(bool wlacz)
    {
        var z = Zadanie();
        if (z == null) return Wynik.Blad;

        try
        {
            if (!wlacz)
            {
                if (z.State is Windows.ApplicationModel.StartupTaskState.Enabled)
                    z.Disable();
                return Wynik.Ok;
            }

            var stan = z.RequestEnableAsync().AsTask().GetAwaiter().GetResult();
            return stan switch
            {
                Windows.ApplicationModel.StartupTaskState.Enabled => Wynik.Ok,
                Windows.ApplicationModel.StartupTaskState.EnabledByPolicy => Wynik.Ok,
                Windows.ApplicationModel.StartupTaskState.DisabledByUser => Wynik.ZablokowanePrzezUzytkownika,
                Windows.ApplicationModel.StartupTaskState.DisabledByPolicy => Wynik.ZablokowanePrzezPolityke,
                _ => Wynik.Blad
            };
        }
        catch { return Wynik.Blad; }
    }

    // ---------- wersja przenosna ----------

    private static Wynik UstawWRejestrze(bool wlacz)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Klucz, true);
            if (k == null) return Wynik.Blad;

            if (k.GetValue(NazwaStara) != null) k.DeleteValue(NazwaStara, false);

            if (wlacz) k.SetValue(Nazwa, $"\"{SciezkaExe}\"");
            else if (k.GetValue(Nazwa) != null) k.DeleteValue(Nazwa, false);

            return Wynik.Ok;
        }
        catch { return Wynik.Blad; }
    }

    /// <summary>Komunikat dla uzytkownika, gdy Windows nie pozwolil wlaczyc autostartu.</summary>
    public static string? Komunikat(Wynik w) => w switch
    {
        Wynik.ZablokowanePrzezUzytkownika =>
            "Autostart został wcześniej wyłączony ręcznie w Windows i program nie może go włączyć sam.\n\n" +
            "Włącz go w: Menedżer zadań → Aplikacje autostartu → Imieniny i Rocznice → Włącz.",
        Wynik.ZablokowanePrzezPolityke =>
            "Autostart jest zablokowany przez zasady grupy na tym komputerze.",
        Wynik.Blad =>
            "Nie udało się zmienić ustawienia autostartu.",
        _ => null
    };
}

public static class Ikony
{
    private static Icon? _app;

    public static Icon Aplikacji
    {
        get
        {
            if (_app != null) return _app;
            try
            {
                var exe = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exe))
                {
                    var ico = Icon.ExtractAssociatedIcon(exe);
                    if (ico != null) return _app = ico;
                }
            }
            catch { /* fallback ponizej */ }
            return _app = SystemIcons.Application;
        }
    }
}

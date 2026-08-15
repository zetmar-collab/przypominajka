using Microsoft.Win32;

namespace Przypominajka;

public static class Autostart
{
    private const string Klucz = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Nazwa = "Przypominajka";

    public static string SciezkaExe
    {
        get
        {
            var p = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(p)) return p;
            return Path.Combine(AppContext.BaseDirectory, "Przypominajka.exe");
        }
    }

    public static void Ustaw(bool wlacz)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Klucz, true);
            if (k == null) return;
            if (wlacz) k.SetValue(Nazwa, $"\"{SciezkaExe}\"");
            else if (k.GetValue(Nazwa) != null) k.DeleteValue(Nazwa, false);
        }
        catch { /* brak uprawnien do rejestru - pomijamy */ }
    }

    public static bool Wlaczony()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Klucz, false);
            return k?.GetValue(Nazwa) != null;
        }
        catch { return false; }
    }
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

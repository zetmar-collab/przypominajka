using System.Globalization;

namespace Przypominajka;

internal static class Program
{
    private static Mutex? _mutex;

    [STAThread]
    private static void Main(string[] args)
    {
        // jedna instancja
        _mutex = new Mutex(true, @"Local\Przypominajka.SingleInstance", out bool pierwsza);
        if (!pierwsza)
        {
            MessageBox.Show("Przypominajka już działa — sprawdź ikonę w zasobniku systemowym.",
                "Przypominajka", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var pl = new CultureInfo("pl-PL");
        CultureInfo.DefaultThreadCurrentCulture = pl;
        CultureInfo.DefaultThreadCurrentUICulture = pl;
        Thread.CurrentThread.CurrentCulture = pl;
        Thread.CurrentThread.CurrentUICulture = pl;

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Awaria(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Awaria(e.ExceptionObject as Exception);

        if (args.Contains("--autotest"))
        {
            Autotest.Uruchom();
            return;
        }

        Application.Run(new AplikacjaTray(
            otworzKalendarz: args.Contains("--kalendarz"),
            otworzUstawienia: args.Contains("--ustawienia")));
    }

    private static void Awaria(Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(Magazyn.Katalog);
            File.AppendAllText(Path.Combine(Magazyn.Katalog, "bledy.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {ex}\n\n");
        }
        catch { }

        MessageBox.Show("Wystąpił nieoczekiwany błąd. Szczegóły zapisano w bledy.log.\n\n" + ex?.Message,
            "Przypominajka", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

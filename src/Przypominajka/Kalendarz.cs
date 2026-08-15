using System.Reflection;
using System.Text.Json;

namespace Przypominajka;

/// <summary>
/// Baza imienin i swiat nietypowych (dane wbudowane w plik exe).
/// Zrodlo: kalbi.pl - import jednorazowy przez tools/scrape_kalbi.py.
/// </summary>
public static class Kalendarz
{
    private static Dictionary<string, List<string>> _imieniny = new();
    private static Dictionary<string, List<string>> _swieta = new();

    public static void Zaladuj()
    {
        _imieniny = Czytaj("Przypominajka.imieniny.json");
        _swieta = Czytaj("Przypominajka.swieta.json");
    }

    private static Dictionary<string, List<string>> Czytaj(string zasob)
    {
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(zasob);
            if (s == null) return new();
            using var r = new StreamReader(s);
            return JsonSerializer.Deserialize<Dictionary<string, List<string>>>(r.ReadToEnd()) ?? new();
        }
        catch { return new(); }
    }

    private static string Klucz(DateTime d) => $"{d.Month:00}-{d.Day:00}";

    public static List<string> Imieniny(DateTime d)
        => _imieniny.TryGetValue(Klucz(d), out var v) ? v : new List<string>();

    public static List<string> Swieta(DateTime d)
        => _swieta.TryGetValue(Klucz(d), out var v) ? v : new List<string>();

    public static bool DaneDostepne => _imieniny.Count > 300;
    public static int DniImienin => _imieniny.Count;
    public static int DniSwiat => _swieta.Count;
}

public static class Polski
{
    private static readonly string[] MiesiaceD =
    {
        "stycznia", "lutego", "marca", "kwietnia", "maja", "czerwca",
        "lipca", "sierpnia", "września", "października", "listopada", "grudnia"
    };

    private static readonly string[] MiesiaceM =
    {
        "Styczeń", "Luty", "Marzec", "Kwiecień", "Maj", "Czerwiec",
        "Lipiec", "Sierpień", "Wrzesień", "Październik", "Listopad", "Grudzień"
    };

    private static readonly string[] DniTyg =
    {
        "poniedziałek", "wtorek", "środa", "czwartek", "piątek", "sobota", "niedziela"
    };

    public static string MiesiacDopelniacz(int m) => MiesiaceD[Math.Clamp(m, 1, 12) - 1];
    public static string MiesiacMianownik(int m) => MiesiaceM[Math.Clamp(m, 1, 12) - 1];

    public static string DzienTygodnia(DateTime d)
        => DniTyg[((int)d.DayOfWeek + 6) % 7];

    public static string DataDluga(DateTime d)
        => $"{d.Day} {MiesiacDopelniacz(d.Month)} {d.Year}, {DzienTygodnia(d)}";

    public static string DataKrotka(DateTime d)
        => $"{d.Day} {MiesiacDopelniacz(d.Month)}";

    /// <summary>Poprawna forma: 1 rok, 2-4 lata, 5+ lat (z wyjatkiem 12-14).</summary>
    public static string Lata(int n)
    {
        if (n == 1) return "rok";
        int r100 = n % 100, r10 = n % 10;
        if (r100 >= 12 && r100 <= 14) return "lat";
        return (r10 >= 2 && r10 <= 4) ? "lata" : "lat";
    }

    public static string LataZLiczba(int n) => $"{n} {Lata(n)}";

    /// <summary>"2 dni" / "1 dzień".</summary>
    public static string Dni(int n) => n == 1 ? "1 dzień" : $"{n} dni";
}

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Przypominajka;

public enum MotywApp { Jasny = 0, Ciemny = 1 }

public enum TypWydarzenia { Urodziny = 0, Rocznica = 1 }

/// <summary>Wydarzenie dodane przez uzytkownika (urodziny lub rocznica).</summary>
public class Wydarzenie
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public TypWydarzenia Typ { get; set; } = TypWydarzenia.Urodziny;
    public string Nazwa { get; set; } = "";
    public int Dzien { get; set; } = 1;
    public int Miesiac { get; set; } = 1;
    /// <summary>Rok zdarzenia; null = uzytkownik nie zna roku (nie liczymy wieku).</summary>
    public int? Rok { get; set; }
    public string Notatka { get; set; } = "";

    [JsonIgnore]
    public bool MaRok => Rok.HasValue && Rok.Value > 1800;

    /// <summary>
    /// Czy wydarzenie wypada w podanym dniu. 29 lutego w roku nieprzestepnym
    /// obchodzimy 28 lutego, zeby przypomnienie nie znikalo na 3 lata.
    /// </summary>
    public bool WypadaW(DateTime dzien)
    {
        if (Miesiac == 2 && Dzien == 29 && !DateTime.IsLeapYear(dzien.Year))
            return dzien.Month == 2 && dzien.Day == 28;
        return dzien.Month == Miesiac && dzien.Day == Dzien;
    }

    /// <summary>Liczba lat konczonych/mijajacych w danym dniu (null gdy brak roku).</summary>
    public int? LiczbaLat(DateTime dzien)
    {
        if (!MaRok) return null;
        int lat = dzien.Year - Rok!.Value;
        return lat < 0 ? null : lat;
    }

    public DateTime? NajblizszaData(DateTime od)
    {
        for (int i = 0; i <= 366; i++)
        {
            var d = od.Date.AddDays(i);
            if (WypadaW(d)) return d;
        }
        return null;
    }
}

public class Ustawienia
{
    public MotywApp Motyw { get; set; } = MotywApp.Jasny;
    /// <summary>Co ile minut pokazywac komunikat (15-720).</summary>
    public int CoIleMinut { get; set; } = 90;
    /// <summary>Maksymalna liczba komunikatow na dobe (1-30).</summary>
    public int MaxDziennie { get; set; } = 8;
    public bool CiszaWlaczona { get; set; } = true;
    public string CiszaOd { get; set; } = "22:00";
    public string CiszaDo { get; set; } = "08:00";
    public bool StartZSystemem { get; set; } = true;
    public bool PokazujImieniny { get; set; } = true;
    public bool PokazujUrodziny { get; set; } = true;
    public bool PokazujRocznice { get; set; } = true;
    public bool PokazujSwieta { get; set; } = true;
    /// <summary>Ile imion pokazac (reszta jako "+N"). 0 = wszystkie.</summary>
    public int MaxImion { get; set; } = 8;
    /// <summary>Po ilu sekundach okno samo znika. 0 = czeka na uzytkownika.</summary>
    public int AutoZamkniecieSekund { get; set; } = 30;
    public bool PokazPrzyStarcie { get; set; } = true;

    public TimeSpan CiszaOdTs => Parse(CiszaOd, new TimeSpan(22, 0, 0));
    public TimeSpan CiszaDoTs => Parse(CiszaDo, new TimeSpan(8, 0, 0));

    private static TimeSpan Parse(string s, TimeSpan dflt)
        => TimeSpan.TryParse(s, out var t) && t < TimeSpan.FromDays(1) ? t : dflt;

    public void Popraw()
    {
        CoIleMinut = Math.Clamp(CoIleMinut, 15, 720);
        MaxDziennie = Math.Clamp(MaxDziennie, 1, 30);
        MaxImion = Math.Clamp(MaxImion, 0, 50);
        AutoZamkniecieSekund = Math.Clamp(AutoZamkniecieSekund, 0, 600);
        if (!TimeSpan.TryParse(CiszaOd, out _)) CiszaOd = "22:00";
        if (!TimeSpan.TryParse(CiszaDo, out _)) CiszaDo = "08:00";
    }

    /// <summary>Czy podana chwila wpada w godziny ciszy (obsluga przejscia przez polnoc).</summary>
    public bool WCiszy(DateTime chwila)
    {
        if (!CiszaWlaczona) return false;
        var od = CiszaOdTs;
        var @do = CiszaDoTs;
        if (od == @do) return false;               // cisza wylaczona logicznie
        var t = chwila.TimeOfDay;
        return od < @do ? (t >= od && t < @do)     // np. 01:00-06:00
                        : (t >= od || t < @do);    // np. 22:00-08:00 (przez polnoc)
    }

    /// <summary>Najblizsza chwila po zakonczeniu ciszy.</summary>
    public DateTime KoniecCiszy(DateTime chwila)
    {
        if (!WCiszy(chwila)) return chwila;
        var @do = CiszaDoTs;
        var dzis = chwila.Date + @do;
        return dzis > chwila ? dzis : chwila.Date.AddDays(1) + @do;
    }

    /// <summary>Ile realnie komunikatow zmiesci sie w dobie przy tych ustawieniach.</summary>
    public int RealnaLiczbaDziennie()
    {
        double dostepneMinut = 24 * 60;
        if (CiszaWlaczona && CiszaOdTs != CiszaDoTs)
        {
            var od = CiszaOdTs; var @do = CiszaDoTs;
            double cisza = od < @do ? (@do - od).TotalMinutes
                                    : (TimeSpan.FromDays(1) - od + @do).TotalMinutes;
            dostepneMinut -= cisza;
        }
        int zOkna = (int)Math.Floor(dostepneMinut / CoIleMinut) + 1;
        return Math.Max(1, Math.Min(MaxDziennie, zOkna));
    }
}

/// <summary>Stan dobowy - licznik pokazan i "nie pokazuj wiecej dzis".</summary>
public class Stan
{
    public string Data { get; set; } = "";          // yyyy-MM-dd
    public int PokazanDzis { get; set; }
    public bool WyciszoneDzis { get; set; }
    public DateTime? NastepnePokazanie { get; set; }

    public void ZresetujJesliNowyDzien(DateTime teraz)
    {
        var dzis = teraz.ToString("yyyy-MM-dd");
        if (Data == dzis) return;
        Data = dzis;
        PokazanDzis = 0;
        WyciszoneDzis = false;
        NastepnePokazanie = null;
    }
}

public static class Magazyn
{
    public static string Katalog { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Przypominajka");

    private static readonly JsonSerializerOptions Opcje = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string Sciezka(string plik) => Path.Combine(Katalog, plik);

    public static T Wczytaj<T>(string plik) where T : new()
    {
        try
        {
            var p = Sciezka(plik);
            if (!File.Exists(p)) return new T();
            var json = File.ReadAllText(p);
            return JsonSerializer.Deserialize<T>(json) ?? new T();
        }
        catch { return new T(); }
    }

    public static void Zapisz<T>(string plik, T dane)
    {
        try
        {
            Directory.CreateDirectory(Katalog);
            var tmp = Sciezka(plik) + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(dane, Opcje));
            File.Copy(tmp, Sciezka(plik), true);
            File.Delete(tmp);
        }
        catch { /* brak uprawnien - dzialamy dalej na stanie w pamieci */ }
    }
}

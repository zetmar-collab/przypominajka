using System.Text;

namespace Przypominajka;

/// <summary>
/// Samotest logiki (bez GUI): Przypominajka.exe --autotest
/// Wynik trafia do %TEMP%\przypominajka-autotest.txt oraz do kodu wyjscia.
/// </summary>
public static class Autotest
{
    private static readonly StringBuilder Log = new();
    private static int _bledy;

    public static void Uruchom()
    {
        Kalendarz.Zaladuj();

        Sprawdz("baza imienin >= 366 dni", Kalendarz.DniImienin >= 366, $"{Kalendarz.DniImienin}");
        Sprawdz("baza swiat >= 300 dni", Kalendarz.DniSwiat >= 300, $"{Kalendarz.DniSwiat}");
        Sprawdz("imieniny 1 stycznia niepuste", Kalendarz.Imieniny(new DateTime(2026, 1, 1)).Count > 0);
        Sprawdz("imieniny 29 lutego niepuste", Kalendarz.Imieniny(new DateTime(2024, 2, 29)).Count > 0);
        Sprawdz("kazdy dzien roku ma imieniny", KazdyDzienMaImieniny());

        // --- formy liczebnikow ---
        Sprawdz("1 -> rok", Polski.Lata(1) == "rok", Polski.Lata(1));
        Sprawdz("2 -> lata", Polski.Lata(2) == "lata", Polski.Lata(2));
        Sprawdz("5 -> lat", Polski.Lata(5) == "lat", Polski.Lata(5));
        Sprawdz("12 -> lat", Polski.Lata(12) == "lat", Polski.Lata(12));
        Sprawdz("13 -> lat", Polski.Lata(13) == "lat", Polski.Lata(13));
        Sprawdz("22 -> lata", Polski.Lata(22) == "lata", Polski.Lata(22));
        Sprawdz("25 -> lat", Polski.Lata(25) == "lat", Polski.Lata(25));
        Sprawdz("33 -> lata", Polski.Lata(33) == "lata", Polski.Lata(33));
        Sprawdz("111 -> lat", Polski.Lata(111) == "lat", Polski.Lata(111));

        // --- wiek ---
        var ur = new Wydarzenie { Typ = TypWydarzenia.Urodziny, Nazwa = "Test", Dzien = 14, Miesiac = 8, Rok = 1990 };
        Sprawdz("wypada 14.08", ur.WypadaW(new DateTime(2026, 8, 14)));
        Sprawdz("nie wypada 15.08", !ur.WypadaW(new DateTime(2026, 8, 15)));
        Sprawdz("wiek 2026 = 36", ur.LiczbaLat(new DateTime(2026, 8, 14)) == 36, $"{ur.LiczbaLat(new DateTime(2026, 8, 14))}");
        Sprawdz("data przyszla -> brak wieku",
            new Wydarzenie { Rok = 2030, Miesiac = 8, Dzien = 14 }.LiczbaLat(new DateTime(2026, 8, 14)) == null);
        Sprawdz("bez roku -> brak wieku",
            new Wydarzenie { Rok = null, Miesiac = 8, Dzien = 14 }.LiczbaLat(new DateTime(2026, 8, 14)) == null);

        // --- 29 lutego ---
        var luty29 = new Wydarzenie { Dzien = 29, Miesiac = 2, Rok = 2000 };
        Sprawdz("29.02 w roku przestepnym", luty29.WypadaW(new DateTime(2024, 2, 29)));
        Sprawdz("29.02 -> 28.02 w roku zwyklym", luty29.WypadaW(new DateTime(2026, 2, 28)));
        Sprawdz("29.02 nie dubluje sie 28.02 w przestepnym", !luty29.WypadaW(new DateTime(2024, 2, 28)));
        Sprawdz("29.02 najblizsza data istnieje", luty29.NajblizszaData(new DateTime(2026, 3, 1)) != null);

        // --- godziny ciszy ---
        var przezPolnoc = new Ustawienia { CiszaWlaczona = true, CiszaOd = "22:00", CiszaDo = "08:00" };
        Sprawdz("cisza 23:00 (przez polnoc)", przezPolnoc.WCiszy(new DateTime(2026, 8, 14, 23, 0, 0)));
        Sprawdz("cisza 03:00 (przez polnoc)", przezPolnoc.WCiszy(new DateTime(2026, 8, 14, 3, 0, 0)));
        Sprawdz("brak ciszy 12:00", !przezPolnoc.WCiszy(new DateTime(2026, 8, 14, 12, 0, 0)));
        Sprawdz("brak ciszy 08:00 (granica)", !przezPolnoc.WCiszy(new DateTime(2026, 8, 14, 8, 0, 0)));
        Sprawdz("cisza 22:00 (granica)", przezPolnoc.WCiszy(new DateTime(2026, 8, 14, 22, 0, 0)));

        var koniec = przezPolnoc.KoniecCiszy(new DateTime(2026, 8, 14, 23, 30, 0));
        Sprawdz("koniec ciszy z 23:30 -> nastepny dzien 08:00",
            koniec == new DateTime(2026, 8, 15, 8, 0, 0), koniec.ToString("yyyy-MM-dd HH:mm"));
        var koniec2 = przezPolnoc.KoniecCiszy(new DateTime(2026, 8, 14, 3, 0, 0));
        Sprawdz("koniec ciszy z 03:00 -> ten sam dzien 08:00",
            koniec2 == new DateTime(2026, 8, 14, 8, 0, 0), koniec2.ToString("yyyy-MM-dd HH:mm"));

        var wDzien = new Ustawienia { CiszaWlaczona = true, CiszaOd = "01:00", CiszaDo = "06:00" };
        Sprawdz("cisza w oknie dziennym 03:00", wDzien.WCiszy(new DateTime(2026, 8, 14, 3, 0, 0)));
        Sprawdz("brak ciszy 23:00 przy oknie 01-06", !wDzien.WCiszy(new DateTime(2026, 8, 14, 23, 0, 0)));

        var bezCiszy = new Ustawienia { CiszaWlaczona = false };
        Sprawdz("cisza wylaczona", !bezCiszy.WCiszy(new DateTime(2026, 8, 14, 3, 0, 0)));

        // --- realna liczba pokazan ---
        var u90 = new Ustawienia { CoIleMinut = 90, MaxDziennie = 20, CiszaWlaczona = true, CiszaOd = "22:00", CiszaDo = "08:00" };
        Sprawdz("90 min + cisza 22-08 => 10 pokazan", u90.RealnaLiczbaDziennie() == 10, $"{u90.RealnaLiczbaDziennie()}");
        var u90limit = new Ustawienia { CoIleMinut = 90, MaxDziennie = 4, CiszaWlaczona = true, CiszaOd = "22:00", CiszaDo = "08:00" };
        Sprawdz("limit uzytkownika ma pierwszenstwo", u90limit.RealnaLiczbaDziennie() == 4, $"{u90limit.RealnaLiczbaDziennie()}");

        // --- reset stanu o polnocy ---
        var stan = new Stan { Data = "2026-08-14", PokazanDzis = 7, WyciszoneDzis = true };
        stan.ZresetujJesliNowyDzien(new DateTime(2026, 8, 15, 0, 1, 0));
        Sprawdz("nowy dzien resetuje licznik", stan.PokazanDzis == 0);
        Sprawdz("nowy dzien kasuje wyciszenie", !stan.WyciszoneDzis);
        stan.PokazanDzis = 3;
        stan.ZresetujJesliNowyDzien(new DateTime(2026, 8, 15, 23, 59, 0));
        Sprawdz("ten sam dzien nie resetuje", stan.PokazanDzis == 3);

        // --- skladanie dnia ---
        var ust = new Ustawienia();
        var wyd = new List<Wydarzenie>
        {
            new() { Typ = TypWydarzenia.Urodziny, Nazwa = "Anna", Dzien = 14, Miesiac = 8, Rok = 1993 },
            new() { Typ = TypWydarzenia.Rocznica, Nazwa = "Ślub", Dzien = 14, Miesiac = 8, Rok = 2016 }
        };
        var poz = Dzien.Zbierz(new DateTime(2026, 8, 14), ust, wyd);
        Sprawdz("dzien zawiera urodziny", poz.Any(p => p.Sekcja == Sekcja.Urodziny && p.Podtekst.Contains("33 lata")),
            string.Join(" | ", poz.Where(p => p.Sekcja == Sekcja.Urodziny).Select(p => p.Podtekst)));
        Sprawdz("dzien zawiera rocznice", poz.Any(p => p.Sekcja == Sekcja.Rocznice && p.Podtekst.Contains("10 lat")),
            string.Join(" | ", poz.Where(p => p.Sekcja == Sekcja.Rocznice).Select(p => p.Podtekst)));
        Sprawdz("dzien zawiera imieniny", poz.Any(p => p.Sekcja == Sekcja.Imieniny));

        var ustBezSwiat = new Ustawienia { PokazujSwieta = false, PokazujImieniny = false };
        var poz2 = Dzien.Zbierz(new DateTime(2026, 8, 14), ustBezSwiat, wyd);
        Sprawdz("filtry dzialaja", poz2.All(p => p.Sekcja is Sekcja.Urodziny or Sekcja.Rocznice));

        // --- walidacja ustawien ---
        var zle = new Ustawienia { CoIleMinut = 5, MaxDziennie = 999, CiszaOd = "bzdura" };
        zle.Popraw();
        Sprawdz("interwal przyciety do 15", zle.CoIleMinut == 15, $"{zle.CoIleMinut}");
        Sprawdz("limit przyciety do 30", zle.MaxDziennie == 30, $"{zle.MaxDziennie}");
        Sprawdz("zla godzina -> 22:00", zle.CiszaOd == "22:00", zle.CiszaOd);

        Zapisz();
    }

    private static bool KazdyDzienMaImieniny()
    {
        var d = new DateTime(2024, 1, 1);              // rok przestepny = 366 dni
        while (d.Year == 2024)
        {
            if (Kalendarz.Imieniny(d).Count == 0)
            {
                Log.AppendLine($"    brak imienin: {d:MM-dd}");
                return false;
            }
            d = d.AddDays(1);
        }
        return true;
    }

    private static void Sprawdz(string nazwa, bool ok, string szczegoly = "")
    {
        if (!ok) _bledy++;
        Log.AppendLine($"{(ok ? "[OK]  " : "[BLAD]")} {nazwa}{(szczegoly.Length > 0 ? $"   -> {szczegoly}" : "")}");
    }

    private static void Zapisz()
    {
        Log.AppendLine();
        Log.AppendLine(_bledy == 0 ? "WYNIK: wszystkie testy przeszly." : $"WYNIK: {_bledy} bledow.");
        var p = Path.Combine(Path.GetTempPath(), "przypominajka-autotest.txt");
        File.WriteAllText(p, Log.ToString(), Encoding.UTF8);
        Environment.ExitCode = _bledy == 0 ? 0 : 1;
    }
}

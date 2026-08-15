namespace Przypominajka;

public enum Sekcja { Imieniny, Urodziny, Rocznice, Swieta }

public class Pozycja
{
    public Sekcja Sekcja { get; init; }
    public string Tekst { get; init; } = "";
    public string Podtekst { get; init; } = "";
}

/// <summary>Sklada wszystko, co przypada na dany dzien.</summary>
public static class Dzien
{
    public static List<Pozycja> Zbierz(DateTime data, Ustawienia u, List<Wydarzenie> wydarzenia,
                                       bool respektujFiltry = true)
    {
        var lista = new List<Pozycja>();

        if (!respektujFiltry || u.PokazujImieniny)
        {
            var imiona = Kalendarz.Imieniny(data);
            if (imiona.Count > 0)
            {
                int limit = u.MaxImion <= 0 ? imiona.Count : Math.Min(u.MaxImion, imiona.Count);
                var pokazane = string.Join(", ", imiona.Take(limit));
                var reszta = imiona.Count - limit;
                lista.Add(new Pozycja
                {
                    Sekcja = Sekcja.Imieniny,
                    Tekst = pokazane + (reszta > 0 ? $" (+{reszta})" : ""),
                    Podtekst = ""
                });
            }
        }

        foreach (var w in wydarzenia.Where(w => w.WypadaW(data)))
        {
            if (w.Typ == TypWydarzenia.Urodziny)
            {
                if (respektujFiltry && !u.PokazujUrodziny) continue;
                var lat = w.LiczbaLat(data);
                lista.Add(new Pozycja
                {
                    Sekcja = Sekcja.Urodziny,
                    Tekst = w.Nazwa,
                    Podtekst = lat.HasValue
                        ? $"kończy dziś {Polski.LataZLiczba(lat.Value)}"
                        : "urodziny"
                });
            }
            else
            {
                if (respektujFiltry && !u.PokazujRocznice) continue;
                var lat = w.LiczbaLat(data);
                lista.Add(new Pozycja
                {
                    Sekcja = Sekcja.Rocznice,
                    Tekst = w.Nazwa,
                    Podtekst = lat.HasValue
                        ? (lat.Value == 0 ? "to dziś!" : $"mija {Polski.LataZLiczba(lat.Value)}")
                        : "rocznica"
                });
            }
        }

        if (!respektujFiltry || u.PokazujSwieta)
        {
            foreach (var s in Kalendarz.Swieta(data))
                lista.Add(new Pozycja { Sekcja = Sekcja.Swieta, Tekst = s });
        }

        return lista;
    }

    public static string NazwaSekcji(Sekcja s) => s switch
    {
        Sekcja.Imieniny => "Imieniny",
        Sekcja.Urodziny => "Urodziny",
        Sekcja.Rocznice => "Rocznice",
        _ => "Święta nietypowe"
    };

    public static string IkonaSekcji(Sekcja s) => "▍";

    /// <summary>Kolor paska sekcji - czytelny w obu motywach.</summary>
    public static Color KolorSekcji(Sekcja s) => s switch
    {
        Sekcja.Imieniny => Color.FromArgb(59, 130, 246),   // niebieski
        Sekcja.Urodziny => Color.FromArgb(217, 70, 130),   // rozowy
        Sekcja.Rocznice => Color.FromArgb(139, 92, 246),   // fioletowy
        _ => Color.FromArgb(234, 138, 30)                  // pomaranczowy
    };

    /// <summary>Krotkie podsumowanie do dymka/tooltipa traya.</summary>
    public static string Podsumowanie(DateTime data, Ustawienia u, List<Wydarzenie> wyd)
    {
        var poz = Zbierz(data, u, wyd);
        if (poz.Count == 0) return "Dziś nic szczególnego";
        var czesci = poz.GroupBy(p => p.Sekcja)
                        .Select(g => $"{NazwaSekcji(g.Key)}: {g.Count()}");
        return string.Join(" · ", czesci);
    }
}

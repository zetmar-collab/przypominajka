# Imieniny i Rocznice

> Wcześniej „Przypominajka” — nazwa w Microsoft Store to **Imieniny i Rocznice**
> (nazwa `Przypominajka` była już zarezerwowana). Nazwa repozytorium została bez zmian.

**[Pobierz z Microsoft Store](https://apps.microsoft.com/detail/9N6ZWCC0MV87)** — instalacja jednym kliknięciem i automatyczne aktualizacje.

Aplikacja na Windows, która przypomina o **imieninach, urodzinach, rocznicach i świętach nietypowych**.
Siedzi w zasobniku systemowym (tray), startuje z Windows, cyklicznie wyświetla komunikat
o tym, co przypada na dany dzień — aż do kliknięcia **„Nie pokazuj więcej dziś”**.

Interfejs i dane wyłącznie po polsku.

---

## Pobranie i uruchomienie

Gotowy plik: **[Releases](https://github.com/zetmar-collab/przypominajka/releases/latest)** → `Przypominajka.exe`

Jeden plik `.exe` (~64 MB), nie wymaga instalacji ani .NET-a na komputerze —
wszystko, łącznie z bazą imienin i świąt, jest w środku. Wystarczy uruchomić.

Windows SmartScreen może przy pierwszym starcie ostrzec, że plik jest od nieznanego
wydawcy (aplikacja nie jest podpisana certyfikatem) — *Więcej informacji → Uruchom mimo to*.

Po pierwszym uruchomieniu program sam dopisuje się do autostartu
(`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`). Można to wyłączyć w Ustawieniach.

**Ważne:** nie przenoś `Przypominajka.exe` po pierwszym uruchomieniu — wpis autostartu
wskazuje na konkretną ścieżkę. Jeśli przeniesiesz plik, wyłącz i włącz autostart w Ustawieniach.

---

## Co robi

| Funkcja | Zachowanie |
|---|---|
| Ikona w trayu | Menu: Pokaż dzisiejsze, Kalendarz, Urodziny i rocznice, Ustawienia, Zakończ. Dwuklik = pokaż dzisiejsze. |
| Komunikat cykliczny | Domyślnie co **90 minut**, maks. **8 razy dziennie**, w prawym dolnym rogu ekranu. |
| „Nie pokazuj więcej dziś” | Wycisza przypomnienia **do północy**. O północy licznik i wyciszenie resetują się same. Można wcześniej wznowić z menu traya („Wznów przypomnienia dziś”). |
| Godziny ciszy | Domyślnie **22:00–08:00**. Obsługuje przejście przez północ. |
| Własny kalendarz | Widok miesiąca z imionami pod każdą datą, czerwona kropka = Twoje urodziny/rocznica tego dnia, panel szczegółów, dodawanie wydarzeń z poziomu wybranego dnia. |
| Urodziny i rocznice | Dodajesz sam. Program liczy z daty: „Anna Kowalska — kończy dziś 33 lata”, „Rocznica ślubu — mija 10 lat”. |
| Motyw | Jasny / ciemny. |

Komunikat nie pojawia się, jeśli danego dnia nie ma **nic** do pokazania (przy odfiltrowanych
kategoriach) — program nie zawraca głowy pustym okienkiem.

---

## Ustawienia

Dostępne z menu traya. Zapisywane w `%APPDATA%\Przypominajka\ustawienia.json`.

- **Motyw** — jasny / ciemny
- **Pokazuj co (minut)** — 15–720, domyślnie 90
- **Maksymalnie razy dziennie** — 1–30, domyślnie 8
- **Okno znika po (sekund)** — domyślnie 30; `0` = czeka na kliknięcie
- **Pokaż komunikat zaraz po uruchomieniu** — domyślnie tak
- **Godziny ciszy** — domyślnie 22:00–08:00
- **Co pokazywać** — imieniny / urodziny / rocznice / święta nietypowe
- **Ile imion pokazywać** — domyślnie 8, reszta jako „+N”; `0` = wszystkie
- **Uruchamiaj razem z Windows**

Na dole okna jest wyliczenie na żywo: *„Przy tych ustawieniach komunikat pokaże się
maksymalnie N razy dziennie”* — bo przy ciszy 22:00–08:00 i odstępie 90 minut fizycznie
mieści się 10 pokazań, nawet jeśli limit ustawisz na 20.

---

## Dane użytkownika

`%APPDATA%\Przypominajka\`

| Plik | Zawartość |
|---|---|
| `ustawienia.json` | ustawienia |
| `wydarzenia.json` | urodziny i rocznice |
| `stan.json` | licznik pokazań i wyciszenie na dziś |
| `bledy.log` | log błędów (tylko w razie awarii) |

Kopia zapasowa = skopiowanie `wydarzenia.json`.

---

## Baza imienin i świąt

Dane pochodzą z **kalbi.pl**:
- [kalendarz imienin](https://www.kalbi.pl/kalendarz-imienin) — 366 dni
- [kalendarz świąt nietypowych](https://www.kalbi.pl/kalendarz-swiat-nietypowych) — 355 dni

Pobierane **jednorazowo** skryptem i wkompilowane w `.exe`. Aplikacja w trakcie działania
**nie łączy się z internetem** — działa w pełni offline i nie obciąża serwera kalbi.pl.
Źródło jest podane w oknie „O programie”.

Odświeżenie bazy (np. za rok):

```bash
python tools/scrape_kalbi.py
```

Skrypt waliduje wynik (kompletność dni, puste wpisy, 29 lutego) i nadpisuje `data/*.json`.
Potem trzeba przebudować `.exe` (patrz niżej).

---

## Budowanie ze źródeł

Wymagane: .NET 8 SDK.

```bash
dotnet publish src/Przypominajka/Przypominajka.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

Ikona (`src/Przypominajka/app.ico`) jest generowana przez `python tools/make_icon.py`.

---

## Pakiet MSIX (Microsoft Store)

```powershell
pwsh tools/build_msix.ps1 -Wersja 1.0.0.0
```

Wynik: `dist\ImieninyiRocznice_1.0.0.0_x64.msix` (~69 MB). Wymaga .NET 8 SDK i Windows 10/11 SDK
(`makeappx.exe`). Skrypt publikuje aplikację, dokłada grafiki i manifest, wstrzykuje numer wersji
i pakuje całość.

**Pakiet jest celowo niepodpisany** — do Partner Center wysyła się go w takiej postaci,
Microsoft podpisuje go własnym certyfikatem przy publikacji.

Tożsamość pakietu (musi zgadzać się z rezerwacją w Partner Center):

| Pole | Wartość |
|---|---|
| `Package/Identity/Name` | `MarekZettel-zetmar.ImieninyiRocznice` |
| `Package/Identity/Publisher` | `CN=15A53D32-C868-48EE-B700-5DBB5449CA1B` |
| `Package/Properties/PublisherDisplayName` | `Marek Zettel - zetmar` |
| Nazwa wyświetlana | Imieniny i Rocznice |
| Architektura | x64 |
| Minimalna wersja Windows | 10.0.17763 (1809) |

Kolejne wydania: `-Wersja 1.0.1.0` — ostatni człon musi być zerem, tego wymaga Store.

### Test instalacji lokalnie

```powershell
pwsh tools/build_msix.ps1 -Wersja 1.0.0.0 -Podpisz
```

Powstają wtedy **dwa osobne pliki** — pakiet dla Store zostaje niepodpisany:

| Plik | Do czego |
|---|---|
| `ImieninyiRocznice_1.0.0.0_x64.msix` | Partner Center (niepodpisany) |
| `ImieninyiRocznice_1.0.0.0_x64_TEST.msix` | test na własnym komputerze (podpisany) |
| `ImieninyiRocznice_TEST.cer` | certyfikat do zaufania przed testem |

Instalacja pakietu testowego wymaga zaufania certyfikatowi — PowerShell **jako administrator**:

```powershell
Import-Certificate -FilePath dist\ImieninyiRocznice_TEST.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
Add-AppxPackage dist\ImieninyiRocznice_1.0.0.0_x64_TEST.msix
```

Po teście warto cofnąć zaufanie i odinstalować:

```powershell
Get-AppxPackage MarekZettel-zetmar.ImieninyiRocznice | Remove-AppxPackage
Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Subject -eq 'CN=15A53D32-C868-48EE-B700-5DBB5449CA1B' | Remove-Item
```

Alternatywa bez certyfikatu: włącz **Tryb dewelopera** i zarejestruj aplikację z luźnych plików —
`Add-AppxPackage -Register build\msix\AppxManifest.xml`.

### Grafiki

`packaging/Assets/` — 52 pliki PNG (kafelki 44/71/150/310, wide, StoreLogo, splash, w skalach
100–400% oraz ikony targetsize 16–256 w wersji z podkładką i bez). Generowane skryptem:

```bash
python tools/make_store_assets.py
```

### Autostart w wersji ze Sklepu

MSIX izoluje zapisy do rejestru, więc wpis w `HKCU\...\Run` **nie zadziała**. Wersja pakietowana
używa `windows.startupTask` z manifestu i WinRT-owego API `StartupTask`; wersja przenośna
dalej korzysta z rejestru. Aplikacja sama wykrywa, w którym trybie działa
(`GetCurrentPackageFullName`), i pokazuje to w oknie „O programie”.

Jeśli użytkownik wyłączy autostart w Menedżerze zadań, Windows nie pozwala włączyć go z powrotem
programowo — aplikacja wykrywa ten stan (`DisabledByUser`) i mówi, gdzie go włączyć ręcznie.

---

## Testy

Wbudowany samotest logiki — 45 przypadków, bez GUI:

```bash
dist\Przypominajka.exe --autotest
```

Wynik: `%TEMP%\przypominajka-autotest.txt`, kod wyjścia 0 = wszystko OK.

Sprawdza m.in.: kompletność bazy, polskie formy liczebników (`1 rok` / `2 lata` / `5 lat` /
`12 lat` / `22 lata`), liczenie wieku, 29 lutego w latach nieprzestępnych, godziny ciszy
przechodzące przez północ, reset licznika o północy, walidację ustawień.

Flagi pomocnicze (diagnostyka): `--kalendarz`, `--ustawienia` — otwierają dane okno od razu po starcie.

---

## Decyzje projektowe

**29 lutego.** Urodziny z 29 lutego w latach nieprzestępnych przypominane są **28 lutego** —
inaczej znikałyby na trzy lata. W roku przestępnym przypominane są tylko 29-go (bez duplikatu).

**Uśpienie komputera.** Program nie polega na odliczaniu w pamięci: co 20 s porównuje
bieżący czas z zapisanym terminem następnego pokazania i reaguje dodatkowo na wybudzenie
systemu (`PowerModeChanged`) oraz zmianę czasu (`TimeChanged`). Po nocy w uśpieniu wszystko
wraca do normy bez restartu.

**Wiek dla dat przyszłych.** Jeśli podasz datę z przyszłości, program nie pokaże ujemnego
wieku — po prostu pominie liczbę lat i ostrzeże przy zapisie.

**Rok opcjonalny.** Nie znasz roku urodzenia? Zaznacz „Nie znam roku” — przypomnienie
zadziała, tylko bez liczenia wieku.

**Okno nie kradnie fokusu.** Powiadomienie ma `WS_EX_NOACTIVATE` — pojawia się nad innymi
oknami, ale nie przerywa pisania.

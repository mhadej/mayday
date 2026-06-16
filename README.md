# Mayday

Mayday to system obsługi zgłoszeń dla serwisu sprzętu komputerowego. Aplikacja pozwala prowadzić zgłoszenia, organizować pracę serwisantów i przekazywać klientom informacje o naprawie.

System ma dwa osobne panele:

- panel pracownika serwisu,
- panel klienta.

## Najważniejsze funkcje

### Zgłoszenia serwisowe

Pracownik może dodawać, edytować, zapisywać i zamykać zgłoszenia. Każde zgłoszenie otrzymuje własny numer. W zgłoszeniu można zapisać:

- numer telefonu klienta wraz z prefiksem kraju oraz adres e-mail,
- hasło do urządzenia,
- markę, model i numer seryjny urządzenia,
- opis usterki oraz dodatkowe uwagi klienta,
- akcesoria przekazane razem ze sprzętem oraz inne akcesoria wpisane ręcznie,
- datę przyjęcia i planowany termin realizacji,
- opiekuna zgłoszenia,
- tablicę Kanban,
- miejsce przechowywania sprzętu,
- koszt pracy, koszt podzespołów i łączny koszt realizacji,
- tagi systemowe oraz własne tagi,
- zdjęcia i inne załączniki.

W szczegółach zgłoszenia pracownik może także dodawać, edytować i usuwać notatki, wysyłać klientowi widoczne dla niego notatki e-mailem, dodawać i usuwać zdjęcia, oznaczać zdjęcia jako widoczne dla klienta, udostępnić kod QR do szybkiego przesłania zdjęć z telefonu serwisanta, resetować hasło klienta, drukować dokumenty oraz zamknąć zgłoszenie.

Po ręcznym przyjęciu zgłoszenia system automatycznie próbuje wysłać klientowi wiadomość e-mail z potwierdzeniem i podstawowymi danymi zgłoszenia.

Jeśli klient korzysta z serwisu pierwszy raz, system tworzy jego konto i generuje hasło do panelu klienta. Nowe hasło jest wysyłane e-mailem. Przez 15 minut można je również umieścić na wydruku potwierdzenia przyjęcia.

### Formularz zgłoszenia wysyłany e-mailem

Pracownik może wybrać opcję `Zgłoszenie E-Mail`, podać adres klienta i wysłać mu link do formularza online.

Klient sam podaje dane kontaktowe, informacje o urządzeniu, opis problemu i uwagi. Może również dodać zdjęcia. Nie może zmienić daty przyjęcia, terminu realizacji, tagów, tablicy ani opiekuna.

Link do formularza:

- zawiera losowy identyfikator,
- działa tylko jeden raz,
- wygasa po 7 dniach.

Po wysłaniu formularza zgłoszenie otrzymuje tag `Potrzebna diagnoza`, trafia na tablicę `DIAGNOZY`, a system próbuje wysłać klientowi e-mail z potwierdzeniem.

### Tablice Kanban

Zgłoszenia są widoczne jako karty na tablicach Kanban. System tworzy główną tablicę `DIAGNOZY` oraz osobne tablice pracowników.

Karty można przenosić między tablicami oraz między kolumnami:

- `Do zrobienia`,
- `W trakcie`,
- `Oczekuje`.

Można także dodawać zwykłe zadania niezwiązane ze zgłoszeniami, na przykład porządkowanie części albo szkolenie pracownika.

### Notatki i wiadomości e-mail

Do zgłoszenia można dodawać:

- notatki wewnętrzne, widoczne tylko dla serwisu,
- notatki widoczne dla klienta.

Notatkę widoczną dla klienta można od razu wysłać e-mailem. Notatki wewnętrzne nie mają takiej możliwości.

### Zdjęcia i kod QR

Zdjęcia można dodawać podczas tworzenia zgłoszenia oraz później, w jego szczegółach. Pracownik decyduje, czy dane zdjęcie ma być widoczne w panelu klienta. Takie zdjęcia są oznaczone czerwonym obramowaniem.

W szczegółach zgłoszenia dostępnych dla serwisanta znajduje się także kod QR. Po zeskanowaniu go telefonem serwisant może szybko dodać zdjęcia bez logowania. Kod zawiera osobny, losowy link przypisany do konkretnego zgłoszenia.

Obsługiwane formaty zdjęć:

`jpg`, `jpeg`, `png`, `webp`, `gif`, `bmp`, `heic`, `heif`, `tif`, `tiff`

Limity:

- maksymalnie 10 zdjęć naraz,
- maksymalnie 10 MB na jeden plik.

### Panel klienta

Klient loguje się numerem telefonu i hasłem. W panelu może zobaczyć swoje zgłoszenia, informacje o urządzeniu, terminy, notatki od serwisu oraz udostępnione zdjęcia. Zdjęcia są pokazane jako miniatury i powiększają się po kliknięciu.

### Hasła klientów

Jeśli klient zapomni hasła, pracownik może użyć przycisku `Reset hasła klienta` w szczegółach zgłoszenia. Administrator ma taką samą możliwość w zakładce `Użytkownicy`.

Po resecie system:

- generuje nowe hasło,
- zapisuje w bazie wyłącznie jego hash,
- pokazuje nowe hasło pracownikowi na ekranie,
- próbuje wysłać je klientowi e-mailem.

Dzięki temu hasło można przekazać klientowi również podczas rozmowy telefonicznej.

### Pozostałe funkcje

System zawiera także:

- wyszukiwanie zgłoszeń i filtrowanie po datach oraz tagach,
- kolory kart informujące o zbliżającym się terminie realizacji,
- statystyki kosztów, liczby reklamacji i popularnych marek,
- bazę wiedzy `Know-How`,
- własne tagi zgłoszeń,
- szablony dokumentów,
- wydruk potwierdzenia przyjęcia i odbioru sprzętu,
- zarządzanie użytkownikami.

Administrator może dodawać konta pracowników, administratorów oraz klientów. Może także resetować hasła i usuwać nieużywane konta.

System nie pozwala usunąć:

- aktualnie zalogowanego pracownika,
- pracownika, którego tablica Kanban zawiera karty,
- klienta, który ma przypisane zgłoszenia.

## Użyte technologie

Aplikacja korzysta z:

- `.NET 9`,
- `Blazor` do wyświetlania stron i obsługi formularzy,
- `Entity Framework Core` do zapisu danych,
- `SQLite` jako lokalnej bazy danych,
- `QRCoder` do generowania kodów QR,
- `Bootstrap` do podstawowego wyglądu interfejsu,
- wbudowanego mechanizmu hashowania haseł z `ASP.NET Core Identity`,
- standardowej obsługi SMTP do wysyłania wiadomości e-mail, na przykład przez Brevo.

## Uruchomienie

Do uruchomienia aplikacji potrzebny jest pakiet `.NET 9 SDK`.

W folderze projektu uruchom:

```bash
dotnet run
```

Następnie otwórz adres pokazany w konsoli. Najważniejsze strony:

- panel pracownika: `/login-admin`,
- panel klienta: `/login-client`.

## Baza danych i dane demonstracyjne

Aplikacja używa lokalnej bazy `SQLite`. Przy pierwszym uruchomieniu automatycznie utworzy plik:

```text
mayday.db
```

Do pustej bazy dodawane są dane demonstracyjne:

- konta testowe,
- przykładowe zgłoszenie laptopa,
- główna tablica Kanban oraz tablice pracowników,
- przykładowe wpisy bazy wiedzy,
- podstawowe tagi,
- szablony dokumentów przyjęcia i odbioru sprzętu.

Dane startowe są dodawane przez plik `Data/DbSeeder.cs`. Nie są dodawane ponownie, jeżeli odpowiednie dane istnieją już w bazie.

### Konta testowe

| Rodzaj konta | Login | Hasło |
| --- | --- | --- |
| Administrator | `admin` | `ADMN` |
| Pracownik | `serwis` | `SRWS` |
| Klient | `501234567` | `KLNT` |

## Konfiguracja wysyłania e-maili

Aby wysyłać wiadomości e-mail, należy skonfigurować konto SMTP, na przykład utworzone w serwisie Brevo. Ustawienia można zapisać lokalnie za pomocą polecenia `dotnet user-secrets set`. Dla sekcji `Email:Smtp` należy podać: `:Enabled`, `:Host`, `:Port`, `:EnableSsl`, `:UserName`, `:Password`, `:SenderEmail`, `:SenderName`.

Adres `SenderEmail` musi być wcześniej zaakceptowany przez dostawcę poczty. Bez konfiguracji SMTP aplikacja nadal działa, ale nie wysyła wiadomości.

## Bezpieczeństwo haseł

Hasła administratorów, pracowników i klientów są zapisywane w bazie w postaci hashy. Oznacza to, że aplikacja może sprawdzić poprawność hasła podczas logowania, ale nie zapisuje jego jawnej treści w bazie.

Jawna wersja hasła nowego klienta jest przechowywana w pamięci uruchomionej aplikacji przez maksymalnie 15 minut. Służy wyłącznie do przygotowania wydruku potwierdzenia przyjęcia. Nie jest zapisywana w cookie ani w pliku bazy danych. Znika po upływie 15 minut albo po ponownym uruchomieniu aplikacji.

Po resecie hasła nowa jawna wartość jest pokazana pracownikowi na ekranie i wysyłana klientowi e-mailem. W bazie nadal zapisywany jest tylko hash.

Hasło do samego urządzenia pozostaje widoczne dla serwisu, ponieważ pracownik może potrzebować go podczas naprawy sprzętu.

W wersji demonstracyjnej hasła generowane automatycznie składają się z czterech wielkich liter.

## Przed prawdziwym wdrożeniem

Obecna wersja jest przygotowana jako projekt demonstracyjny. Przed użyciem aplikacji w prawdziwym serwisie należy:

- usunąć albo zastąpić dane demonstracyjne z pliku `Data/DbSeeder.cs`,
- ustawić dłuższe hasła generowane automatycznie,
- skonfigurować własny adres nadawcy wiadomości e-mail,
- uruchomić aplikację pod adresem dostępnym z innych urządzeń, aby formularze wysyłane klientom e-mailem oraz kody QR skanowane przez serwisanta działały również poza komputerem serwisanta.

# FTP Retention Manager

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF-0078D4)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?logo=windows&logoColor=white)
![License](https://img.shields.io/badge/License-brak-informacji-lightgrey)

Aplikacja desktopowa do zarządzania retencją plików na serwerze FTP. Pozwala połączyć się z serwerem, wyszukać pliki i katalogi według daty modyfikacji oraz przejrzeć listę elementów przed ich usunięciem.

> [!WARNING]
> Operacja usuwania jest trwała. Zawsze najpierw użyj przycisku **„Skanuj (Podgląd)”** i sprawdź wszystkie pozycje na liście.

## Funkcje

- testowanie połączenia z serwerem FTP,
- ręczne wprowadzanie hosta, portu, loginu, hasła i ścieżki zdalnej,
- wczytywanie poświadczeń z plików TXT i XML,
- generowanie szablonu pliku konfiguracyjnego XML,
- wyszukiwanie rekurencyjne w katalogu zdalnym,
- dwa tryby filtrowania według daty modyfikacji:
  - elementy starsze niż wskazana data,
  - elementy zmodyfikowane dokładnie w wskazanym dniu,
- opcjonalny filtr rozszerzeń plików, np. `.pdf`, `.zip` lub `.tar.gz`,
- opcjonalne usuwanie pustych katalogów,
- podgląd nazwy, pełnej ścieżki zdalnej, daty modyfikacji i rozmiaru,
- podsumowanie liczby dopasowanych elementów i ich łącznego rozmiaru,
- ciemny, prosty interfejs w technologii WPF.

## Technologie

- **C# / .NET 10**
- **WPF** – aplikacja desktopowa systemu Windows
- **FluentFTP 55.1.0**

## Wymagania

- Windows,
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0),
- dostęp do serwera FTP,
- host, port, nazwa użytkownika i hasło.

Projekt korzysta obecnie z `FtpEncryptionMode.None`, więc połączenie nie jest szyfrowane. Nie używaj tego narzędzia do przesyłania poufnych danych przez niezaufane sieci.

## Uruchomienie

### Z Visual Studio

1. Otwórz `ftp_file_remover/ftp_file_remover.slnx`.
2. Ustaw projekt `ftp_file_remover` jako projekt startowy.
3. Uruchom aplikację klawiszem **F5**.

### Z wiersza polecenia

```powershell
dotnet restore ./ftp_file_remover/ftp_file_remover/ftp_file_remover.csproj
dotnet run --project ./ftp_file_remover/ftp_file_remover/ftp_file_remover.csproj
```

## Konfiguracja połączenia

### Ręcznie

W zakładce **Ręcznie** podaj:

- adres hosta lub adres IP,
- port FTP,
- nazwę użytkownika,
- hasło,
- ścieżkę bazową na serwerze.

### Plik TXT

Plik tekstowy musi zawierać parametry w formacie `klucz=wartość`:

```text
host=ftp.mojserwer.pl
port=21
user=admin_backup
password=TajneHaslo123
remotepath=/backups/prod/
```

### Plik XML

Aplikacja może wczytać XML o następującej strukturze:

```xml
<?xml version="1.0" encoding="utf-8"?>
<FtpConfig>
  <Host>ftp.mojserwer.pl</Host>
  <Port>21</Port>
  <Username>admin_backup</Username>
  <Password>TajneHaslo123</Password>
  <RemotePath>/backups/prod/</RemotePath>
</FtpConfig>
```

Szablon można wygenerować bezpośrednio z zakładki **Plik XML**. Plik zostanie zapisany jako `ftp-config.xml` w bieżącym katalogu aplikacji.

> [!CAUTION]
> Pliki TXT i XML przechowują hasło w postaci jawnej. Przechowuj je w zabezpieczonym katalogu i nie umieszczaj ich w repozytorium.

## Sposób użycia

1. Wybierz metodę konfiguracji połączenia.
2. Kliknij **„Testuj połączenie z serwerem FTP”**.
3. Wybierz kryterium daty i datę graniczną.
4. Opcjonalnie wpisz filtr rozszerzenia, np. `.log`.
5. Opcjonalnie zaznacz **„Usuń puste foldery”**.
6. Kliknij **„Skanuj (Podgląd)”** i przejrzyj znalezione elementy.
7. Dopiero po sprawdzeniu listy kliknij **„Usuń dopasowane”**.

## Struktura projektu

```text
FTP_File_Remover/
├── README.md
└── ftp_file_remover/
    ├── ftp_file_remover.slnx
    └── ftp_file_remover/
        ├── App.xaml
        ├── App.xaml.cs
        ├── MainWindow.xaml
        ├── MainWindow.xaml.cs
        └── model/
            └── ElementToDeleteData.cs
```

## Status projektu

Projekt jest w fazie rozwoju i obecnie oferuje podstawowy przepływ skanowania i usuwania danych. Potencjalne kierunki dalszego rozwinięcia to szyfrowane połączenia FTPS, bezpieczniejsze zarządzanie poświadczeniami, potwierdzenie przed usunięciem oraz testy jednostkowe i integracyjne.

# ParkManager

Aplikacja do obsługi parkingu. Projekt z programowania obiektowego w C#.

## Uruchomienie

Visual Studio 2022 (17.8 lub nowsze), pakiet .NET desktop development i SDK .NET 8.
Otworzyć `ParkManager.sln` i uruchomić klawiszem F5. NuGet pobierze Microsoft.Data.Sqlite.
Baza SQLite powstaje automatycznie w `%LOCALAPPDATA%\ParkManager\parking.db`.

## Obsługa

1. W zakładce Pojazdy dodać pojazd, np. RZ12345, Samochód.
2. W zakładce Miejsca dodać miejsce A01.
3. W zakładce Wjazd / wyjazd wybrać pojazd i miejsce, zarejestrować wjazd.
4. Zaznaczyć postój i zarejestrować wyjazd. Opłata pojawi się w oknie i w historii.
5. W zakładce Taryfa można zmienić stawkę dla kolejnych postojów.

Opłata jest liczona za rozpoczęte godziny: samochód 100%, motocykl 50%, bus 150% stawki bazowej. Nie można usunąć pojazdu ani miejsca powiązanego z historią.

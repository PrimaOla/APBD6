# APBD6

REST API dla wizyt w przychodni przygotowane na ćwiczenia APBD 6.

Projekt jest aplikacją ASP.NET Core Web API opartą na kontrolerach. Komunikacja z bazą danych SQL Server jest wykonana ręcznie przez ADO.NET z użyciem `Microsoft.Data.SqlClient`. Projekt nie używa Entity Framework.

## Technologie

- .NET 8
- ASP.NET Core Web API
- SQL Server
- ADO.NET
- Microsoft.Data.SqlClient
- Swagger

## Baza Danych

Skrypty SQL znajdują się w katalogu głównym projektu:

- `01_create_and_seed_clinic.sql` - tworzy bazę `ClinicAdoNet`, tabele i dane testowe.
- `02_drop_clinic_tables.sql` - usuwa tabele z bazy.
- `03_drop_clinic_database.sql` - usuwa całą bazę.

Model bazy obejmuje:

- `Specializations`
- `Doctors`
- `Patients`
- `Appointments`

## Uruchomienie SQL Server W Dockerze

```powershell
docker run `
  -e "ACCEPT_EULA=Y" `
  -e "MSSQL_SA_PASSWORD=TwojeHaslo123!" `
  -p 1433:1433 `
  --name sqlserver `
  -d mcr.microsoft.com/mssql/server:2022-latest
```

Po uruchomieniu kontenera odczekaj kilkanaście sekund i wykonaj skrypt tworzący bazę:

```powershell
sqlcmd -S localhost,1433 -U sa -P "TwojeHaslo123!" -i "C:\Users\48797\szkolne2\APBD6\01_create_and_seed_clinic.sql"
```

Connection string w `appsettings.json`:

```text
Server=localhost,1433;Database=ClinicAdoNet;User Id=sa;Password=TwojeHaslo123!;TrustServerCertificate=True
```

## Uruchomienie API

```powershell
cd C:\Users\48797\szkolne2\APBD6
dotnet run
```

Swagger:

```text
http://localhost:5109/swagger
```

Można też użyć pliku:

```text
APBD6.http
```

## Endpointy

| Metoda | Endpoint | Opis |
| --- | --- | --- |
| GET | `/api/appointments` | Zwraca listę wizyt. Obsługuje filtry `status` i `patientLastName`. |
| GET | `/api/appointments/{idAppointment}` | Zwraca szczegóły jednej wizyty. |
| POST | `/api/appointments` | Tworzy nową wizytę ze statusem `Scheduled`. |
| PUT | `/api/appointments/{idAppointment}` | Aktualizuje istniejącą wizytę. |
| DELETE | `/api/appointments/{idAppointment}` | Usuwa wizytę, jeśli nie jest zakończona. |

## Przykładowe Żądanie POST

```json
{
  "idPatient": 1,
  "idDoctor": 2,
  "appointmentDate": "2027-05-20T10:30:00",
  "reason": "Control visit"
}
```

## Przykładowe Żądanie PUT

```json
{
  "idPatient": 1,
  "idDoctor": 1,
  "appointmentDate": "2027-05-22T12:00:00",
  "status": "Scheduled",
  "reason": "Rescheduled cardiology consultation",
  "internalNotes": "Patient asked for a later hour."
}
```

## Reguły Biznesowe

- Pacjent musi istnieć i być aktywny.
- Lekarz musi istnieć i być aktywny.
- Nowa wizyta musi mieć termin w przyszłości.
- Opis wizyty jest wymagany i może mieć maksymalnie 250 znaków.
- Status wizyty musi być jednym z: `Scheduled`, `Completed`, `Cancelled`.
- Lekarz nie może mieć dwóch zaplanowanych wizyt dokładnie w tym samym terminie.
- Nie można zmienić terminu wizyty o statusie `Completed`.
- Nie można usunąć wizyty o statusie `Completed`.

## Statusy HTTP

- `200 OK` - poprawny odczyt albo aktualizacja.
- `201 Created` - poprawne utworzenie wizyty.
- `204 No Content` - poprawne usunięcie wizyty.
- `400 Bad Request` - błędne dane wejściowe.
- `404 Not Found` - wizyta nie istnieje.
- `409 Conflict` - naruszenie reguły biznesowej.

## Testy Manualne

Sprawdzone scenariusze:

- Pobranie listy wizyt.
- Pobranie listy z filtrami `status` i `patientLastName`.
- Pobranie szczegółów istniejącej wizyty.
- Obsługa `404` dla nieistniejącej wizyty.
- Dodanie poprawnej wizyty.
- Obsługa `400` dla wizyty w przeszłości.
- Obsługa `409` dla konfliktu terminu lekarza.
- Aktualizacja wizyty.
- Usunięcie wizyty `Scheduled`.
- Obsługa `409` przy próbie usunięcia wizyty `Completed`.

## Uwagi

Wszystkie wartości pochodzące z route, query stringa oraz body są przekazywane do SQL przez parametry `SqlCommand`. API zwraca DTO i nie udostępnia bezpośrednio struktury tabel bazy danych.

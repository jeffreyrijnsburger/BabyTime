# BabyTime

BabyTime is een zelfgehost gezinsdashboard voor voeding, groei en de voorbereiding op de komst van een baby. Registreer voedingen met timers voor links en rechts, bekijk grafieken voor gewicht, lengte en temperatuur, en exporteer registraties naar PDF. Het dashboard biedt ook een checklist, fotoalbum en gedeelde bestanden. De Android-app ondersteunt browseraanmelding, vertrouwde apparaten en meldingen voor de volgende voeding.

## Webapp starten

Je hebt de .NET 10 SDK en een PostgreSQL-database nodig. Maak een lege database en een databasegebruiker die daarin tabellen mag aanmaken en wijzigen.

1. Kopieer `BabyTime.Web/appsettings.example.json` naar `BabyTime.Web/appsettings.json`.
2. Vul bij `ConnectionStrings.Postgres` je verbindingsreeks in, bijvoorbeeld `Host=localhost;Port=5432;Database=babytime;Username=babytime;Password=<databasewachtwoord>`.
3. Configureer beide ouderaccounts met unieke e-mailadressen en sterke wachtwoorden van minstens twaalf tekens, met hoofdletters, kleine letters, cijfers en speciale tekens.
4. Start de app vanuit de repository.

   ```bash
   dotnet run --project BabyTime.Web --launch-profile http
   ```

Open [localhost:5044/inloggen](http://localhost:5044/inloggen). Bij de eerste start past BabyTime de databasemigraties toe, maakt het de ouderaccounts aan en vult het een voorbeeldprofiel en een checklist in.

Gebruik HTTPS voor een gedeelde installatie. Bewaar databasegegevens en ouderwachtwoorden buiten Git. Bewaar ook je database, uploads en ASP.NET Core Data Protection-sleutels op duurzame opslag.

## Android

Zie [de Android-bouwinstructies](BabyTime.Android/README.md) voor de SDK-vereisten en het bouwen van de APK. De standaardbuild verwijst naar de huidige BabyTime-installatie. Gebruik voor een eigen installatie je eigen HTTPS-host in `MainActivity.java`, `BrowserSignIn.java` en `FeedingNotification.java`. Onderteken je eigen APK met je eigen sleutel.

## Tests

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

## Licentie

De BabyTime-broncode valt onder de [MIT-licentie](LICENSE). Gebundelde bibliotheken behouden hun eigen licenties. Deze staan bij de bibliotheken in [BabyTime.Web/wwwroot/lib](BabyTime.Web/wwwroot/lib).

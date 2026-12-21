# BabyTime

BabyTime is a self-hosted dashboard for two parents to share feeding logs, growth measurements and everyday planning. Record a feed on your phone, check the history from a laptop, and keep family notes, lists and files on the same server.

[User guide](docs/user-guide.md) · [Screenshot gallery](docs/screenshots/README.md) · [Illustrated brochure](docs/screenshots/BabyTime-overview.pdf) · [Run BabyTime](#run-the-web-app-locally)

[Español](docs/es/README.md) · [Français](docs/fr/README.md) · [Deutsch](docs/de/README.md) · [Português](docs/pt-BR/README.md) · [简体中文](docs/zh-CN/README.md)

<p align="center">
  <img src="docs/screenshots/dashboard.png" width="960" alt="BabyTime dashboard with a demo baby profile, shared memo and checklist summary">
</p>

## Features at a glance

| Feature | What you can do | See it |
| --- | --- | --- |
| Feeding | Time the left and right sides in one session, add past feeds manually and record spit-up, diapers and notes. | [Feeding walkthrough](docs/user-guide.md#feeding) |
| Next feeding | See suggested times from 3 to 5 hours after the last feeding started. Keep those times in an ongoing Android notification. | [Notification walkthrough](docs/user-guide.md#show-the-next-feeding-in-notifications) |
| Pumping | Save the milk expressed on each side in milliliters, record duration and a note, and review the session history and totals. | [Pumping walkthrough](docs/user-guide.md#pumping) |
| Shared reminders | Schedule a one-time or repeating reminder for both caregivers. Each phone can receive its own notification. | [Reminder setup](docs/user-guide.md#shared-reminders) |
| Weight, length and temperature | Log each measurement on its own page. Review charts and history with preset or custom date ranges. | [Measurement walkthrough](docs/user-guide.md#weight-length-and-temperature) |
| Baby profiles and dashboard | Keep separate baby profiles with birth dates, due dates and notes. See age or pregnancy progress, shared memos and upcoming tasks. | [Dashboard and profiles](docs/user-guide.md#dashboard-and-baby-profiles) |
| Checklist and purchases | Assign tasks and track due dates. Keep a shopping list with prices, quantities and purchase status. | [Planning walkthrough](docs/user-guide.md#checklist-and-purchases) |
| Photos, files and chat | Keep an album, upload documents for both parents and share quick updates. | [Sharing walkthrough](docs/user-guide.md#photos-files-and-chat) |
| PDF exports | Download records from a single section or a combined dossier from the Dashboard. | [Export walkthrough](docs/user-guide.md#pdf-exports) |
| Web and Android | Sign in from a browser or the Android app. Set your own start page and accent color, and manage trusted Android devices. | [Account settings](docs/user-guide.md#android-and-account-settings) |

## What it looks like

### Log a feeding

Choose **Start left** or **Start right**, switch sides if needed and select **Finish** when you are done. The history shows how much time was recorded on each side. Use the period controls and filters to find earlier sessions. [Feeding instructions](docs/user-guide.md#feeding)

![Feeding overview with next feeding times and a chart showing left and right durations](docs/screenshots/feeding.png)

### Follow growth

Choose **Weight**, **Length** or **Temperature**, then select a baby and a date range. Add a measurement beside the chart or export the selected readings to PDF. [Measurement instructions](docs/user-guide.md#weight-length-and-temperature)

![Weight history with date ranges, a chart and the form for adding a measurement](docs/screenshots/weight.png)

### Share plans with the other parent

The checklist supports assignments and due dates. The shopping list tracks quantities and estimated prices. You can keep reference links, files and quick updates alongside the rest of the family's records. [Checklist and purchases](docs/user-guide.md#checklist-and-purchases) · [Photos, files and chat](docs/user-guide.md#photos-files-and-chat)

## Android

The Android app connects to the same BabyTime server. You can approve sign-in in your browser, manage trusted devices in BabyTime and tap the ongoing **Next feeding** notification to return to Feeding. It supports Android 11 and later. [Android setup and build guide](BabyTime.Android/README.md)

## Run the web app locally

Install the .NET 10 SDK and PostgreSQL. Create an empty database and a role that can create and modify tables in its schema.

1. Copy the sample configuration from the repository root.

   ```bash
   cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
   ```

2. Set `ConnectionStrings.Postgres` in the copied file. For example, use the following format with your own database and credentials.

   ```text
   Host=localhost;Port=5432;Database=babytime;Username=babytime;Password=<database-password>
   ```

3. Fill in both `SeedParents` entries with distinct email addresses and passwords of at least 12 characters. Each password must contain uppercase and lowercase letters, a digit and a special character.
4. Start the server from the repository root.

   ```bash
   dotnet run --project BabyTime.Web --launch-profile http
   ```

Open [the local sign-in page](http://localhost:5044/inloggen) and choose your language from the language menu. BabyTime supports Dutch, English, Spanish, French, German, Brazilian Portuguese and Simplified Chinese. On first startup, BabyTime applies the database migrations, creates both parent accounts and adds a sample baby profile and checklist. Set `SeedCulture` to a supported language tag before the first startup to create the sample entries in that language.

For a fresh database, also apply the included SQL migration for Purchases, Photos and related links after the first startup. Use the same database role you configured for the web app. The command below uses the example local database names.

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

For a shared installation, serve BabyTime over HTTPS. Store credentials in environment variables or the ignored `appsettings.json`. Back up the PostgreSQL database and `wwwroot/uploads/`. Set `DataProtection:KeyPath` to a persistent directory so sign-in sessions can survive an app redeployment.

## Run the tests

Run the test project from the repository root.

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

To include the PostgreSQL integration tests, set `BABYTIME_TEST_POSTGRES` to a connection string for a dedicated test server. The test role needs permission to connect to the `postgres` database and create databases. The test suite creates and drops its own temporary database.

## Contribute

Report a bug, suggest a feature or open a pull request. AI-assisted contributions are welcome. [Contribution guide](CONTRIBUTING.md)

## License

BabyTime's source code is available under the [MIT License](LICENSE). Bundled libraries retain their own licenses, see [the bundled library licenses](BabyTime.Web/wwwroot/lib) and [the Noto Sans CJK font license](BabyTime.Web/PdfFonts/OFL-NotoSansCJK.txt).

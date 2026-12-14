# BabyTime

BabyTime is a self-hosted family dashboard for tracking feeding and growth and preparing for a new baby. The web app supports separate left and right feeding timers, charts for weight, length and temperature, PDF exports, a checklist, a photo album and shared files.

The Android app connects to a BabyTime server and supports browser sign-in, trusted devices and an ongoing notification with the next feeding times. [Android setup and build guide](BabyTime.Android/README.md)

## See BabyTime in action

<p align="center">
  <img src="docs/screenshots/dashboard.png" width="960" alt="BabyTime dashboard with a fictional baby profile, account overview and family notes">
</p>

Keep a feeding log, follow growth over time and share a checklist with your family. The showcase walks through all the main screens with fictional data. [Screenshot gallery](docs/screenshots/README.md) · [Download the illustrated brochure](docs/screenshots/BabyTime-overview.pdf)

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

Open [the local sign-in page](http://localhost:5044/inloggen) and choose **EN** to use the English interface. On first startup, BabyTime applies the database migrations, creates the two parent accounts and adds a sample baby profile and checklist.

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

BabyTime's source code is available under the [MIT License](LICENSE). Bundled libraries retain their own licenses, which are included in [BabyTime.Web/wwwroot/lib](BabyTime.Web/wwwroot/lib).

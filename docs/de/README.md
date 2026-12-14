# BabyTime auf Deutsch

BabyTime ist eine Familienübersicht für deinen eigenen Server. Zwei Elternkonten teilen sich Stillprotokolle, Messungen, Aufgaben, Einkäufe, Fotos, Dateien und Nachrichten. Startseite und Akzentfarbe sind persönliche Einstellungen.

Wähle **Deutsch** im Sprachmenü auf der Anmeldeseite oder in der oberen Navigation. Die Abbildungen zeigen eine erfundene Familie in der englischen Oberfläche.

![Familienübersicht mit Babyprofil, Notizen und Aufgaben](../screenshots/dashboard.png)

## Stillen

Wähle unter **Stillen** das Baby und anschließend **Links starten** oder **Rechts starten**. Beim Wechsel der Seite bleibt die Stillmahlzeit dieselbe. Du kannst pausieren und auf einer beliebigen Seite fortsetzen. Mit **Beenden** speicherst du einen Eintrag mit beiden Zeiten. Der Timer bleibt auf dem Server gespeichert, wenn du die Seite neu lädst. In unterstützten Browsern bleibt der Bildschirm bei sichtbarem Tab und laufendem Timer an.

Nach dem Stillen fragt BabyTime nach Spucken, einer nassen Windel und Stuhlgang. Jede Antwort wird einzeln gespeichert. Mit **Später eintragen** kannst du die Fragen schließen und jederzeit bei der letzten Stillmahlzeit wieder öffnen. Mit **Eintrag hinzufügen** kannst du rückwirkend eine Stillmahlzeit erfassen. Wähle eine oder beide Seiten, gib bei zwei Seiten die letzte an und lass unbekannte Zeiten leer. Du kannst auch eine einzelne Beobachtung oder Notiz eintragen.

Die fünf Zeiten unter **Nächste Stillmahlzeit** werden ab Beginn der letzten Stillmahlzeit berechnet: 3, 3½, 4, 4½ und 5 Stunden später. Im Verlauf kannst du zwischen **Tag**, **Woche** und **Monat** wechseln, ein Datum auswählen, nach Seite oder Spucken filtern und die Notizen durchsuchen.

![Stilltimer, mögliche nächste Zeiten und Verlauf](../screenshots/feeding.png)

![Fragen zu Spucken, Urin und Stuhl nach dem Stillen](feeding-observations.png)

## Abpumpen

Wähle unter **Abpumpen** das Baby sowie Datum und Uhrzeit. Trage die Milliliter pro Seite ein und ergänze bei Bedarf eine Notiz. Lass eine Seite ohne Messung frei oder gib `0` für eine gemessene Menge von null ein. Du kannst Zeiträume auswählen, Summen ansehen und Einträge bearbeiten oder löschen. Über den PDF-Export lädst du die ausgewählten Sitzungen herunter. Die Dauer kannst du in Minuten eintragen.

![Abpumpvorgänge nach Seite](../screenshots/pumping.png)

## Gewicht, Körperlänge und Temperatur

Für jede Messung gibt es eine eigene Seite mit Diagramm, Verlauf und PDF-Export. Gib Gewicht in Gramm, Körperlänge in Zentimetern und Temperatur in Grad Celsius ein. Wähle das Baby, gib Datum, Uhrzeit und Wert an und speichere. Die Auswahl von 7, 30 oder 90 Tagen, **Alle Daten** oder einem eigenen Zeitraum gilt für das Diagramm und die Liste. Gespeicherte Messungen lassen sich bearbeiten und löschen. Beim Temperaturdiagramm stehen farbliche Bereiche und weiterführende Links.

![Gewichtsdiagramm mit Zeitraum und Eingabeformular](../screenshots/weight.png)

[Körperlänge](../screenshots/length.png) · [Temperatur](../screenshots/temperature.png)

## Familienplanung

- **Babyprofile und Übersicht.** Erfasse Namen, Geburtsdatum, Schwangerschaftsbeginn oder voraussichtlichen Geburtstermin. Die Übersicht zeigt das Alter oder den Schwangerschaftsfortschritt, gemeinsame Notizen und anstehende Aufgaben. [Babyprofile](../screenshots/baby-profiles.png)
- **Checkliste.** Aufgaben lassen sich zuweisen, priorisieren, terminieren und mit Links oder Fotos ergänzen. Filtere nach Status, Kategorie oder zuständiger Person. [Checkliste](../screenshots/checklist.png)
- **Einkäufe.** Halte Mengen, geschätzte Einzelpreise und Produktlinks fest. Markiere erledigte Einkäufe und sieh dir die geschätzte Gesamtsumme und den offenen Betrag an. [Einkäufe](../screenshots/purchases.png)
- **Fotos, Dateien und Chat.** Ergänze Fotos um Beschriftungen, lade gemeinsame Dokumente hoch und schicke dem anderen Elternteil eine kurze Nachricht. [Fotos](../screenshots/photos.png) · [Dateien](../screenshots/files.png) · [Chat](../screenshots/chat.png)
- **PDF.** Lade einen Bereich oder über die Übersicht das gesamte Dossier herunter. Messungs-PDFs richten sich nach dem ausgewählten Profil und Zeitraum. Der Stillauszug enthält den gespeicherten Verlauf aller Profile. Links zu Originaldateien erfordern eine Anmeldung.

## Android und Einstellungen

Die App benötigt Android 11 oder neuer und eine Internetverbindung. Bei der Browseranmeldung öffnet sie den Standardbrowser zur Bestätigung des Geräts. Ist der Browser bereits angemeldet, bestätige das Gerät und wähle **BabyTime öffnen**. Die direkte Anmeldung in der App ist ebenfalls möglich. Unter **Einstellungen → Geräteverwaltung** findest du die vertrauenswürdigen Geräte und kannst den Zugriff widerrufen.

Öffne in der Android-App **Stillen → Stillbenachrichtigung**, wähle das Baby und schalte die Benachrichtigung ein. Erlaube Benachrichtigungen, wenn Android danach fragt. Ein Tipp auf die Benachrichtigung öffnet Stillen. PDFs werden unter Downloads gespeichert. Ab Android 13 lässt sich die App-Sprache in den Android-Einstellungen wählen. Die Sprache der Familienübersicht stellst du in BabyTime ein.

Unter **Einstellungen** kannst du Startseite und Akzentfarbe ändern. Standardmäßig öffnet sich Stillen. Bei einem Verbindungsabbruch lädt **Jetzt neu laden** dieselbe Seite erneut. [Einstellungen](../screenshots/settings.png) · [Timer im mobilen Browser](../screenshots/feeding-mobile.png)

## Installation und Tests

Installiere das .NET 10 SDK und PostgreSQL. Erstelle eine leere Datenbank mit einem Benutzer, der ihre Tabellen anlegen und ändern darf. Kopiere die Beispielkonfiguration, ergänze die PostgreSQL-Verbindungszeichenfolge und richte zwei Elternkonten ein. Verwende unterschiedliche Adressen und Passwörter mit mindestens 12 Zeichen, Groß- und Kleinbuchstaben, einer Ziffer und einem Sonderzeichen. Setze `SeedCulture` auf `de-DE`, um die Startaufgaben auf Deutsch anzulegen. Bereits gespeicherte Inhalte bleiben in ihrer ursprünglichen Sprache.

```bash
cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
dotnet run --project BabyTime.Web --launch-profile http
```

Führe nach dem ersten Start das Skript für Einkäufe und Fotos aus.

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

Öffne [die lokale Anmeldung](http://localhost:5044/inloggen). Nutze für eine gemeinsam verwendete Installation HTTPS. Speichere Zugangsdaten in Umgebungsvariablen oder in der lokalen, von Git ignorierten Datei. Sichere Datenbank, Uploads und Datenschutzschlüssel. Lege unter `DataProtection:KeyPath` ein dauerhaftes Verzeichnis fest.

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

Für PostgreSQL-Integrationstests setze `BABYTIME_TEST_POSTGRES` auf die Verbindungszeichenfolge eines Testservers. Die Rolle muss sich mit `postgres` verbinden und Datenbanken anlegen dürfen. Die Tests erstellen und entfernen ihre eigene temporäre Datenbank.

## Android bauen

Du benötigst Bash, JDK 17, Android SDK Platform 36, D8/R8 sowie `aapt2`, `zipalign`, `apksigner` und `zip`. Setze `JAVA_HOME`, `ANDROID_JAR` und `R8_JAR`. Explizite Programmpfade kannst du über `AAPT2` und `ZIPALIGN` angeben. Für einen eigenen HTTPS-Server passe die Adressen in `MainActivity.java`, `BrowserSignIn.java` und `FeedingNotification.java` vor dem Build an.

```bash
bash BabyTime.Android/build.sh
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk
apksigner verify BabyTime.Android/build/BabyTime.apk
```

Signiere die APK mit deinem eigenen Schlüssel. Ein Update von `com.infamust.babytime` benötigt denselben Schlüssel wie die vorhandene App und einen höheren `versionCode` im Manifest.

## Mitwirken und Lizenz

Beschreibe Fehler mit App-Version, Plattform und Schritten zum Nachstellen. Erstelle für einen Beitrag einen Fork und einen Branch von `main`, führe die Tests aus und öffne einen Pull Request. Erkläre die Änderung und deine Prüfungen. Bei Änderungen der Oberfläche kannst du Screenshots mit fiktiven Daten hinzufügen.

KI-Unterstützung für Code, Tests, Übersetzungen und Dokumentation ist erlaubt. Prüfe das Ergebnis, beachte die Lizenzen und halte Zugangsdaten und private Familiendaten aus KI-Anfragen und Beiträgen heraus. BabyTime steht unter der [MIT-Lizenz](../../LICENSE). Bibliotheken und die Schrift für chinesische PDFs behalten ihre eigenen Lizenzen.

[Vollständige Galerie](../screenshots/README.md) · [Deutsche Broschüre](BabyTime-overview.pdf)

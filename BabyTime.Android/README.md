# BabyTime voor Android

De app opent het eigen BabyTime-dashboard op baby.infamust.com. De website en de app delen dezelfde gegevens, startpagina en accentkleur. PDF-downloads komen in Downloads. De app vereist een internetverbinding en Android 11 of hoger.

Bij de eerste aanmelding opent de app de standaardbrowser. Bevestig daar het apparaat en kies **Open BabyTime**. Een bestaande browsersessie kan daarvoor worden hergebruikt. De gewone login is ook beschikbaar. De sessie blijft bewaard op het apparaat. In **Instellingen → Apparaatbeheer** kun je via de browser gekoppelde Android-apparaten bekijken en hun toegang intrekken.

Bouw met JDK 17, Android SDK 36, aapt2, zipalign, D8 en zip. Zet ANDROID_JAR, R8_JAR en JAVA_HOME en voer `bash build.sh` uit. Het buildscript maakt `build/BabyTime-unsigned.apk`. Onderteken het pakket voor installatie met apksigner en de bestaande BabyTime-ondertekeningssleutel. De pakketnaam is `com.infamust.babytime`.

Het adaptieve icoon bevat een eigen beeldmerk van een slapende baby in een mintgroene deken en een koraalkleurig hartje. Hetzelfde beeldmerk staat naast de naam BabyTime in het logo.

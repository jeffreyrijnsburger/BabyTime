# BabyTime for Android

The Android app requires Android 11 or later and an internet connection. It shares the same records, start page and accent color as the web app. PDF exports are saved in Downloads.

## Sign in and manage devices

On first sign-in, the app opens the default browser. If you already have a BabyTime session there, confirm the device and choose **Open BabyTime** to return to the app. You can also sign in directly in the app. To review or revoke browser-linked devices, go to **Settings → Device management**.

## Show the next feeding in notifications

Open **Feeding**, select the baby and choose **Feeding notification**. Choose **Turn on** and allow notifications when Android prompts you. The ongoing notification shows times from 3 to 5 hours after the start of that baby's last recorded feeding. Tap the notification to open Feeding. Use **Turn off** in the same settings to remove it.

The guide includes a screenshot of the feeding timer in the mobile web interface and steps for device approval and account settings. [Android walkthrough](../docs/user-guide.md#android-and-account-settings)

## Shared reminders

Use Android 1.5.0 or later with BabyTime Web 0.7.17 or later. Each caregiver signs in on their own phone, opens **Reminders → Notifications on this phone** and chooses **Turn on**. Allow notifications and, if offered, alarms and reminders. Reopen this control to check the last successful sync or disable alerts on this device. Turning off notifications on one phone leaves the shared list and the other phone unchanged.

Choose a title and a future date and time in Amsterdam time. Set the reminder to run once, daily, weekly, or every two, three or four hours. Daily and weekly times follow the clock in Amsterdam. Hourly repeats follow elapsed time. Editing or deleting a reminder changes the schedule for both caregivers.

The app schedules downloaded alerts on the device. It requests a sync after changes, while active and periodically in the background. Android controls when background jobs run. Changes, cancellations and short-notice reminders can arrive late. For a reminder needed soon, open BabyTime on both phones and check the last sync time. If notifications or exact alarms are restricted, check the device settings. A phone that is offline can still show an old reminder until it receives a cancellation. Signing out clears local reminders. Sign in and enable them again to resume.

## Change the language

On Android 13 and later, open the system language settings for BabyTime to choose the language used by native notifications and prompts. Use the language menu inside BabyTime to change the dashboard language. The app supports Dutch, English, Spanish, French, German, Brazilian Portuguese and Simplified Chinese.

## Build and sign the APK

The build needs Bash, JDK 17, Android SDK Platform 36, D8/R8 and the Android build tools. Make `aapt2`, `zipalign`, `apksigner` and `zip` available on your path. Set `JAVA_HOME` to your JDK directory, `ANDROID_JAR` to the Platform 36 `android.jar` file and `R8_JAR` to the D8/R8 JAR file. The build script also accepts explicit tool paths in `AAPT2` and `ZIPALIGN`.

Run the build from the repository root.

```bash
bash BabyTime.Android/build.sh
```

The build produces `BabyTime.Android/build/BabyTime-unsigned.apk`. Sign it with your own keystore to install a new build.

```bash
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk

apksigner verify BabyTime.Android/build/BabyTime.apk
```

To update an existing installation of `com.infamust.babytime` in place, use the same signing key as the installed APK and increase `versionCode` in the Android manifest for each release.

## Connect to your own server

The default build connects to `baby.infamust.com`. Before building for another instance, set your HTTPS server in `MainActivity.java`, `BrowserSignIn.java` and `FeedingNotification.java`. These settings cover the web view, browser sign-in and notification requests. [Android Java source](src/main/java/com/infamust/babytime)

## App icon

The adaptive launcher icon shows a sleeping baby in a mint-green blanket with a coral heart. The same mark appears alongside the BabyTime name in the app logo.

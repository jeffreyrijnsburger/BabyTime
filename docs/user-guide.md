# BabyTime user guide

This guide follows the same screens you see in the English web interface. The screenshots use a fictional family and are also available in the [screenshot gallery](screenshots/README.md).

- [Get started](#get-started)
- [Feeding](#feeding)
- [Pumping](#pumping)
- [Shared reminders](#shared-reminders)
- [Weight, length and temperature](#weight-length-and-temperature)
- [Dashboard and baby profiles](#dashboard-and-baby-profiles)
- [Checklist and purchases](#checklist-and-purchases)
- [Photos, files and chat](#photos-files-and-chat)
- [PDF exports](#pdf-exports)
- [Android and account settings](#android-and-account-settings)

## Get started

1. Sign in with one of the parent accounts configured for your BabyTime server. On a fresh installation, the server creates both accounts when it starts.
2. Choose your language on the sign-in page or from the language menu in the navigation.
3. Open **Baby profiles** to edit the sample profile or add a new one. Use the baby picker on Feeding and the measurement pages if you have multiple profiles.
4. Open **Feeding** to log a session or **Dashboard** to see baby profiles, shared memos and checklist items.

Both parent accounts use the same family records. The start page and accent color are saved per account. [Web app setup](../README.md#run-the-web-app-locally)

## Feeding

### Time a session

1. On **Feeding**, choose **Start left** or **Start right**.
2. Select the other side during the feed to switch timers. Both durations stay in the same session.
3. Use **Pause** for a break. Select the side you want to resume on when you continue.
4. Choose **Finish** to close the session. In **After the feeding**, answer the questions about spit-up, a wet diaper and stool. Each answer saves separately. Choose **Record later** to close the questions and reopen them from the last feeding when ready.

A running timer is saved on the server, so reloading the page can restore the session. On supported browsers, BabyTime keeps the screen awake while the timer is running and the tab is visible.

### Add a past feeding or an observation

Choose **Add a log entry** in the overview and enter the date and time. Select the side or sides used and enter each duration you know. If you select both sides, choose which side you finished on. Leave a side's duration blank if it is unknown. You can also log spit-up, wet or stool diapers and a note, including an observation without a feeding.

### Find the next feeding and review history

**Next feeding** shows five times calculated from the start of the last recorded feeding. The offsets are 3, 3½, 4, 4½ and 5 hours. For example, a feed starting at 08:15 gives times from 11:15 through 13:15 in half-hour steps.

Switch between **Day**, **Week** and **Month** in the feeding overview. Use the date picker to move to a particular period. Filter by side or spit-up, or search the notes. The overview shows separate left and right durations alongside counts for feedings and diaper observations.

![Feeding overview with a side picker, next feeding times and the period chart](screenshots/feeding.png)

![Quick questions about spit-up, a wet diaper and stool after feeding](screenshots/feeding-observations.png)

The [mobile timer screenshot](screenshots/feeding-mobile.png) shows an active feed. For the Android notification, see [Android and account settings](#android-and-account-settings).

## Pumping

1. Open **Pumping**. Select a baby if your household has more than one profile.
2. Enter the session date and time, then the amount expressed on the left and right in milliliters. Leave a side blank if you did not record it. Enter `0` when you measured zero.
3. Add the session duration in minutes and a note if you have them. Select **Save**.
4. Use the date range to review sessions and totals. Each entry has edit and delete buttons.

Choose **Download PDF** for the selected baby's pumping history and date range. The PDF includes the amounts per side, the session total, duration and note.

![Pumping log with per-side amounts, duration, a session note and totals](screenshots/pumping.png)

## Shared reminders

Open **Reminders**. Enter a title, select a future date and time in Amsterdam time and choose a repeat option. Choose **Save**. Both caregivers see the same schedule. Use the pencil to update a reminder or the bin to remove it for both caregivers, including future repetitions.

Choose **Notifications on this phone** on each Android phone. See [shared reminder setup and sync timing](../BabyTime.Android/README.md#shared-reminders) for permissions and background delivery. [Mobile example in Dutch](screenshots/README.md#shared-reminders)

## Weight, length and temperature

Each measurement type has its own page, chart, history and PDF export.

| Page | What to enter |
| --- | --- |
| **Weight** | Grams, for example `5220`. |
| **Length** | Centimeters, for example `56.2`. |
| **Temperature** | Degrees Celsius, for example `37.0`. The chart and history use colored bands. Guidance links are shown below the chart. |

Choose a baby, enter when the measurement was taken, enter the value and select **Save**. Use **7 days**, **30 days**, **90 days** or **All dates** to change the view, or open **Custom date range** and choose your own dates. The range controls both the chart and the history. Use the edit or delete icon beside a saved measurement to correct it.

Choose **Download PDF** from a measurement page to export the chosen baby's chart and readings for the selected range.

![Weight page with range presets, a trend chart and the measurement form](screenshots/weight.png)

[Length chart](screenshots/length.png) · [Temperature chart](screenshots/temperature.png)

## Dashboard and baby profiles

Open **Baby profiles → New baby** to add a nickname, birth date, pregnancy start date, due date or notes. Add the dates that apply to the profile. A profile with a birth date shows the baby's age. Before a birth date is recorded, the dashboard can show the pregnancy week and due date status from the dates you entered.

The **Dashboard** brings those profiles together with shared memos, upcoming checklist items and open items. Add a memo for a quick handover. Use the checklist for tasks that need an assignee, status or due date.

![The family dashboard with a baby profile and a shared memo](screenshots/dashboard.png)

[Baby profile screen](screenshots/baby-profiles.png)

## Checklist and purchases

### Checklist

Create a task with a title. Set a category, priority, assignee, due date or pregnancy week as needed. Add a link or photo to keep reference material with the task. Use the checklist filters to find tasks by status, category, priority, parent or due date. Mark a completed task as done from its card.

![Checklist filters and tasks for a demo family](screenshots/checklist.png)

### Purchases

Use **Purchases** to keep a shopping list with a category, estimated unit price and quantity for each item. Mark items as purchased as you go. The page shows estimated totals and lets you keep product links with the related item.

![Purchase cards with quantities, prices and purchase status](screenshots/purchases.png)

## Photos, files and chat

| Screen | How to use it |
| --- | --- |
| **Photos** | Choose **Add photo**, then add a caption or related link from the photo card. |
| **Files** | Choose **Add file** for a document you both need. Use its download link to get the original file. |
| **Chat** | Send a short message to the other parent. Each message shows who sent it. |

![A shared file with a name, upload date and download action](screenshots/files.png)

[Photo album](screenshots/photos.png) · [Family chat](screenshots/chat.png)

## PDF exports

- Use **Download PDF** on a screen to export that section. For example, the feeding export includes the feeding history across profiles, and a measurement export follows the baby and date range selected on that screen.
- Use **Dossier PDF** on the **Dashboard** for one document across sections, such as profiles, feeding, measurements, tasks and memos.
- File entries in a PDF contain links back to BabyTime. Opening an original shared file still requires sign-in.

The Android app saves PDF downloads in Downloads.

## Android and account settings

### Sign in and manage devices

Open the Android app and choose browser sign-in. If the standard browser already has a BabyTime session, approve the device there and choose **Open BabyTime** to return to the app. You can also sign in directly in the app. Open **Settings → Device management** to review or revoke browser-linked devices.

### Show the next feeding in notifications

In the Android app, open **Feeding**, select the baby and choose **Feeding notification**. Turn it on and allow Android notifications if prompted. The ongoing notification shows the suggested times for that baby. Tap it to go back to **Feeding**. You can turn the notification off from the same control.

### Personalize your account and recover a connection

In **Settings**, choose **Page to open after sign-in** and an **Accent color**, then save. Feeding is the default start page. If the web app shows a reconnect dialog, choose **Refresh now** to reload the current page. For a feeding in progress, check the restored timer after the connection returns.

![Account settings showing the start page, accent color and device management](screenshots/settings.png)

[Android installation and build guide](../BabyTime.Android/README.md) · [Sign-in screen](screenshots/sign-in.png)

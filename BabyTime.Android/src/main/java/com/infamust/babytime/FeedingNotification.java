package com.infamust.babytime;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.app.job.JobInfo;
import android.app.job.JobScheduler;
import android.content.BroadcastReceiver;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.webkit.CookieManager;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.text.NumberFormat;
import java.time.DateTimeException;
import java.time.OffsetDateTime;
import java.time.ZoneId;
import java.time.ZonedDateTime;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Objects;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.function.BooleanSupplier;

import javax.net.ssl.HttpsURLConnection;

public final class FeedingNotification extends BroadcastReceiver {
    static final String OPEN = "com.infamust.babytime.OPEN_FEEDING";
    static final String BABY = "feeding_notification_baby";
    static final String CHANNEL = "next-feeding";
    private static final String DISMISS = "com.infamust.babytime.DISMISS_FEEDING";
    private static final String ENDPOINT = "https://baby.infamust.com/android/volgende-voeding?baby=";
    private static final int ID = 180;
    private static final int JOB = 181;
    private static final ZoneId ZONE = ZoneId.of("Europe/Amsterdam");
    private static final ExecutorService NETWORK = Executors.newSingleThreadExecutor();
    private static final AtomicBoolean REFRESHING = new AtomicBoolean();

    private static final class Slot {
        final int minutes;
        final ZonedDateTime time;

        Slot(int minutes, ZonedDateTime time) {
            this.minutes = minutes;
            this.time = time;
        }
    }

    private static SharedPreferences preferences(Context context) {
        return context.getSharedPreferences("feeding_notification", Context.MODE_PRIVATE);
    }

    static int selectedBaby(Context context) {
        return preferences(context).getInt(BABY, 0);
    }

    static void enable(Context context, int baby) {
        if (selectedBaby(context) != baby) clear(context);
        preferences(context).edit().putInt(BABY, baby).apply();
        schedule(context);
        refresh(context, () -> true, null);
    }

    static void disable(Context context) {
        preferences(context).edit().remove(BABY).apply();
        context.getSystemService(JobScheduler.class).cancel(JOB);
        clear(context);
    }

    @Override public void onReceive(Context context, Intent intent) {
        if (DISMISS.equals(intent.getAction())) disable(context);
    }

    static void clear(Context context) {
        context.getSystemService(NotificationManager.class).cancel(ID);
    }

    static boolean canShow(Context context) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        NotificationChannel channel = manager.getNotificationChannel(CHANNEL);
        return manager.areNotificationsEnabled()
            && (channel == null || channel.getImportance() != NotificationManager.IMPORTANCE_NONE);
    }

    static void schedule(Context context) {
        if (selectedBaby(context) <= 0 || !canShow(context)) return;
        JobScheduler scheduler = context.getSystemService(JobScheduler.class);
        if (scheduler.getPendingJob(JOB) != null) return;
        scheduler.schedule(new JobInfo.Builder(JOB, new ComponentName(context, FeedingNotificationJob.class))
            .setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY)
            .setPeriodic(15 * 60 * 1000L)
            .setPersisted(true)
            .build());
    }

    static boolean refresh(Context context, BooleanSupplier valid, Runnable finished) {
        Context app = context.getApplicationContext();
        int baby = selectedBaby(app);
        if (baby <= 0 || !canShow(app) || !REFRESHING.compareAndSet(false, true)) return false;
        NETWORK.execute(() -> {
            try {
                if (valid.getAsBoolean()) update(app, baby, valid);
            } catch (IOException | JSONException | DateTimeException | SecurityException ignored) {
                // A failed refresh leaves the last successful notification in place.
            } finally {
                REFRESHING.set(false);
                if (finished != null) finished.run();
            }
        });
        return true;
    }

    private static void update(Context context, int baby, BooleanSupplier valid) throws IOException, JSONException {
        String address = ENDPOINT + baby;
        CookieManager cookies = CookieManager.getInstance();
        String cookie = cookies.getCookie(address);
        if (cookie == null || cookie.isEmpty()) {
            clear(context);
            return;
        }

        HttpsURLConnection connection = (HttpsURLConnection) new URL(address).openConnection();
        connection.setInstanceFollowRedirects(false);
        connection.setConnectTimeout(6000);
        connection.setReadTimeout(6000);
        connection.setRequestProperty("Cookie", cookie);
        connection.setRequestProperty("Accept", "application/json");
        try {
            int status = connection.getResponseCode();
            if (!valid.getAsBoolean() || selectedBaby(context) != baby || !Objects.equals(cookie, cookies.getCookie(address))) return;
            if (status == 401 || status == 403 || status == 302) {
                clear(context);
                return;
            }
            if (status != 200) return;

            try (InputStream input = connection.getInputStream()) {
                ByteArrayOutputStream body = new ByteArrayOutputStream();
                byte[] chunk = new byte[512];
                for (int count; (count = input.read(chunk)) != -1;) {
                    if (body.size() + count > 2048) return;
                    body.write(chunk, 0, count);
                }
                List<Slot> times = new ArrayList<>();
                JSONArray data = new JSONObject(new String(body.toByteArray(), StandardCharsets.UTF_8)).getJSONArray("times");
                if (data.length() != 0 && data.length() != 5) return;
                for (int i = 0; i < data.length(); i++) {
                    JSONObject slot = data.getJSONObject(i);
                    times.add(new Slot(slot.getInt("minutes"),
                        OffsetDateTime.parse(slot.getString("at")).atZoneSameInstant(ZONE)));
                }
                if (valid.getAsBoolean() && selectedBaby(context) == baby
                        && Objects.equals(cookie, cookies.getCookie(address)) && canShow(context))
                    show(context, baby, times);
            }
        } finally {
            connection.disconnect();
        }
    }

    private static void show(Context context, int baby, List<Slot> times) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        NotificationChannel channel = new NotificationChannel(CHANNEL,
            context.getString(R.string.feeding_notification_channel), NotificationManager.IMPORTANCE_LOW);
        channel.setShowBadge(false);
        manager.createNotificationChannel(channel);

        Intent open = new Intent(context, MainActivity.class).setAction(OPEN).putExtra(BABY, baby);
        PendingIntent openApp = PendingIntent.getActivity(context, ID, open,
            PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);
        Intent dismiss = new Intent(context, FeedingNotification.class).setAction(DISMISS);
        PendingIntent dismissNotification = PendingIntent.getBroadcast(context, ID, dismiss, PendingIntent.FLAG_IMMUTABLE);

        Locale locale = context.getResources().getConfiguration().getLocales().get(0);
        String title = context.getString(R.string.feeding_notification_title);
        String summary = context.getString(R.string.feeding_notification_empty);
        String detail = summary;
        if (!times.isEmpty()) {
            List<String> hours = new ArrayList<>(times.size());
            List<String> rows = new ArrayList<>(times.size());
            DateTimeFormatter clock = DateTimeFormatter.ofPattern("HH:mm", locale);
            DateTimeFormatter dated = DateTimeFormatter.ofPattern("d MMM HH:mm", locale);
            NumberFormat offset = NumberFormat.getNumberInstance(locale);
            ZonedDateTime today = ZonedDateTime.now(ZONE);
            ZonedDateTime previous = today;
            for (Slot slot : times) {
                ZonedDateTime time = slot.time;
                hours.add(time.toLocalDate().equals(previous.toLocalDate()) ? clock.format(time) : dated.format(time));
                String value = time.toLocalDate().equals(today.toLocalDate()) ? clock.format(time) : dated.format(time);
                rows.add(context.getString(R.string.feeding_notification_interval, offset.format(slot.minutes / 60d), value));
                previous = time;
            }
            summary = String.join(" · ", hours);
            detail = String.join("\n", rows);
        }

        Notification publicView = new Notification.Builder(context, CHANNEL)
            .setSmallIcon(R.drawable.ic_feeding_notification)
            .setContentTitle(title)
            .setContentText(context.getString(R.string.feeding_notification_open))
            .build();
        Notification notification = new Notification.Builder(context, CHANNEL)
            .setSmallIcon(R.drawable.ic_feeding_notification)
            .setContentTitle(title)
            .setContentText(summary)
            .setStyle(new Notification.BigTextStyle().bigText(detail))
            .setContentIntent(openApp)
            .setDeleteIntent(dismissNotification)
            .setOngoing(true)
            .setShowWhen(false)
            .setOnlyAlertOnce(true)
            .setVisibility(Notification.VISIBILITY_PRIVATE)
            .setPublicVersion(publicView)
            .build();
        manager.notify(ID, notification);
    }
}

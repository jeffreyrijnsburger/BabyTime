package com.infamust.babytime;

import android.app.NotificationManager;
import android.app.job.JobInfo;
import android.app.job.JobParameters;
import android.app.job.JobScheduler;
import android.app.job.JobService;
import android.content.ComponentName;
import android.content.Context;
import android.content.SharedPreferences;
import android.os.Handler;
import android.os.Looper;
import android.webkit.CookieManager;

import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.HashMap;
import java.util.Map;
import java.util.UUID;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import javax.net.ssl.HttpsURLConnection;

/** Both parents read the same schedule. Only the device opt-in and delivery state are local. */
public final class ReminderSync extends JobService {
    static final String OPEN = "com.infamust.babytime.OPEN_REMINDERS";
    private static final String ENDPOINT = "https://baby.infamust.com/android/herinneringen";
    private static final int JOB = 205;
    private static final ExecutorService NETWORK = Executors.newSingleThreadExecutor();
    private static final Handler MAIN = new Handler(Looper.getMainLooper());
    private static int generation;
    private static boolean running;
    private static boolean again;
    private JobParameters current;

    private static SharedPreferences settings(Context context) {
        return context.getSharedPreferences("reminder-settings", MODE_PRIVATE);
    }

    static boolean subscribed(Context context) {
        return settings(context).getBoolean("enabled", false);
    }

    static long lastSync(Context context) {
        return settings(context).getLong("synced", 0);
    }

    static void enable(Context context) {
        if (!subscribed(context)) {
            settings(context).edit().putBoolean("enabled", true).putLong("since", System.currentTimeMillis()).apply();
        }
        schedule(context);
        refresh(context);
    }

    static void schedule(Context context) {
        if (!subscribed(context)) return;
        JobScheduler jobs = context.getSystemService(JobScheduler.class);
        if (jobs.getPendingJob(JOB) == null)
            jobs.schedule(new JobInfo.Builder(JOB, new ComponentName(context, ReminderSync.class))
                .setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY)
                .setPeriodic(15 * 60 * 1000L).setPersisted(true).build());
    }

    static void disable(Context context) {
        generation++;
        settings(context).edit().clear().apply();
        context.getSystemService(JobScheduler.class).cancel(JOB);
        ReminderAlarm.clear(context);
    }

    @Override public boolean onStartJob(JobParameters params) {
        current = params;
        boolean started = fetch(this, () -> {
            if (current == params) jobFinished(params, false);
        });
        if (!started) current = null;
        return started;
    }

    @Override public boolean onStopJob(JobParameters params) {
        current = null;
        return false;
    }

    static void refresh(Context context) {
        fetch(context.getApplicationContext(), null);
    }

    private static boolean fetch(Context context, Runnable finished) {
        if (!subscribed(context)) return false;
        if (running) { again = true; return false; }
        CookieManager cookies = CookieManager.getInstance();
        String cookie = cookies.getCookie(ENDPOINT);
        if (cookie == null || cookie.isEmpty()) { disable(context); return false; }
        int expected = generation;
        long since = settings(context).getLong("since", 0);
        running = true;
        NETWORK.execute(() -> {
            try {
                Map<String, String> snapshot = download(cookie, since);
                MAIN.post(() -> {
                    if (expected != generation || !cookie.equals(cookies.getCookie(ENDPOINT))) return;
                    if (snapshot == null) disable(context);
                    else apply(context, snapshot);
                });
            } catch (IOException | JSONException | IllegalArgumentException | SecurityException ignored) {
                // Incomplete snapshots never erase the last successfully synced alarms.
            } finally {
                MAIN.post(() -> {
                    running = false;
                    if (finished != null) finished.run();
                    if (again) { again = false; refresh(context); }
                });
            }
        });
        return true;
    }

    private static Map<String, String> download(String cookie, long since) throws IOException, JSONException {
        HttpsURLConnection connection = (HttpsURLConnection) new URL(ENDPOINT).openConnection();
        connection.setInstanceFollowRedirects(false);
        connection.setConnectTimeout(6000);
        connection.setReadTimeout(6000);
        connection.setRequestProperty("Cookie", cookie);
        connection.setRequestProperty("Accept", "application/json");
        try {
            int status = connection.getResponseCode();
            if (status == 401 || status == 403 || status == 302) return null;
            if (status != 200) throw new IOException();
            try (InputStream input = connection.getInputStream()) {
                ByteArrayOutputStream body = new ByteArrayOutputStream();
                byte[] chunk = new byte[4096];
                for (int count; (count = input.read(chunk)) != -1;) {
                    if (body.size() + count > 1024 * 1024) throw new IOException();
                    body.write(chunk, 0, count);
                }
                JSONArray rows = new JSONObject(new String(body.toByteArray(), StandardCharsets.UTF_8)).getJSONArray("reminders");
                Map<String, String> result = new HashMap<>();
                Instant after = Instant.ofEpochMilli(Math.max(since, System.currentTimeMillis() - 3600000L));
                for (int i = 0; i < rows.length(); i++) {
                    JSONObject row = rows.getJSONObject(i);
                    String key = UUID.fromString(row.getString("id")) + ":" + row.getInt("revision");
                    Reminder item = Reminder.fromServer(key, row.getString("title"),
                        Reminder.Repeat.valueOf(row.getString("repeat")), Instant.ofEpochMilli(row.getLong("start")),
                        ReminderAlarm.ZONE, after);
                    if (item != null) result.put(key, item.encode());
                }
                return result;
            }
        } finally {
            connection.disconnect();
        }
    }

    private static void apply(Context context, Map<String, String> snapshot) {
        SharedPreferences store = ReminderAlarm.store(context);
        SharedPreferences.Editor edit = store.edit();
        // Keep the locally advanced occurrence or delivered marker for an unchanged revision.
        for (String key : store.getAll().keySet()) {
            if (snapshot.remove(key) == null) {
                edit.remove(key);
                context.getSystemService(NotificationManager.class).cancel(key, 1);
            }
        }
        snapshot.forEach(edit::putString);
        edit.apply();
        settings(context).edit().putLong("synced", System.currentTimeMillis()).apply();
        ReminderAlarm.reconcile(context);
    }
}

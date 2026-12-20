package com.infamust.babytime;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;

import java.time.Instant;
import java.time.ZoneId;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;

public final class ReminderAlarm extends BroadcastReceiver {
    static final String CHANNEL = "shared-reminders";
    static final ZoneId ZONE = ZoneId.of("Europe/Amsterdam");

    static SharedPreferences store(Context context) {
        return context.getSharedPreferences(CHANNEL, Context.MODE_PRIVATE);
    }

    static List<Reminder> all(Context context) {
        List<Reminder> result = new ArrayList<>();
        store(context).getAll().forEach((id, value) -> {
            if (!"done".equals(value)) result.add(Reminder.decode(id, (String) value));
        });
        result.sort(Comparator.comparing(r -> r.due));
        return result;
    }

    static void clear(Context context) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        for (String id : store(context).getAll().keySet()) manager.cancel(id, 1);
        store(context).edit().clear().apply();
        schedule(context, null);
    }

    static boolean enabled(Context context) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        NotificationChannel channel = manager.getNotificationChannel(CHANNEL);
        return manager.areNotificationsEnabled()
            && (channel == null || channel.getImportance() != NotificationManager.IMPORTANCE_NONE);
    }

    static boolean exact(Context context) {
        return Build.VERSION.SDK_INT < 31 || context.getSystemService(AlarmManager.class).canScheduleExactAlarms();
    }

    @Override public void onReceive(Context context, Intent intent) {
        reconcile(context);
    }

    // All callers run on the main thread. A stale alarm after editing cannot deliver an old title or time.
    static void reconcile(Context context) {
        List<Reminder> entries = all(context);
        Instant now = Instant.now();
        Instant earliest = null;
        SharedPreferences.Editor edit = store(context).edit();
        boolean allowed = enabled(context);
        for (Reminder item : entries) {
            if (!item.due.isAfter(now)) {
                if (!allowed) continue;
                try {
                    show(context, item);
                } catch (SecurityException denied) {
                    continue;
                }
                Reminder next = item.after(now, ZONE);
                if (next == null) {
                    edit.putString(item.id, "done");
                    continue;
                }
                edit.putString(item.id, next.encode());
                item = next;
            }
            if (earliest == null || item.due.isBefore(earliest)) earliest = item.due;
        }
        edit.apply();
        schedule(context, earliest);
    }

    private static PendingIntent alarm(Context context, int code) {
        return PendingIntent.getBroadcast(context, code, new Intent(context, ReminderAlarm.class),
            PendingIntent.FLAG_IMMUTABLE);
    }

    private static void schedule(Context context, Instant due) {
        AlarmManager manager = context.getSystemService(AlarmManager.class);
        PendingIntent precise = alarm(context, 1);
        PendingIntent fallback = alarm(context, 2);
        if (due == null) {
            manager.cancel(precise);
            manager.cancel(fallback);
            return;
        }
        // Revoking exact alarm access removes exact alarms and stops the process.
        // Keep one inexact backup. Reconciliation replaces both when either fires.
        manager.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, due.toEpochMilli(), fallback);
        if (exact(context)) {
            try {
                manager.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, due.toEpochMilli(), precise);
            } catch (SecurityException revoked) {
                // Permission changed after canScheduleExactAlarms().
            }
        }
    }

    private static void show(Context context, Reminder item) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        String label = context.getString(R.string.reminders);
        manager.createNotificationChannel(new NotificationChannel(CHANNEL, label, NotificationManager.IMPORTANCE_HIGH));
        PendingIntent open = PendingIntent.getActivity(context, 200,
            new Intent(context, MainActivity.class).setAction(ReminderSync.OPEN).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP),
            PendingIntent.FLAG_IMMUTABLE);
        Notification notification = new Notification.Builder(context, CHANNEL)
            .setSmallIcon(R.drawable.ic_feeding_notification)
            .setContentTitle(item.title)
            .setContentText(label)
            .setStyle(new Notification.BigTextStyle().bigText(item.title))
            .setWhen(item.due.toEpochMilli())
            .setShowWhen(true)
            .setAutoCancel(true)
            .setCategory(Notification.CATEGORY_REMINDER)
            .setVisibility(Notification.VISIBILITY_PRIVATE)
            .setPublicVersion(new Notification.Builder(context, CHANNEL)
                .setSmallIcon(R.drawable.ic_feeding_notification).setContentTitle(label).build())
            .setContentIntent(open)
            .build();
        manager.notify(item.id, 1, notification);
    }
}

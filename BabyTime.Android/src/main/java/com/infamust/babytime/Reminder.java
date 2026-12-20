package com.infamust.babytime;

import java.time.Duration;
import java.time.Instant;
import java.time.LocalDateTime;
import java.time.ZoneId;
import java.time.temporal.ChronoUnit;


/** Device-local schedule. Calendar repeats keep their wall time across DST changes. */
final class Reminder {
    enum Repeat { Once, Daily, Weekly, Every2h, Every3h, Every4h }
    final String id;
    final String title;
    final Repeat repeat;
    final Instant due;
    final LocalDateTime wallTime;

    static Reminder fromServer(String id, String title, Repeat repeat, Instant start, ZoneId zone, Instant after) {
        return new Reminder(id, title, repeat, start, LocalDateTime.ofInstant(start, zone)).after(after, zone);
    }

    private Reminder(String id, String title, Repeat repeat, Instant due, LocalDateTime wallTime) {
        this.id = id;
        this.title = title.trim();
        if (this.title.isEmpty() || this.title.length() > 100) throw new IllegalArgumentException();
        this.repeat = repeat;
        this.due = due;
        this.wallTime = wallTime;
    }

    // Advance past all missed occurrences in one step after a reboot or clock change.
    Reminder after(Instant now, ZoneId zone) {
        if (due.isAfter(now)) return this;
        if (repeat == Repeat.Once) return null;
        if (repeat == Repeat.Daily || repeat == Repeat.Weekly) {
            int days = repeat == Repeat.Daily ? 1 : 7;
            long elapsed = ChronoUnit.DAYS.between(wallTime.toLocalDate(), LocalDateTime.ofInstant(now, zone).toLocalDate());
            LocalDateTime next = wallTime.plusDays(Math.max(1, elapsed / days) * days);
            while (!next.atZone(zone).withLaterOffsetAtOverlap().toInstant().isAfter(now)) next = next.plusDays(days);
            return new Reminder(id, title, repeat, next.atZone(zone).withLaterOffsetAtOverlap().toInstant(), next);
        }
        int hours = repeat == Repeat.Every2h ? 2 : repeat == Repeat.Every3h ? 3 : 4;
        long steps = Duration.between(due, now).toHours() / hours + 1;
        Instant next = due.plus(steps * hours, ChronoUnit.HOURS);
        return new Reminder(id, title, repeat, next, LocalDateTime.ofInstant(next, zone));
    }

    String encode() {
        return repeat.name() + "|" + due.toEpochMilli() + "|" + wallTime + "|" + title;
    }

    static Reminder decode(String id, String value) {
        String[] parts = value.split("\\|", 4);
        return new Reminder(id, parts[3], Repeat.valueOf(parts[0]), Instant.ofEpochMilli(Long.parseLong(parts[1])),
            LocalDateTime.parse(parts[2]));
    }
}

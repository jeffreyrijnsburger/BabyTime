package com.infamust.babytime;

import java.time.Instant;
import java.time.ZoneId;

public final class ReminderTest {
    private static final ZoneId NL = ZoneId.of("Europe/Amsterdam");

    private static Reminder scheduled(Reminder.Repeat repeat, String start, String after) {
        return Reminder.fromServer("abc:1", "Fles | links 🍼", repeat, Instant.parse(start), NL, Instant.parse(after));
    }

    private static void check(boolean value) {
        if (!value) throw new AssertionError();
    }

    public static void main(String[] args) {
        String start = "2027-03-27T01:30:00Z";
        Reminder once = scheduled(Reminder.Repeat.Once, start, "2027-03-27T01:29:00Z");
        check(once.after(once.due, NL) == null);
        check(scheduled(Reminder.Repeat.Once, start, start) == null);
        Reminder stored = Reminder.decode(once.id, once.encode());
        check(stored.title.equals(once.title) && stored.due.equals(once.due));
        Reminder daily = scheduled(Reminder.Repeat.Daily, start, start);
        check(daily.due.equals(Instant.parse("2027-03-28T01:30:00Z")));
        check(daily.after(daily.due, NL).due.equals(Instant.parse("2027-03-29T00:30:00Z")));
        Reminder weekly = scheduled(Reminder.Repeat.Weekly, "2027-10-24T00:30:00Z", "2027-10-31T00:45:00Z");
        check(weekly.due.equals(Instant.parse("2027-10-31T01:30:00Z")));
        for (int hours = 2; hours <= 4; hours++) {
            Reminder.Repeat repeat = Reminder.Repeat.valueOf("Every" + hours + "h");
            Reminder session = scheduled(repeat, start, "2027-03-30T01:30:00Z");
            check(session.due.equals(Instant.parse("2027-03-30T01:30:00Z").plusSeconds(hours * 3600L)));
        }
        System.out.println("Reminder scheduling tests passed");
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

// All calls run in the transaction opened by Store.Run. A stale selection
// cannot silently change an item edited or rescheduled in another chat.
public sealed partial class Inbox {
    static void CheckSession(string session) {
        if (session != null && !Regex.IsMatch(session, @"\A[A-Za-z0-9_.:-]{1,128}\z"))
            throw new ReminderInputException("Invalid session ID.");
    }

    static long ParseInstant(string input) {
        DateTimeOffset value;
        if (input == null || !Regex.IsMatch(input, @"\A\d{4}-\d\d-\d\dT\d\d:\d\d(:\d\d(\.\d{1,7})?)?(Z|[+-]\d\d:\d\d)\z")
            || !DateTimeOffset.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            throw new ReminderInputException("Specify an ISO date and time with Z or an explicit UTC offset.");
        return value.UtcDateTime.Ticks;
    }

    static long FutureTime(string input) {
        long ticks = ParseInstant(input);
        if (ticks <= DateTime.UtcNow.Ticks)
            throw new ReminderInputException("Choose a future time.");
        return ticks;
    }

    // Calendar midnight, not a 24-hour duration. In zones with a skipped midnight
    // choose the first valid local minute. For repeated midnights choose the first.
    internal static long Tomorrow(long now, TimeZoneInfo zone) {
        var local = TimeZoneInfo.ConvertTimeFromUtc(new DateTime(now, DateTimeKind.Utc),zone);
        var next = DateTime.SpecifyKind(local.Date.AddDays(1),DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(next)) next = next.AddMinutes(1);
        if (zone.IsAmbiguousTime(next))
            return new DateTimeOffset(next,zone.GetAmbiguousTimeOffsets(next).Max()).UtcDateTime.Ticks;
        return TimeZoneInfo.ConvertTimeToUtc(next,zone).Ticks;
    }

    public long PauseEnd() {
        var rows = db.Rows("SELECT ends FROM notification_pause WHERE id=1");
        return rows.Count == 0 ? 0 : (long)rows[0][0];
    }

    // Retain the end time so a conversation active across midnight can catch up
    // on its next prompt without waiting for the normal inactivity threshold.
    public long SetPause(string action, string until, long now) {
        if ((action == "until") != (until != null))
            throw new ReminderInputException("Specify a timestamp only for the until action.");
        long ends;
        switch (action) {
            case "until_tomorrow": ends = Tomorrow(now,TimeZoneInfo.Local); break;
            case "until":
                ends = ParseInstant(until);
                if (ends <= now) throw new ReminderInputException("Choose a future time.");
                break;
            case "resume": ends = PauseEnd() > now ? now : PauseEnd(); break;
            default: throw new ReminderInputException("Unknown notification setting.");
        }
        db.Exec("INSERT OR REPLACE INTO notification_pause(id,ends) VALUES(1,?)",ends);
        return ends;
    }

    public Reminder SaveDetails(string text, string session, string context, string until) {
        CheckSession(session);
        if (context != null && InputError(context) != null)
            throw new ReminderInputException("Context must be a single line of up to 500 UTF-16 units.");
        long due = until == null ? 0 : FutureTime(until);
        var item = Save(text,session);
        db.Exec("UPDATE items SET context=coalesce(?,context),until=?,timed=? WHERE id=?",
            context == null ? null : context.Trim(), due, due == 0 ? 0L : 1L, item.id);
        return Get(item.id);
    }

    public object History(string id) {
        return db.Rows("SELECT kind,session,at FROM activity WHERE item=? ORDER BY at DESC,rowid DESC LIMIT 25", id)
            .Select(row => new {
                kind = (string)row[0], session = (string)row[1],
                at = new DateTime((long)row[2], DateTimeKind.Utc).ToString("o")
            }).ToArray();
    }

    // Time and action predicates must apply to the same historical event.
    public Reminder[] Search(string query, string status, string since, string before,
                             string kind, int offset, int limit) {
        if (offset < 0 || limit < 1 || limit > 50 || (query != null && query.Length > 500)
            || (kind != null && kind.Length > 32))
            throw new ReminderInputException("Invalid search or page size.");
        var args = new List<object>();
        string sql = "SELECT " + Columns + " FROM items WHERE 1=1";
        if (status != null && status != "all") {
            if (status != "pending" && status != "used" && status != "dismissed")
                throw new ReminderInputException("Unknown status.");
            sql += " AND status=?";
            args.Add(status);
        }
        if (!String.IsNullOrWhiteSpace(query)) {
            sql += " AND instr(lower(text || ' ' || coalesce(context,'')),lower(?))>0";
            args.Add(query.Trim());
        }
        if (since != null || before != null || kind != null) {
            sql += " AND EXISTS (SELECT 1 FROM activity a WHERE a.item=items.id";
            if (kind != null) { sql += " AND a.kind=?"; args.Add(kind); }
            if (since != null) { sql += " AND a.at>=?"; args.Add(ParseInstant(since)); }
            if (before != null) { sql += " AND a.at<?"; args.Add(ParseInstant(before)); }
            sql += ")";
        }
        sql += " ORDER BY created DESC,id LIMIT ? OFFSET ?";
        args.Add((long)limit);
        args.Add((long)offset);
        return db.Rows(sql,args.ToArray()).Select(FromRow).ToArray();
    }

    public Reminder Update(string id, long revision, string action, string until, string text, string session) {
        CheckSession(session);
        var r = Get(id);
        if (r == null || r.revision != revision)
            throw new ReminderInputException("This item changed or is unavailable. Refresh before acting.");
        if ((action != "edit" && text != null) || (action != "snooze" && until != null))
            throw new ReminderInputException("Unexpected update parameters.");
        if (r.status != "pending" && action != "recall" && action != "restore" && action != "edit")
            throw new ReminderInputException("Only pending items support this action.");
        switch (action) {
            case "accept": r.status = "used"; break;
            case "dismiss": r.status = "dismissed"; break;
            case "restore": r.status = "pending"; break;
            case "snooze": r.until = FutureTime(until); r.timed = true; break;
            case "defer": break;
            case "recall": break;
            case "edit":
                string error = InputError(text);
                if (error != null) throw new ReminderInputException(error);
                r.text = text.Trim();
                if (db.Rows("SELECT id FROM items WHERE text=? AND id<>? AND status='pending' LIMIT 1",r.text,id).Count != 0)
                    throw new ReminderInputException("A pending reminder already has this wording.");
                break;
            default: throw new ReminderInputException("Unknown action.");
        }
        if (action != "recall") {
            if (action != "snooze" && action != "edit") { r.timed = false; r.until = 0; }
            db.Exec("UPDATE items SET text=?,status=?,until=?,timed=?,last_offer=0,revision=revision+1 WHERE id=? AND revision=?",
                r.text, r.status, r.until, r.timed ? 1L : 0L, id, revision);
        }
        db.Exec("INSERT INTO activity(item,kind,session,at) VALUES(?,?,?,?)",id,action,session,DateTime.UtcNow.Ticks);
        return Get(id);
    }

    public void Mute(string session, bool muted) {
        CheckSession(session);
        if (String.IsNullOrEmpty(session) || db.Rows("SELECT id FROM sessions WHERE id=?",session).Count == 0)
            throw new ReminderInputException("No such conversation. Use the current conversation ID.");
        db.Exec("UPDATE sessions SET muted=? WHERE id=?",muted ? 1L : 0L,session);
    }
}

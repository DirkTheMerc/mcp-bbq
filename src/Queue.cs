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

    // A successful conversational save can exclude its own prompt from idle time.
    // The next prompt invalidates the token, including if the clock hasn't advanced.
    internal void PreserveClock(string session, string token) {
        if (token == null) return;
        var row = db.Rows("SELECT previous,submitted FROM capture_clock WHERE session=? AND token=?",session,token).FirstOrDefault();
        if (row != null) db.Exec("UPDATE sessions SET last=? WHERE id=? AND last=?",row[0],session,row[1]);
    }

    public Reminder SaveDetails(string text, string session, string context, string until, string capture=null,string project=null) {
        CheckSession(session);
        if (context != null && InputError(context) != null)
            throw new ReminderInputException("Context must be a single line of up to 500 UTF-16 units.");
        long due = until == null ? 0 : FutureTime(until);
        var item = Save(text,session,project);
        db.Exec("UPDATE items SET context=coalesce(?,context),until=?,timed=? WHERE id=?",
            context == null ? null : context.Trim(), due, due == 0 ? 0L : 1L, item.id);
        PreserveClock(session,capture);
        return Get(item.id);
    }

    // Only attach notes to a still-current direct capture. Never renew or retime it.
    internal Reminder AddContext(string session,string id,long revision,string context) {
        if (InputError(context)!=null || db.Exec("UPDATE items SET context=?,revision=revision+1 WHERE id=? AND origin=? AND revision=? AND status='pending' AND context IS NULL",
            context.Trim(),id,session,revision)!=1)
            throw new ReminderInputException("No notes added. Check the capture, its revision and the one-line context.");
        db.Exec("INSERT INTO activity(item,kind,session,at) VALUES(?,'context',?,?)",id,session,DateTime.UtcNow.Ticks);
        return Get(id);
    }

    // No prompt is copied by the hook. The model supplies a project and a safe summary
    // for this opening only. A duplicate must never renew someone else's topic.
    internal Reminder ParkRequest(string session,string token,string project,string text,string context) {
        CheckOffer(session,token,DateTime.UtcNow.Ticks);
        if (db.Exec("UPDATE offer_requests SET can_park=0 WHERE session=? AND token=? AND can_park=1 AND item IS NULL",session,token)!=1)
            throw new ReminderInputException("This opening cannot save another request.");
        if (InputError(context)!=null || InputError(text)!=null || String.IsNullOrWhiteSpace(project))
            throw new ReminderInputException("Supply a project, a short topic and one line of context, each within its limit.");
        string pid=ProjectId(project,session,true);
        if (db.Rows("SELECT 1 FROM items WHERE text=? AND project_id IS ? LIMIT 1",text.Trim(),pid).Count!=0)
            throw new ReminderInputException("A matching topic already exists. It was left unchanged.");
        var item=SaveDetails(text,session,context,null,null,project);
        db.Exec("UPDATE offer_requests SET item=?,rev=? WHERE session=? AND token=?",item.id,item.revision,session,token);
        return item;
    }

    internal object ContinueRequest(string session,string token,string until) {
        var link=db.Rows("SELECT item,rev FROM offer_requests WHERE session=? AND token=?",session,token).FirstOrDefault();
        if (link==null) throw new ReminderInputException("No matching request-first menu. No changes made.");
        string id=(string)link[0];
        long end=SnoozeOffer(session,token,until,DateTime.UtcNow.Ticks);
        // A changed or moved request rolls back the whole choice, including the snooze.
        if (id!=null) Update(id,(long)link[1],"accept",null,null,session);
        return new {until=new DateTime(end,DateTimeKind.Utc).ToString("o"),resumed=id};
    }

    // One session snapshot. Later additions never become part of a prior choice.
    internal string Offer(string session, string saved, long now) {
        string token = Guid.NewGuid().ToString("N");
        db.Exec("DELETE FROM offer_items WHERE session=?",session);
        db.Exec("DELETE FROM offer_requests WHERE session=?",session);
        int count = db.Exec("INSERT INTO offer_items(session,token,item,rev) " +
            "SELECT ?,?,id,revision FROM items WHERE status='pending' AND until<=? AND id<>? " +
            "ORDER BY timed DESC,until,CASE WHEN project_id=? THEN 0 ELSE 1 END,created,id",
            session,token,now,saved,ProjectId(null,session,false));
        if (count == 0) return null;
        db.Exec("INSERT OR REPLACE INTO offers(session,item,revision,at) SELECT session,item,rev,? FROM offer_items WHERE session=?",now,session);
        db.Exec("INSERT INTO activity(item,kind,session,at) SELECT item,'offered',session,? FROM offer_items WHERE session=?",now,session);
        return token;
    }

    internal int CheckOffer(string session, string token, long now) {
        var counts = db.Rows("SELECT count(*),count(i.id) FROM offer_items o LEFT JOIN items i ON " +
            "i.id=o.item AND i.revision=o.rev AND i.status='pending' AND i.until<=? WHERE o.session=? AND o.token=?",
            now,session,token)[0];
        if ((long)counts[0] == 0 || (long)counts[0] != (long)counts[1])
            throw new ReminderInputException("BBQ list changed or expired. No changes made. Review the current queue before choosing again.");
        return Convert.ToInt32(counts[0]);
    }

    internal Reminder[] ReadOffer(string session, string token, int offset, int limit) {
        return db.Rows("SELECT " + Columns + " FROM items JOIN offer_items ON id=item " +
            "WHERE session=? AND token=? ORDER BY offer_items.rowid LIMIT ? OFFSET ?",session,token,limit,offset)
            .Select(FromRow).ToArray();
    }

    internal long SnoozeOffer(string session, string token, string until, long now) {
        long end = until == null ? now + 2 * TimeSpan.TicksPerHour : ParseInstant(until);
        if (end <= now) throw new ReminderInputException("Choose a future time.");
        int count = CheckOffer(session,token,now);
        int changed = db.Exec("UPDATE items SET until=?,timed=1,last_offer=0,revision=revision+1 " +
            "WHERE id IN (SELECT item FROM offer_items WHERE session=? AND token=?)",end,session,token);
        if (changed != count) throw new InvalidOperationException();
        db.Exec("INSERT INTO activity(item,kind,session,at) SELECT item,'snooze',session,? FROM offer_items WHERE session=?",now,session);
        db.Exec("DELETE FROM offer_items WHERE session=?",session);
        db.Exec("DELETE FROM offer_requests WHERE session=?",session);
        return end;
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
                             string kind, int offset, int limit,string project=null) {
        // Allow one extra row for MCP pagination lookahead.
        if (offset < 0 || limit < 1 || limit > 51 || (query != null && query.Length > 500)
            || (kind != null && kind.Length > 32))
            throw new ReminderInputException("Invalid search or page size.");
        var args = new List<object>();
        string sql = "SELECT " + Columns + " FROM items WHERE 1=1";
        if (project!=null) {
            sql += " AND project_id IS ?";
            args.Add(ProjectId(project,null,false));
        }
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
                if (db.Rows("SELECT id FROM items WHERE text=? AND id<>? AND status='pending' AND project_id IS ? LIMIT 1",r.text,id,ProjectId(r.project,null,false)).Count != 0)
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

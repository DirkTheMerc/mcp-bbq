using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

public sealed class Reminder {
    public string id, text, origin, status, context, project;
    public long until, created, revision;
    public bool timed;
    public override string ToString() {return text+"  /  "+project;}
}
// Only fixed, content-free messages from the input validator may reach the UI.
public sealed class ReminderInputException : ArgumentException {
    internal ReminderInputException(string message) : base(message) {}
}

public sealed partial class Inbox {
    internal readonly Db db;
    internal Inbox(Db connection) { db = connection; }
    internal const string Columns = "id,text,origin,status,context,until,created,revision,timed,(SELECT label FROM projects WHERE pid=items.project_id)";
    internal static Reminder FromRow(object[] row) {
        return new Reminder {
            id = (string)row[0], text = (string)row[1], origin = (string)row[2],
            status = (string)row[3], context = (string)row[4], until = (long)row[5],
            created = (long)row[6], revision = (long)row[7], timed = (long)row[8] != 0, project = (string)row[9] ?? Loose
        };
    }

    public Reminder Get(string id) {
        var rows = db.Rows("SELECT " + Columns + " FROM items WHERE id=?", id);
        return rows.Count == 0 ? null : FromRow(rows[0]);
    }

    // Only the local window loads the full active list into memory.
    public List<Reminder> items {
        get {
            return db.Rows("SELECT " + Columns + " FROM items WHERE status='pending' ORDER BY created,rowid")
                     .Select(FromRow).ToList();
        }
    }
    public const int MaxUnits = 500;
    public static string InputError(string value) {
        string text = (value ?? "").Trim();
        if (text.Length > MaxUnits)
            return "Nothing saved. The limit is 500 UTF-16 units. Shorten the reminder and try again.";
        if (text.Length == 0 || text.Any(Char.IsControl) || text.Contains("\u2028") || text.Contains("\u2029"))
            return "Nothing saved. Enter a reminder on one line.";
        for (int i=0; i<text.Length; i++) {
            if (!Char.IsSurrogate(text[i])) continue;
            if (!Char.IsSurrogatePair(text,i)) return "Nothing saved. Check for an incomplete Unicode character.";
            i++;
        }
        return null;
    }

    public Reminder Save(string value, string session, string project=null) {
        string error = InputError(value);
        if (error != null) throw new ReminderInputException(error);
        string text = value.Trim();
        long now = DateTime.UtcNow.Ticks;
        string pid=ProjectId(project,session,true);
        var matches = db.Rows("SELECT id FROM items WHERE text=? AND project_id IS ? ORDER BY (status='pending') DESC,created DESC LIMIT 1",text,pid);
        string id;
        if (matches.Count == 0) {
            id = Guid.NewGuid().ToString("N");
            db.Exec("INSERT INTO items(id,text,origin,created,project_id) VALUES(?,?,?,?,?)",id,text,session,now,pid);
        } else {
            id = (string)matches[0][0];
            db.Exec("UPDATE items SET status='pending',origin=?,until=0,timed=0,last_offer=0,revision=revision+1 WHERE id=?",session,id);
        }
        db.Exec("INSERT INTO activity(item,kind,session,at) VALUES(?,?,?,?)",id,
                matches.Count == 0 ? "created" : "saved",session,now);
        return Get(id);
    }

    public bool Dismiss(string id, string displayed, long revision) {
        int changed = db.Exec("UPDATE items SET status='dismissed',timed=0,until=0,revision=revision+1 WHERE id=? AND text=? AND revision=? AND status='pending'",id,displayed,revision);
        if (changed == 0) return false;
        db.Exec("INSERT INTO activity(item,kind,at) VALUES(?,'dismiss',?)",id,DateTime.UtcNow.Ticks);
        return true;
    }
}
static class Store {
    public static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    public static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    static readonly string Folder = Environment.GetEnvironmentVariable("NTWT_TEST_HOME") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NextTimeWeTalk");

    static FileStream Acquire() {
        Directory.CreateDirectory(Folder);
        for (int i = 0; ; i++) {
            try {
                return File.Open(Path.Combine(Folder,"inbox.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            } catch (IOException) {
                if (i >= 120) throw;
                Thread.Sleep(25);
            }
        }
    }
    public static Reminder[] List() { return Run(box => box.items.ToArray()); }

    static void Initialize(Db db) {
        long version = (long)db.Rows("PRAGMA user_version")[0][0];
        if (version == 1) return;
        if (version != 0 || db.Rows("SELECT 1 FROM sqlite_master LIMIT 1").Count != 0)
            throw new InvalidDataException("Unknown BBQ database schema.");

        db.Exec(@"CREATE TABLE items(
            id TEXT PRIMARY KEY NOT NULL, text TEXT NOT NULL, origin TEXT,
            status TEXT NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','used','dismissed')),
            context TEXT, until INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL,
            revision INTEGER NOT NULL DEFAULT 1, timed INTEGER NOT NULL DEFAULT 0,
            last_offer INTEGER NOT NULL DEFAULT 0)");
        db.Exec("CREATE TABLE activity(item TEXT,kind TEXT NOT NULL,session TEXT,at INTEGER NOT NULL,revision INTEGER)");
        db.Exec("CREATE TABLE sessions(id TEXT PRIMARY KEY,last INTEGER NOT NULL DEFAULT 0,muted INTEGER NOT NULL DEFAULT 0,armed INTEGER NOT NULL DEFAULT 0)");
        db.Exec("CREATE TABLE offers(session TEXT,item TEXT,revision INTEGER,at INTEGER NOT NULL,PRIMARY KEY(session,item,revision))");
        db.Exec("CREATE INDEX due ON items(status,until)");
        db.Exec("CREATE INDEX rotation ON items(status,last_offer,timed DESC,until,created,id)");
        db.Exec("CREATE INDEX alarms ON items(timed,status,until)");
        db.Exec("CREATE INDEX exact_text ON items(text)");
        db.Exec("CREATE INDEX item_history ON activity(item,at)");
        db.Exec("CREATE INDEX alarm_history ON activity(item,kind,revision)");
        db.Exec("CREATE INDEX chronology ON activity(at)");
        string raw;
        try { raw = File.ReadAllText(Path.Combine(Folder,"inbox.json"),Utf8); }
        catch (FileNotFoundException) { raw = null; }
        if (raw != null) ImportLegacy(db,raw);
        db.Exec("PRAGMA user_version=1");
    }

    static InvalidDataException InvalidLegacy() {
        return new InvalidDataException("Legacy reminder file could not be imported.");
    }

    static long Ticks(object value) {
        if (!(value is long || value is int)) throw InvalidLegacy();
        long result = Convert.ToInt64(value);
        if (result < -DateTime.MaxValue.Ticks || result > DateTime.MaxValue.Ticks) throw InvalidLegacy();
        return result;
    }

    // Keep the v1 file intact. Import at most once in the schema transaction.
    static void ImportLegacy(Db db, string raw) {
        Dictionary<string,object> doc;
        try { doc = Json.DeserializeObject(raw) as Dictionary<string,object>; }
        catch (Exception) { throw InvalidLegacy(); }
        if (doc == null || !doc.ContainsKey("version") || !Object.Equals(doc["version"],1) ||
            !doc.ContainsKey("items") || !(doc["items"] is object[]) ||
            !doc.ContainsKey("fresh") || !(doc["fresh"] is Dictionary<string,object>))
            throw InvalidLegacy();

        long now = DateTime.UtcNow.Ticks;
        foreach (object entry in (object[])doc["items"]) {
            var row = entry as Dictionary<string,object>;
            if (row == null || !row.ContainsKey("id") || !row.ContainsKey("text")) throw InvalidLegacy();
            string id = row["id"] as string, text = row["text"] as string;
            if (!System.Text.RegularExpressions.Regex.IsMatch(id ?? "", @"\A[0-9a-f]{32}\z") ||
                Inbox.InputError(text) != null || text != text.Trim()) throw InvalidLegacy();
            object origin;
            if (row.TryGetValue("origin",out origin) && origin != null && !(origin is string)) throw InvalidLegacy();
            long until = row.ContainsKey("until") ? Ticks(row["until"]) : 0;
            if (until < 0) throw InvalidLegacy();
            db.Exec("INSERT INTO items(id,text,origin,until,created) VALUES(?,?,?,?,?)",id,text,origin,until,now);
            db.Exec("INSERT INTO activity(item,kind,session,at) VALUES(?,'imported',?,?)",id,origin,now);
        }
        foreach (var pair in (Dictionary<string,object>)doc["fresh"]) {
            long marker = Ticks(pair.Value);
            if (String.IsNullOrWhiteSpace(pair.Key)) throw InvalidLegacy();
            // v1.3 stored a signed expiry set seven days after first use.
            long last = Math.Max(0,Math.Abs(marker) - TimeSpan.FromDays(7).Ticks);
            db.Exec("INSERT INTO sessions(id,last,armed) VALUES(?,?,?)",pair.Key,last,marker > now ? 1 : 0);
        }
    }

    public static T Run<T>(Func<Inbox,T> action) {
        using (Acquire())
        using (var db = new Db(Path.Combine(Folder,"bbq.sqlite3"))) {
            db.Exec("BEGIN IMMEDIATE");
            // SQLite rolls back any uncommitted transaction on connection close.
            Initialize(db);
            Inbox.ProjectSchema(db);
            Inbox.ReviewSchema(db);
            db.Exec("CREATE TABLE IF NOT EXISTS dashboard_order(kind TEXT,entry TEXT,pos INTEGER NOT NULL,PRIMARY KEY(kind,entry))");
            // Additive to v1. A missing row means notifications have never been paused.
            db.Exec("CREATE TABLE IF NOT EXISTS notification_pause (id INTEGER PRIMARY KEY CHECK(id=1), ends INTEGER NOT NULL)");
            db.Exec("CREATE TABLE IF NOT EXISTS offer_items(session TEXT, token TEXT, item TEXT, rev INTEGER, PRIMARY KEY(session,item))");
            db.Exec("CREATE TABLE IF NOT EXISTS offer_requests(session TEXT PRIMARY KEY,token TEXT NOT NULL,can_park INTEGER NOT NULL,item TEXT,rev INTEGER)");
            db.Exec("CREATE TABLE IF NOT EXISTS capture_clock(session TEXT PRIMARY KEY, token TEXT, previous INTEGER, submitted INTEGER)");
            T result = action(new Inbox(db));
            db.Exec("COMMIT");
            return result;
        }
    }
}

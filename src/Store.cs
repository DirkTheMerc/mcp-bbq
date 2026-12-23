using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

public sealed class Reminder {
    public string id, text, origin, heldBy, turn;
    public long until;
}

// Only fixed, content-free messages from the input validator may reach the UI.
public sealed class ReminderInputException : ArgumentException {
    internal ReminderInputException(string message) : base(message) {}
}

public sealed class Inbox {
    public int version = 1;
    public List<Reminder> items = new List<Reminder>();
    // V1-compatible session marker and expiry. See Hooks.cs.
    public Dictionary<string,long> fresh = new Dictionary<string,long>();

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

    public Reminder Save(string value, string session) {
        string error = InputError(value);
        if (error != null) throw new ReminderInputException(error);
        string text = value.Trim();
        var existing = items.Find(r => String.Equals(r.text, text, StringComparison.Ordinal));
        if (existing != null) {
            // A new request renews this reminder even if a previous turn has it reserved.
            existing.origin = session;
            existing.heldBy = existing.turn = null;
            existing.until = 0;
            return existing;
        }
        if (items.Count >= 100) throw new ReminderInputException("Nothing saved. Inbox full. Select Done on an old item first.");
        var item = new Reminder { id = Guid.NewGuid().ToString("N"), text = text, origin = session };
        items.Add(item);
        return item;
    }
    public bool Dismiss(string id, string displayed) {
        return items.RemoveAll(r => r.id == id && r.text == displayed) > 0;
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
    public static Reminder[] List() {
        if (!File.Exists(Path.Combine(Folder,"inbox.json"))) return new Reminder[0];
        return Run(box => box.items.ToArray());
    }
    // Reject missing fields and coercions before the typed serializer can
    // substitute defaults or change the original wording.
    static Inbox Parse(string raw) {
        var doc = Json.DeserializeObject(raw) as Dictionary<string,object>;
        if (doc == null || !doc.ContainsKey("version") || !Object.Equals(doc["version"],1) ||
            !doc.ContainsKey("items") || !(doc["items"] is object[]) ||
            !doc.ContainsKey("fresh") || !(doc["fresh"] is Dictionary<string,object>))
            throw new InvalidDataException("Invalid inbox structure.");
        foreach (object entry in (object[])doc["items"]) {
            var row = entry as Dictionary<string,object>;
            if (row == null || !row.ContainsKey("id") || !(row["id"] is string) ||
                !row.ContainsKey("text") || !(row["text"] is string))
                throw new InvalidDataException("Invalid reminder structure.");
        }
        var box = Json.Deserialize<Inbox>(raw);
        if (box == null || box.version != 1 || box.items == null || box.fresh == null ||
            box.items.Any(r => r == null || String.IsNullOrEmpty(r.text) || !System.Text.RegularExpressions.Regex.IsMatch(r.id ?? "", @"\A[0-9a-f]{32}\z")) ||
            box.items.Select(r => r.id).Distinct().Count() != box.items.Count)
            throw new InvalidDataException("Invalid reminder store.");
        return box;
    }

    public static T Run<T>(Func<Inbox,T> action) {
        using (Acquire()) {
            string file = Path.Combine(Folder, "inbox.json");
            string previous = File.Exists(file) ? File.ReadAllText(file, Utf8) : null;
            var box = previous == null ? new Inbox() : Parse(previous);
            var before = Json.Serialize(box);
            T result = action(box);
            string next = Json.Serialize(box);
            if (before != next) {
                string temp = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".tmp");
                try {
                    File.WriteAllText(temp, next, Utf8);
                    if (previous == null) File.Move(temp, file);
                    else File.Replace(temp, file, null);
                } finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            return result;
        }
    }
}





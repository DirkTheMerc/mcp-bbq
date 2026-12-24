using System;
using System.Linq;
using System.Text.RegularExpressions;

// Proposals are private dashboard records. Only an explicit dashboard click
// creates a decision. The MCP surface can stage and read, never decide.
internal sealed class Suggestion {
    internal string id,session,source,key,project,topic,reason,related;
    public override string ToString() {return topic+"  /  "+project;}
}

public sealed partial class Inbox {
    internal static void ReviewSchema(Db db) {
        db.Exec(@"CREATE TABLE IF NOT EXISTS review_alerts(
            id TEXT PRIMARY KEY,session TEXT NOT NULL,source TEXT NOT NULL,idea TEXT NOT NULL,
            destination TEXT NOT NULL COLLATE NOCASE,topic TEXT NOT NULL,reason TEXT NOT NULL,related TEXT,
            UNIQUE(source,idea,destination))");
        db.Exec(@"CREATE TABLE IF NOT EXISTS review_decisions(
            seq INTEGER PRIMARY KEY,alert TEXT NOT NULL UNIQUE,decision TEXT NOT NULL,item TEXT,at INTEGER NOT NULL,hinted INTEGER DEFAULT 0)");
        db.Exec("CREATE INDEX IF NOT EXISTS review_by_session ON review_alerts(session)");
    }

    internal object Propose(string session,string source,string key,string project,string topic,string reason,string related) {
        CheckSession(session);
        CheckSession(source);
        if (session==null || source==null || !Regex.IsMatch(key??"",@"\A[a-z0-9][a-z0-9_-]{0,79}\z") ||
            !ValidLabel(project) || (related!=null && (!ValidLabel(related) ||
            related.Trim().Equals(project.Trim(),StringComparison.OrdinalIgnoreCase))) ||
            InputError(topic)!=null || InputError(reason)!=null ||
            Regex.IsMatch(topic+reason,@"[\p{Cf}]"))
            throw new ReminderInputException("Check the source, stable idea key, project and short single-line review text.");
        project=project.Trim();
        topic=topic.Trim();
        reason=reason.Trim();
        related=related==null?null:related.Trim();
        var old=db.Rows(@"SELECT a.id,a.session,d.decision,a.topic,a.related FROM review_alerts a
            LEFT JOIN review_decisions d ON d.alert=a.id WHERE a.source=? AND a.idea=? AND a.destination=?",
            source,key,project).FirstOrDefault();
        if (old!=null) {
            if ((string)old[3]!=topic || (string)old[4]!=related)
                throw new ReminderInputException("This idea key already has a different proposal. Do not overwrite or automatically resubmit.");
            return new {alert=(string)old[1]==session?(string)old[0]:null,state=(string)old[2]??"pending",created=false};
        }
        string id=Guid.NewGuid().ToString("N");
        db.Exec("INSERT INTO review_alerts VALUES(?,?,?,?,?,?,?,?)",id,session,source,key,project,topic,reason,related);
        return new {alert=id,state="pending",created=true};
    }

    internal Suggestion[] Alerts(string id=null) {
        return db.Rows(@"SELECT a.id,a.session,a.source,a.idea,a.destination,a.topic,a.reason,a.related
            FROM review_alerts a LEFT JOIN review_decisions d ON d.alert=a.id
            LEFT JOIN dashboard_order o ON o.kind='alerts' AND o.entry=a.id
            WHERE d.alert IS NULL AND (? IS NULL OR a.id=?) ORDER BY o.pos IS NULL,o.pos,a.rowid",id,id)
            .Select(r=>new Suggestion {id=(string)r[0],session=(string)r[1],source=(string)r[2],key=(string)r[3],
                project=(string)r[4],topic=(string)r[5],reason=(string)r[6],related=(string)r[7]}).ToArray();
    }

    internal string Decide(string id,bool add) {
        var a=Alerts(id).SingleOrDefault();
        if (a==null || id==null) throw new ReminderInputException("Already reviewed. Refresh your alerts.");
        string item=null;
        string decision="ignored";
        if (add) {
            string pid=ProjectId(a.project,null,true);
            // Never renew, re-schedule or re-open a matching item during review.
            if (db.Rows("SELECT 1 FROM items WHERE text=? AND project_id IS ? LIMIT 1",a.topic,pid).Count!=0)
                throw new ReminderInputException("A matching topic already exists. Review the queue and history before ignoring this proposal.");
            item=Save(a.topic,a.session,a.project).id;
            if (a.related!=null) db.Exec("UPDATE items SET context=? WHERE id=?","Related project (reference only) — "+a.related,item);
            decision="added";
        }
        db.Exec("INSERT INTO review_decisions(alert,decision,item,at) VALUES(?,?,?,?)",id,decision,item,DateTime.UtcNow.Ticks);
        return decision;
    }

    internal object Decisions(string session,long after) {
        CheckSession(session);
        if (session==null || after<0) throw new ArgumentException();
        var rows=db.Rows(@"SELECT d.seq,a.id,d.decision,d.item FROM review_decisions d
            JOIN review_alerts a ON a.id=d.alert WHERE a.session=? AND d.seq>? ORDER BY d.seq LIMIT 21",session,after);
        var decisions=rows.Take(20).Select(r=>new {sequence=(long)r[0],alert=(string)r[1],decision=(string)r[2],item=(string)r[3]}).ToArray();
        return new {decisions,after=decisions.Length==0?after:decisions.Last().sequence,more=rows.Count>20};
    }

    // A prompt hint is best effort. Durable results remain available for re-reading.
    internal string DecisionHint(string session) {
        var counts=db.Rows(@"SELECT max(d.seq),count(*),sum(CASE WHEN d.decision='added' THEN 1 ELSE 0 END)
            FROM review_decisions d JOIN review_alerts a ON a.id=d.alert WHERE a.session=? AND d.hinted=0",session)[0];
        if ((long)counts[1]==0) return "";
        long last=(long)counts[0],added=(long)counts[2],ignored=(long)counts[1]-added;
        db.Exec(@"UPDATE review_decisions SET hinted=1 WHERE hinted=0 AND seq<=? AND alert IN
            (SELECT id FROM review_alerts WHERE session=?)",last,session);
        return "BBQ dashboard recorded "+added+" added and "+ignored+" ignored through sequence "+last+
            ". Read get_review_results with this session if relevant. Never repeat those writes. Add means queued only. Ignore means skip. Neither authorizes project changes. ";
    }
}

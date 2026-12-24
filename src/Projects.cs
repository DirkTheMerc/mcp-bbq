using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

internal sealed class ProjectCount {
    public string project;
    public long count;
    public override string ToString() {return project+" ("+count+")";}
}

public sealed partial class Inbox {
    internal const string Loose = "Uncategorized";

    internal static void ProjectSchema(Db db) {
        db.Exec("CREATE TABLE IF NOT EXISTS projects(pid TEXT PRIMARY KEY,label TEXT UNIQUE COLLATE NOCASE,folder TEXT UNIQUE)");
        db.Exec("CREATE TABLE IF NOT EXISTS project_sessions(session TEXT PRIMARY KEY,folder TEXT,leaf TEXT)");
        if (!db.Rows("PRAGMA table_info(items)").Any(r=>(string)r[1]=="project_id"))
            db.Exec("ALTER TABLE items ADD COLUMN project_id TEXT");
        db.Exec("CREATE INDEX IF NOT EXISTS project_topics ON items(project_id,status,until)");
    }

    // Never open the path or place a raw path in the queue or model instructions.
    // A folder hint is scoped to one session. Don't create a project for every chat.
    internal void ObserveFolder(string session,string cwd) {
        if (String.IsNullOrEmpty(cwd)) return;
        db.Exec("DELETE FROM project_sessions WHERE session=?",session);
        if (!Regex.IsMatch(cwd,@"\A[a-zA-Z]:[\\/]") || cwd.Length>255) return;
        string path;
        try { path=Path.GetFullPath(cwd).TrimEnd('\\'); }
        catch (ArgumentException) { return; }
        catch (NotSupportedException) { return; }
        catch (PathTooLongException) { return; }
        if (path.Length<=3) return;
        foreach (var generic in new[]{Environment.SpecialFolder.UserProfile,Environment.SpecialFolder.DesktopDirectory,
            Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.LocalApplicationData})
            if (String.Equals(path,Environment.GetFolderPath(generic),StringComparison.OrdinalIgnoreCase)) return;
        string leaf=Path.GetFileName(path);
        if (!ValidLabel(leaf) || leaf.Equals(Loose,StringComparison.OrdinalIgnoreCase)) return;
        using (var hash=SHA256.Create()) {
            string folder=BitConverter.ToString(hash.ComputeHash(Store.Utf8.GetBytes(path.ToUpperInvariant()))).Replace("-","");
            db.Exec("INSERT INTO project_sessions VALUES(?,?,?)",session,folder,leaf);
        }
    }
    static bool ValidLabel(string label) {
        return label!=null && label.Length<=80 && InputError(label)==null &&
            !Regex.IsMatch(label,@"[\p{Cf}\\/:]");
    }

    internal string ProjectId(string name,string session,bool create) {
        string folder=null;
        if (name==null) {
            var match=db.Rows("SELECT folder,leaf FROM project_sessions WHERE session=?",session).FirstOrDefault();
            if (match==null) return null;
            folder=(string)match[0];
            var found=db.Rows("SELECT pid FROM projects WHERE folder=?",folder).FirstOrDefault();
            if (found!=null) return (string)found[0];
            if (!create) return null;
            name=(string)match[1];
        }
        name=name.Trim();
        if (name.Equals(Loose,StringComparison.OrdinalIgnoreCase)) return null;
        if (!ValidLabel(name)) throw new ReminderInputException("Use a project name of 1 to 80 characters without path separators or control characters.");
        var byName=db.Rows("SELECT pid FROM projects WHERE label=?",name).FirstOrDefault();
        if (byName!=null) {
            if (folder==null) return (string)byName[0];
            // Same leaf in a different directory must not silently combine projects.
            name=name.Substring(0,Math.Min(70,name.Length))+" · "+folder.Substring(0,6);
        }
        if (!create) throw new ReminderInputException("Project not found. Check the queue summary.");
        string pid=Guid.NewGuid().ToString("N");
        db.Exec("INSERT INTO projects VALUES(?,?,?)",pid,name,folder);
        return pid;
    }

    internal ProjectCount[] Summary(string offer=null,string session=null) {
        string sql="SELECT coalesce(p.label,?),count(*) FROM items i LEFT JOIN projects p ON p.pid=i.project_id ";
        var rows=offer==null ? db.Rows(sql+"WHERE i.status='pending' GROUP BY i.project_id ORDER BY 2 DESC,1",Loose)
            : db.Rows(sql+"JOIN offer_items o ON o.item=i.id WHERE o.session=? AND o.token=? GROUP BY i.project_id ORDER BY 2 DESC,1",Loose,session,offer);
        return rows.Select(r=>new ProjectCount {project=(string)r[0],count=(long)r[1]}).ToArray();
    }

    internal Reminder Move(string id,long revision,string project,string session) {
        var item=Get(id);
        if (item==null || item.revision!=revision || project==null)
            throw new ReminderInputException("Topic changed or unavailable. Refresh before moving it.");
        string pid=ProjectId(project,null,true);
        if (db.Rows("SELECT 1 FROM items WHERE id=? AND project_id IS ?",id,pid).Count!=0) return item;
        if (item.status=="pending" && db.Rows("SELECT 1 FROM items WHERE text=? AND status='pending' AND project_id IS ?",item.text,pid).Count!=0)
            throw new ReminderInputException("This project already has that topic.");
        db.Exec("UPDATE items SET project_id=?,revision=revision+1 WHERE id=?",pid,id);
        db.Exec("INSERT INTO activity(item,kind,session,at) VALUES(?,'move',?,?)",id,session,DateTime.UtcNow.Ticks);
        return Get(id);
    }
}

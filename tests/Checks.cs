using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Map = System.Collections.Generic.Dictionary<string,object>;

class Checks {
    static void Check(bool ok,string label) {
        if (!ok) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static string Hook(string name, string session="race", string prompt="hello") {
        return Store.Json.Serialize(Hooks.Process(new Map {
            {"session_id",session},{"hook_event_name",name},{"source","startup"},{"prompt",prompt}
        }));
    }
    static int Main(string[] args) {
        if (args.Length != 1) return 2;
        string path = Path.Combine(args[0],"unit-inbox");
        if (Directory.Exists(path)) return 2;
        Directory.CreateDirectory(path);
        Environment.SetEnvironmentVariable("NTWT_TEST_HOME",path);
        try {
            var legacy = Path.Combine(path,"inbox.json");
            File.WriteAllText(legacy,"{malformed");
            bool failed = false;
            try { Store.List(); } catch (InvalidDataException) { failed = true; }
            Check(failed,"malformed migration refused");
            File.WriteAllText(legacy,"{\"version\":1,\"items\":[],\"fresh\":{}}");
            var r = Store.Run(box => box.SaveDetails("Topic","origin",null,DateTime.UtcNow.AddHours(5).ToString("o")));
            int notices = 0;
            Store.Run(box => Alarm.Poll(box,r.until-1,()=>notices++));
            Check(notices == 0,"no early alarm");
            Store.Run(box => Alarm.Poll(box,r.until,()=>notices++));
            Store.Run(box => Alarm.Poll(box,r.until+1,()=>notices++));
            Check(notices == 1 && Store.List().Length == 1,"alarm once without consuming topic");
            Store.Run(box => box.Update(r.id,r.revision,"defer",null,null,"origin"));
            Hook("SessionStart");
            var replies = new string[4];
            Parallel.For(0,4,i=>replies[i]=Hook("UserPromptSubmit"));
            Check(replies.Count(x=>x.Contains(r.id))==1,"concurrent first prompt offered once");
            Hook("SessionStart");
            Check(!Hook("UserPromptSubmit").Contains(r.id),"late startup did not rearm");
            Check(!Store.Run(box=>box.Dismiss(r.id,r.text,r.revision)), "stale window cannot dismiss a rescheduled item");
            var ids = Store.Run(box => Enumerable.Range(0,7).Select(i=>box.Save("Topic " + i,null).id).ToArray());
            Hook("SessionStart","a");
            string a = Hook("UserPromptSubmit","a");
            Hook("SessionStart","b");
            string b = Hook("UserPromptSubmit","b");
            Check(ids.Count(id=>a.Contains(id))==5 && ids.All(id=>a.Contains(id) || b.Contains(id)),
                "overflow topics rotate across new sessions");
            Hook("UserPromptSubmit","a","silence notifications in this session");
            Store.Run(box=>box.db.Exec("UPDATE sessions SET last=0 WHERE id='a'"));
            Check(!Hook("UserPromptSubmit","a").Contains("IDs:"),"mute survives an idle return");
            Hook("UserPromptSubmit","a","unmute BBQ in this chat");
            Store.Run(box=>box.db.Exec("UPDATE sessions SET last=0 WHERE id='a'"));
            Check(Hook("UserPromptSubmit","a").Contains("IDs:"),"unmute restores return offers");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}

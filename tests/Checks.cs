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
    static string At(string name, string session, long now, string prompt="hello") {
        return Store.Json.Serialize(Hooks.ProcessAt(new Map {
            {"session_id",session},{"hook_event_name",name},{"source","startup"},{"prompt",prompt}
        }, () => now));
    }
    static string Token(string hook, string prefix="Offer: ") {
        var match = System.Text.RegularExpressions.Regex.Match(hook,prefix+"([0-9a-f]{32})");
        if (!match.Success) throw new Exception("Missing " + prefix);
        return match.Groups[1].Value;
    }
    static string[] Members(string session, string hook) {
        var token = Token(hook);
        return Store.Run(box=>box.ReadOffer(session,token,0,200).Select(x=>x.id).ToArray());
    }
    sealed class Topic {
        public string id { get; set; }
        public string text { get; set; }
    }
    sealed class Page {
        public int total { get; set; }
        public int? nextOffset { get; set; }
        public Topic[] items { get; set; }
    }
    static Page Read(string session,string offer,int offset,bool manual=false) {
        var fields = new Map {{"offset",offset}};
        if (!manual) { fields.Add("session",session); fields.Add("offer",offer); }
        string json = Mcp.Reply(Store.Json.Serialize(new {jsonrpc="2.0",id=1,method="tools/call",
            @params=new {name=manual ? "list_reminders" : "get_offer",arguments=fields}}));
        var result = (Map)Store.Json.DeserializeObject(json);
        var response = (Map)result["result"];
        if ((bool)response["isError"]) return null;
        var content = (Map)((object[])response["content"])[0];
        return Store.Json.Deserialize<Page>((string)content["text"]);
    }
    static void Groups() {
        const string submit = "UserPromptSubmit";
        long m = TimeSpan.TicksPerMinute, now = DateTime.UtcNow.Ticks;
        Store.Run(box=>box.db.Exec("UPDATE items SET status='dismissed'"));
        At("SessionStart","clock",now);
        At(submit,"clock",now);
        var added = At(submit,"clock",now+49*m,"BBQ: One new idea");
        var idle = At(submit,"clock",now+120*m);
        Check(!added.Contains("Offer:") && Members("clock",idle).Length==1,
            "direct save at minute 49 leaves 71 minutes on the idle clock");
        At("SessionStart","natural",now);
        At(submit,"natural",now);
        var hint = At(submit,"natural",now+49*m,"Let's talk about that later");
        Store.Run(box=>box.SaveDetails("Natural capture","natural",null,null,Token(hint,"turn only: ")));
        Check(Members("natural",At(submit,"natural",now+120*m)).Length==2,
            "conversational save with current token preserves idle clock");
        At("SessionStart","active",now);
        At(submit,"active",now);
        var old = At(submit,"active",now+49*m,"Let's talk about this later");
        At(submit,"active",now+50*m,"Ordinary follow up");
        Store.Run(box=>box.SaveDetails("Late save","active",null,null,Token(old,"turn only: ")));
        Check(!At(submit,"active",now+120*m).Contains("Offer:"),
            "ordinary activity resets idle clock and a late save cannot rewind it");

        Store.Run(box=>box.db.Exec("UPDATE items SET created=? WHERE status='pending'",now-m));
        Store.Run(box=>Enumerable.Range(4,97).Select(i=>box.Save("Fictional topic "+i,null)).ToArray());
        var all = Store.List().Select(x=>x.id).ToArray();
        At("SessionStart","many",now);
        string opening = At(submit,"many",now);
        string offer = Token(opening);
        Check(all.Length==100 && !opening.Contains("Fictional topic") && !all.Any(id=>opening.Contains(id))
            && opening.Contains("Want to see more?") && opening.Contains("snooze all N")
            && opening.Split(new[]{"What would you like to do?"},StringSplitOptions.None).Length==2,
            "100 eligible items, one menu and one opaque reference");
        var more = At(submit,"many",now+m,"show me more");
        Check(more.Contains(offer) && !more.Contains("Offer:"),"more keeps the original offer");
        var first = Read("many",offer,0);
        Check(first.items.Length==3 && first.items.All(x=>!x.text.StartsWith("Fictional topic")),
            "first page contains only the oldest three untimed topics");
        var seen = new System.Collections.Generic.List<string>();
        var listed = new System.Collections.Generic.List<string>();
        foreach (int offset in new[]{0,3,10,20,30,40,50,60,70,80,90}) {
            var p = Read("many",offer,offset);
            var manual = Read("many",offer,offset,true);
            int size = offset==0 ? 3 : offset==3 ? 7 : 10;
            int? next = offset==90 ? (int?)null : offset+size;
            if (p.total!=100 || p.items.Length!=size || p.nextOffset!=next ||
                manual.items.Length!=size || manual.nextOffset!=next) throw new Exception("Pagination at "+offset);
            seen.AddRange(p.items.Select(x=>x.id));
            listed.AddRange(manual.items.Select(x=>x.id));
        }
        Check(seen.Count==100 && listed.Count==100 && all.All(id=>seen.Contains(id) && listed.Contains(id)),
            "MCP automatic and manual pages return 3, 7, then 10 without gaps, duplicates or a trailing page");
        Check(Read("other",offer,0)==null && Read("many",offer,1)==null && Read("many",offer,100)==null,
            "wrong conversation, invalid offset and past-end reads refused");
        var extra = Store.Run(box=>box.Save("Extra",null));
        long deadline = Store.Run(box=>box.SnoozeOffer("many",offer,null,now+m));
        Check(deadline==now+121*m && Store.List().Count(x=>x.until==deadline && x.timed)==100 &&
            Store.Run(box=>box.Get(extra.id)).until==0,"snooze covers all 100 including unseen pages, excludes later additions");
        At(submit,"many",now+110*m);
        string due = At(submit,"many",deadline);
        Check(Members("many",due).Length==101 && !At(submit,"many",deadline+1).Contains("Offer:"),
            "deadline in active conversation includes newly added topics once");
        Store.Run(box=>box.Update(extra.id,extra.revision,"edit",null,"Changed",null));
        bool stale=false;
        try { Store.Run(box=>box.SnoozeOffer("many",Token(due),null,deadline+2)); }
        catch (ReminderInputException) { stale=true; }
        Check(stale && Store.List().Count(x=>x.until==deadline)==100,"edited member rejects entire stale snooze");
        int alerts = 0;
        Store.Run(box=>box.db.Exec("UPDATE items SET timed=1,until=? WHERE status='pending'",deadline));
        Store.Run(box=>Alarm.Poll(box,deadline,()=>alerts++));
        Store.Run(box=>Alarm.Poll(box,deadline+1,()=>alerts++));
        Check(alerts==1,"101 simultaneous tray reminders request a single alert");
    }
    // Deliver mouse messages straight to the offscreen test control only.
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr w,IntPtr l);
    static void Mouse(SortList list,int message,int y) {
        SendMessage(list.Handle,message,new IntPtr(message==0x202?0:1),new IntPtr((y<<16)|16));
    }
    static void Drag(SortList list,int from,int y) {
        int start=list.GetItemRectangle(from).Top+list.ItemHeight/2;
        Mouse(list,0x201,start);
        Mouse(list,0x200,y);
        Mouse(list,0x202,y);
    }
    static void Key(SortList list,System.Windows.Forms.Keys key) {
        var handler=typeof(SortList).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        handler.Invoke(list,new object[]{new System.Windows.Forms.Message(),key});
    }
    static void OrderingChecks(Dashboard view,Reminder chosen) {
        var list=view.Controls.OfType<SortList>().Single();
        string[] original=list.Items.Cast<Reminder>().Select(x=>x.id).ToArray();
        var target=(Reminder)list.Items[3];
        Drag(list,3,-4);
        Check(original.SequenceEqual(list.Items.Cast<Reminder>().Select(x=>x.id)),"drop outside cancels");
        Drag(list,3,2);
        Check(((Reminder)list.Items[0]).id==target.id && list.SelectedIndex==0,"WinForms mouse drag moves a queue topic to first and keeps it selected");
        using (var opened=new Dashboard()) {
            var reopened=opened.Controls.OfType<SortList>().Single();
            Check(((Reminder)reopened.Items[0]).id==target.id,"saved order survives a new dashboard");
        }
        Drag(list,0,4*list.ItemHeight-3);
        Check(original.SequenceEqual(list.Items.Cast<Reminder>().Select(x=>x.id)),"downward drop respects insertion boundary");
        var timed=list.Items.Cast<Reminder>().Single(x=>x.timed);
        list.SelectedIndex=list.Items.IndexOf(timed);
        Key(list,System.Windows.Forms.Keys.Control|System.Windows.Forms.Keys.Home);
        var current=Store.Run(b=>b.Get(timed.id));
        Check(((Reminder)list.Items[0]).id==timed.id && timed.until==current.until && timed.revision==current.revision &&
            timed.status==current.status && current.timed,"Ctrl+Home persists without changing timing, revision or status");
        Mouse(list,0x201,20);
        Mouse(list,0x200,150);
        Key(list,System.Windows.Forms.Keys.Escape);
        Mouse(list,0x202,150);
        Check(((Reminder)list.Items[0]).id==timed.id,"Escape cancels a drag");
        var full=list.Items.Cast<Reminder>().ToArray();
        var filtered=full.Where(x=>x.project=="Island Atlas").Select(x=>x.id).ToArray();
        Store.Run(b=>b.Reorder(false,"Island Atlas","",filtered,1,0));
        var reordered=Store.Run(b=>b.DashboardTopics(false,null,"",DateTime.UtcNow.Ticks));
        Check(reordered.Where(x=>x.project=="Island Atlas").Select(x=>x.id).SequenceEqual(filtered.Reverse()) &&
            full.Select((x,i)=>x.project=="Island Atlas" || x.id==reordered[i].id).All(x=>x),
            "project reorder preserves hidden positions");
        bool stale=false;
        try {Store.Run(b=>b.Reorder(false,null,"",full.Select(x=>x.id).ToArray(),1,0));}
        catch (ReminderInputException) {stale=true;}
        Check(stale,"stale dashboard cannot overwrite another window's order");
        view.Reload(chosen.id);
    }
    static void DashboardChecks() {
        var startup=new Map {{"session_id","game"},{"hook_event_name","SessionStart"},{"source","startup"},{"cwd",@"C:\Fictional\Northwind"}};
        Hooks.Process(startup);
        string note=Hook("UserPromptSubmit","game","BBQ: Draw the harbor at dusk");
        Check(note.Contains("saved") && !note.Contains("Northwind"),"workspace labels stay out of hook instructions");
        var first=Store.List().Single();
        Check(first.project=="Northwind","direct hook capture inherits project");
        var other=Store.Run(box=>box.SaveDetails("Draw the harbor at dusk","game",null,null,null,"Island Atlas"));
        var saved=Store.Run(box=>box.SaveDetails("Draw the harbor at dusk","game","Try a softer palette for the water and the lighthouse.",null));
        Check(first.id!=other.id && first.id==saved.id && saved.revision==2,"renewals and duplicates stay project scoped");
        var loose=Store.Run(box=>box.SaveDetails("Pick up the field recorder","game",null,null,null,Inbox.Loose));
        var cross=Store.Run(box=>box.Move(other.id,other.revision,"Studio",null));
        bool stale=false;
        try {Store.Run(box=>box.Move(other.id,other.revision,"Archive",null));} catch(ReminderInputException){stale=true;}
        Check(stale && cross.project=="Studio" && loose.project==Inbox.Loose,"move, stale protection and unclassified override");
        Store.Run(box=>box.Update(cross.id,cross.revision,"dismiss",null,null,null));
        Store.Run(box=>box.Save("Build the lighthouse animation","game"));
        Store.Run(box=>box.SaveDetails("Test the ferry route",null,null,DateTime.UtcNow.AddHours(2).ToString("o"),null,"Northwind"));
        Store.Run(box=>box.Save("Choose a typeface for the trail map",null,"Island Atlas"));
        Store.Run(box=>box.Save("Check the coastline labels",null,"Island Atlas"));
        var all=Store.Run(box=>box.Summary());
        Check(all.Length==3 && all.Sum(x=>x.count)==6 && all.Single(x=>x.project=="Northwind").count==3 &&
            Store.Run(box=>box.Search(null,"pending",null,null,null,0,10,"Island Atlas")).Length==2,
            "project summary counts include snoozed, exclude archived, support filtering");
        startup["session_id"]="new";
        Hooks.Process(startup);
        var request=Hook("UserPromptSubmit","new","ok just show me in the dashboard");
        Check(request.Contains("open_dashboard") && !request.Contains("get_offer") && !request.Contains("Offer:") &&
            !request.Contains("Northwind"),"dashboard request skips opening offer and queue reads");
        startup["session_id"]="more";
        Hooks.Process(startup);
        var offered=Hook("UserPromptSubmit","more");
        var page=Read("more",Token(offered),0);
        Check(page.total==5 && page.items.Take(2).Any(t=>t.id==first.id),"new chat prioritizes current project");
        Check(Dashboard.Reference(saved)=="BBQ item "+saved.id,"copy reference contains only opaque identity");
        startup["session_id"]="reference";
        Hooks.Process(startup);
        string single=Hook("UserPromptSubmit","reference",Dashboard.Reference(saved));
        Check(single.Contains("get_reminder") && !single.Contains("get_offer") && !single.Contains("Offer:"),
            "pasted reference requests only one topic even on a first prompt");
        var launch=Dashboard.LaunchCommand();
        Check(!launch.UseShellExecute && launch.FileName==System.Windows.Forms.Application.ExecutablePath &&
            launch.Arguments=="dashboard","local dashboard launch uses only this executable and a fixed argument");
        System.Windows.Forms.Application.EnableVisualStyles();
        using (var host=new System.Windows.Forms.Panel())
        using (var view=new Dashboard()) {
            // A visible child of an unhosted panel can render without a desktop window.
            view.TopLevel=false;
            view.FormBorderStyle=System.Windows.Forms.FormBorderStyle.None;
            host.Size=view.Size;
            host.Controls.Add(view);
            host.CreateControl();
            view.Visible=true;
            view.Reload(first.id);
            OrderingChecks(view,first);
            using (var bmp=new System.Drawing.Bitmap(view.Width,view.Height)) {
                view.DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,view.Width,view.Height));
                bmp.Save(Path.Combine(Environment.GetEnvironmentVariable("NTWT_TEST_HOME"),"dashboard-preview.png"));
            }
            view.UpdateTopic("snooze");
            Check(Store.Run(box=>box.Get(first.id)).until>DateTime.UtcNow.Ticks,"dashboard snoozes selected topic");
            view.UpdateTopic("accept");
            Check(Store.Run(box=>box.Get(first.id)).status=="used","dashboard done moves selected topic to history");
            int previous=Store.List().Length;
            string topic="Build a clean prototype in a separate project";
            string why="An earlier attempt was set aside. Keep its notes separate from the restart.";
            Store.Run(box=>box.Propose("more","chat-A","restart","Harbor",topic,why,"Harbor Archive"));
            Store.Run(box=>box.Propose("more","chat-A","restart","Harbor",topic,why,"Harbor Archive"));
            Store.Run(box=>box.Propose("more","chat-A","path","Harbor Archive","Review the original project's folder reference",
                "The project name and folder label differ. Verify before proposing any changes.",null));
            Store.Run(box=>box.Propose("more","chat-B","tour","Island Atlas","Plan the new user walkthrough",
                "The setup guide shipped. The walkthrough is still listed as planned.",null));
            var suggestions=Store.Run(box=>box.Alerts());
            Check(suggestions.Length==3 && Store.List().Length==previous,"staging and retries leave queue untouched");
            view.ShowAlerts();
            Check(view.Controls.Cast<System.Windows.Forms.Control>().Count(c=>c.Visible)==2,
                "only alerts and the navigation rail are visible in review mode");
            var alertRows=view.Controls.OfType<System.Windows.Forms.Panel>().SelectMany(p=>p.Controls.OfType<SortList>()).Single();
            Drag(alertRows,2,1);
            Check(Store.Run(b=>b.Alerts())[0].id==suggestions[2].id && Store.List().Length==previous &&
                Store.Run(b=>b.DashboardTopics(false,null,"",DateTime.UtcNow.Ticks))[0].timed,
                "dragging alerts persists separately without adding or reordering queue items");
            Drag(alertRows,0,3*alertRows.ItemHeight-3);
            alertRows.SelectedIndex=0;
            using (var bmp=new System.Drawing.Bitmap(view.Width,view.Height)) {
                view.DrawToBitmap(bmp,new System.Drawing.Rectangle(0,0,view.Width,view.Height));
                bmp.Save(Path.Combine(Environment.GetEnvironmentVariable("NTWT_TEST_HOME"),"alerts-preview.png"));
            }
            view.DecideSelected(true);
            view.DecideSelected(true);
            var added=Store.List().Single(r=>r.text==topic);
            Check(added.project=="Harbor" && added.context.Contains("Harbor Archive") &&
                Store.List().Length==previous+1 && Store.Run(box=>box.Alerts()).Length==2,
                "Add preserves a soft reference without merging or double-adding");
            view.ShowAlerts();
            view.DecideSelected(false);
            Store.Run(box=>box.Propose("another","chat-A","path","Harbor Archive","Review the original project's folder reference",why,null));
            Check(Store.Run(box=>box.Alerts()).Length==1 && Store.List().Length==previous+1,
                "Ignore survives re-analysis across sessions and adds nothing");
            bool denied=false;
            try {Store.Run(box=>box.Decide(suggestions[1].id,true));} catch(ReminderInputException){denied=true;}
            Check(denied,"a stale Add cannot override Ignore");
            string hint=Hook("UserPromptSubmit","more","continue");
            Check(hint.Contains("1 added and 1 ignored") && !hint.Contains("Harbor") &&
                !Hook("UserPromptSubmit","more","continue").Contains("get_review_results"),
                "originating prompt gets one content-free summary");
            string result=Store.Json.Serialize(Store.Run(box=>box.Decisions("more",0)));
            Check(result.Contains(added.id) && result.Contains("ignored") && !result.Contains("Harbor") &&
                !Store.Json.Serialize(Store.Run(box=>box.Decisions("another",0))).Contains(added.id),
                "decision receipts persist, exclude topic prose and stay session scoped");
            Store.Run(box=>box.Propose("more","chat-C","duplicate","Harbor",topic,why,null));
            string duplicate=Store.Run(box=>box.Alerts()).Last().id;
            denied=false;
            try {Store.Run(box=>box.Decide(duplicate,true));} catch(ReminderInputException){denied=true;}
            Check(denied && Store.Run(box=>box.Get(added.id)).revision==added.revision,
                "a duplicate alert cannot renew or reset an existing topic");
            view.Close();
        }
        startup["session_id"]="separate";
        startup["cwd"]=@"C:\Elsewhere\Northwind";
        Hooks.Process(startup);
        Check(Store.Run(box=>box.Save("Different root","separate")).project!="Northwind","same folder names across roots stay separate");
    }
    [STAThread]
    static int Main(string[] args) {
        bool dashboard=args.Length==2 && args[1]=="dashboard";
        if (args.Length != 1 && !dashboard) return 2;
        string path = Path.Combine(args[0],dashboard?"dashboard-inbox":"unit-inbox");
        if (Directory.Exists(path)) return 2;
        Directory.CreateDirectory(path);
        Environment.SetEnvironmentVariable("NTWT_TEST_HOME",path);
        try {
            if (dashboard) {DashboardChecks(); return 0;}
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
            Check(replies.Count(x=>x.Contains("Offer:"))==1,"concurrent first prompt offered once");
            Hook("SessionStart");
            Check(!Hook("UserPromptSubmit").Contains("Offer:"),"late startup did not rearm");
            Check(!Store.Run(box=>box.Dismiss(r.id,r.text,r.revision)), "stale window cannot dismiss a rescheduled item");
            var ids = Store.Run(box => Enumerable.Range(0,7).Select(i=>box.Save("Topic " + i,null).id).ToArray());
            Hook("SessionStart","a");
            string a = Hook("UserPromptSubmit","a");
            Hook("SessionStart","b");
            string b = Hook("UserPromptSubmit","b");
            Check(ids.All(id=>Members("a",a).Contains(id) && Members("b",b).Contains(id)),
                "each new session offers all eligible items together");
            Hook("UserPromptSubmit","a","silence notifications in this session");
            Store.Run(box=>box.db.Exec("UPDATE sessions SET last=0 WHERE id='a'"));
            Check(!Hook("UserPromptSubmit","a").Contains("Offer:"),"mute survives an idle return");
            Hook("UserPromptSubmit","a","unmute BBQ in this chat");
            Store.Run(box=>box.db.Exec("UPDATE sessions SET last=0 WHERE id='a'"));
            Check(Hook("UserPromptSubmit","a").Contains("Offer:"),"unmute restores return offers");
            var pacific = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
            var spring = new DateTime(2026,3,8,8,0,0,DateTimeKind.Utc);
            var fall = new DateTime(2026,11,1,7,0,0,DateTimeKind.Utc);
            Check(Inbox.Tomorrow(spring.Ticks,pacific)==spring.AddHours(23).Ticks &&
                  Inbox.Tomorrow(fall.Ticks,pacific)==fall.AddHours(25).Ticks,
                  "calendar midnight across both daylight saving transitions");
            var due = Store.Run(box=>box.SaveDetails("Due during quiet time",null,null,DateTime.UtcNow.AddDays(2).ToString("o")));
            long start = due.until - TimeSpan.TicksPerMinute;
            long midnight = Inbox.Tomorrow(start,TimeZoneInfo.Local);
            // Use a known local day boundary well beyond the current wall clock.
            long before = midnight - 2 * TimeSpan.TicksPerMinute;
            Store.Run(box=>box.db.Exec("UPDATE items SET until=? WHERE id=?",midnight-TimeSpan.TicksPerMinute,due.id));
            At("SessionStart","quiet",before);
            At("UserPromptSubmit","quiet",before,"Stop reminders until tomorrow");
            At("SessionStart","stillMuted",before);
            At("UserPromptSubmit","stillMuted",before,"Mute BBQ in this chat");
            int alerts = 0;
            Store.Run(box=>Alarm.Poll(box,midnight-1,()=>alerts++));
            Check(alerts==0 && !At("UserPromptSubmit","quiet",midnight-1).Contains("Offer:"),
                  "no alert or prompt just before midnight");
            Store.Run(box=>Alarm.Poll(box,midnight,()=>alerts++));
            Check(alerts==1 && Members("quiet",At("UserPromptSubmit","quiet",midnight)).Contains(due.id) &&
                  !At("UserPromptSubmit","quiet",midnight+1).Contains("Offer:"),
                  "tray and active chat catch up once at midnight");
            Check(!At("UserPromptSubmit","stillMuted",midnight).Contains("Offer:"),
                  "individual chat mute survives global expiration");
            Store.Run(box=>box.db.Exec("DROP TABLE notification_pause"));
            Check(Store.Run(box=>box.PauseEnd())==0 && Store.Run(box=>box.Get(due.id))!=null,
                  "upgrade an existing 1.4.0 store without losing items");
            Groups();
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}

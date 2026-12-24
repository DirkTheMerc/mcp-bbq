using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

internal sealed partial class Dashboard {
    readonly HashSet<string> expanded=new HashSet<string>();
    Button masterView,projectView;
    bool byProject;
    int hovering=-1;
    bool Grouped {get {return byProject && filter==null && !past;}}
    void SetupViews() {
        masterView=Act(this,"Master queue",584,32,141,RightTop,()=>ChooseView(false),Blue,Color.White);
        projectView=Act(this,"By project",727,32,130,RightTop,()=>ChooseView(true),Color.White,Blue);
        rows.GripIndent=i=>Grouped && rows.Items[i] is Reminder ? 30:0;
        rows.HitAction=(i,p)=>{
            var bounds=rows.GetItemRectangle(i);
            if (rows.Items[i] is ProjectCount) return ToggleBounds(bounds).Contains(p);
            return rows.SelectedIndex==i && ActionBounds(bounds).Contains(p);
        };
        rows.RunAction=RowAction;
        rows.SnapGap=ProjectGap;
        rows.KeyTarget=KeyboardTarget;
        rows.Outside=SidebarTarget;
        rows.DropOutside=MoveToSidebar;
        rows.ClearOutside=()=>Highlight(-1);
        rows.KeyDown+=delegate(object sender,KeyEventArgs e) {
            var group=rows.SelectedItem as ProjectCount;
            if (group==null || e.Modifiers!=Keys.None) return;
            if (e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter ||
                e.KeyCode==Keys.Right && !expanded.Contains(group.project) ||
                e.KeyCode==Keys.Left && expanded.Contains(group.project)) {
                e.SuppressKeyPress=true;
                RowAction(rows.SelectedIndex);
            }
        };
    }
    void ChooseView(bool grouped) {
        byProject=grouped;
        filter=null;
        past=false;
        Reload(null);
    }
    void StyleViews() {
        masterView.Visible=projectView.Visible=!review.Visible && !past && filter==null;
        masterView.BackColor=byProject?Color.White:Blue;
        projectView.BackColor=byProject?Blue:Color.White;
        masterView.ForeColor=projectView.BackColor;
        projectView.ForeColor=masterView.BackColor;
        heading.Width=masterView.Visible ? masterView.Left-heading.Left-8 : ClientSize.Width-heading.Left-266;
    }
    static Rectangle ActionBounds(Rectangle r) {
        return new Rectangle(r.Right-100,r.Top+(r.Height-32)/2,88,32);
    }
    static Rectangle ToggleBounds(Rectangle r) {
        return new Rectangle(27,r.Top+(r.Height-36)/2,38,36);
    }
    void RowAction(int index) {
        if (index<0 || rows.SelectedIndex!=index || review.Visible) return;
        var group=rows.Items[index] as ProjectCount;
        if (group==null) {UpdateTopic(past?"restore":"accept");return;}
        if (!expanded.Add(group.project)) expanded.Remove(group.project);
        int top=rows.TopIndex;
        Reload(null);
        SelectHeading(group.project,top);
    }
    void SelectHeading(string project,int top) {
        int i=rows.Items.Cast<object>().ToList().FindIndex(o=>o is ProjectCount && ((ProjectCount)o).project==project);
        if (i<0) return;
        rows.TopIndex=Math.Min(top,i);
        rows.SelectedIndex=i;
        rows.Focus();
    }
    void Populate(Reminder[] topics,string select) {
        rows.Items.Clear();
        if (Grouped) {
            var children=topics.ToLookup(t=>t.project);
            foreach (var g in groups) {
                var members=children[g.project].ToArray();
                if (members.Length==0 && query.Text.Trim().Length>0) continue;
                rows.Items.Add(new ProjectCount {project=g.project,count=members.Length});
                if (members.Any(t=>t.id==select)) expanded.Add(g.project);
                if (expanded.Contains(g.project)) rows.Items.AddRange(members);
            }
        } else rows.Items.AddRange(topics);
        rows.SelectedIndex=select==null ? -1 : rows.Items.Cast<object>().ToList().FindIndex(o=>o is Reminder && ((Reminder)o).id==select);
    }
    void DrawGroup(DrawItemEventArgs e,ProjectCount group) {
        var r=e.Bounds;
        var g=e.Graphics;
        bool open=expanded.Contains(group.project);
        using (var bg=new SolidBrush(e.Index==rows.SelectedIndex?Selected:Hex("E8EDF4"))) g.FillRectangle(bg,r);
        Rectangle toggle=ToggleBounds(r);
        g.FillRectangle(Brushes.White,toggle);
        using (var icon=Face(16,true)) PaintText(g,open?"−":"+",icon,new Rectangle(34,toggle.Top,30,toggle.Height),Blue);
        using (var title=Face(11,true)) PaintText(g,group.project,title,new Rectangle(76,r.Y,r.Width-226,r.Height),Ink);
        PaintText(g,group.count+" "+(group.count==1?"topic":"topics"),Font,new Rectangle(r.Right-134,r.Y,113,r.Height),Muted,true);
        g.DrawLine(Pens.White,0,r.Bottom-1,r.Width,r.Bottom-1);
        if ((e.State&DrawItemState.Focus)!=0) e.DrawFocusRectangle();
    }

    void Highlight(int index) {
        if (hovering==index) return;
        hovering=index;
        projects.Invalidate();
    }
    bool SidebarTarget(int from,Point p,bool tick) {
        int index=-1;
        if (!past && rows.Items[from] is Reminder) {
            Point pt=projects.PointToClient(rows.PointToScreen(p));
            if (projects.ClientRectangle.Contains(pt)) {
                if (tick && pt.Y<16 && projects.TopIndex>0) projects.TopIndex--;
                if (tick && pt.Y>projects.ClientSize.Height-16 && projects.TopIndex<projects.Items.Count-1) projects.TopIndex++;
                index=projects.IndexFromPoint(pt);
                if (index<=0 || groups[index-1].project==((Reminder)rows.Items[from]).project) index=-1;
            }
        }
        Highlight(index);
        return index>0;
    }
    void MoveToSidebar(int from) {
        if (hovering<1 || past || review.Visible) return;
        var item=rows.Items[from] as Reminder;
        if (item==null) return;
        string destination=groups[hovering-1].project;
        rows.CancelDrag();
        try {
            Store.Run(b=>b.Move(item.id,item.revision,destination,null));
            Reload(item.id);
            info.Text="Moved to "+destination+".";
        } catch (ReminderInputException ex) {info.Text=ex.Message;}
        catch {info.Text="Could not confirm the move. Refresh to check.";}
    }

    // Project headers move as blocks. A topic stays inside its current block
    // unless explicitly dropped on a project in the navigation rail.
    int[] Peers(int source) {
        var topic=rows.Items[source] as Reminder;
        return Enumerable.Range(0,rows.Items.Count).Where(i=>topic==null ? rows.Items[i] is ProjectCount :
            rows.Items[i] is Reminder && ((Reminder)rows.Items[i]).project==topic.project).ToArray();
    }
    int ProjectGap(int source,int gap) {
        if (!Grouped) return gap;
        if (rows.Items[source] is ProjectCount) {
            while (gap<rows.Items.Count && rows.Items[gap] is Reminder) gap++;
            return gap;
        }
        var peers=Peers(source);
        return gap>=peers[0] && gap<=peers.Last()+1 ? gap:-1;
    }
    int KeyboardTarget(int source,Keys key) {
        if (!Grouped) {
            if (key==Keys.Home) return 0;
            if (key==Keys.End) return rows.Items.Count-1;
            return source+(key==Keys.Up?-1:1);
        }
        var peers=Peers(source);
        int at=Array.IndexOf(peers,source);
        if (key==Keys.Home) return peers[0];
        if (key==Keys.End) return peers.Last();
        return peers[Math.Max(0,Math.Min(peers.Length-1,at+(key==Keys.Up?-1:1)))];
    }
    void MoveGrouped(int from,int to) {
        int[] peers=Peers(from);
        int source=Array.IndexOf(peers,from);
        int target=Array.FindLastIndex(peers,x=>x<=to);
        if (target<0 || source==target) return;
        try {
            var group=rows.Items[from] as ProjectCount;
            if (group!=null) {
                var names=peers.Select(i=>((ProjectCount)rows.Items[i]).project).ToArray();
                int top=rows.TopIndex;
                Store.Run(b=>b.ReorderProjects(names,source,target));
                Reload(null);
                SelectHeading(group.project,top);
                info.Text="Project order saved. Master queue unchanged.";
            } else {
                var item=(Reminder)rows.Items[from];
                var ids=peers.Select(i=>((Reminder)rows.Items[i]).id).ToArray();
                Store.Run(b=>b.Reorder(false,item.project,query.Text,ids,source,target));
                Reload(item.id);
                info.Text="Order saved within "+item.project+".";
            }
        } catch (ReminderInputException ex) {info.Text=ex.Message;}
        catch {info.Text="Could not confirm the new order. Refresh to check.";}
    }
}

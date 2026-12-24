using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// Native local view. Neither launching it nor navigating it needs a model read.
internal sealed partial class Dashboard : Form {
    internal static ProcessStartInfo LaunchCommand() {
        return new ProcessStartInfo(Application.ExecutablePath,"dashboard") {
            UseShellExecute=false, CreateNoWindow=true
        };
    }
    internal static object Open() {
        try {
            if (!Environment.UserInteractive) throw new InvalidOperationException();
            // No user input, paths, topic text or model arguments in the command.
            using (var p=Process.Start(LaunchCommand())) {
                if (p==null) throw new InvalidOperationException();
                return new {launchRequested=true};
            }
        } catch {
            throw new ReminderInputException("Could not launch the local BBQ dashboard. Run Talk.exe dashboard on your Windows desktop.");
        }
    }

    static Color Hex(string s) {return ColorTranslator.FromHtml("#"+s);}
    static readonly Color Ink=Hex("182536"), Muted=Hex("596C7D"), Rail=Hex("172435"),
        Paper=Hex("F4F6F9"), Orange=Hex("FF8657"), Blue=Hex("224F8C"), Selected=Hex("E7F0FF");
    const AnchorStyles Across=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
    const AnchorStyles Foot=AnchorStyles.Left|AnchorStyles.Bottom;
    const AnchorStyles RightTop=AnchorStyles.Right|AnchorStyles.Top;
    const AnchorStyles RightFoot=AnchorStyles.Right|AnchorStyles.Bottom;
    readonly Panel rail=new Panel {BackColor=Rail};
    readonly ListBox projects=new ListBox();
    readonly SortList rows=new SortList();
    readonly TextBox query=new TextBox(), detail=new TextBox();
    readonly Label heading, summary, info, empty;
    readonly Button copy, move, finish, archive, history;
    readonly Timer debounce=new Timer {Interval=220};
    readonly Timer refreshTimes=new Timer {Interval=30000};
    ProjectCount[] groups=new ProjectCount[0];
    string filter;
    bool loading, past;

    static Font Face(float size,bool bold=false) {return new Font("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular);}
    static T Put<T>(Control parent,T c,int x,int y,int w,int h,AnchorStyles anchor) where T:Control {
        c.SetBounds(x,y,w,h);
        c.Anchor=anchor;
        parent.Controls.Add(c);
        return c;
    }
    static Label Caption(Control p,string text,int x,int y,int w,int h,float size,Color ink,bool strong,AnchorStyles anchor) {
        return Put(p,new Label {Text=text,Font=Face(size,strong),ForeColor=ink,UseMnemonic=false,
            TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,BackColor=Color.Transparent},x,y,w,h,anchor);
    }
    static Button Act(Control p,string title,int x,int y,int w,AnchorStyles anchor,Action click,Color bg,Color fg) {
        var b=Put(p,new Button {Text=title,ForeColor=fg,BackColor=bg,Font=Face(10,true),
            FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand},x,y,w,37,anchor);
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate {click();};
        return b;
    }
    static void PaintText(Graphics g,string text,Font face,Rectangle bounds,Color ink,bool right=false) {
        TextRenderer.DrawText(g,text,face,bounds,ink,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|
            TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|(right ? TextFormatFlags.Right : TextFormatFlags.Left));
    }
    static void Brand(object sender,PaintEventArgs e) {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using (var path=new GraphicsPath())
        using (var fill=new SolidBrush(Orange)) {
            path.AddBezier(40,25,46,42,19,43,26,60);
            path.AddBezier(26,60,32,76,62,69,59,49);
            path.AddBezier(59,49,58,41,54,39,52,36);
            path.AddBezier(52,36,54,43,49,46,48,46);
            path.AddBezier(48,46,51,38,47,29,40,25);
            g.FillPath(fill,path);
            g.FillEllipse(Brushes.Bisque,36,51,13,16);
        }
    }
    internal Dashboard() {
        SuspendLayout();
        Font=Face(10);
        Text="BBQ  ·  Backburner Queue";
        BackColor=Paper;
        ForeColor=Ink;
        StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(1140,730);
        MinimumSize=new Size(1000,665);
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Put(this,rail,0,0,236,730,AnchorStyles.Top|Foot);
        rail.Paint+=Brand;
        Caption(rail,"BBQ",70,21,142,44,22,Color.White,true,Across);
        Caption(rail,"Backburner Queue",24,80,203,24,10,Hex("C0CCDC"),false,Across);
        Caption(rail,"PROJECTS",24,139,200,23,9,Hex("A1B5CB"),true,Across);
        projects.AccessibleName="Projects and pending counts";
        projects.BackColor=Rail;
        projects.ForeColor=Color.White;
        projects.DrawMode=DrawMode.OwnerDrawFixed;
        projects.ItemHeight=44;
        projects.IntegralHeight=false;
        projects.BorderStyle=BorderStyle.None;
        projects.DrawItem+=DrawProject;
        projects.MouseClick+=delegate(object sender,MouseEventArgs e) {
            if (projects.IndexFromPoint(e.Location)==0 && (review.Visible || past)) {
                review.Visible=false;
                ChooseView(byProject);
            }
        };
        projects.SelectedIndexChanged+=delegate {
            if (loading || projects.SelectedIndex<0) return;
            review.Visible=false;
            filter=projects.SelectedIndex==0 ? null : groups[projects.SelectedIndex-1].project;
            Reload(null);
        };
        Put(rail,projects,12,173,212,364,Across|AnchorStyles.Bottom);
        history=Act(rail,"View history",16,608,204,Foot,delegate {review.Visible=false;past=!past;Reload(null);},Hex("283D54"),Color.White);
        Caption(rail,"LOCAL  /  THIS PC",24,670,190,32,9,Hex("B8C8DB"),true,Foot);

        heading=Caption(this,"All projects",266,18,535,54,22,Ink,true,Across);
        summary=Caption(this,"",268,74,815,28,11,Muted,false,Across);
        Act(this,"Refresh",889,32,90,RightTop,delegate{Reload(ChosenId());},Color.White,Ink);
        Act(this,"+  Add topic",991,32,119,RightTop,delegate{ChangeProject(true);},Orange,Ink);
        var field=Put(this,new Panel{BackColor=Color.White},270,124,840,46,Across);
        Caption(field,"Search",12,4,70,38,10,Muted,true,AnchorStyles.Left|AnchorStyles.Top);
        query.AccessibleName="Search topics and notes";
        query.BorderStyle=BorderStyle.None;
        query.Font=Face(11);
        Put(field,query,89,12,730,28,Across);
        query.TextChanged+=delegate{debounce.Stop();debounce.Start();};
        debounce.Tick+=delegate{debounce.Stop();Reload(null);};

        Caption(this,"TOPIC  /  PROJECT",296,184,410,30,9,Muted,true,Across);
        rows.MoveRow=(from,to)=>MoveDisplayed(rows,from,to);
        Caption(this,"STATUS",878,184,120,30,9,Muted,true,RightTop);
        rows.AccessibleName="BBQ topics";
        rows.AccessibleDescription+=" Drag to a project to move. Ctrl+Enter activates the selected row action. Escape clears selection.";
        rows.BorderStyle=BorderStyle.None;
        rows.IntegralHeight=false;
        rows.ItemHeight=60;
        rows.DrawMode=DrawMode.OwnerDrawFixed;
        rows.DrawItem+=DrawTopic;
        rows.SelectedIndexChanged+=delegate{if (!loading) Inspect();};
        Put(this,rows,270,218,840,300,Across|AnchorStyles.Bottom);
        empty=Caption(this,"",286,235,670,40,11,Muted,false,Across);
        empty.BackColor=Color.White;
        empty.BringToFront();
        detail.AccessibleName="Selected topic and notes";
        detail.BorderStyle=BorderStyle.None;
        detail.ReadOnly=true;
        detail.Multiline=true;
        detail.BackColor=Paper;
        detail.ForeColor=Ink;
        detail.ScrollBars=ScrollBars.Vertical;
        detail.Font=Face(11);
        Put(this,detail,271,537,838,70,Foot|AnchorStyles.Right);
        copy=Act(this,"Copy reference",270,626,147,Foot,CopyReference,Color.White,Blue);
        move=Act(this,"Move",428,626,70,Foot,delegate{ChangeProject(false);},Color.White,Ink);
        archive=Act(this,"Archive topic",817,626,143,RightFoot,delegate{UpdateTopic("dismiss");},Color.White,Ink);
        finish=Act(this,"Done",981,626,129,RightFoot,Close,Blue,Color.White);
        finish.AccessibleName="Done, close dashboard";
        finish.AccessibleDescription="Close this window without changing any topics.";
        info=Caption(this,"",269,678,840,30,9,Muted,false,Foot|AnchorStyles.Right);
        SetupAlerts();
        SetupViews();
        Activated+=delegate{Reload(ChosenId());};
        refreshTimes.Tick+=delegate{if (!past && !review.Visible) rows.Invalidate();};
        refreshTimes.Start();
        FormClosed+=delegate{debounce.Dispose();refreshTimes.Dispose();};
        ResumeLayout(true);
        Reload(null);
    }

    void DrawProject(object sender,DrawItemEventArgs e) {
        if (e.Index<0 || e.Index>=projects.Items.Count) return;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        var r=e.Bounds;
        bool drop=e.Index==hovering;
        using (var b=new SolidBrush(drop?Blue:selected ? Hex("30465E") : Rail)) e.Graphics.FillRectangle(b,r);
        if (selected || drop) using (var b=new SolidBrush(Orange)) e.Graphics.FillRectangle(b,0,r.Y+8,4,r.Height-16);
        long n=e.Index==0 ? groups.Sum(x=>x.count) : groups[e.Index-1].count;
        PaintText(e.Graphics,(string)projects.Items[e.Index],Font,new Rectangle(10,r.Y,r.Width-53,r.Height),Color.White);
        PaintText(e.Graphics,n.ToString(),Font,new Rectangle(r.Width-47,r.Y,41,r.Height),selected?Orange:Hex("C6D4E6"),true);
        if ((e.State&DrawItemState.Focus)!=0) e.DrawFocusRectangle();
    }
    internal static string State(Reminder r,long now) {
        if (r.status!="pending") return r.status=="used" ? "Used" : "Archived";
        if (r.until>now) {
            long mins=(r.until-now+TimeSpan.TicksPerMinute-1)/TimeSpan.TicksPerMinute;
            if (mins<60) return "In "+mins+"m";
            if (mins>=1440) return "In "+(mins/1440)+"d "+(mins%1440/60)+"h";
            return "In "+(mins/60)+"h "+(mins%60)+"m";
        }
        return r.until>0 ? "Due" : "Ready";
    }
    void DrawTopic(object sender,DrawItemEventArgs e) {
        if (e.Index<0 || e.Index>=rows.Items.Count) return;
        var group=rows.Items[e.Index] as ProjectCount;
        if (group!=null) {DrawGroup(e,group);return;}
        var item=(Reminder)rows.Items[e.Index];
        var r=e.Bounds;
        var g=e.Graphics;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        using (var b=new SolidBrush(selected?Selected:Color.White)) g.FillRectangle(b,r);
        if (selected) using (var b=new SolidBrush(Blue)) g.FillRectangle(b,0,r.Y,4,r.Height);
        string status=State(item,DateTime.UtcNow.Ticks);
        Color shade=status=="Ready"?Hex("137360"):status=="Due"?Hex("AD451E"):status.StartsWith("In ",StringComparison.Ordinal)?Hex("7048A3"):Muted;
        int inset=Grouped?61:31;
        using (var title=Face(10,true)) PaintText(g,item.text,title,new Rectangle(inset,r.Y+5,r.Width-260-inset,26),Ink);
        string label=item.project;
        if (item.until>0) label+="   /   "+new DateTime(item.until,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, h:mm tt");
        PaintText(g,label,Font,new Rectangle(inset,r.Y+29,r.Width-260-inset,25),Muted);
        using (var b=new SolidBrush(shade)) g.FillEllipse(b,r.Width-242,r.Y+26,8,8);
        PaintText(g,status,Font,new Rectangle(r.Width-227,r.Y,121,r.Height),shade);
        if (selected && Chosen!=null) {
            Rectangle action=ActionBounds(r);
            using (var bg=new SolidBrush(Hex("116B57"))) g.FillRectangle(bg,action);
            using (var font=Face(10,true)) TextRenderer.DrawText(g,past?"Restore":"✓  Done",font,action,Color.White,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        }
        g.DrawLine(Pens.Gainsboro,0,r.Bottom-1,r.Width,r.Bottom-1);
        if ((e.State&DrawItemState.Focus)!=0) e.DrawFocusRectangle();
    }
    Reminder Chosen {get {return rows.SelectedItem as Reminder;}}
    string ChosenId() {return Chosen==null ? null : Chosen.id;}
    internal void Reload(string select) {
        rows.CancelDrag();
        rows.CanSort=!past;
        loading=true;
        projects.BeginUpdate();
        rows.BeginUpdate();
        try {
            var data=Store.Run(box=>new {
                alertCount=(long)box.db.Rows("SELECT count(*) FROM review_alerts a WHERE NOT EXISTS (SELECT 1 FROM review_decisions d WHERE d.alert=a.id)")[0][0],
                groups=box.DashboardProjects(),
                topics=box.DashboardTopics(past,filter,query.Text,DateTime.UtcNow.Ticks)
            });
            ShowCount(data.alertCount);
            groups=data.groups;
            projects.Items.Clear();
            projects.Items.Add("All projects");
            foreach (var group in groups) projects.Items.Add(group.project);
            projects.SelectedIndex=filter==null ? 0 : 1+Array.FindIndex(groups,x=>x.project==filter);
            heading.Text=past ? "History   /   "+(filter??"All projects") : filter??"All projects";
            history.Text=past?"Back to queue":"View history";
            StyleViews();
            Populate(data.topics,select);
            int count=data.topics.Length;
            summary.Text=String.Format("{0} {1}     /     {2} pending overall     /     {3} uncategorized",count,past?"in history":"in view",groups.Sum(x=>x.count),groups.Single(g=>g.project==Inbox.Loose).count);
            empty.Visible=!review.Visible && rows.Items.Count==0;
            empty.Text=query.Text.Length>0?"No matching topics.":past?"No history in this view.":"Nothing pending here. Add a topic to get started.";
            info.Text=past?"Select a topic to restore it.":Grouped?"Use + to expand   /   Drag headings to reorder   /   Drop a topic on a project at left":
                "Drag rows to reorder or drop on a project to move   /   Ctrl+Home moves to top   /   Esc clears selection";
        } catch {
            rows.Items.Clear();
            empty.Visible=!review.Visible;
            summary.Text="";
            empty.Text="Could not load the local queue. Refresh to retry.";
            info.Text="No change confirmed.";
        } finally {
            projects.EndUpdate();
            rows.EndUpdate();
            loading=false;
            Inspect();
        }
    }

    void Inspect() {
        var r=Chosen;
        copy.Enabled=move.Enabled=archive.Enabled=r!=null;
        archive.Visible=!review.Visible && !past;
        finish.Enabled=true;
        rows.Invalidate();
        detail.Text=r==null?(rows.SelectedItem is ProjectCount?"Expand a project with + or Enter. Drag its heading to move the whole group.":"Select a topic to see its details. Done below closes the dashboard."):r.text+(String.IsNullOrEmpty(r.context)?"":Environment.NewLine+r.context);
    }
    internal static string Reference(Reminder r) {return "BBQ item "+r.id;}
    void CopyReference() {
        if (Chosen==null) return;
        try {Clipboard.SetText(Reference(Chosen));info.Text="Reference copied. Paste it into chat to discuss this topic.";}
        catch {info.Text="Could not copy. Try again.";}
    }
    internal void UpdateTopic(string action) {
        var r=Chosen;
        if (r==null) return;
        try {
            if (action!="restore" && action!="dismiss" && action!="accept") return;
            Store.Run(box=>box.Update(r.id,r.revision,action,null,null,null));
            Reload(null);
            info.Text=action=="restore"?"Restored.":"Moved to history. Choose View history to restore.";
        } catch (ReminderInputException e) {info.Text=e.Message;}
        catch {info.Text="Could not confirm the update. Refresh and check the queue.";}
    }
    void ChangeProject(bool add) {
        var r=Chosen;
        if (!add && r==null) return;
        using (var dialog=new Form {Text=add?"Add topic":"Move topic",Font=Font,ClientSize=new Size(490,280),
            StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}) {
            Caption(dialog,add?"New topic":"Move selected topic",18,14,450,31,12,Ink,true,Across);
            var draft=Put(dialog,new TextBox {Text=add?"":r.text,ReadOnly=!add,AccessibleName="Topic"},21,54,447,30,Across);
            Caption(dialog,"Project   /   Choose or type a new name",18,98,450,27,10,Muted,false,Across);
            var target=Put(dialog,new ComboBox {AccessibleName="Project"},21,131,447,32,Across);
            foreach (var p in groups) target.Items.Add(p.project);
            target.Text=add?filter??Inbox.Loose:r.project;
            var error=Caption(dialog,"",18,163,450,50,9,Ink,false,Across);
            dialog.AcceptButton=Act(dialog,add?"Save":"Move",360,222,108,RightFoot,delegate {
                try {
                    var saved=Store.Run(box=>add ? box.Save(draft.Text,null,target.Text) : box.Move(r.id,r.revision,target.Text,null));
                    filter=saved.project;
                    if (add) past=false;
                    query.Clear();
                    Reload(saved.id);
                    dialog.Close();
                } catch (ReminderInputException e) {error.Text=e.Message;}
                catch {error.Text="Could not confirm changes. Check the queue.";}
            },Blue,Color.White);
            dialog.CancelButton=Act(dialog,"Cancel",240,222,106,RightFoot,()=>dialog.Close(),Paper,Ink);
            dialog.ShowDialog(this);
        }
    }
}

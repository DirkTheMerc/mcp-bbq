using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal sealed partial class Dashboard {
    readonly Panel review=new Panel {BackColor=Paper,Visible=false};
    readonly SortList proposals=new SortList();
    readonly TextBox explanation=new TextBox();
    Button bell,addSuggestion,ignoreSuggestion;
    Label alertState,alertTitle;
    bool loadingAlerts;

    internal void ShowCount(long count) {
        bell.Text="Alerts  ("+count+")";
        bell.AccessibleName="Review suggestions, "+count+" waiting";
        bell.BackColor=count>0 ? Orange : Hex("283D54");
        bell.ForeColor=count>0 ? Ink : Color.White;
    }
    void SetupAlerts() {
        bell=Act(rail,"Alerts",16,555,204,Foot,ShowAlerts,Orange,Ink);
        bell.Paint+=delegate(object sender,PaintEventArgs e) {
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using (var pen=new Pen(bell.ForeColor,1.9f)) {
                int y=bell.Height/2;
                g.DrawArc(pen,17,y-8,14,14,180,180);
                g.DrawLines(pen,new[]{new Point(17,y-1),new Point(17,y+1),new Point(15,y+5),new Point(33,y+5),new Point(31,y+1),new Point(31,y-1)});
                g.DrawArc(pen,21,y+5,6,6,10,160);
                g.DrawLine(pen,24,y-10,24,y-8);
            }
        };
        Put(this,review,236,0,904,730,Across|AnchorStyles.Bottom);
        // Only one view participates in painting, keyboard focus or accessibility.
        review.VisibleChanged+=delegate {
            foreach (Control c in Controls)
                if (c!=rail && c!=review) c.Visible=!review.Visible;
            if (!review.Visible) {
                StyleViews();
                empty.Visible=rows.Items.Count==0;
                Inspect();
            }
        };
        review.BringToFront();
        Caption(review,"Review alerts",30,18,450,54,22,Ink,true,Across);
        Act(review,"Refresh",646,32,90,RightTop,ShowAlerts,Color.White,Ink);
        Act(review,"Back to queue",747,32,135,RightTop,delegate {
            review.Visible=false;
            Reload(null);
            rows.Focus();
        },Blue,Color.White);
        alertTitle=Caption(review,"",32,75,829,30,11,Muted,false,Across);
        Caption(review,"SUGGESTED WORK   /   PROJECT",35,124,641,30,9,Muted,true,Across);
        proposals.AccessibleName="Suggestions awaiting your decision";
        proposals.MoveRow=(from,to)=>MoveDisplayed(proposals,from,to);
        proposals.BorderStyle=BorderStyle.None;
        proposals.DrawMode=DrawMode.OwnerDrawFixed;
        proposals.ItemHeight=62;
        proposals.IntegralHeight=false;
        proposals.DrawItem+=delegate(object sender,DrawItemEventArgs e) {
            if (e.Index<0 || e.Index>=proposals.Items.Count) return;
            var a=(Suggestion)proposals.Items[e.Index];
            var r=e.Bounds;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using (var b=new SolidBrush(selected?Selected:Color.White)) e.Graphics.FillRectangle(b,r);
            if (selected) using (var b=new SolidBrush(Blue)) e.Graphics.FillRectangle(b,0,r.Top,4,r.Height);
            using (var title=Face(10,true)) PaintText(e.Graphics,a.topic,title,new Rectangle(31,r.Y+4,r.Width-46,27),Ink);
            PaintText(e.Graphics,a.project+(a.related==null?"":"    /    Related to "+a.related),Font,
                new Rectangle(31,r.Y+29,r.Width-46,26),Muted);
            e.Graphics.DrawLine(Pens.Gainsboro,0,r.Bottom-1,r.Width,r.Bottom-1);
            if ((e.State&DrawItemState.Focus)!=0) e.DrawFocusRectangle();
        };
        proposals.SelectedIndexChanged+=delegate {if (!loadingAlerts) DescribeAlert();};
        Put(review,proposals,34,161,842,248,Across|AnchorStyles.Bottom);
        Caption(review,"REVIEW DETAILS",32,425,500,28,9,Muted,true,Foot);
        explanation.ReadOnly=explanation.Multiline=true;
        explanation.BorderStyle=BorderStyle.None;
        explanation.BackColor=Paper;
        explanation.ForeColor=Ink;
        explanation.Font=Face(11);
        explanation.AccessibleName="Proposed topic, reason and source";
        explanation.ScrollBars=ScrollBars.Vertical;
        Put(review,explanation,35,459,844,136,Foot|AnchorStyles.Right);
        ignoreSuggestion=Act(review,"Ignore",615,620,106,RightFoot,()=>DecideSelected(false),Color.White,Ink);
        addSuggestion=Act(review,"Add to BBQ",735,620,140,RightFoot,()=>DecideSelected(true),Orange,Ink);
        Caption(review,"Adding a topic queues it for later.",32,622,389,36,10,Muted,false,Foot);
        alertState=Caption(review,"",32,668,845,43,10,Blue,false,Foot|AnchorStyles.Right);
        Activated+=delegate {if (review.Visible) ShowAlerts();};
    }
    internal void ShowAlerts() {
        proposals.CancelDrag();
        var old=proposals.SelectedItem as Suggestion;
        loadingAlerts=true;
        proposals.BeginUpdate();
        review.Visible=true;
        review.BringToFront();
        proposals.Items.Clear();
        try {
            var list=Store.Run(box=>box.Alerts());
            ShowCount(list.Length);
            alertTitle.Text=list.Length==0?"All caught up. No suggestions need review.":
                list.Length+" awaiting review     /     Drag rows to reorder     /     Ctrl+Home moves to top";
            proposals.Items.AddRange(list);
            int oldIndex=old==null?-1:Array.FindIndex(list,a=>a.id==old.id);
            if (oldIndex>=0) proposals.SelectedIndex=oldIndex;
            else if (old==null && list.Length>0) proposals.SelectedIndex=0;
            alertState.Text="Ignore keeps this suggestion out of future reviews. Neither choice starts work.";
        } catch {
            alertTitle.Text="Could not load alerts.";
            alertState.Text="Refresh to retry.";
        } finally {
            proposals.EndUpdate();
            loadingAlerts=false;
            DescribeAlert();
        }
    }
    void DescribeAlert() {
        var a=proposals.SelectedItem as Suggestion;
        ignoreSuggestion.Enabled=addSuggestion.Enabled=a!=null;
        explanation.Text=a==null?"":a.topic+"\r\n"+a.reason+"\r\nProject  /  "+a.project+
            (a.related==null?"":"    ·    Related to "+a.related)+"\r\nSource chat  /  "+a.source;
    }
    internal void DecideSelected(bool add) {
        var a=proposals.SelectedItem as Suggestion;
        if (a==null) return;
        try {
            Store.Run(box=>box.Decide(a.id,add));
            ShowAlerts();
            // After a click, require a fresh selection to protect against double clicks.
            proposals.ClearSelected();
            DescribeAlert();
            alertState.Text=add?"Added to BBQ. No project files changed.":"Ignored. Nothing added to the queue.";
        } catch (ReminderInputException ex) {alertState.Text=ex.Message;}
        catch {alertState.Text="Could not confirm the decision. Refresh before trying again.";}
    }
}

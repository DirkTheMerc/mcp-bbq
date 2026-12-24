using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public sealed partial class Inbox {
    // Display metadata only. Do not touch revisions, history, offers or due times.
    internal Reminder[] DashboardTopics(bool past,string filter,string query,long now) {
        string order=past?"":"d.pos IS NULL,d.pos,";
        return db.Rows("SELECT "+Columns+" FROM items LEFT JOIN dashboard_order d ON d.kind='queue' AND d.entry=items.id "+
            "WHERE "+(past?"status<>'pending'":"status='pending'")+
            (filter==null?"":" AND project_id IS ?")+" AND instr(lower(text||' '||coalesce(context,'')),lower(?))>0 "+
            "ORDER BY "+order+"CASE WHEN until>? THEN 1 ELSE 0 END,timed DESC,until,created DESC,id",
            filter==null?new object[]{query,now}:new object[]{ProjectId(filter,null,false),query,now})
            .Select(FromRow).ToArray();
    }

    internal bool Reorder(bool alerts,string filter,string query,string[] shown,int from,int to) {
        if (from<0 || to<0 || from>=shown.Length || to>=shown.Length || from==to) return false;
        long now=DateTime.UtcNow.Ticks;
        string kind=alerts?"alerts":"queue";
        var visible=alerts ? Alerts().Select(a=>a.id).ToArray()
            : DashboardTopics(false,filter,query,now).Select(t=>t.id).ToArray();
        if (!visible.SequenceEqual(shown))
            throw new ReminderInputException("The list changed. Refresh and move the topic again.");
        var all=alerts || (filter==null && query=="") ? visible :
            DashboardTopics(false,null,"",now).Select(t=>t.id).ToArray();
        // A filtered drag permutes only visible slots. Hidden rows keep their places.
        var slots=new HashSet<string>(visible);
        var ordered=visible.ToList();
        ordered.RemoveAt(from);
        ordered.Insert(to,shown[from]);
        db.Exec("DELETE FROM dashboard_order WHERE kind=?",kind);
        int next=0;
        for (int i=0;i<all.Length;i++) {
            string id=slots.Contains(all[i])?ordered[next++]:all[i];
            db.Exec("INSERT INTO dashboard_order(kind,entry,pos) VALUES(?,?,?)",kind,id,i);
        }
        return true;
    }
}

// Handle the local drag directly. No clipboard data, external drops or OLE payloads.
internal sealed class SortList : ListBox {
    internal Action<int,int> MoveRow;
    internal bool CanSort=true;
    readonly Timer scroll=new Timer {Interval=135};
    Point start;
    int source=-1, gap=-1;
    bool dragging;
    internal SortList() {
        scroll.Tick+=delegate {
            if (!dragging || !Capture) {CancelDrag();return;}
            Point p=PointToClient(MousePosition);
            int edge=Math.Min(24,ItemHeight/3);
            if (!ClientRectangle.Contains(p)) {Preview(p);return;}
            if (p.Y<edge && TopIndex>0) TopIndex--;
            else if (p.Y>=ClientSize.Height-edge && TopIndex<Items.Count-1) TopIndex++;
            Preview(p);
        };
        AccessibleDescription="Drag to reorder. Ctrl+Home moves to top, Ctrl+End to bottom, Ctrl+Up or Ctrl+Down moves one row.";
    }
    protected override void Dispose(bool disposing) {
        if (disposing) scroll.Dispose();
        base.Dispose(disposing);
    }
    internal void CancelDrag() {
        if (source<0) return;
        source=gap=-1;
        dragging=false;
        scroll.Stop();
        Capture=false;
        Cursor=Cursors.Default;
        Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) {
        if (!Capture) CancelDrag();
        base.OnMouseCaptureChanged(e);
    }
    protected override void OnDrawItem(DrawItemEventArgs e) {
        base.OnDrawItem(e);
        if (!CanSort || e.Index<0 || e.Index>=Items.Count) return;
        var r=e.Bounds;
        using (var brush=new SolidBrush(Color.FromArgb(114,133,155)))
            for (int col=0;col<2;col++) for (int row=-1;row<=1;row++)
                e.Graphics.FillEllipse(brush,12+col*5,r.Top+r.Height/2+row*6-2,3,3);
        if (gap==e.Index || gap==e.Index+1) {
            int y=gap==e.Index?r.Top:r.Bottom-3;
            using (var brush=new SolidBrush(Color.FromArgb(234,92,35))) e.Graphics.FillRectangle(brush,0,y,r.Width,3);
        }
    }
    void Preview(Point p) {
        int before=gap;
        gap=-1;
        if (ClientRectangle.Contains(p)) {
            int index=IndexFromPoint(p);
            if (index<0) gap=Items.Count;
            else {
                var r=GetItemRectangle(index);
                gap=p.Y<r.Top+r.Height/2?index:index+1;
            }
        }
        Cursor=gap<0?Cursors.No:Cursors.SizeNS;
        if (before!=gap) Invalidate();
    }
    // A native single-select ListBox otherwise captures the mouse for selection
    // tracking and may change the source item while crossing other rows.
    protected override void WndProc(ref Message m) {
        const int down=0x201,up=0x202,move=0x200,dbl=0x203;
        if (CanSort && Items.Count>1 && (m.Msg==down || m.Msg==dbl || source>=0 && (m.Msg==move || m.Msg==up))) {
            var p=new Point(unchecked((int)m.LParam.ToInt64()));
            if (m.Msg==down || m.Msg==dbl) {
                int i=IndexFromPoint(p);
                if (i>=0) {
                    Focus();
                    SelectedIndex=i;
                    source=i;
                    start=p;
                    Capture=true;
                    return;
                }
            } else if (m.Msg==move) {
                Size threshold=SystemInformation.DragSize;
                if (!dragging && (Math.Abs(p.X-start.X)>=threshold.Width || Math.Abs(p.Y-start.Y)>=threshold.Height)) {
                    dragging=true;
                    scroll.Start();
                }
                if (dragging) Preview(p);
                return;
            } else {
                if (dragging) Preview(p);
                int from=source,to=gap>source?gap-1:gap;
                CancelDrag();
                if (to>=0 && from!=to) MoveRow(from,to);
                return;
            }
        }
        base.WndProc(ref m);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if (source>=0 && keyData==Keys.Escape) {CancelDrag();return true;}
        if (CanSort && source<0 && SelectedIndex>=0 && (keyData&Keys.Modifiers)==Keys.Control) {
            int to;
            switch (keyData&Keys.KeyCode) {
                case Keys.Home: to=0;break;
                case Keys.End: to=Items.Count-1;break;
                case Keys.Up: to=SelectedIndex-1;break;
                case Keys.Down: to=SelectedIndex+1;break;
                default: return base.ProcessCmdKey(ref msg,keyData);
            }
            if (to>=0 && to<Items.Count && to!=SelectedIndex) MoveRow(SelectedIndex,to);
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
}

internal sealed partial class Dashboard {
    void MoveDisplayed(SortList list,int from,int to) {
        bool alerts=list==proposals;
        if (alerts!=review.Visible || (!alerts && past)) return;
        string[] ids=alerts ? list.Items.Cast<Suggestion>().Select(x=>x.id).ToArray()
            : list.Items.Cast<Reminder>().Select(x=>x.id).ToArray();
        var notice=alerts?alertState:info;
        try {
            if (!Store.Run(b=>b.Reorder(alerts,filter,query.Text,ids,from,to))) return;
            if (alerts) ShowAlerts(); else Reload(ids[from]);
            if (to==0 && list.Items.Count>0) list.TopIndex=0;
            list.Focus();
            notice.Text="Order saved. Moved to position "+(to+1)+" in this view.";
        } catch (ReminderInputException ex) {notice.Text=ex.Message;}
        catch {notice.Text="Could not confirm the new order. Refresh to check.";}
    }
}

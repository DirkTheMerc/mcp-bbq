using System;
using System.Drawing;
using System.Security.Principal;
using System.Windows.Forms;

// Explicitly started Windows tray process. No startup registration, service or
// model access. A conversation's mute flag affects only in-chat offers.
static class Alarm {
    // Called inside Store.Run. One notification request per batch. The OS may
    // suppress it, so "alarm" never means read, offered in chat or dismissed.
    internal static int Poll(Inbox box, long now, Action notify) {
        if (box.PauseEnd() > now) return 0;
        var due = box.db.Rows(
            "SELECT i.id,i.revision FROM items i WHERE i.timed=1 AND i.status='pending' " +
            "AND i.until>0 AND i.until<=? AND NOT EXISTS (" +
            "SELECT 1 FROM activity a WHERE a.item=i.id AND a.kind='alarm' AND a.revision=i.revision) " +
            "ORDER BY i.until LIMIT 100", now);
        if (due.Count == 0) return 0;
        notify();
        foreach (var item in due)
            box.db.Exec("INSERT INTO activity(item,kind,at,revision) VALUES(?,'alarm',?,?)",
                item[0],now,item[1]);
        return due.Count;
    }

    public static int Run() {
        bool owner;
        using (var identity = WindowsIdentity.GetCurrent())
        using (var guard = new System.Threading.Mutex(true,
                @"Local\BBQ.Alarm." + identity.User.Value, out owner)) {
            if (!owner) return 0;
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                RunTray();
                return 0;
            } finally { guard.ReleaseMutex(); }
        }
    }

    static void RunTray() {
        const string title = "BBQ alarms";
        using (var menu = new ContextMenuStrip())
        using (var tray = new NotifyIcon { Text = title, Icon = SystemIcons.Information, ContextMenuStrip = menu })
        using (var timer = new Timer { Interval = 250 }) {
            InboxWindow inbox = null;
            Action open = delegate {
                if (inbox == null || inbox.IsDisposed) inbox = new InboxWindow();
                if (inbox.WindowState == FormWindowState.Minimized) inbox.WindowState = FormWindowState.Normal;
                inbox.Show();
                inbox.Activate();
            };
            menu.Items.Add("&Open BBQ inbox",null,delegate { open(); });
            menu.Items.Add("E&xit BBQ alarms",null,delegate { Application.ExitThread(); });
            tray.BalloonTipClicked += delegate { open(); };
            tray.MouseClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) open();
            };
            timer.Tick += delegate {
                timer.Interval = 30000;
                try {
                    Store.Run(box => Poll(box, DateTime.UtcNow.Ticks, delegate {
                        tray.ShowBalloonTip(10000, title, "A reminder is due. Open your BBQ inbox to review.",
                            ToolTipIcon.Info);
                    }));
                    tray.Text = title;
                } catch (Exception) {
                    tray.Text = "BBQ alarms unavailable. Retrying in 30 seconds.";
                }
            };
            tray.Visible = true;
            timer.Start();
            try { Application.Run(); }
            finally {
                timer.Stop();
                tray.Visible = false;
                if (inbox != null) inbox.Dispose();
            }
        }
    }
}

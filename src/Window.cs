using System;
using System.Drawing;
using System.Windows.Forms;

public sealed class InboxWindow : Form {
    internal readonly TextBox Current = new TextBox(), Entry = new TextBox();
    internal readonly Button Next = new Button(), Done = new Button(), Save = new Button();
    internal readonly Label Status = new Label();
    readonly Label position = new Label();
    readonly Color ink = SystemColors.WindowText;
    readonly Color accent = SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(12, 94, 89);
    readonly Color muted = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(75, 90, 103);
    string currentId;
    long currentRevision;
    int index;

    public InboxWindow() {
        SuspendLayout();
        Text = "BBQ (Backburner Queue)";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 11);
        ClientSize = new Size(640, 496);
        MinimumSize = new Size(520, 450);
        BackColor = SystemColors.Window;
        ForeColor = ink;
        var across = AnchorStyles.Left | AnchorStyles.Right;
        var bottom = AnchorStyles.Bottom;
        var left = AnchorStyles.Left | bottom;
        var right = AnchorStyles.Right | bottom;

        var title = new Label { Text = "BBQ (Backburner Queue)", Font = new Font(Font.FontFamily, 20, FontStyle.Bold) };
        Place(title, 26, 18, 592, 46, across | AnchorStyles.Top);
        position.ForeColor = muted;
        Place(position, 30, 69, 580, 28, across | AnchorStyles.Top);
        Current.AccessibleName = "Current reminder";
        Current.ReadOnly = Current.Multiline = Current.WordWrap = true;
        Current.BackColor = BackColor;
        Current.BorderStyle = BorderStyle.None;
        Current.Font = new Font(Font.FontFamily, 15);
        Current.ScrollBars = ScrollBars.Vertical;
        Place(Current, 32, 104, 576, 164, across | AnchorStyles.Top | bottom);

        ActionButton(Next, "&Next", 30, 278, left, false);
        ActionButton(Done, "&Done", 506, 278, right, true);
        Done.AccessibleDescription = "Archive the displayed reminder in BBQ history";
        Place(new Panel { BackColor = SystemColors.ControlDark }, 30, 338, 580, 1, bottom | across);
        Place(new Label { Text = "N&ew reminder", ForeColor = muted }, 30, 356, 440, 26, bottom | across);
        // Let the complete input reach validation, including a pasted 501st
        // unit or line break. Keep bad input editable, even after activation.
        Entry.MaxLength = 0;
        Entry.Multiline = true;
        Entry.WordWrap = false;
        Entry.AcceptsReturn = false;
        Entry.AccessibleName = "New reminder";
        Place(Entry, 32, 392, 459, 30, bottom | across);
        ActionButton(Save, "&Save", 506, 385, right, true);
        Save.Enabled = false;
        Status.ForeColor = muted;
        Place(Status, 30, 441, 578, 50, bottom | across);

        Entry.TextChanged += delegate { ValidateDraft(); };
        AcceptButton = Save;
        Next.AccessibleName = "Next reminder";
        Done.AccessibleName = "Done with this reminder";
        Current.AccessibleDescription = "Full saved text. Read only. Scroll down for longer reminders.";
        Next.Click += delegate { UpdateInbox(Next); };
        Done.Click += delegate { UpdateInbox(Done); };
        Save.Click += delegate { UpdateInbox(Save); };
        Activated += delegate { UpdateInbox(null); };
        ResumeLayout(true);
        UpdateInbox(null);
        ActiveControl = Entry;
    }

    void ValidateDraft() {
        string error = Inbox.InputError(Entry.Text);
        Save.Enabled = error == null;
        if (Entry.Text.Length == 0) {
            Status.Text = "Enter one line, up to 500 UTF-16 units.";
        } else {
            Status.Text = error ?? String.Format("{0} of {1} UTF-16 units", Entry.Text.Trim().Length, Inbox.MaxUnits);
        }
        Status.ForeColor = error == null ? muted : ink;
        Entry.AccessibleDescription = Status.Text;
    }

    void Place(Control c, int x, int y, int width, int height, AnchorStyles anchors) {
        c.SetBounds(x, y, width, height);
        c.Anchor = anchors;
        c.TabIndex = Controls.Count;
        Controls.Add(c);
    }

    void ActionButton(Button b, string caption, int x, int y, AnchorStyles anchors, bool solid) {
        b.Text = caption;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = accent;
        b.BackColor = solid ? accent : BackColor;
        b.ForeColor = solid ? SystemColors.HighlightText : (SystemInformation.HighContrast ? ink : accent);
        Place(b, x, y, 104, 42, anchors);
    }

    // Resolve the displayed ID under the store lock. Another window can
    // remove that item, and Done must never remove its replacement by index.
    void UpdateInbox(Button action) {
        string selected = currentId;
        string notice = "Done (Alt+D) archives this topic. Next (Alt+N) browses.";
        string warning = null;
        try {
            var items = Store.Run(box => {
                if (action == Save) {
                    int count = box.items.Count;
                    try {
                        selected = box.Save(Entry.Text, null).id;
                        notice = box.items.Count == count ? "Already in your BBQ inbox." : "Saved in your BBQ inbox.";
                    } catch (ReminderInputException ex) { warning = ex.Message; }
                } else if (action == Done && selected != null) {
                    notice = box.Dismiss(selected, Current.Text, currentRevision) ? "Archived in BBQ history." : "This item changed or was removed. Check again.";
                }
                return box.items;
            });
            int found = items.FindIndex(item => item.id == selected);
            index = found >= 0 ? found : index < items.Count ? index : 0;
            if (action == Next && found >= 0) index = (index + 1) % items.Count;
            bool empty = items.Count == 0;
            currentId = empty ? null : items[index].id;
            currentRevision = empty ? 0 : items[index].revision;
            position.Text = empty ? "Inbox empty" : String.Format("Reminder {0} of {1}   ·   Saved text only. Never authorizes actions.", index + 1, items.Count);
            Current.Text = empty ? "No pending reminders." : items[index].text;
            Current.ForeColor = empty ? muted : ink;
            Done.Enabled = !empty;
            Next.Enabled = items.Count > 1;
            if (action == Save && warning == null) Entry.Clear();
            if (action == null && empty) notice = "Add a reminder below for your next conversation.";
            Status.Text = warning ?? notice;
            Status.ForeColor = warning == null ? muted : ink;
            if (Entry.Text.Length > 0 && Inbox.InputError(Entry.Text) != null) ValidateDraft();
        } catch (Exception) {
            Done.Enabled = Next.Enabled = false;
            position.Text = "Inbox unavailable";
            Current.Text = "Could not open the BBQ inbox.";
            Status.ForeColor = ink;
            Status.Text = "Could not confirm changes. Reopen this window to retry.";
        }
    }
}


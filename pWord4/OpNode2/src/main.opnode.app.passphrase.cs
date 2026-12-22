using OpNode2Lib;

namespace OpNode2;

// consumer: pword.protection.portable
internal sealed class PassphraseDialog : Form
{
    internal readonly TextBox Secret = new() { UseSystemPasswordChar = true, Dock = DockStyle.Fill };
    internal readonly TextBox Repeat = new() { UseSystemPasswordChar = true, Dock = DockStyle.Fill };
    internal readonly Button Copy = new() { Text = "Copy passphrase", AutoSize = true, Enabled = false };
    readonly Button ok = new() { Enabled = false, AutoSize = true, DialogResult = DialogResult.OK };
    protected override bool ShowWithoutActivation => StartPosition == FormStartPosition.Manual;
    internal bool Ready => ok.Enabled;

    internal PassphraseDialog(bool creating, Action<string>? copy = null)
    {
        Font = Style.Body;
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        Secret.AccessibleName = "Document passphrase";
        Repeat.AccessibleName = "Confirm document passphrase";
        Style.Button(Copy);
        Text = creating ? "Protect this document" : "Unlock this document";
        ClientSize = new Size(476, creating ? 413 : 142);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = ShowInTaskbar = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(14) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        void Row(Control c, int height)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
            layout.Controls.Add(c,0,layout.RowCount++);
        }
        Label LabelFor(string s) => new() { Text = s, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        Row(LabelFor(creating ? "New passphrase   •   15+ characters, ideally random words" : "Passphrase"),27);
        Row(Secret,32);
        if (creating)
        {
            Row(LabelFor("Confirm passphrase"),24);
            Row(Repeat,32);
            var save = LabelFor("Save your passphrase in a password manager or secure offline copy. There is no separate recovery key or reset.");
            save.Font = new Font(Font,FontStyle.Bold);
            save.BackColor = Style.Tint;
            save.ForeColor = Style.Ink;
            save.Padding = new Padding(7);
            Row(save,83);
            Row(LabelFor("Unprotected notes and email can expose it to anyone with access. Clipboard history, sync or other apps may retain a copy."),65);
            var result = LabelFor("");
            Copy.Click += (_,_) => {
                if (!Ready) return;
                try
                {
                    if (copy != null) copy(Secret.Text); else Clipboard.SetText(Secret.Text);
                    result.Text = "Copied. Save securely and clear clipboard history.";
                }
                catch (System.Runtime.InteropServices.ExternalException) { result.Text = "Clipboard unavailable. Try again."; }
            };
            Row(Copy,36);
            Row(result,30);
            Repeat.TextChanged += (_,_) => { result.Text = ""; UpdateState(); };
        }
        void UpdateState()
        {
            ok.Enabled = !creating ? Secret.TextLength > 0 :
                Secret.Text.Trim().Length >= ProtectedBook.MinimumLength && Secret.Text == Repeat.Text;
            Copy.Enabled = creating && ok.Enabled;
        }
        Secret.TextChanged += (_,_) => UpdateState();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        ok.Text = creating ? "Save protected" : "Unlock";
        Style.Button(ok,true);
        Style.Button(cancel);
        buttons.Controls.AddRange([cancel,ok]);
        Row(buttons,40);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }
}

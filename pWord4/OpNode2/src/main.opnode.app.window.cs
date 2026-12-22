using OpNode2Lib;

namespace OpNode2;

internal sealed partial class MainForm : Form
{
    internal Workbook Book { get; private set; } = new();
    internal Node Selected => tree.SelectedNode?.Tag as Node ?? Book.Current.Root;
    internal sealed class NodeTree : TreeView
    {
        // Exercise the same managed event as a secondary mouse click without moving the desktop pointer.
        internal void SelectForMenu(TreeNode row) =>
            OnNodeMouseClick(new TreeNodeMouseClickEventArgs(row, MouseButtons.Right, 1, row.Bounds.X, row.Bounds.Y));
    }
    internal readonly NodeTree tree = new()
    {
        Dock = DockStyle.Fill,
        HideSelection = false,
        ShowNodeToolTips = true,
        AllowDrop = true,
        DrawMode = TreeViewDrawMode.OwnerDrawText,
        FullRowSelect = false,
        ItemHeight = 26,
        BorderStyle = BorderStyle.None,
        Indent = 22,
        ShowLines = false
    };
    readonly ImageList icons = new() { ColorDepth = ColorDepth.Depth32Bit };
    readonly TextBox title = new() { ReadOnly = true, TextAlign = HorizontalAlignment.Center, BackColor = SystemColors.Window };
    readonly TextBox key = new() { Name = "key" }, value = new() { Name = "value" };
    readonly CheckBox clear = new() { Text = "Clear both fields", ThreeState = true, Checked = true, AutoSize = true };
    internal readonly CheckBox password = new() { Text = "Password", AutoSize = true };
    readonly CheckBox missing = new() { Text = "Null", AutoSize = true };
    readonly Button apply = new() { Text = "Add", Name = "apply" };
    readonly Label status = new() { Dock = DockStyle.Bottom, Text = "Ready", Height = 32, Padding = new Padding(11, 0, 6, 0), AutoEllipsis = true, AccessibleName = "Node status", BackColor = Style.Tint, TextAlign = ContentAlignment.MiddleLeft };
    readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    readonly TextBox details = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        BackColor = SystemColors.Info,
        ScrollBars = ScrollBars.Vertical
    };
    readonly ListView attributes = Table("Attribute", "Value");
    readonly ListView namespaces = Table("Prefix / Suffix", "URI");
    readonly TextBox command = new() { Dock = DockStyle.Top, PlaceholderText = "help, find text, sum, undo" };
    readonly TextBox history = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    readonly ToolTip tips = new();
    readonly Stack<Workbook> undo = new();
    readonly Dictionary<Node, TreeNode> views = new();
    Node? clipboard;
    bool dirty, sorting, rebuilding;
    string? path, source;
    enum Mode { Add, Edit, Insert }
    Mode mode;
    Node? target;

    protected override bool ShowWithoutActivation => !ShowInTaskbar;
    internal MainForm()
    {
        Font = Style.Body;
        BackColor = Style.Paper;
        ForeColor = Style.Ink;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        key.AccessibleName = "Node name";
        value.AccessibleName = "Node value";
        title.AccessibleName = "Master name";
        tree.AccessibleName = "Nodes";
        details.AccessibleName = "Selected value";
        command.AccessibleName = "Local command";
        missing.AccessibleDescription = "Save a missing value instead of an empty string";
        tips.SetToolTip(missing, missing.AccessibleDescription);
        tips.SetToolTip(title, "Double-click to rename. Right-click to manage masters.");
        tips.SetToolTip(details, "Double-click to edit a value or extract an attachment.");
        tips.SetToolTip(tree, "Right-click to add, edit or calculate");
        title.Font = Style.Strong;
        title.ForeColor = Style.Accent;
        title.BorderStyle = BorderStyle.None;
        key.BorderStyle = value.BorderStyle = BorderStyle.FixedSingle;
        details.BorderStyle = BorderStyle.None;
        details.BackColor = Style.Paper;
        details.ForeColor = Style.Ink;
        details.Font = new Font("Segoe UI", 11f);
        tree.ForeColor = Style.Ink;
        tabs.Padding = new Point(12, 6);
        StartPosition = FormStartPosition.Manual;
        var area = Screen.PrimaryScreen!.WorkingArea;
        Size = new Size(410, Math.Min(820, area.Height));
        MinimumSize = new Size(387, 550);
        Location = new Point(area.Right - Width - 8, area.Top + Math.Max(0, (area.Height - Height) / 2));
        Icon = Icon.ExtractAssociatedIcon(typeof(MainForm).Assembly.Location) ?? SystemIcons.Application;
        var menu = Menus();
        Style.Strip(menu);
        MainMenuStrip = menu;
        status.Font = Style.Body;
        var split = new SplitContainer
        {
            Orientation = Orientation.Horizontal,
            Dock = DockStyle.Fill,
            Height = 570,
            SplitterDistance = 395,
            Panel1MinSize = 85,
            Panel2MinSize = 68
        };
        split.BackColor = Style.Tint;
        split.SplitterWidth = 6;
        split.Panel1.BackColor = Style.Paper;
        split.Panel1.Padding = new Padding(9, 9, 9, 5);
        split.Panel2.Padding = new Padding(8, 5, 8, 4);
        split.Panel1.Controls.Add(tree);
        split.Panel2.Controls.Add(tabs);
        AddTab("Value", details);
        AddTab("Namespaces", namespaces);
        AddTab("Attributes", attributes);
        AddTab("Cmd", history);
        tabs.TabPages[3].Controls.Add(command);
        command.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Guard(RunCommand); }
        };
        details.DoubleClick += (_, _) => EditLongValue();
        attributes.DoubleClick += (_, _) => Guard(EditAttribute);
        namespaces.DoubleClick += (_, _) => Guard(() => Mapping(namespaces.SelectedIndices.Contains(1)));
        Controls.AddRange([split, Editor(), Toolbar(), menu, status]);
        ConfigureTree();
        key.TextChanged += (_, _) =>
        {
            password.Enabled = !Secret(key.Text);
            if (!password.Enabled) password.Checked = true;
        };
        password.CheckedChanged += (_, _) => value.UseSystemPasswordChar = password.Checked;
        tips.SetToolTip(password, "Mask this value and require a protected file. The name password is always protected.");
        RefreshTree(Book.Current.Root);
        FormClosing += (_, e) => e.Cancel = !CanLeave();
        Disposed += (_, _) =>
        {
            if (session != null) Array.Clear(session);
            session = null;
            tips.Dispose();
            icons.Dispose();
        };
    }

    static ListView Table(string first, string second)
    {
        var list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
        list.Columns.Add(first, 105);
        list.Columns.Add(second, 190);
        return list;
    }

    void AddTab(string name, Control content)
    {
        var page = new TabPage(name) { Padding = new Padding(9), BackColor = Style.Paper };
        page.Controls.Add(content);
        tabs.TabPages.Add(page);
    }

    static Button ButtonFor(string text, Action action)
    {
        var button = new Button { Text = text, Dock = DockStyle.Fill };
        button.Click += (_, _) => action();
        return button;
    }

    Control Editor()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 168,
            ColumnCount = 4,
            RowCount = 4,
            Padding = new Padding(9, 5, 9, 7),
            BackColor = Style.Tint
        };
        panel.ColumnStyles.Add(new(SizeType.Absolute, 58));
        panel.ColumnStyles.Add(new(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new(SizeType.Absolute, 60));
        panel.ColumnStyles.Add(new(SizeType.Absolute, 78));
        for (int i = 0; i < 4; i++) panel.RowStyles.Add(new(SizeType.Percent, 25));
        void Place(Control c, int col, int row, int width = 1)
        {
            c.Dock = DockStyle.Fill;
            c.Margin = c is TextBox ? new Padding(4, c == title ? 10 : 7, 4, 4) : new Padding(4);
            if (c is Button button) Style.Button(button, c == apply);
            panel.Controls.Add(c, col, row);
            panel.SetColumnSpan(c, width);
        }
        var prev = ButtonFor("◀", () => MoveMaster(-1));
        prev.AccessibleName = "Previous master";
        Place(prev, 0, 0);
        Place(title, 1, 0, 2);
        var next = ButtonFor("▶", () => MoveMaster(1));
        next.AccessibleName = "Next master";
        Place(next, 3, 0);
        title.DoubleClick += (_, _) => MasterAction("Rename");
        Place(new Label { Text = "Name:", TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        Place(key, 1, 1, 2);
        Place(ButtonFor("Cancel", ResetEditor), 3, 1);
        Place(new Label { Text = "Value:", TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        Place(value, 1, 2);
        Place(missing, 2, 2);
        var attach = ButtonFor("Attach", () => Guard(Attach));
        tips.SetToolTip(attach, "Attach a file to the selected node");
        Place(attach, 3, 2);
        var options = new FlowLayoutPanel { WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
        options.Controls.AddRange([clear, password]);
        Place(options, 0, 3, 3);
        Place(apply, 3, 3);
        clear.CheckStateChanged += (_, _) => clear.Text = clear.CheckState switch
        {
            CheckState.Checked => "Clear both fields",
            CheckState.Indeterminate => "Clear value only",
            _ => "Keep both fields"
        };
        missing.CheckedChanged += (_, _) => value.Enabled = !missing.Checked;
        apply.Click += (_, _) => Guard(Apply);
        foreach (var field in new[] { key, value })
            field.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Guard(Apply); }
                if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; ResetEditor(); }
            };
        return panel;
    }

    void ConfigureTree()
    {
        foreach (var name in new[] { "Master", "Empty", "ExpandedLink", "Sum", "Multiplication", "Subtraction", "Division", "Sin", "Cos", "Tan" })
            icons.Images.Add(name, ImageFor(name));
        tree.ImageList = icons;
        tree.DrawNode += (_, e) =>
        {
            if (e.Node == null) return;
            if (tree.SelectedNode != e.Node) { e.DrawDefault = true; return; }
            using var selection = new SolidBrush(Style.Accent);
            e.Graphics.FillRectangle(selection, Rectangle.Inflate(e.Bounds, 3, -1));
            TextRenderer.DrawText(e.Graphics, e.Node.Text, tree.Font, e.Bounds, Style.HighlightText,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        tree.AfterSelect += (_, _) => { if (!rebuilding) ShowSelection(); };
        tree.NodeMouseClick += (_, e) => tree.SelectedNode = e.Node;
        tree.NodeMouseDoubleClick += (_, _) => Guard(OpenLink);
        tree.ItemDrag += (_, e) =>
        {
            if (e.Item is TreeNode row) tree.DoDragDrop(row, DragDropEffects.Copy);
        };
        tree.DragOver += (_, e) =>
        {
            if (e.Data?.GetDataPresent(typeof(TreeNode)) == true) e.Effect = DragDropEffects.Copy;
        };
        tree.DragDrop += (_, e) =>
        {
            var row = tree.GetNodeAt(tree.PointToClient(new Point(e.X, e.Y)));
            if (row?.Tag is Node to && e.Data?.GetData(typeof(TreeNode)) is TreeNode { Tag: Node from })
                Guard(() => Paste(to, from, false));
        };
    }

    static Bitmap ImageFor(string name)
    {
        if (name is "Empty" or "ExpandedLink")
        {
            var bitmap = new Bitmap(16, 16);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Style.Accent, 1.4f);
            if (name == "Empty")
            {
                g.DrawRectangle(pen, 3, 2, 9, 12);
                g.DrawLine(pen, 5, 6, 10, 6);
                g.DrawLine(pen, 5, 9, 9, 9);
            }
            else g.DrawPolygon(pen, [new Point(1,3),new Point(6,3),new Point(8,5),new Point(14,5),
                new Point(14,13),new Point(1,13)]);
            return bitmap;
        }
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("OpNode2.icons." + name + ".ico");
        using var icon = new Icon(stream!, 16, 16);
        return icon.ToBitmap();
    }

    void RefreshTree(Node focus)
    {
        var expanded = views.Where(p => p.Value.IsExpanded).Select(p => p.Key).ToHashSet();
        rebuilding = true;
        tree.BeginUpdate();
        try
        {
            views.Clear();
            tree.Nodes.Clear();
            TreeNode Row(Node n)
            {
                string image = n.Operation switch
                {
                    Operation.None => n.Parent == null ? "Master" : n.Nodes.Count == 0 ? "Empty" : "ExpandedLink",
                    Operation.Divide => "Division",
                    Operation.Subtract => "Subtraction",
                    Operation.Multiply => "Multiplication",
                    Operation.Average or Operation.Min or Operation.Max => "Sum",
                    _ => n.Operation.ToString()
                };
                var row = new TreeNode(n.Text)
                {
                    Tag = n,
                    ImageKey = image,
                    SelectedImageKey = image,
                    ToolTipText = n.ErrorString ?? (n.Operation == Operation.None ? n.ToolTipText : n.Operation.ToString())
                };
                views.Add(n, row);
                IEnumerable<Node> children = n.Children;
                if (sorting) children = children.OrderBy(child => child.Text);
                foreach (var child in children) row.Nodes.Add(Row(child));
                return row;
            }
            tree.Nodes.Add(Row(Book.Current.Root));
            foreach (var n in expanded) if (views.TryGetValue(n, out var row)) row.Expand();
            tree.Nodes[0].Expand();
            tree.SelectedNode = views.GetValueOrDefault(focus, tree.Nodes[0]);
            tree.SelectedNode.EnsureVisible();
            title.Text = Book.Current.Title;
            Caption();
        }
        finally { tree.EndUpdate(); rebuilding = false; }
        ShowSelection();
    }

    void ShowSelection()
    {
        var node = Selected;
        details.Text = node.Tag is byte[] bytes ? $"{node.AttachmentName ?? "Attachment"} ({bytes.Length:N0} bytes)"
            : node.Sensitive ? "••••••••" : node.Value ?? "";
        attributes.Items.Clear();
        foreach (var pair in node.Attributes) attributes.Items.Add(new ListViewItem([pair.Key, pair.Value ?? ""]));
        namespaces.Items.Clear();
        namespaces.Items.Add(new ListViewItem([node.Namespace?.Prefix ?? "", node.Namespace?.URI_PREFIX ?? ""]));
        namespaces.Items.Add(new ListViewItem([node.Namespace?.Suffix ?? "", node.Namespace?.URI_SUFFIX ?? ""]));
        if (target != null && target != node) ResetEditor();
        string count = node.Nodes.Count == 1 ? "1 child" : $"{node.Nodes.Count} children";
        string kind = node.Sensitive ? "Password" : node.Operation != Operation.None ? node.Operation.ToString()
            : node.Tag == null ? "Null" : node.Tag is byte[]? "Attachment" : node.Name;
        status.Text = node.ErrorString ?? $"{kind}   •   {count}   •   Master {Book.Index + 1} of {Book.Masters.Count}";
    }

    static bool Secret(string name) => name.Equals("password", StringComparison.OrdinalIgnoreCase);
    void Caption()
    {
        string state = RecoveryError != null ? " • Autosave stopped" : recovery != null ? " • Autosave" : "";
        Text = $"OpNode 2{(dirty ? " *" : "")}{state}  {Path.GetFileName(path ?? source)}".TrimEnd();
    }

    private void InitializeComponent()
    {

    }

    void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "OpNode 2", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}


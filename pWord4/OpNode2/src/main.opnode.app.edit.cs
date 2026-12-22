using OpNode2Lib;

namespace OpNode2;

internal sealed partial class MainForm
{
    void ResetEditor()
    {
        mode = Mode.Add;
        missing.Enabled = value.Enabled = true;
        target = null;
        apply.Text = "Add";
        value.Clear();
        key.Clear();
        missing.Checked = password.Checked = false;
        value.UseSystemPasswordChar = false;
    }

    void Begin(Mode next)
    {
        ResetEditor();
        mode = next;
        target = Selected;
        apply.Text = next == Mode.Edit ? "Apply" : next.ToString();
        if (next == Mode.Edit)
        {
            key.Text = Selected.Name;
            password.Checked = Selected.Sensitive;
            value.Text = Selected.Value ?? "";
            missing.Checked = Selected.Tag == null;
            if (Selected.Tag is byte[]) missing.Enabled = value.Enabled = false;
        }
        key.Focus();
        key.SelectAll();
        status.Text = $"{next}  {target.Text}";
    }

    void Apply()
    {
        var focus = target ?? Selected;
        var name = key.Text;
        var text = missing.Checked ? null : value.Text;
        bool marked = password.Checked;
        var state = clear.CheckState;
        if (!Node.IsValidXmlName(name) && (mode != Mode.Edit || name != focus.Name))
            throw new InvalidOperationException("Enter a valid pWord name. Avoid spaces, leading digits and special characters. Prefixes can be ns or prefix.");
        if (mode == Mode.Edit)
        {
            Change(() => {
                if (focus.Name != name)
                {
                    focus.Name = focus.Text = name;
                }
                focus.IsPassword = marked;
                if (focus.Tag is not byte[]) focus.Value = text;
                return focus;
            });
        }
        else
        {
            var added = new Node(name,text) { IsPassword = marked, Namespace = mode == Mode.Add ? focus.Namespace : (focus.Parent as Node)?.Namespace };
            if (mode == Mode.Insert) Insert(focus,added);
            else Change(() => { focus.Nodes.Add(added); return focus; });
            views[focus].Expand();
        }
        ResetEditor();
        if (state != CheckState.Checked) key.Text = name;
        if (state != CheckState.Checked && marked) password.Checked = true;
        if (state == CheckState.Unchecked && !marked && !Secret(name)) { value.Text = text; missing.Checked = text == null; }
        key.Focus();
    }

    void Change(Func<Node> action)
    {
        var before = Book.Copy();
        try
        {
            var focus = action();
            // consumer: pword.evaluation.children
            focus.RecalculatePath();
            dirty = true;
            RefreshTree(focus);
            if (undo.Count >= 20)
            {
                var keep = undo.Take(19).Reverse().ToArray();
                undo.Clear();
                foreach (var snapshot in keep) undo.Push(snapshot);
            }
            undo.Push(before);
        }
        catch { Book = before; RefreshTree(Book.Current.Root); throw; }
        AutosaveRecovery();
    }

    internal void Undo()
    {
        if (!undo.TryPop(out var previous)) return;
        Book = previous;
        dirty = true;
        ResetEditor();
        RefreshTree(Book.Current.Root);
        AutosaveRecovery();
    }

    void MoveMaster(int distance)
    {
        Book.Move(distance);
        ResetEditor();
        RefreshTree(Book.Current.Root);
    }

    void MasterAction(string operation)
    {
        if (operation == "Delete")
        {
            if (Confirm("Delete this entire master?")) Change(() => { Book.Delete(); return Book.Current.Root; });
            return;
        }
        if (Prompt(operation + " Master", operation == "Rename" ? Book.Current.Title : "") is not string name) return;
        Change(() => {
            if (operation == "Rename") Book.Rename(name); else Book.Add(name);
            return Book.Current.Root;
        });
    }

    void Insert(Node before, Node added)
    {
        if (before.Parent is not Node parent) throw new InvalidOperationException("Choose a child to insert before.");
        Change(() => { parent.Nodes.Insert(before.Index,added); return added; });
    }

    void Paste(Node to, Node? from, bool sibling)
    {
        if (from == null) throw new InvalidOperationException("First use Get Node or Cut Node.");
        var clone = (Node)from.Clone();
        if (sibling) Insert(to,clone);
        else Change(() => { to.Nodes.Add(clone); return clone; });
    }

    void Delete(bool cut)
    {
        var node = Selected;
        if (node.Parent is not Node parent) throw new InvalidOperationException("Use the master menu for roots.");
        if (cut) clipboard = (Node)node.Clone();
        else if (!Confirm("Delete this node and its children?")) return;
        Change(() => { node.Remove(); return parent; });
    }

    void SetOperation(Operation op)
    {
        var node = Selected;
        if (node.Tag is byte[]) throw new InvalidOperationException("Remove the attachment first.");
        Change(() => { node.Operation = op; return node; });
    }

    void EditLongValue()
    {
        var node = Selected;
        if (node.Tag is byte[]) { Guard(Extract); return; }
        if (node.Sensitive) { Begin(Mode.Edit); return; }
        if (Prompt("Edit Value",node.Value ?? "", true) is string text)
            Change(() => { node.Value = text; return node; });
    }

    void EditAttribute()
    {
        var node = Selected;
        string original = attributes.SelectedItems.Count == 0 ? "" : attributes.SelectedItems[0].Text;
        if (Prompt("Attribute name",original) is not string name) return;
        if (!Node.IsValidXmlName(name)) throw new InvalidOperationException("Invalid attribute name.");
        if (Prompt("Attribute value",node.getAttrValue(original) ?? "") is not string text) return;
        Change(() => {
            if (original != "") node.DeleteAttribute(original);
            node.AddAttribute(name,text);
            return node;
        });
        tabs.SelectedIndex = 2;
    }

    void Mapping(bool suffix)
    {
        var node = Selected;
        var ns = node.Namespace ?? new NameSpace();
        string label = suffix ? "Suffix" : "Prefix";
        if (Prompt(label, (suffix ? ns.Suffix : ns.Prefix) ?? "") is not string part) return;
        var uri = part == "" ? null : Prompt(label + " URI",(suffix ? ns.URI_SUFFIX : ns.URI_PREFIX) ?? "");
        if (part != "" && string.IsNullOrEmpty(uri)) return;
        string? mapping = part == "" ? null : part;
        var result = suffix ? ns with { Suffix = mapping, URI_SUFFIX = uri } : ns with { Prefix = mapping, URI_PREFIX = uri };
        Change(() => { node.Namespace = result == new NameSpace() ? null : result; return node; });
        tabs.SelectedIndex = 1;
    }

    string lastQuery = "";
    void FindNext(string? term = null)
    {
        if (string.IsNullOrEmpty(term)) return;
        var matches = Book.Current.Root.Find(term).ToList();
        if (matches.Count == 0) { status.Text = "No match"; return; }
        int index = term == lastQuery ? matches.IndexOf(Selected) + 1 : 0;
        lastQuery = term;
        tree.SelectedNode = views[matches[index % matches.Count]];
        tree.SelectedNode.EnsureVisible();
        tree.Focus();
    }

    void RunCommand()
    {
        var text = command.Text.Trim();
        command.Clear();
        history.AppendText("> " + text + Environment.NewLine);
        if (text.StartsWith("find ", StringComparison.OrdinalIgnoreCase)) FindNext(text[5..]);
        else if (text.Equals("undo", StringComparison.OrdinalIgnoreCase)) Undo();
        else if (Enum.TryParse<Operation>(text,true,out var op) && Enum.IsDefined(op)) SetOperation(op);
        else history.AppendText("find text, undo, " + string.Join(", ",Enum.GetNames<Operation>()) + Environment.NewLine);
    }

    bool Confirm(string text) => MessageBox.Show(this,text,"OpNode 2",MessageBoxButtons.YesNo,
        MessageBoxIcon.Question,MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    string? Prompt(string caption, string initial, bool longValue = false)
    {
        using var dialog = new Form { Text = caption, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(370,longValue ? 250 : 74), ShowInTaskbar = false, MinimizeBox = false, MaximizeBox = false };
        var input = new TextBox { Multiline = longValue, Dock = DockStyle.Fill, Text = initial,
            ScrollBars = longValue ? ScrollBars.Both : ScrollBars.None, AcceptsReturn = longValue };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 35, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        buttons.Controls.AddRange([cancel,ok]);
        dialog.Controls.AddRange([input,buttons]);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        return dialog.ShowDialog(this) == DialogResult.OK ? input.Text : null;
    }
}




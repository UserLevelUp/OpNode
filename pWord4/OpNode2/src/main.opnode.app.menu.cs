using OpNode2Lib;

namespace OpNode2;

internal sealed partial class MainForm
{
    ToolStripMenuItem Item(ToolStripItemCollection menu, string text, Action? click = null, Keys keys = Keys.None)
    {
        var item = new ToolStripMenuItem(text) { ShortcutKeys = keys };
        if (click != null) item.Click += (_,_) => Guard(click);
        menu.Add(item);
        return item;
    }

    internal ContextMenuStrip NodeMenu => tree.ContextMenuStrip!;
    MenuStrip Menus()
    {
        var menu = new MenuStrip();
        var file = Item(menu.Items,"&File").DropDownItems;
        Item(file,"&New",New,Keys.Control | Keys.N);
        Item(file,"&Open…",Open,Keys.Control | Keys.O);
        Item(file,"&Save",() => Save(false),Keys.Control | Keys.S);
        Item(file,"Save &As…",() => Save(true),Keys.Control | Keys.Shift | Keys.S);
        file.Add(autosave);
        autosave.Click += (_,_) => ToggleRecovery();
        Item(file,"Export XML",() => Export(Format.Xml));
        Item(file,"E&xit",Close);
        var view = Item(menu.Items,"&View").DropDownItems;
        Item(view,"Alphabetize a-Z",() => { sorting = true; RefreshTree(Selected); });
        Item(view,"Alphabetize Off",() => { sorting = false; RefreshTree(Selected); });
        Item(view,"Namespaces",() => tabs.SelectedIndex = 1);
        Item(view,"Attributes",() => tabs.SelectedIndex = 2);
        Item(view,"Expand all",tree.ExpandAll);
        Item(view,"Collapse all",tree.CollapseAll);
        Item(menu.Items,"&Undo",Undo, Keys.Control | Keys.Z);
        var help = Item(menu.Items,"&Help").DropDownItems;
        Item(help,"About OpNode 2",() => MessageBox.Show(this,
            "OpNode 2  ·  .NET 11\nRight-click a node for actions. Double-click Value to edit.\nOpen works on a copy. Save to a new file.\nUse .opnode for encryption. Legacy .pwd is plaintext.","OpNode 2"));

        title.ContextMenuStrip = new ContextMenuStrip();
        foreach (var action in new[] {"Add","Rename","Delete"})
            Item(title.ContextMenuStrip.Items,action + " Master",() => MasterAction(action));
        tree.ContextMenuStrip = new ContextMenuStrip();
        var nodes = NodeMenu.Items;
        Item(nodes,"Add To",() => Begin(Mode.Add),Keys.Control|Keys.A);
        Item(nodes,"Edit",() => Begin(Mode.Edit),Keys.Control|Keys.E);
        Item(nodes,"Insert",() => Begin(Mode.Insert),Keys.Control|Keys.I);
        Item(nodes,"Copy",() => { if (!string.IsNullOrEmpty(Selected.Value)) Clipboard.SetText(Selected.Value); },Keys.Control|Keys.C);
        var attr = Item(nodes,"Attributes").DropDownItems;
        Item(attr,"Add",() => { attributes.SelectedItems.Clear(); EditAttribute(); },Keys.Control|Keys.Shift|Keys.A);
        Item(attr,"Delete selected",() => {
            if (attributes.SelectedItems.Count > 0) Change(() => { Selected.DeleteAttribute(attributes.SelectedItems[0].Text); return Selected; });
        });
        var ns = Item(nodes,"Namespace").DropDownItems;
        Item(ns,"Set Prefix",() => Mapping(false));
        Item(ns,"Set Suffix",() => Mapping(true));
        Item(nodes,"Find",() => FindNext(Prompt("Find",lastQuery)),Keys.Control|Keys.F);
        Item(nodes,"Find Next",() => FindNext(lastQuery),Keys.F3);
        nodes.Add(new ToolStripSeparator());
        Item(nodes,"Get Node",() => clipboard = (Node)Selected.Clone(),Keys.Control|Keys.G);
        Item(nodes,"Cut Node",() => Delete(true),Keys.Control|Keys.X);
        Item(nodes,"Put Node In",() => Paste(Selected,clipboard,false),Keys.Control|Keys.P);
        Item(nodes,"Insert Node",() => Paste(Selected,clipboard,true),Keys.Insert);
        var mark = Item(nodes,"Mark / unmark password",() => Change(() => {
            Selected.IsPassword = !Selected.IsPassword;
            ResetEditor();
            return Selected;
        }));
        NodeMenu.Opening += (_,_) => {
            mark.Checked = Selected.Sensitive;
            mark.Enabled = !Secret(Selected.Name);
        };
        Item(nodes,"Delete Node",() => Delete(false),Keys.Delete);
        var attachment = Item(nodes,"Attachment").DropDownItems;
        Item(attachment,"Attach…",Attach);
        Item(attachment,"Save attachment…",Extract);
        Item(attachment,"Remove",() => {
            if (Selected.Tag is byte[] && Confirm("Remove the attachment?"))
                Change(() => { Selected.Tag = null; Selected.AttachmentName = null; return Selected; });
        });
        var export = Item(nodes,"Export Node").DropDownItems;
        Item(export,"to XML/HTML",() => Export(Format.Xml),Keys.F11);
        Item(export,"XML->XSLT->Result",() => Export(Format.Transform));
        Item(export,"Export to JSON",() => Export(Format.Json));
        Item(export,"Export to JSON rough",() => Export(Format.Rough));
        var import = Item(nodes,"Import Node").DropDownItems;
        Item(import,"from XML/HTML",() => Import(false));
        Item(import,"from JSON",() => Import(true));
        var operations = Item(nodes,"Operations").DropDownItems;
        Item(operations,"Clear Operations",() => SetOperation(Operation.None));
        var math = Item(operations,"Math").DropDownItems;
        var trig = Item(math,"Trig").DropDownItems;
        var stats = Item(math,"Statistics").DropDownItems;
        foreach (var op in Enum.GetValues<Operation>().Skip(1))
        {
            var group = op switch {
                Operation.Sin or Operation.Cos or Operation.Tan => trig,
                Operation.Min or Operation.Max or Operation.Average => stats,
                _ => math
            };
            var operation = Item(group,op == Operation.Subtract ? "Minus" : op.ToString(),() => SetOperation(op));
            if (op == Operation.Subtract)
            {
                operation.ShortcutKeys = Keys.Control | Keys.M;
                operation.ToolTipText = "First numeric child minus each remaining value in stored order.";
            }
        }
        Item(nodes,"Open Link",OpenLink);
        return menu;
    }

    ToolStrip Toolbar()
    {
        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        void Tool(string text, Action action, Image? image = null)
        {
            var item = new ToolStripButton(text,image,(_,_) => Guard(action));
            item.DisplayStyle = image == null ? ToolStripItemDisplayStyle.Text : ToolStripItemDisplayStyle.Image;
            bar.Items.Add(item);
        }
        Tool("Keep on top",() => { TopMost = !TopMost; status.Text = TopMost ? "Pinned" : "Unpinned"; },ImageFor("AutoHide"));
        var eye = new Bitmap(20,16);
        using (var g = Graphics.FromImage(eye))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Brushes.White,1,3,18,10);
            g.DrawEllipse(Pens.Black,1,3,18,10);
            g.FillEllipse(Brushes.Black,6,4,8,8);
            g.FillEllipse(Brushes.White,8,5,2,2);
        }
        Tool("Open last export",Reopen,eye);
        bar.Items.Add(new ToolStripSeparator());
        Tool("Find",() => FindNext(Prompt("Find",!value.UseSystemPasswordChar && value.Text.Length > 0 ? value.Text : lastQuery)));
        Tool("Next",() => FindNext(lastQuery));
        Tool("Collapse",tree.CollapseAll);
        Tool("Edit",() => Begin(Mode.Edit));
        Style.Strip(bar);
        return bar;
    }
}




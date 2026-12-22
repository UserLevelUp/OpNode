using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;
using System.Runtime.ExceptionServices;

namespace OpNode2.Tests;

[TestClass]
public class WindowTests
{
    internal static void Sta(Action run)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { run(); } catch (Exception e) { failure = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    internal static void Offscreen(Form form)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-20000,-20000);
        form.Show();
        form.PerformLayout();
    }

    internal static void Snapshot(Form form, string name)
    {
        using var image = new Bitmap(form.Width,form.Height);
        form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
        image.Save(Path.Combine(AppContext.BaseDirectory,name+".png"));
    }

    [TestMethod]
    public void EditorAndContextMenus() => Sta(() => {
        using var form = new MainForm();
        Offscreen(form);
        var tree = (TreeView)form.Controls.OfType<SplitContainer>().Single().Panel1.Controls[0];
        var key = (TextBox)form.Controls.Find("key",true).Single();
        var value = (TextBox)form.Controls.Find("value",true).Single();
        var add = (Button)form.Controls.Find("apply",true).Single();
        ToolStripMenuItem Menu(params string[] path)
        {
            var items = form.NodeMenu.Items;
            ToolStripMenuItem? last = null;
            foreach (var text in path)
            {
                last = items.OfType<ToolStripMenuItem>().Single(m => m.Text == text);
                items = last.DropDownItems;
            }
            return last!;
        }
        void Add(string name, string text)
        {
            key.Text = name;
            value.Text = text;
            add.PerformClick();
        }
        Assert.AreEqual("MASTER",form.Selected.Name);
        Assert.IsTrue(tree.Height > 50);
        Add("Budget","");
        tree.SelectedNode = tree.Nodes[0].Nodes[0];
        Add("First","8");
        Add("Second","2");
        Menu("Operations","Math","Sum").PerformClick();
        Assert.AreEqual(10m,decimal.Parse(form.Selected.Value!));
        tree.SelectedNode = tree.Nodes[0].Nodes[0].Nodes[1];
        Menu("Edit").PerformClick();
        Add("Second","4");
        Assert.AreEqual(12m,decimal.Parse(((Node)form.Selected.Parent!).Value!));
        Menu("Insert").PerformClick();
        Add("Middle","1");
        Assert.AreEqual("Middle",form.Selected.Name);
        Menu("Get Node").PerformClick();
        Menu("Put Node In").PerformClick();
        Assert.AreEqual("Middle",form.Selected.Parent!.Name);
        Menu("Cut Node").PerformClick();
        Assert.AreEqual(0,form.Selected.Nodes.Count);
        Menu("Mark / unmark password").PerformClick();
        Assert.IsTrue(form.Selected.IsPassword);
        Menu("Edit").PerformClick();
        Assert.IsTrue(value.UseSystemPasswordChar);
        form.Undo();
        Assert.IsFalse(form.Book.ContainsPasswords);
        Assert.AreEqual(4,Menu("Export Node").DropDownItems.Count);
        Menu("Export Node","Export to JSON");
        Menu("Export Node","Export to JSON rough");
        Menu("Import Node","from JSON");
        tree.ExpandAll();
        tree.SelectedNode = tree.Nodes[0].Nodes[0];
        Snapshot(form,"window");
    });

    [TestMethod]
    public void ImportAndLastExportUseDifferentPaths() => Sta(() => {
        using var form = new MainForm();
        Offscreen(form);
        var file = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".json");
        try
        {
            form.ImportText("{'a':['A','B'],'b':null,'#order':['a','b','a']}",true);
            Assert.AreEqual("MASTER",form.Selected.Name);
            Assert.AreEqual("b",form.Selected.Nodes[1].Name);
            form.WriteExport(file,PWordJson.Serialize(form.Selected));
            form.ImportText("<other>new</other>",false);
            Assert.AreEqual(file,form.LastExport);
            Assert.AreEqual(3,PWordJson.Deserialize(File.ReadAllText(file)).Length);
            Assert.ThrowsException<IOException>(() => form.WriteExport(file,"unwanted"));
            Assert.AreEqual(file,form.LastExport);
        }
        finally { File.Delete(file); }
    });
}

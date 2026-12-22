using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MinusMenuTests
{
    // register: pword.evaluation.children
    [DataTestMethod]
    [DataRow("8,2","6")]
    [DataRow("2,8","-6")]
    [DataRow("-8,-2","-6")]
    [DataRow("8,-2","10")]
    [DataRow("8,0","8")]
    [DataRow("0,8","-8")]
    [DataRow("5","5")]
    [DataRow("10,2,5","3")]
    public void MenuUsesStoredOrderEvenInSortedView(string values,string result) => WindowTests.Sta(() => {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        var add = (Button)form.Controls.Find("apply",true).Single();
        var key = (TextBox)form.Controls.Find("key",true).Single();
        var value = (TextBox)form.Controls.Find("value",true).Single();
        int i = 0;
        foreach (var text in values.Split(','))
        {
            key.Text = i++ == 0 ? "z" : "a";
            value.Text = text;
            add.PerformClick();
        }
        var view = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(m => m.Text == "&View");
        view.DropDownItems[0].PerformClick();
        var tree = form.tree;
        tree.SelectForMenu(tree.Nodes[0]);
        ToolStripMenuItem Find(ToolStripItemCollection items,string label) =>
            items.OfType<ToolStripMenuItem>().Single(i => i.Text == label);
        var operations = Find(form.NodeMenu.Items,"Operations");
        var minus = Find(Find(operations.DropDownItems,"Math").DropDownItems,"Minus");
        minus.PerformClick();
        Assert.AreEqual(Operation.Subtract,form.Selected.Operation);
        Assert.AreEqual(result,form.Selected.Value);
        var details = (TextBox)form.Controls.OfType<SplitContainer>().Single().Panel2.Controls
            .OfType<TabControl>().Single().TabPages[0].Controls[0];
        Assert.AreEqual(result,details.Text);
        if (values == "8,2")
        {
            Assert.AreEqual("a",tree.Nodes[0].Nodes[0].Text);
            tree.SelectForMenu(tree.Nodes[0].Nodes[0]);
            Find(form.NodeMenu.Items,"Edit").PerformClick();
            value.Text = "3";
            add.PerformClick();
            Assert.AreEqual("5",form.Book.Current.Root.Value);
        }
    });
}

using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MenuTests
{
    // register: pword.evaluation.children
    [TestMethod]
    public void RightClickMasterAndChildThenCalculateThroughMenus() => WindowTests.Sta(() => {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var window = new MainForm();
        WindowTests.Offscreen(window);
        var tree = window.tree;
        ToolStripMenuItem ActionItem(ToolStripItemCollection items,string text) =>
            items.OfType<ToolStripMenuItem>().Single(i => i.Text == text);
        void Add(TreeNode parent, string name, string text)
        {
            tree.SelectForMenu(parent);
            Assert.AreSame(parent.Tag,window.Selected);
            ActionItem(window.NodeMenu.Items,"Add To").PerformClick();
            ((TextBox)window.Controls.Find("key",true).Single()).Text = name;
            ((TextBox)window.Controls.Find("value",true).Single()).Text = text;
            ((Button)window.Controls.Find("apply",true).Single()).PerformClick();
            Assert.AreSame(parent.Tag,window.Selected);
        }
        Add(tree.Nodes[0],"Budget","");
        var budget = window.Selected.getChild(0)!;
        budget.Namespace = new("ns",null,"urn:test");
        Add(tree.Nodes[0].Nodes[0],"item","8");
        Add(tree.Nodes[0].Nodes[0],"item","2");
        Assert.AreEqual(budget.Namespace,budget.getChild(0)!.Namespace);
        Assert.AreEqual(2,budget.Nodes.Count);
        Assert.AreEqual(budget,window.Selected);
        var operations = ActionItem(window.NodeMenu.Items,"Operations").DropDownItems;
        var math = ActionItem(operations,"Math").DropDownItems;
        foreach (var (group,label,expected) in new[]{
            ("","Sum","10.0"), ("","Minus","6"), ("","Multiply","16"), ("","Divide","4"),
            ("Trig","Sin","0.899620907863409"), ("Trig","Cos","0.0605493787869568"), ("Trig","Tan","14.8576405883325"),
            ("Statistics","Average","5.0"), ("Statistics","Min","2"), ("Statistics","Max","8")
        })
        {
            var menu = group == "" ? math : ActionItem(math,group).DropDownItems;
            ActionItem(menu,label).PerformClick();
            Assert.AreEqual(expected,budget.Value,label);
        }
        ActionItem(operations,"Clear Operations").PerformClick();
        Assert.AreEqual(Operation.None,budget.Operation);
        Add(tree.Nodes[0],"website","");
        Add(tree.Nodes[0].Nodes[1],"password","synthetic-only");
        Assert.IsTrue(window.Book.ContainsPasswords);
        Assert.AreEqual(2,window.Book.Current.Root.Nodes.Count);
    });
}

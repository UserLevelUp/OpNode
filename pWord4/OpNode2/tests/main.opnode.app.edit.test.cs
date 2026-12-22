using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpNode2.Tests;

[TestClass]
public class EditingTests
{
    [TestMethod]
    public void ManualNullDiffersFromExplicitEmptyAndSortIsDisplayOnly() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        var key = (TextBox)form.Controls.Find("key",true).Single();
        var add = (Button)form.Controls.Find("apply",true).Single();
        key.Text = "z";
        add.PerformClick();
        key.Text = "a";
        add.Parent!.Controls.OfType<CheckBox>().Single(c => c.Text == "Null").Checked = true;
        add.PerformClick();
        Assert.AreEqual("",form.Selected.Nodes[0].Tag);
        Assert.IsNull(form.Selected.Nodes[1].Tag);
        var view = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(m => m.Text == "&View");
        view.DropDownItems[0].PerformClick();
        Assert.AreEqual("a",form.tree.Nodes[0].Nodes[0].Text);
        Assert.AreEqual("z",form.Selected.Nodes[0].Name);
        view.DropDownItems[1].PerformClick();
        Assert.AreEqual("z",form.tree.Nodes[0].Nodes[0].Text);
        key.Text = "website";
        form.password.Checked = true;
        var value = (TextBox)form.Controls.Find("value",true).Single();
        Assert.IsTrue(value.UseSystemPasswordChar);
        value.Text = "synthetic test";
        add.PerformClick();
        Assert.IsTrue(form.Selected.getChild(2)!.IsPassword);
        Assert.AreEqual("",value.Text);
        Assert.IsFalse(form.password.Checked);
        key.Text = "password";
        Assert.IsTrue(value.UseSystemPasswordChar);
        Assert.IsFalse(form.password.Enabled);
    });
}

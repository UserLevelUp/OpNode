using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpNode2.Tests;

[TestClass]
public class LayoutTests
{
    [TestMethod]
    public void MinimumWindowKeepsEditorTreeTabsAndAccessibleNames() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        form.Size = form.MinimumSize;
        form.PerformLayout();
        var split = form.Controls.OfType<SplitContainer>().Single();
        var tabs = split.Panel2.Controls.OfType<TabControl>().Single();
        Assert.AreEqual(4,tabs.TabCount);
        Assert.IsTrue(form.tree.Height > 50);
        Assert.IsTrue(tabs.Height >= 50);
        foreach (var id in new[]{"key","value","apply"})
        {
            var control = form.Controls.Find(id,true).Single();
            Assert.IsTrue(control.Visible && control.Enabled && control.Width >= 60);
            Assert.IsTrue(control.Parent!.ClientRectangle.Contains(control.Bounds));
            if (id != "apply") Assert.IsFalse(string.IsNullOrEmpty(control.AccessibleName));
        }
        Assert.AreEqual("Nodes",form.tree.AccessibleName);
    });
}

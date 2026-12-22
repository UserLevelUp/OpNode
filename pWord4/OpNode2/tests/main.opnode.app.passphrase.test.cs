using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpNode2.Tests;

[TestClass]
public class PassphraseTests
{
    [STATestMethod]
    public void OnlyExplicitCopySendsMatchingSyntheticPassphrase()
    {
        const string fake = "not a real passphrase 1234";
        var copies = new List<string>();
        using var prompt = new PassphraseDialog(true,copies.Add);
        WindowTests.Offscreen(prompt);
        prompt.Secret.Text = fake;
        prompt.Repeat.Text = fake + "x";
        Assert.IsFalse(prompt.Ready);
        prompt.Copy.PerformClick();
        Assert.AreEqual(0,copies.Count);
        prompt.Repeat.Text = fake;
        Assert.IsTrue(prompt.Ready);
        Assert.AreEqual(0,copies.Count);
        Assert.IsTrue(prompt.Secret.UseSystemPasswordChar && prompt.Repeat.UseSystemPasswordChar);
        prompt.Copy.PerformClick();
        CollectionAssert.AreEqual(new[]{fake},copies);
        WindowTests.Snapshot(prompt,"passphrase");
        using var unlock = new PassphraseDialog(false,copies.Add);
        unlock.Secret.Text = fake;
        Assert.IsTrue(unlock.Ready);
        Assert.IsFalse(unlock.Copy.Enabled);
    }
}

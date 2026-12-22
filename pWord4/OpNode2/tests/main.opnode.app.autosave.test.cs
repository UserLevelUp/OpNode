using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;
using System.Security.Cryptography;
using System.Text;

namespace OpNode2.Tests;

[TestClass]
public class AutosaveTests
{
    const string Phrase = "synthetic fixture only 9081";
    const string Sample = "synthetic-only-private-2917";
    static ToolStripMenuItem Auto(MainForm form) =>
        form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(m => m.Text == "&File")
            .DropDownItems.OfType<ToolStripMenuItem>().Single(m => m.Text == "Autosave encrypted recovery copy");

    static string NewPath() => Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".opnode");

    // register: pword.protection.portable
    [TestMethod]
    public void ProtectedRecoveryTracksChangesAndUndoWithoutWritingSourceOrManualSave() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        var toggle = Auto(form);
        Assert.IsFalse(toggle.Enabled);
        var source = NewPath();
        var primary = NewPath();
        string? snapshot = null;
        try
        {
            ProtectedBook.Save(new Workbook(),source,Phrase);
            var sourceBytes = File.ReadAllBytes(source);
            form.LoadCopy(ProtectedBook.Open(source,Phrase),source);
            Assert.IsFalse(toggle.Enabled);
            Assert.ThrowsException<IOException>(() => form.SaveNewProtected(source,Phrase));
            Assert.IsNull(form.RecoveryPath);
            form.SaveNewProtected(primary,Phrase);
            byte[] manualBytes = File.ReadAllBytes(primary);
            Assert.IsTrue(toggle.Enabled);
            Assert.IsFalse(toggle.Checked);
            Assert.IsNull(form.RecoveryPath);
            toggle.PerformClick();
            snapshot = form.RecoveryPath;
            Assert.IsNotNull(snapshot);
            Assert.IsTrue(toggle.Checked);
            StringAssert.EndsWith(snapshot,".opnode");
            Assert.AreNotEqual(primary,snapshot);
            Assert.AreNotEqual(source,snapshot);
            Assert.AreEqual(Path.GetDirectoryName(primary),Path.GetDirectoryName(snapshot));
            Assert.AreEqual(0,ProtectedBook.Open(snapshot,Phrase).Current.Root.Nodes.Count);

            ((TextBox)form.Controls.Find("key",true).Single()).Text = "website";
            form.password.Checked = true;
            ((TextBox)form.Controls.Find("value",true).Single()).Text = Sample;
            ((Button)form.Controls.Find("apply",true).Single()).PerformClick();
            var recovered = ProtectedBook.Open(snapshot,Phrase).Current.Root.getChild(0)!;
            Assert.IsTrue(recovered.IsPassword);
            Assert.AreEqual(Sample,recovered.Value);
            Assert.IsTrue(form.Text.Contains('*'));
            byte[] protectedBytes = File.ReadAllBytes(snapshot);
            foreach (string secret in new[]{Sample,Phrase,"website"})
                foreach (var encoding in new[]{Encoding.UTF8,Encoding.Unicode})
                    Assert.IsTrue(protectedBytes.AsSpan().IndexOf(encoding.GetBytes(secret)) < 0);
            Assert.ThrowsException<CryptographicException>(() => ProtectedBook.Open(snapshot,Phrase+"wrong"));
            form.ImportText("{'item':'added'}",true);
            Assert.AreEqual(2,ProtectedBook.Open(snapshot,Phrase).Current.Root.Nodes.Count);
            form.Undo();
            Assert.AreEqual(1,ProtectedBook.Open(snapshot,Phrase).Current.Root.Nodes.Count);
            toggle.PerformClick();
            Assert.IsFalse(toggle.Checked);
            var retained = File.ReadAllBytes(snapshot);
            form.ImportText("{'item':'off'}",true);
            CollectionAssert.AreEqual(retained,File.ReadAllBytes(snapshot));
            CollectionAssert.AreEqual(sourceBytes,File.ReadAllBytes(source));
            CollectionAssert.AreEqual(manualBytes,File.ReadAllBytes(primary));
            form.LoadCopy(new Workbook(),null);
            Assert.IsFalse(toggle.Enabled);
            Assert.IsNull(form.RecoveryPath);
        }
        finally
        {
            if (snapshot != null) File.Delete(snapshot);
            File.Delete(primary);
            File.Delete(source);
        }
    });

    [TestMethod]
    public void ExternalEditStopsRecoveryAndLeavesChangeUnsaved() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        string primary = NewPath();
        string? recovery = null;
        try
        {
            form.SaveNewProtected(primary,Phrase);
            Auto(form).PerformClick();
            recovery = form.RecoveryPath;
            Assert.IsNotNull(recovery);
            var unexpected = File.ReadAllBytes(recovery);
            unexpected[^1] ^= 1;
            File.WriteAllBytes(recovery,unexpected);
            form.ImportText("{'new':'still in memory'}",true);
            Assert.AreEqual("new",form.Selected.Nodes[0].Name);
            Assert.IsNotNull(form.RecoveryError);
            Assert.IsFalse(Auto(form).Checked);
            Assert.IsTrue(form.Text.Contains('*'));
            CollectionAssert.AreEqual(unexpected,File.ReadAllBytes(recovery));
            Assert.AreEqual(0,ProtectedBook.Open(primary,Phrase).Current.Root.Nodes.Count);
            Assert.AreEqual(0,Directory.GetFiles(AppContext.BaseDirectory,Path.GetFileName(recovery)+".*.tmp").Length);
            form.Undo();
            Assert.AreEqual(0,form.Selected.Nodes.Count);
        }
        finally
        {
            if (recovery != null) File.Delete(recovery);
            File.Delete(primary);
        }
    });

    [TestMethod]
    public void AnotherSaveAsDisarmsOldRecovery() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        string primary = NewPath(), next = NewPath();
        string? recovery = null;
        try
        {
            form.SaveNewProtected(primary,Phrase);
            Auto(form).PerformClick();
            recovery = form.RecoveryPath;
            Assert.IsNotNull(recovery);
            byte[] first = File.ReadAllBytes(recovery);
            form.SaveNewProtected(next,Phrase+"new");
            Assert.IsFalse(Auto(form).Checked);
            Assert.IsNull(form.RecoveryPath);
            form.ImportText("{'new':'value'}",true);
            CollectionAssert.AreEqual(first,File.ReadAllBytes(recovery));
            Assert.AreEqual(0,ProtectedBook.Open(recovery,Phrase).Current.Root.Nodes.Count);
        }
        finally
        {
            if (recovery != null) File.Delete(recovery);
            File.Delete(primary);
            File.Delete(next);
        }
    });
}

using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class FileWorkflowTests
{
    [TestMethod]
    public void DefaultSaveAndCompatibleOpenFilters() => WindowTests.Sta(() => {
        using var save = MainForm.SaveDocumentDialog();
        Assert.IsTrue(save.AddExtension);
        Assert.AreEqual("opnode",save.DefaultExt);
        Assert.AreEqual(1,save.FilterIndex);
        Assert.AreEqual("*.opnode",save.Filter.Split('|')[1]);
        Assert.AreEqual("*.pwd",save.Filter.Split('|')[3]);
        using var open = MainForm.OpenDocumentDialog();
        CollectionAssert.AreEquivalent(new[]{"*.opnode","*.opn2","*.pwd"},open.Filter.Split('|')[1].Split(';'));
        Assert.IsTrue(ProtectedBook.UsesProtectedExtension("Example.OPN2"));
        Assert.IsTrue(ProtectedBook.UsesProtectedExtension("Example.OpNode"));
        Assert.IsFalse(ProtectedBook.UsesProtectedExtension("Example.opnode.pwd"));
    });

    [TestMethod]
    public void PreviousProtectedFileSavesAsNewExtensionAndRemainsUnchanged() => WindowTests.Sta(() => {
        // The synthetic fixture was written by the pre-extension-change Release library.
        const string phrase = "synthetic extension test";
        var old = Path.Combine(AppContext.BaseDirectory,"fixtures","synthetic-v1.opn2");
        var original = File.ReadAllBytes(old);
        string output = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".opnode");
        using var form = new MainForm();
        try
        {
            Assert.IsTrue(ProtectedBook.UsesProtectedExtension(old));
            form.LoadCopy(ProtectedBook.Open(old,phrase),old);
            Assert.AreEqual("synthetic input",form.Book.Current.Root.getChild(0)!.Value);
            Assert.ThrowsException<IOException>(() => form.SaveNewProtected(Path.ChangeExtension(output,".opn2"),phrase));
            form.SaveNewProtected(output,phrase);
            Assert.IsTrue(ProtectedBook.UsesProtectedExtension(output));
            var reopened = ProtectedBook.Open(output,phrase).Current.Root.getChild(0)!;
            Assert.AreEqual("synthetic input",reopened.Value);
            Assert.IsTrue(reopened.IsPassword);
            CollectionAssert.AreEqual(original,File.ReadAllBytes(old));
        }
        finally { File.Delete(output); }
    });

    // register: pword.interchange.order
    [DataTestMethod]
    [DataRow(JsonExportFormat.Json)]
    [DataRow(JsonExportFormat.JsonRough)]
    public void ExportThenImportAtSelectedParent(JsonExportFormat format) => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        form.ImportText("{'site':{'item':['A','B'],'child':{'note':'C'}}}",true);
        form.tree.SelectedNode = form.tree.Nodes[0].Nodes[0];
        var parent = form.Selected;
        string path = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".json");
        try
        {
            form.WriteExport(path,PWordJson.Serialize(parent,format));
            form.ImportText(File.ReadAllText(path),true);
            Assert.AreSame(parent,form.Selected);
            Assert.AreEqual(path,form.LastExport);
            var imported = parent.getChild(3)!;
            CollectionAssert.AreEqual(new[]{"site","item","item","child","note"},imported.Walk().Select(n => n.Name).ToArray());
            CollectionAssert.AreEqual(new string?[]{null,"A","B",null,"C"},imported.Walk().Select(n => n.Value).ToArray());
        }
        finally { File.Delete(path); }
    });

    [TestMethod]
    public void InvalidOrderDoesNotPartiallyImport() => WindowTests.Sta(() => {
        using var form = new MainForm();
        WindowTests.Offscreen(form);
        form.ImportText("{'first':'value'}",true);
        Assert.ThrowsException<Newtonsoft.Json.JsonReaderException>(() =>
            form.ImportText("{'new':'item','#order':['missing']}",true));
        Assert.AreEqual(1,form.Selected.Nodes.Count);
        Assert.AreEqual("first",form.Selected.Nodes[0].Name);
    });
}

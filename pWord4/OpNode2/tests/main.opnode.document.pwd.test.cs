using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class StorageTests
{
    static Workbook Fixture(string file) => Workbook.Open(Path.Combine(AppContext.BaseDirectory, "fixtures", file));

    // register: pword.storage.masters
    [TestMethod]
    public void FrameworkMastersFieldsOperationsAndBinary()
    {
        var book = Fixture("two-masters.pwd");
        Assert.AreEqual(2, book.Masters.Count);
        Assert.AreEqual("second", book.Masters[1].Title);
        var sum = book.Current.Root.getChild(0)!;
        Assert.AreEqual("7", sum.Value);
        Assert.AreEqual(Operation.Sum, sum.Operation);
        Assert.AreEqual("kg", sum.getAttrValue("unit"));
        Assert.AreEqual("urn:test", sum.Namespace?.URI_PREFIX);
        CollectionAssert.AreEqual(new byte[]{0,255,44}, (byte[])book.Current.Root.Nodes[1].Tag!);
        RoundTrip(book);
    }

    [TestMethod]
    public void OlderTreeNodeSynthetic()
    {
        var book = Fixture("synthetic-treenode.pwd");
        var site = book.Current.Root.getChild(0)!;
        Assert.AreEqual("Example",book.Current.Title);
        Assert.AreEqual("site",site.Name);
        Assert.AreEqual("synthetic-only-8791",site.getChild(0)!.Value);
        Assert.AreEqual("",site.getChild(1)!.Value);
        Assert.IsNull(site.getChild(2)!.Value);
        VerifySensitiveLegacyTree(book);

        // Keep the non-sensitive branch on the legacy write/read path too.
        var plain = new Workbook();
        plain.Current.Root.Nodes.Add((Node)site.Nodes[1].Clone());
        plain.Current.Root.Nodes.Add((Node)site.Nodes[2].Clone());
        RoundTrip(plain);
    }

    [TestMethod]
    public void OlderTreeNodeDocumentation()
    {
        var book = Fixture("documentation.pwd");
        Assert.AreEqual(226, book.Current.Root.Walk().Count());
        VerifySensitiveLegacyTree(book);
    }

    static void VerifySensitiveLegacyTree(Workbook book)
    {
        // The public legacy writer must refuse an unencrypted copy containing a password key.
        Assert.IsTrue(book.ContainsPasswords);
        using var raw = new MemoryStream();
        Assert.ThrowsException<InvalidOperationException>(() => Pwd.Write(book,raw));
        var path = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".opnode");
        try
        {
            const string testOnly = "synthetic fixture passphrase";
            ProtectedBook.Save(book,path,testOnly);
            Compare(book.Current.Root,ProtectedBook.Open(path,testOnly).Current.Root);
        }
        finally { File.Delete(path); }
    }

    [TestMethod]
    public void EveryOperationNullAndEmptyAndAttachment()
    {
        var book = new Workbook();
        var root = book.Current.Root;
        root.Nodes.AddRange([new Node("same",""), new Node("other"), new Node("same","x")]);
        foreach (var op in Enum.GetValues<Operation>())
            root.Nodes.Add(new Node("operation","stored") { Operation = op, Namespace = new("ns","b","urn:a","urn:b") });
        root.Nodes.Add(new Node("attachment"){Tag = new byte[] { 12, 0 }, AttachmentName = "a.dat"});
        RoundTrip(book);
    }

    [TestMethod]
    public void SaveRefusesExistingPathByDefault()
    {
        var path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid()+".pwd");
        try
        {
            var book = new Workbook();
            book.Save(path);
            book.Add("New");
            Assert.ThrowsException<IOException>(() => book.Save(path));
            Assert.AreEqual(1, Workbook.Open(path).Masters.Count);
            book.Save(path, replace: true);
            Assert.AreEqual(2, Workbook.Open(path).Masters.Count);
        }
        finally { File.Delete(path); }
    }

    static void RoundTrip(Workbook original)
    {
        using var stream = new MemoryStream();
        Pwd.Write(original, stream);
        stream.Position = 0;
        var copy = Pwd.Read(stream);
        Assert.AreEqual(original.Masters.Count, copy.Masters.Count);
        foreach (var (a,b) in original.Masters.Zip(copy.Masters))
        {
            Assert.AreEqual(a.Title,b.Title);
            Compare(a.Root,b.Root);
        }
    }

    static void Compare(Node a, Node b)
    {
        Assert.AreEqual(a.Name,b.Name);
        Assert.AreEqual(a.Text,b.Text);
        Assert.AreEqual(a.Checked,b.Checked);
        Assert.AreEqual(a.IsPassword,b.IsPassword);
        Assert.AreEqual(a.Value,b.Value);
        Assert.AreEqual(a.Namespace,b.Namespace);
        Assert.AreEqual(a.Operation,b.Operation);
        Assert.AreEqual(a.AttachmentName,b.AttachmentName);
        if (a.Tag is byte[] bytes) CollectionAssert.AreEqual(bytes,(byte[])b.Tag!);
        CollectionAssert.AreEqual(a.Attributes.ToArray(),b.Attributes.ToArray());
        Assert.AreEqual(a.Nodes.Count,b.Nodes.Count);
        foreach (var pair in a.Children.Zip(b.Children)) Compare(pair.First,pair.Second);
    }
}

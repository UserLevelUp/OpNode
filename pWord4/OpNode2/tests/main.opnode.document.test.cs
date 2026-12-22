using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MasterTests
{
    [TestMethod]
    public void NavigateRenameAndDeleteWithBoundsAndEvents()
    {
        var book = new Workbook();
        int moves = 0;
        book.Changed += (_, _) => moves++;
        book.Move(-1);
        Assert.AreEqual(0, moves);
        book.Add("Two");
        var second = book.Current.Root;
        book.Move(1);
        Assert.AreEqual(1, moves);
        book.Move(-1);
        Assert.AreEqual("MASTER", book.Current.Title);
        book.Move(1);
        Assert.AreSame(second, book.Current.Root);
        Assert.AreEqual(3, moves);
        book.Rename("Notes");
        Assert.AreEqual("Notes", book.Current.Title);
        book.Delete();
        Assert.AreEqual(0, book.Index);
        Assert.ThrowsException<InvalidOperationException>(book.Delete);
    }

    [TestMethod]
    public void CloneAndFindDoNotShareMutableData()
    {
        var book = new Workbook();
        var child = new Node("item") { Tag = new byte[]{1,2} };
        child.AddAttribute("attr","search");
        book.Current.Root.Nodes.Add(child);
        var copy = book.Copy().Current.Root.Find("search").Single();
        ((byte[])copy.Tag!)[0] = 3;
        copy.DeleteAttribute("attr");
        Assert.AreEqual(1, (int)((byte[])child.Tag!)[0]);
        Assert.IsTrue(book.Current.Root.hasName("item"));
        Assert.AreEqual("search", child.getAttrValue("attr"));
    }
}

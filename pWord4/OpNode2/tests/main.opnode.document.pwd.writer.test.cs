using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;
using System.Security.Cryptography;

namespace OpNode2.Tests;

[TestClass]
public class LegacyWriterTests
{
    // register: pword.storage.masters
    [TestMethod]
    public void PreserveFrameworkVerifiedBytesIncludingAttachmentReference()
    {
        var book = Workbook.Open(Path.Combine(AppContext.BaseDirectory,"fixtures","two-masters.pwd"));
        book.Current.Root.Nodes.Add(new Node("empty",""));
        book.Current.Root.Nodes.Add(new Node("missing"));
        using var output = new MemoryStream();
        Pwd.Write(book,output);
        // Only update after a fresh isolated read with .NET Framework pWordLib. Inline byte arrays
        // worked in the inert reader but left the old TreeNode.UserData null.
        Assert.AreEqual("16062A0E0D8F77BAC62888891F358FAD36A50FBB1FEF53270F57278DF0F237F1",
            Convert.ToHexString(SHA256.HashData(output.ToArray())));
    }
}

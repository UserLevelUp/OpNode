using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class ProtectionTests
{
    // register: pword.protection.portable
    [TestMethod]
    public void PortableRecoveryAuthenticatesBeforeReading()
    {
        const string sample = "SYNTHETIC-VALUE-938762";
        const string phrase = "synthetic test phrase only 1726";
        string path = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid() + ".opnode");
        try
        {
            var book = new Workbook();
            var website = new Node("sampleSite",sample) { IsPassword = true };
            website.Nodes.AddRange([new Node("empty",""),new Node("missing")]);
            book.Current.Root.Nodes.Add(website);
            Assert.ThrowsException<InvalidOperationException>(() => book.Save(path));
            using var raw = new MemoryStream();
            Assert.ThrowsException<InvalidOperationException>(() => Pwd.Write(book,raw));
            Assert.AreEqual(0L,raw.Length);
            Assert.IsFalse(File.Exists(path));
            ProtectedBook.Save(book,path,phrase);
            var bytes = File.ReadAllBytes(path);
            foreach (var token in new[]{sample,phrase,"sampleSite","MASTER"})
                foreach (var encoding in new[]{Encoding.UTF8,Encoding.Unicode})
                    Assert.IsTrue(bytes.AsSpan().IndexOf(encoding.GetBytes(token)) < 0);
            var copy = ProtectedBook.Open(path,new string(phrase.ToCharArray()));
            var back = copy.Current.Root.getChild(0)!;
            Assert.IsTrue(back.IsPassword && back.Sensitive);
            Assert.AreEqual(sample,back.Value);
            Assert.AreEqual("",back.Nodes[0].Tag);
            Assert.IsNull(back.Nodes[1].Tag);
            Assert.ThrowsException<CryptographicException>(() => ProtectedBook.Open(path,phrase+"!"));
            ProtectedBook.Save(book,path,phrase,replace:true);
            var replacement = File.ReadAllBytes(path);
            CollectionAssert.AreNotEqual(bytes[8..24],replacement[8..24]); // salt
            CollectionAssert.AreNotEqual(bytes[24..36],replacement[24..36]); // nonce
            foreach (int offset in new[]{8,24,50,bytes.Length-1})
            {
                var damaged = bytes.ToArray();
                damaged[offset] ^= 1;
                File.WriteAllBytes(path,damaged);
                Assert.ThrowsException<CryptographicException>(() => ProtectedBook.Open(path,phrase));
            }
        }
        finally { File.Delete(path); }
    }

    [TestMethod]
    public void PlaintextInterchangeDoesNotCarryProtection()
    {
        const string sample = "synthetic-export-only-8321";
        var node = new Node("website",sample) { IsPassword = true };
        foreach (var format in Enum.GetValues<JsonExportFormat>())
        {
            var text = PWordJson.Serialize(node, format);
            StringAssert.Contains(text, sample);
            var imported = PWordJson.Deserialize(text).Single();
            Assert.AreEqual(sample, imported.Value);
            Assert.IsFalse(imported.IsPassword);
        }
        StringAssert.Contains(NodeXml.Document(node).OuterXml, sample);
    }

    [TestMethod]
    public void PasswordKeyAndShortPhraseRules()
    {
        var book = new Workbook();
        book.Current.Root.Nodes.Add(new Node("Password","synthetic"));
        Assert.IsTrue(book.ContainsPasswords);
        Assert.ThrowsException<ArgumentException>(() => ProtectedBook.Save(book,"","short"));
    }
}

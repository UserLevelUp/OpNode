using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class RecoveryTests
{
    [TestMethod]
    public void ExistingRecoveryNameIsNeverClaimed()
    {
        const string phrase = "synthetic-only-phrase-123";
        var path = Path.Combine(AppContext.BaseDirectory,Guid.NewGuid()+".opnode");
        var book = new Workbook();
        ProtectedBook.Save(book,path,phrase);
        var copy = new RecoveryCopy(path);
        try
        {
            File.WriteAllText(copy.FileName,"different file");
            Assert.ThrowsException<IOException>(() => copy.Update(book,phrase));
            Assert.AreEqual("different file",File.ReadAllText(copy.FileName));
        }
        finally { File.Delete(copy.FileName); File.Delete(path); }
    }
}

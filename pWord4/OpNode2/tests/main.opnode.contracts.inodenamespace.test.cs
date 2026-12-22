using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib.Interfaces;
using OpNode2Lib.Implementations;

namespace OpNode2.Tests;

[TestClass]
public class NamespaceTests
{
    [TestMethod]
    public void NamespaceInterfaceClonesBothMappings()
    {
        INodeNamespace ns = new BasicOpNode { Prefix="ns", Suffix="end", PrefixUri="urn:a", SuffixUri="urn:b" };
        var clone = ns.Clone();
        Assert.IsTrue(clone.HasPrefix() && clone.HasSuffix());
        Assert.AreEqual("urn:a", clone.PrefixUri);
        Assert.AreEqual("urn:b", clone.SuffixUri);
        clone.Prefix = "other";
        Assert.AreEqual("ns", ns.Prefix);
    }
}

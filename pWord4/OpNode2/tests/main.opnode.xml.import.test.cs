using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;
using System.Xml;

namespace OpNode2.Tests;

[TestClass]
public class XmlImportTests
{
    [TestMethod]
    public void OwnTextCdataNamespaceAndRepeatedChildren()
    {
        var node = NodeXml.Read("<r id='42'>A<![CDATA[B]]><ns:item xmlns:ns='urn:x'>C</ns:item><item>D</item></r>");
        Assert.AreEqual("AB",node.Value);
        Assert.AreEqual("42",node.getAttrValue("id"));
        Assert.AreEqual("urn:x",node.getChild(0)!.Namespace!.URI_PREFIX);
        var round = NodeXml.Read(NodeXml.Document(node).OuterXml);
        CollectionAssert.AreEqual(new[]{"AB","C","D"},round.Walk().Select(n => n.Value).ToArray());
        Assert.AreEqual("ns",round.getChild(0)!.Namespace!.Prefix);
    }

    [TestMethod]
    public void DtdIsRejected() =>
        Assert.ThrowsException<XmlException>(() => NodeXml.Read("<!DOCTYPE r [<!ENTITY x 'example'>]><r>&x;</r>"));
}

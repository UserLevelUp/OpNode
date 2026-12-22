using System.Text.RegularExpressions;
using System.Xml;

namespace OpNode2Lib;

public static class NodeXml
{
    public static Node Read(string text)
    {
        var settings = new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 32_000_000
        };
        using var reader = XmlReader.Create(new StringReader(text), settings);
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(reader);
        return PWordJson.ReadXmlNode(doc.DocumentElement!);
    }

    public static XmlDocument Document(Node root)
    {
        var doc = new XmlDocument();
        doc.AppendChild(doc.CreateXmlDeclaration("1.0", null, "yes"));
        doc.AppendChild(Element(doc, root));
        return doc;
    }

    private static XmlElement Element(XmlDocument doc, Node node)
    {
        if (node.Tag is byte[]) throw new InvalidOperationException("Use a full document for binary attachments.");
        string name = node.Name.Length > 0 ? node.Name : node.Text;
        var ns = node.Namespace;
        if (ns?.Prefix is { Length: > 0 } prefix && name.StartsWith(prefix + ":", StringComparison.Ordinal))
            name = name[(prefix.Length + 1)..];
        if (!string.IsNullOrEmpty(ns?.Prefix) && string.IsNullOrEmpty(ns.URI_PREFIX))
            throw new InvalidDataException("A namespace prefix requires a URI.");
        var element = doc.CreateElement(ns?.Prefix ?? "", XmlConvert.EncodeLocalName(name), ns?.URI_PREFIX ?? "");
        // Keep an explicit empty text node for XmlNodeConverter and legacy JSON rough.
        element.InnerText = node.Value ?? "";
        foreach (var (key, value) in node.Attributes)
            if (value != null) element.SetAttribute(XmlConvert.EncodeLocalName(key), value);
        if (node.Text.StartsWith(name + " ", StringComparison.Ordinal))
            foreach (Match m in Regex.Matches(node.Text, """\s+(\w+)=['"]([^'"]*)['"]"""))
                element.SetAttribute(m.Groups[1].Value, m.Groups[2].Value);
        foreach (var child in node.Children) element.AppendChild(Element(doc, child));
        return element;
    }
}

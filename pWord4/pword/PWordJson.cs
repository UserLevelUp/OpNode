using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using pWordLib.dat;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;

namespace myPword
{
    public enum JsonExportFormat { Json, JsonRough }

    public static class PWordJson
    {
        public static string Serialize(pNode node, JsonExportFormat format = JsonExportFormat.Json)
        {
            if (format == JsonExportFormat.JsonRough)
            {
                // CallRecursive parses inline attributes and can change Text. Work on a copy.
                var copy = (pNode)node.Clone();
                return JsonConvert.SerializeXmlNode(copy.CallRecursive(copy), Newtonsoft.Json.Formatting.Indented, false);
            }

            var result = new JObject();
            if (node.Parent == null && node.Name == "MASTER" &&
                (node.Tag == null || node.Tag.Equals("") || node.Tag.Equals("MASTER")) &&
                node.getKeys().Count == 0 && node.Namespace == null)
                WriteChildren(result, node);
            else
                result.Add(Key(node), WriteValue(node));

            return result.ToString(Newtonsoft.Json.Formatting.Indented);
        }

        // Quote keys that would otherwise look like metadata, including the escape itself.
        private static string Key(pNode node)
        {
            string name = string.IsNullOrEmpty(node.Name) ? node.Text : node.Name;
            return name.Length > 0 && @"@#?\".Contains(name[0]) ? @"\" + name : name;
        }

        private static JToken WriteValue(pNode node)
        {
            var value = node.Tag == null ? JValue.CreateNull() : new JValue(node.Tag);
            if (node.Nodes.Count == 0 && node.getKeys().Count == 0 && node.Namespace == null)
                return value;

            var result = new JObject();
            foreach (string key in node.getKeys())
                result.Add("@" + key, node.getAttrValue(key));
            if (node.Namespace != null)
                result.Add("#namespace", JObject.FromObject(node.Namespace));
            if (node.Tag != null && !node.Tag.Equals(""))
                result.Add("#text", value);
            WriteChildren(result, node);
            return result;
        }

        private static void WriteChildren(JObject result, pNode parent)
        {
            var children = parent.Nodes.Cast<pNode>();
            var groups = children.GroupBy(Key).ToList();
            foreach (var group in groups)
            {
                result.Add(group.Key, group.Count() == 1
                    ? WriteValue(group.First())
                    : new JArray(group.Select(WriteValue)));
            }

            // Grouping A, B, A as { A: [...], B: ... } would lose the position of B.
            if (!children.SequenceEqual(groups.SelectMany(g => g)))
                result.Add("#order", new JArray(children.Select(Key)));
        }

        public static pNode[] Deserialize(string json)
        {
            // Json.NET's XML writer puts the declaration first. Read rough files with
            // its original XML converter, including any repeated XML property names.
            using (var probe = new JsonTextReader(new StringReader(json)))
            {
                if (probe.Read() && probe.TokenType == JsonToken.StartObject && probe.Read() &&
                    probe.TokenType == JsonToken.PropertyName && (string)probe.Value == "?xml")
                {
                    var settings = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };
                    var xml = JsonConvert.DeserializeObject<XmlDocument>(json, settings);
                    if (xml.DocumentElement == null)
                        throw new JsonReaderException("Missing XML root element.");
                    return new[] { ReadXmlNode(xml.DocumentElement) };
                }
            }

            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                var document = JObject.Load(reader, new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                });
                if (reader.Read())
                    throw new JsonReaderException("Unexpected content after the JSON object.");
                return ReadChildren(document);
            }
        }

        private static pNode[] ReadChildren(JObject obj)
        {
            var children = new List<pNode>();
            foreach (var property in obj.Properties())
            {
                string key = property.Name;
                if (key.StartsWith("@") || key == "#text" || key == "#namespace" || key == "#order")
                    continue;

                string name = key.StartsWith(@"\") ? key.Substring(1) : key;
                if (property.Value is JArray items)
                {
                    foreach (var item in items)
                        children.Add(ReadValue(name, item));
                }
                else
                    children.Add(ReadValue(name, property.Value));
            }

            if (!(obj["#order"] is JArray order))
                return children.ToArray();

            var queues = children.GroupBy(Key).ToDictionary(g => g.Key, g => new Queue<pNode>(g));
            if (order.Count != children.Count)
                throw new JsonReaderException("Incomplete sibling order.");
            var ordered = new List<pNode>();
            foreach (string key in order)
            {
                if (key == null || !queues.TryGetValue(key, out var queue) || queue.Count == 0)
                    throw new JsonReaderException("Invalid sibling order.");
                ordered.Add(queue.Dequeue());
            }
            return ordered.ToArray();
        }

        private static pNode ReadValue(string name, JToken value)
        {
            var node = new pNode(name);
            if (value is JObject obj)
            {
                node.Tag = (string)obj["#text"];
                node.Namespace = obj["#namespace"]?.ToObject<NameSpace>();
                foreach (var attr in obj.Properties().Where(p => p.Name.StartsWith("@")))
                    node.AddAttribute(attr.Name.Substring(1), (string)attr.Value);
                node.Nodes.AddRange(ReadChildren(obj));
            }
            else
                node.Tag = (string)value;
            return node;
        }

        private static pNode ReadXmlNode(XmlElement element)
        {
            var node = new pNode(XmlConvert.DecodeName(element.LocalName));
            if (element.Prefix.Length != 0)
                node.Namespace = new NameSpace { Prefix = element.Prefix, URI_PREFIX = element.NamespaceURI };
            foreach (XmlAttribute attr in element.Attributes)
                if (attr.Prefix != "xmlns")
                    node.AddAttribute(XmlConvert.DecodeName(attr.LocalName), attr.Value);

            // InnerText also includes every descendant. Only direct text belongs to this node.
            // The XML writer maps both missing and empty tags to "", historically imported as null.
            string text = string.Concat(element.ChildNodes.OfType<XmlText>().Select(t => t.Value));
            node.Tag = text.Length == 0 ? null : text;
            foreach (var child in element.ChildNodes.OfType<XmlElement>())
                node.Nodes.Add(ReadXmlNode(child));
            return node;
        }
    }
}

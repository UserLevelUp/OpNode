#nullable disable
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using System.IO;
using System.Linq;

namespace OpNode2.Tests
{
    [TestClass]
    public class PWordJsonTests
    {
        private static Node Node(string key, string value = null, params Node[] children)
        {
            var node = new Node(key) { Tag = value };
            node.Nodes.AddRange(children);
            return node;
        }

        [TestMethod]
        public void DefaultExportMatchesKeyedTreeAndRoundTripsMissingPaths()
        {
            var root = Node("MASTER", "MASTER",
                Node("life", "", Node("name", "life"),
                    Node("work", "", Node("name", "work"), Node("path")), Node("path", "C:\\life")));

            string json = PWordJson.Serialize(root);
            var expected = JObject.Parse(@"{
                'life': { 'name': 'life', 'work': { 'name': 'work', 'path': null }, 'path': 'C:\\life' }
            }");
            Assert.IsTrue(JToken.DeepEquals(expected, JObject.Parse(json)), json);
            Assert.AreEqual(json, PWordJson.Serialize(PWordJson.Deserialize(json).Single()));
            Assert.AreEqual("", root.Nodes[0].Tag);
        }

        [TestMethod]
        public void CleanLeavesPreserveNullEmptyWhitespaceAndLiteralStrings()
        {
            var root = Node("MASTER", "MASTER", Node("missing"), Node("empty", ""), Node("space", "  "),
                Node("literal", "null"), Node("date", "2024-01-02T03:04:05.000Z"), Node("quoted", "é\n\"\\"));
            string json = PWordJson.Serialize(root);
            var obj = JObject.Parse(json);
            Assert.AreEqual(JTokenType.Null, obj["missing"].Type);
            Assert.AreEqual("", (string)obj["empty"]);
            var imported = PWordJson.Deserialize(json);
            CollectionAssert.AreEqual(root.Nodes.Cast<Node>().Select(n => n.Tag).ToArray(),
                imported.Select(n => n.Tag).ToArray());
        }

        [TestMethod]
        // register: pword.interchange.order
        public void RepeatedKeysKeepAllValuesAndInterleavedSiblingOrder()
        {
            var root = Node("group", "own", Node("item", "same"), Node("other", "middle"),
                Node("item", "same"), Node("item"), Node("item", ""), Node("item", null, Node("nested", "ok")));
            root.AddAttribute("id", "42");
            string json = PWordJson.Serialize(root);
            var items = (JArray)JObject.Parse(json)["group"]["item"];
            Assert.AreEqual(5, items.Count);
            var copy = PWordJson.Deserialize(json).Single();
            Assert.AreEqual("42", copy.getAttrValue("id"));
            Assert.AreEqual("own", copy.Tag);
            Assert.AreEqual("other", copy.Nodes[1].Name);
            Assert.AreEqual("same", copy.Nodes[2].Tag);
            Assert.IsNull(copy.Nodes[3].Tag);
            Assert.AreEqual("", copy.Nodes[4].Tag);
            Assert.AreEqual("ok", copy.Nodes[5].Nodes[0].Tag);
            Assert.AreEqual(json, PWordJson.Serialize(copy));
        }

        [TestMethod]
        public void SelectedSubtreeAndLiteralMetadataNamesRemainData()
        {
            var selected = Node("MASTER", "original", new Node("child", "value"), Node("#text", "text"),
                Node("@key", "value"), Node("?xml", "literal"), Node("a / b", "data"), Node(@"\name", "name"));
            Node("MASTER", "MASTER", selected);
            var json = PWordJson.Serialize(selected);
            var copy = PWordJson.Deserialize(json).Single();
            Assert.AreEqual("MASTER", copy.Name);
            Assert.AreEqual("original", copy.Tag);
            CollectionAssert.AreEqual(selected.Nodes.Cast<Node>().Select(n => n.Name).ToArray(),
                copy.Nodes.Cast<Node>().Select(n => n.Name).ToArray());
            Assert.AreEqual("value", copy.Nodes[0].Tag);
            Assert.AreEqual(json, PWordJson.Serialize(copy));
        }

        [TestMethod]
        public void RoughMatchesExistingXmlSerializerAndRetainsMasterAndRepeatedValues()
        {
            var root = Node("MASTER", "MASTER", Node("life", "", Node("item", "one"),
                Node("item", "one"), Node("item", "two"), Node("missing"), Node("empty", "")));
            string expected = JsonConvert.SerializeXmlNode(root.CallRecursive(root), Formatting.Indented, false);
            string json = PWordJson.Serialize(root, JsonExportFormat.JsonRough);
            Assert.AreEqual(expected, json);
            var obj = JObject.Parse(json);
            Assert.AreEqual("1.0", (string)obj["?xml"]["@version"]);
            Assert.AreEqual("", (string)obj["MASTER"]["life"]["#text"]);
            var copy = PWordJson.Deserialize(json).Single();
            Assert.AreEqual("MASTER", copy.Name);
            Assert.AreEqual("MASTER", copy.Tag);
            var life = (Node)copy.Nodes[0];
            CollectionAssert.AreEqual(new object[] { "one", "one", "two", null, null },
                life.Nodes.Cast<Node>().Select(n => n.Tag).ToArray());
            Assert.AreEqual(json, PWordJson.Serialize(copy, JsonExportFormat.JsonRough));
        }

        [TestMethod]
        public void LegacyImportKeepsOwnTextAttributesAndNamespacedChildren()
        {
            const string json = @"{ '?xml': { '@version':'1.0', '@standalone':'yes' },
                'group': { '@id':'42', '#text':'A', 'item':['B','B'],
                    'ns:label': { '@xmlns:ns':'urn:test', '#text':'C' } } }";
            var root = PWordJson.Deserialize(json).Single();
            Assert.AreEqual("A", root.Tag);
            Assert.AreEqual("42", root.getAttrValue("id"));
            Assert.AreEqual(3, root.Nodes.Count);
            var label = (Node)root.Nodes[2];
            Assert.AreEqual("label", label.Name);
            Assert.AreEqual("ns", label.Namespace.Prefix);
            Assert.AreEqual("urn:test", label.Namespace.URI_PREFIX);
            Assert.AreEqual("C", label.Tag);
            string expected = JsonConvert.SerializeXmlNode(root.CallRecursive(root), Formatting.Indented, false);
            Assert.AreEqual(expected, PWordJson.Serialize(root, JsonExportFormat.JsonRough));
        }

        [TestMethod]
        public void RoughEmptyLeavesMatchHistoricalXmlImportWhileCleanKeepsEmptyString()
        {
            var root = Node("root", "A", Node("missing"), Node("empty", ""), Node("child", "B"));
            string rough = PWordJson.Serialize(root, JsonExportFormat.JsonRough);
            var legacy = new System.Xml.XmlDocument();
            legacy.LoadXml(JsonConvert.DeserializeXmlNode(rough).InnerXml);
            Assert.IsNull(legacy.SelectSingleNode("/root/missing").FirstChild);
            Assert.IsNull(legacy.SelectSingleNode("/root/empty").FirstChild);
            var copy = PWordJson.Deserialize(rough).Single();
            Assert.IsNull(copy.Nodes[0].Tag);
            Assert.IsNull(copy.Nodes[1].Tag);
            Assert.AreEqual("A", copy.Tag);
            Assert.AreEqual("B", copy.Nodes[2].Tag);
            Assert.AreEqual(rough, PWordJson.Serialize(copy, JsonExportFormat.JsonRough));
            Assert.AreEqual("", PWordJson.Deserialize(PWordJson.Serialize(root)).Single().Nodes[1].Tag);
        }

        [TestMethod]
        public void RoughExportDoesNotMutateInlineAttributesOnLiveNodes()
        {
            var child = Node("item", "value");
            child.Text = "item id='42'";
            var root = Node("root", null, child);
            var json = PWordJson.Serialize(root, JsonExportFormat.JsonRough);
            Assert.AreEqual("42", (string)JObject.Parse(json)["root"]["item"]["@id"]);
            Assert.AreEqual("item id='42'", child.Text);
            Assert.AreEqual(0, child.getKeys().Count);
        }

        private static void AssertSameTree(Node expected, Node actual, string position)
        {
            Assert.AreEqual(expected.Name, actual.Name, position + " name");
            Assert.AreEqual(expected.Tag, actual.Tag, position + " value");
            CollectionAssert.AreEqual(expected.getKeys().ToArray(), actual.getKeys().ToArray(), position + " attributes");
            foreach (var key in expected.getKeys())
                Assert.AreEqual(expected.getAttrValue(key), actual.getAttrValue(key), position + " @" + key);

            Assert.AreEqual(expected.Nodes.Count, actual.Nodes.Count, position + " child count");
            for (int i = 0; i < expected.Nodes.Count; i++)
                AssertSameTree((Node)expected.Nodes[i], (Node)actual.Nodes[i], position + "/" + i);
        }

        [DataTestMethod]
        [DataRow(JsonExportFormat.Json)]
        [DataRow(JsonExportFormat.JsonRough)]
        public void FileRoundTripPreservesEveryChildInOrder(JsonExportFormat format)
        {
            var root = Node("life", "parent",
                Node("name", "life"),
                Node("group", "one", Node("0item", "first"), Node("0item", "first"), Node("path")),
                Node("group", "two", Node("name", "second"), Node("sub", "inner",
                    Node("path", "C:\\test & <tag>"), Node("date", "2025-01-01T00:00:00.000Z"))),
                Node("path", "last"));
            root.AddAttribute("id", "01");
            string file = Path.Combine(AppContext.BaseDirectory, System.Guid.NewGuid() + ".json");
            try
            {
                File.WriteAllText(file, PWordJson.Serialize(root, format));
                var imported = PWordJson.Deserialize(File.ReadAllText(file)).Single();
                AssertSameTree(root, imported, "root");
                Assert.AreEqual(File.ReadAllText(file), PWordJson.Serialize(imported, format));
            }
            finally
            {
                File.Delete(file);
            }
        }

        [TestMethod]
        public void RoughFileConvertsToCleanWithoutLosingDigitLeadingKeysOrSiblingOrder()
        {
            const string rough = @"{ '?xml': { '@version': '1.0' }, 'MASTER': { '#text':'MASTER',
                'life': { '#text':'', 'name':'life', '0key': { '#text':'', 'name':'0key', 'path':'' }, 'path':'end' }
            }}";
            var expected = Node("life", null, Node("name", "life"),
                Node("0key", null, Node("name", "0key"), Node("path")), Node("path", "end"));
            var master = PWordJson.Deserialize(rough).Single();
            string clean = PWordJson.Serialize(master);
            AssertSameTree(expected, PWordJson.Deserialize(clean).Single(), "life");
        }

        [TestMethod]
        public void LegacyImportReadsRepeatedPropertiesInFileOrder()
        {
            const string json = @"{ '?xml': { '@version':'1.0' },
                'root': { 'item':'A', 'other':'B', 'item':'C' } }";
            var expected = Node("root", null, Node("item", "A"), Node("other", "B"), Node("item", "C"));
            AssertSameTree(expected, PWordJson.Deserialize(json).Single(), "root");
            AssertSameTree(expected, PWordJson.Deserialize(PWordJson.Serialize(expected)).Single(), "root");
        }

        [TestMethod]
        public void InterleavedSiblingsKeepExactOrderInCleanAndLegacyGroupingInRough()
        {
            var root = Node("root", null, Node("item", "A"), Node("other", "B"), Node("item", "C"));
            AssertSameTree(root, PWordJson.Deserialize(PWordJson.Serialize(root)).Single(), "root");

            // The legacy format has no way to tell A,B,C from A,C,B once the two items are grouped.
            var rough = PWordJson.Serialize(root, JsonExportFormat.JsonRough);
            Assert.AreEqual(JsonConvert.SerializeXmlNode(root.CallRecursive(root), Formatting.Indented, false), rough);
            var grouped = Node("root", null, Node("item", "A"), Node("item", "C"), Node("other", "B"));
            AssertSameTree(grouped, PWordJson.Deserialize(rough).Single(), "root");
        }
    }
}


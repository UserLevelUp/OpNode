using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class InterchangeTests
{
    // register: pword.interchange.order
    [DataTestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    [DataRow(5)]
    [DataRow(6)]
    public void CompareLegacyOutputsAndImports(int index)
    {
        string path = Path.Combine(AppContext.BaseDirectory,"fixtures","legacy-json.json");
        var fixture = JArray.Parse(File.ReadAllText(path))[index];
        var node = PWordJson.Deserialize((string)fixture["input"]!).Single();
        if ((bool)fixture["attachment"]!) node.Nodes[0].Tag = new byte[]{0,255,44};
        foreach (var fmt in Enum.GetValues<JsonExportFormat>())
        {
            string key = fmt == JsonExportFormat.Json ? "clean" : "rough";
            if (fixture[key]!.Type == JTokenType.Null)
            {
                // The legacy XML converter rejects binary values and reserved metadata names.
                if (index == 5) Assert.ThrowsException<InvalidDataException>(() => PWordJson.Serialize(node,fmt));
                else Assert.ThrowsException<InvalidOperationException>(() => PWordJson.Serialize(node,fmt));
                continue;
            }
            var actual = PWordJson.Serialize(node,fmt);
            Assert.AreEqual((string?)fixture[key], actual);
            Assert.AreEqual((string?)fixture[key+"Back"], PWordJson.Serialize(PWordJson.Deserialize(actual).Single()));
        }
    }
}

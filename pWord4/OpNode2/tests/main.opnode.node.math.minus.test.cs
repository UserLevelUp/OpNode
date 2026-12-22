using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MinusTests
{
    [DataTestMethod]
    [DataRow("8,2", "6")]
    [DataRow("2,8", "-6")]
    [DataRow("-8,-2", "-6")]
    [DataRow("8,-2", "10")]
    [DataRow("-8,2", "-10")]
    [DataRow("0,8", "-8")]
    [DataRow("8,0", "8")]
    [DataRow("8,8", "0")]
    [DataRow("0", "0")]
    [DataRow("-5", "-5")]
    [DataRow("5", "5")]
    [DataRow("10,2,5", "3")]
    [DataRow("8.5,0.25,1", "7.25")]
    [DataRow("bad,8,bad,2", "6")]
    [DataRow("bad", "0")]
    [DataRow("", "0")]
    public void FirstNumericOperandStartsDifference(string operands, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var parent = new Node("result") { Operation = Operation.Subtract };
            foreach (string operand in operands.Split(',',StringSplitOptions.RemoveEmptyEntries))
                parent.Nodes.Add(new Node("operand",operand));
            parent.Recalculate();
            Assert.AreEqual(decimal.Parse(expected),decimal.Parse(parent.Value!));
            Assert.AreEqual(operands.Contains("bad"), parent.ErrorString != null);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [TestMethod]
    public void StoredLegacyResultIsPreservedUntilRecalculated()
    {
        var book = new Workbook();
        var node = new Node("difference","-10.0"){ Operation = Operation.Subtract };
        node.Nodes.AddRange([new Node("z","8"),new Node("a","2")]);
        book.Current.Root.Nodes.Add(node);
        using var file = new MemoryStream();
        Pwd.Write(book,file);
        file.Position = 0;
        var loaded = Pwd.Read(file).Current.Root.getChild(0)!;
        Assert.AreEqual("-10.0",loaded.Value);
        Assert.AreEqual(Operation.Subtract,loaded.Operation);
        loaded.getChild(1)!.RecalculatePath();
        Assert.AreEqual("6",loaded.Value);
    }
}

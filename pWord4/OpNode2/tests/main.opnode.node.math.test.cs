using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MathTests
{
    [DataTestMethod]
    [DataRow(Operation.Sum, 10)]
    [DataRow(Operation.Subtract, 6)]
    [DataRow(Operation.Divide, 4)]
    [DataRow(Operation.Multiply, 16)]
    [DataRow(Operation.Min, 2)]
    [DataRow(Operation.Max, 8)]
    [DataRow(Operation.Average, 5)]
    public void DecimalOperations(Operation operation, int expected)
    {
        var n = new Node("op") { Operation = operation };
        n.Nodes.AddRange([new Node("a","8"),new Node("b","2"),new Node("c","n/a")]);
        n.Recalculate();
        Assert.AreEqual((decimal)expected, decimal.Parse(n.Value!));
        Assert.IsNotNull(n.ErrorString);
    }

    [DataTestMethod]
    [DataRow(Operation.Sin)]
    [DataRow(Operation.Cos)]
    [DataRow(Operation.Tan)]
    public void TrigMultipliesRadians(Operation op)
    {
        var n = new Node("op") { Operation = op };
        n.Nodes.AddRange([new Node("a","1"),new Node("b","2")]);
        n.Recalculate();
        Func<double,double> f = op switch {
            Operation.Sin => Math.Sin, Operation.Cos => Math.Cos, _ => Math.Tan
        };
        Assert.AreEqual(f(1) * f(2), double.Parse(n.Value!), 1e-12);
    }

    [TestMethod]
    public void OnlyEditedBranchAndAncestorsRecalculate()
    {
        var root = new Node("root"){ Operation = Operation.Sum };
        var saved = new Node("stored","10") { Operation = Operation.Average };
        saved.Nodes.AddRange([new Node("x","8"),new Node("y","2")]);
        var edit = new Node("other","4");
        root.Nodes.AddRange([saved,edit]);
        edit.RecalculatePath();
        Assert.AreEqual("10",saved.Value);
        Assert.AreEqual(14m,decimal.Parse(root.Value!));
        saved.getChild(0)!.RecalculatePath();
        Assert.AreEqual(5m,decimal.Parse(saved.Value!));
        Assert.AreEqual(9m,decimal.Parse(root.Value!));
    }

    [TestMethod]
    public void RecalculateFromLeaves()
    {
        var sum = new Node("sum") { Operation = Operation.Sum };
        var quotient = new Node("q") { Operation = Operation.Divide };
        quotient.Nodes.AddRange([new Node("x","10"),new Node("y","0")]);
        sum.Nodes.AddRange([quotient, new Node("item","4")]);
        sum.Recalculate();
        Assert.AreEqual("Infinity", quotient.Value);
        quotient.getChild(1)!.Value = "2";
        sum.Recalculate();
        Assert.AreEqual(9m, decimal.Parse(sum.Value!));
        Assert.IsNull(sum.ErrorString);
        quotient.Operation = Operation.None;
        quotient.Value = "6";
        sum.Recalculate();
        Assert.AreEqual(10m, decimal.Parse(sum.Value!));
    }
}

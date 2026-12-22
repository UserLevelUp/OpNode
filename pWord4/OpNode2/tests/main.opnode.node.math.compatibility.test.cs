using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpNode2Lib;

namespace OpNode2.Tests;

[TestClass]
public class MathCompatibilityTests
{
    // register: pword.evaluation.children
    [TestMethod]
    public void LegacyFixturesAndCorrectedStatistics()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            int matched = 0, adjusted = 0, minus = 0;
            foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory,"fixtures","legacy-math.txt")))
            {
                var row = line.Split(" = ");
                var inputs = row[0].Split(' ');
                var op = Enum.Parse<Operation>(inputs[0]);
                var n = new Node("total") { Operation = op };
                foreach (var s in inputs[1].Split(',',StringSplitOptions.RemoveEmptyEntries))
                    n.Nodes.Add(new Node("item",s));
                n.Recalculate();
                if (op == Operation.Subtract)
                {
                    // Keep the legacy baseline independent of the corrected calculation.
                    var numbers = n.Children.Select(c => c.Value).Where(s => decimal.TryParse(s,out _))
                        .Select(s => decimal.Parse(s!)).ToArray();
                    Assert.AreEqual(-numbers.Sum(), decimal.Parse(row[1]), line);
                    Assert.AreEqual(numbers.FirstOrDefault() - numbers.Skip(1).Sum(),decimal.Parse(n.Value!),line);
                    minus++;
                }
                else if (op is Operation.Min or Operation.Max or Operation.Average)
                {
                    decimal[] numbers = n.Children.Select(c => c.Value).Where(s => decimal.TryParse(s,out _))
                        .Select(s => decimal.Parse(s!)).DefaultIfEmpty().ToArray();
                    decimal expected = op == Operation.Average ? numbers.Average() :
                        op == Operation.Min ? numbers.Min() : numbers.Max();
                    Assert.AreEqual(expected,decimal.Parse(n.Value!),line);
                    if (decimal.Parse(row[1]) != expected) adjusted++;
                }
                else
                {
                    Assert.AreEqual(row[1],n.Value,line);
                    matched++;
                }
            }
            Assert.AreEqual(54,matched);
            Assert.AreEqual(9,minus);
            // Six averages, six positive minima, one negative maximum.
            Assert.AreEqual(13,adjusted);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }
}

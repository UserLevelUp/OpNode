using System.Globalization;

namespace OpNode2Lib;

public enum Operation { None, Divide, Multiply, Subtract, Sum, Sin, Cos, Tan, Average, Min, Max }

public static class Evaluation
{
    // Visit a node once, after all operands. The UI invokes this on edits, never on file open.
    public static void Recalculate(this Node node)
    {
        foreach (var child in node.Children) child.Recalculate();
        Evaluate(node);
    }

    // publish: pword.evaluation.children
    // Unrelated edits must not rewrite stored legacy statistics in a different branch.
    public static void RecalculatePath(this Node changed)
    {
        for (Node? n = changed; n != null; n = n.Parent as Node) Evaluate(n);
    }

    private static void Evaluate(Node node)
    {
        node.ErrorString = null;
        if (node.Operation == Operation.None) return;
        if (node.Tag is byte[]) throw new InvalidOperationException("Remove the attachment before calculating.");
        try
        {
            node.Value = Calculate(node);
        }
        catch (OverflowException)
        {
            node.Value = decimal.MaxValue.ToString(CultureInfo.CurrentCulture);
            node.ErrorString = "Numeric overflow";
        }
    }

    private static string Calculate(Node node)
    {
        var op = node.Operation;
        var children = node.Children.ToArray();
        bool trig = op is Operation.Sin or Operation.Cos or Operation.Tan;
        double product = 0;
        decimal total = 0.0m;
        int count = 0;
        for (int i = 0; i < children.Length; i++)
        {
            if (trig && double.TryParse(children[i].Value, out double angle))
            {
                double factor = op switch {
                    Operation.Sin => Math.Sin(angle), Operation.Cos => Math.Cos(angle), _ => Math.Tan(angle)
                };
                product = i == 0 ? factor : product * factor;
            }
            else if (!trig && decimal.TryParse(children[i].Value, out decimal x))
            {
                if (op == Operation.Divide && i != 0 && x == 0) return "Infinity";
                total = op switch {
                    Operation.Divide => i == 0 ? x : total / x,
                    Operation.Multiply => i == 0 ? x : total * x,
                    // Minus starts with the first numeric child, in stored sibling order.
                    Operation.Subtract => count == 0 ? x : total - x,
                    Operation.Min => count == 0 ? x : Math.Min(total, x),
                    Operation.Max => count == 0 ? x : Math.Max(total, x),
                    _ => total + x
                };
                count++;
            }
            else
            {
                if (i == 0 && op is Operation.Divide or Operation.Multiply) total = 0m;
                node.ErrorString = "Non-numeric operand at child " + (i + 1);
            }
        }
        if (op == Operation.Average && count > 0) total /= count;
        // .NET Framework used 15 significant digits and displayed negative zero as 0.
        if (trig) return product == 0 ? "0" : product.ToString("G15", CultureInfo.CurrentCulture);
        return total.ToString(CultureInfo.CurrentCulture);
    }
}

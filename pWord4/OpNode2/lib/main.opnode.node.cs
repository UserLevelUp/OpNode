using System.Xml;

namespace OpNode2Lib;

public sealed record NameSpace(string? Prefix = null, string? Suffix = null,
    string? URI_PREFIX = null, string? URI_SUFFIX = null);

// The TreeNode collection is the authoritative sibling order. A display label is not the key.
public sealed class Node : TreeNode
{
    public Node(string key = "", string? value = null) : base(key) { Name = key; Tag = value; }
    public string? Value { get => Tag as string; set => Tag = value; }
    public bool IsPassword { get; set; }
    public bool Sensitive => IsPassword || Name.Equals("password", StringComparison.OrdinalIgnoreCase);
    public string? AttachmentName { get; set; }
    public NameSpace? Namespace { get; set; }
    public SortedList<string, string?> Attributes { get; } = new();
    public Operation Operation { get; set; }
    public string? ErrorString { get; internal set; }
    public IEnumerable<Node> Children => Nodes.Cast<Node>();
    public static Node Master() => new("MASTER", "MASTER");

    // Deliberately pWord's editor rules. Imported keys may use a wider alphabet.
    const string Forbidden = "!@#$%^&*()+=[]{}|\\;:'\",<>/?";
    public static bool IsValidXmlName(string? name)
    {
        if (string.IsNullOrEmpty(name) || char.IsDigit(name[0]) || name.Contains(' ')) return false;
        var colon = name.IndexOf(':');
        if (colon > 0 && name[..colon] is not ("ns" or "prefix")) return false;
        var local = name[(colon + 1)..];
        return colon != 0 && local.Length > 0 && !local.Any(Forbidden.Contains);
    }

    public void setName(string key)
    {
        if (!IsValidXmlName(key))
            key = new string(key.Where(c => c != ' ' && !Forbidden.Contains(c)).SkipWhile(char.IsDigit).ToArray());
        Name = key.Length == 0 ? Guid.NewGuid().ToString() : key;
    }

    public string getName() => Name;
    public string getValue() => Value ?? "";
    public Node? getChild(int i) => i >= 0 && i < Nodes.Count ? (Node)Nodes[i] : null;
    public bool hasName(string key) => Children.Any(n => n.Name == key);
    public IList<string> getKeys() => Attributes.Keys;
    public string? getAttrValue(string key) => Attributes.TryGetValue(key, out var v) ? v : null;
    public void AddAttribute(string key, string? value) => Attributes.Add(key, value);
    public void DeleteAttribute(string key) => Attributes.Remove(key);
    public XmlDocument CallRecursive(Node root) => NodeXml.Document(root);

    public IEnumerable<Node> Walk() => Children.SelectMany(child => child.Walk()).Prepend(this);
    public IEnumerable<Node> Find(string term) => Walk().Where(n =>
        n.Text.Contains(term) || n.Name.Contains(term) || n.Value?.Contains(term) == true ||
        n.Attributes.ContainsKey(term) || n.Attributes.ContainsValue(term));

    public override object Clone()
    {
        var copy = new Node(Name, Value) {
            Text = Text, IsPassword = IsPassword, AttachmentName = AttachmentName, Namespace = Namespace,
            Operation = Operation, Checked = Checked, ToolTipText = ToolTipText
        };
        if (Tag is byte[] bytes) copy.Tag = bytes.ToArray();
        foreach (var pair in Attributes) copy.AddAttribute(pair.Key, pair.Value);
        foreach (var child in Children) copy.Nodes.Add((Node)child.Clone());
        return copy;
    }
}



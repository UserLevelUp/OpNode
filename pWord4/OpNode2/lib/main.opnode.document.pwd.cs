using System.Formats.Nrbf;

namespace OpNode2Lib;

// consumer: pword.storage.masters
// Decode inert records only. Never load an assembly, resolve a type, or execute a callback from a file.
public static partial class Pwd
{
    private static InvalidDataException Invalid() => new("Unsupported or malformed pWord document.");
    private static T[] ArrayOf<T>(ArrayRecord? item, int max = 200_001)
    {
        if (item is not SZArrayRecord<T> a || a.Length > max) throw Invalid();
        return a.GetArray()!;
    }

    public static Workbook Read(Stream stream)
    {
        if (stream.CanSeek && stream.Length > 128 * 1024 * 1024) throw Invalid();
        if (NrbfDecoder.Decode(stream) is not ClassRecord list ||
            list.TypeName.FullName != "System.Collections.ArrayList") throw Invalid();
        var items = ArrayOf<SerializationRecord>(list.GetArrayRecord("_items"));
        int size = list.GetInt32("_size");
        if (size < 3 || size > items.Length || (items[0] as PrimitiveTypeRecord)?.Value is not int count ||
            count != (size - 1) / 2 || size % 2 == 0) throw Invalid();
        var masters = new List<Master>();
        var visited = new HashSet<ClassRecord>();
        for (int i = 1; i < size; i += 2)
        {
            if ((items[i] as PrimitiveTypeRecord)?.Value is not string title ||
                items[i + 1] is not ClassRecord root) throw Invalid();
            masters.Add(new Master(title, ReadNode(root, visited, 0)));
        }
        return new Workbook(masters);
    }

    private static object? Field(ClassRecord rec, string key) => rec.HasMember(key) ? rec.GetRawValue(key) : null;
    private static Node ReadNode(ClassRecord data, HashSet<ClassRecord> visited, int depth)
    {
        if (depth > 256 || !visited.Add(data) || visited.Count > 100_000 ||
            data.TypeName.FullName is not ("pWordLib.dat.pNode" or "System.Windows.Forms.TreeNode")) throw Invalid();
        var label = data.GetString("Text") ?? "";
        var key = Field(data, "Name") as string;
        var node = new Node(string.IsNullOrEmpty(key) ? label : key) {
            Text = label, IsPassword = Field(data, "IsPassword") is true, Checked = Field(data, "IsChecked") is true,
            ToolTipText = Field(data, "ToolTipText") as string ?? "",
            AttachmentName = Field(data, "AttachmentName") as string
        };
        node.Tag = Field(data, "UserData") switch {
            null => null, string text => text, ArrayRecord a => ArrayOf<byte>(a, 64 * 1024 * 1024),
            _ => throw new InvalidDataException("Unsupported node payload.")
        };
        if (Field(data, "namespace") is ClassRecord ns)
        {
            string? Part(string key) => Field(ns, "<" + key + ">k__BackingField") as string;
            node.Namespace = new(Part("Prefix"), Part("Suffix"), Part("URI_PREFIX"), Part("URI_SUFFIX"));
        }
        if (Field(data, "attributes") is ClassRecord attrs)
        {
            int size = attrs.GetInt32("_size");
            var keys = ArrayOf<string>(attrs.GetArrayRecord("keys"));
            var values = ArrayOf<string>(attrs.GetArrayRecord("values"));
            if (size < 0 || size > keys.Length || size > values.Length) throw Invalid();
            for (int i = 0; i < size; i++) node.AddAttribute(keys[i], values[i]);
        }
        if (Field(data, "operations") is ClassRecord ops)
        {
            int count = ops.GetInt32("_size");
            if (count is < 0 or > 1) throw Invalid();
            if (count == 1)
            {
                var values = ArrayOf<SerializationRecord>(ops.GetArrayRecord("_items"));
                if (values.FirstOrDefault() is not ClassRecord op ||
                    !Enum.TryParse<Operation>(op.TypeName.Name, out var mode) || !Enum.IsDefined(mode)) throw Invalid();
                node.Operation = mode;
            }
        }
        int children = data.GetInt32("ChildCount");
        if (children < 0 || children > 100_000) throw Invalid();
        for (int i = 0; i < children; i++)
            node.Nodes.Add(ReadNode(data.GetClassRecord("children" + i) ?? throw Invalid(), visited, depth + 1));
        return node;
    }
}


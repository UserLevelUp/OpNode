using System.Text;

namespace OpNode2Lib;

public static partial class Pwd
{
    // publish: pword.storage.masters
    // Only the known pWord schema. No runtime type or assembly names are taken from input.
    public static void Write(Workbook book, Stream output)
    {
        if (book.ContainsPasswords) throw new InvalidOperationException("Use a protected document for passwords.");
        WritePayload(book, output);
    }

    internal static void WritePayload(Workbook book, Stream output)
    {
        int total = 0;
        foreach (var master in book.Masters)
            foreach (var node in master.Root.Walk())
                if (++total > 100_000 || node.Level > 256 || node.Attributes.Count > 200_001 ||
                    node.Tag is byte[] { Length: > 64 * 1024 * 1024 }) throw Invalid();
        using var binary = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true);
        new LegacyWriter(binary).Write(book);
        if (output.CanSeek && output.Length > 128 * 1024 * 1024)
            throw new InvalidDataException("Document exceeds 128 MiB.");
    }

    private sealed class LegacyWriter(BinaryWriter b)
    {
        const string Library = "pWordLib, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
        const string Framework = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        const string Str = "[System.String, mscorlib" + Framework + "]";
        const string Operations = "System.Collections.Generic.List`1[[pWordLib.dat.IOperate, " + Library + "]]";
        const string Attributes = "System.Collections.Generic.SortedList`2[" + Str + "," + Str + "]";
        const string Comparer = "System.Collections.Generic.GenericComparer`1[" + Str + "]";
        int nextId = 4;
        readonly Queue<Action> pending = new();

        // NRBF RecordTypeEnumeration values
        enum Record : byte { Header = 0, SystemClass = 4, Class = 5, String = 6, Array = 7,
            Primitive = 8, Reference = 9, Null = 10, End = 11, Library = 12,
            Bytes = 15, Objects = 16, Strings = 17 }
        void Start(Record type, int id) { b.Write((byte)type); b.Write(id); }

        public void Write(Workbook book)
        {
            Start(Record.Header, 1); b.Write(-1); b.Write(1); b.Write(0);
            Start(Record.Library, 2); b.Write(Library);
            Start(Record.Library, 3); b.Write("System" + Framework);
            int n = 1 + 2 * book.Masters.Count;
            Class(1, "System.Collections.ArrayList", 0, new() {
                ["_items"] = (Action<int>)(id => {
                    Start(Record.Objects, id); b.Write(n);
                    b.Write((byte)Record.Primitive); b.Write((byte)8); b.Write(book.Masters.Count);
                    foreach (var m in book.Masters) { Value(m.Title); Value((Action<int>)(i => Tree(i, m.Root))); }
                }), ["_size"] = n, ["_version"] = n
            });
            while (pending.TryDequeue(out var write)) write();
            b.Write((byte)Record.End);
        }

        // Primitive members are inline. Strings are object records. All other fields use references.
        void Class(int id, string name, int assembly, Dictionary<string, object?> fields)
        {
            Start(assembly == 0 ? Record.SystemClass : Record.Class, id);
            b.Write(name); b.Write(fields.Count);
            foreach (string key in fields.Keys) b.Write(key);
            foreach (var v in fields.Values) b.Write((byte)(v is int or bool ? 0 : v is string ? 1 : 2));
            foreach (var v in fields.Values)
                if (v is int or bool) b.Write((byte)(v is int ? 8 : 1));
            if (assembly != 0) b.Write(assembly);
            foreach (var v in fields.Values) Value(v);
        }

        void Value(object? value)
        {
            switch (value)
            {
                case null: b.Write((byte)Record.Null); break;
                case bool flag: b.Write(flag); break;
                case int num: b.Write(num); break;
                case string text: Start(Record.String, nextId++); b.Write(text); break;
                case byte[] bytes:
                    Value((Action<int>)(i => {
                        Start(Record.Bytes, i); b.Write(bytes.Length); b.Write((byte)2); b.Write(bytes);
                    })); break;
                case Action<int> write:
                    int id = nextId++;
                    Start(Record.Reference, id);
                    pending.Enqueue(() => write(id)); break;
                default: throw Invalid();
            }
        }

        Action<int> Strings(IEnumerable<string?> values) => id => {
            var items = values.ToArray();
            Start(Record.Strings, id); b.Write(items.Length);
            foreach (var value in items) Value(value);
        };

        void Tree(int id, Node node)
        {
            if (node.Tag is not (null or string or byte[])) throw Invalid();
            var fields = new Dictionary<string, object?> {
                ["operations"] = (Action<int>)(i => WriteOperations(i, node.Operation)),
                ["namespace"] = node.Namespace is not { } ns ? null : (Action<int>)(i =>
                    Class(i, "pWordLib.dat.NameSpace", 2, new() {
                        ["<Prefix>k__BackingField"] = ns.Prefix, ["<Suffix>k__BackingField"] = ns.Suffix,
                        ["<URI_PREFIX>k__BackingField"] = ns.URI_PREFIX, ["<URI_SUFFIX>k__BackingField"] = ns.URI_SUFFIX
                    })),
                ["attributes"] = (Action<int>)(i => Class(i, Attributes, 3, new() {
                    ["keys"] = Strings(node.Attributes.Keys), ["values"] = Strings(node.Attributes.Values),
                    ["_size"] = node.Attributes.Count, ["version"] = 0,
                    ["comparer"] = (Action<int>)(j => Class(j, Comparer, 0, new())),
                    ["keyList"] = null, ["valueList"] = null
                })),
                ["Text"] = node.Text, ["ToolTipText"] = node.ToolTipText, ["Name"] = node.Name,
                ["IsChecked"] = node.Checked, ["ImageIndex"] = -1, ["ImageKey"] = "",
                ["SelectedImageIndex"] = -1, ["SelectedImageKey"] = "", ["ChildCount"] = node.Nodes.Count
            };
            int index = 0;
            foreach (var child in node.Children)
                fields["children" + index++] = (Action<int>)(i => Tree(i, child));
            if (node.IsPassword) fields["IsPassword"] = true;
            if (node.Tag != null) fields["UserData"] = node.Tag;
            if (node.AttachmentName != null) fields["AttachmentName"] = node.AttachmentName;
            Class(id, "pWordLib.dat.pNode", 2, fields);
        }

        void WriteOperations(int id, Operation op)
        {
            int count = op == Operation.None ? 0 : 1;
            Class(id, Operations, 0, new() {
                ["_size"] = count, ["_version"] = 0,
                ["_items"] = (Action<int>)(i => {
                    Start(Record.Array, i);
                    b.Write((byte)0); b.Write(1); b.Write(count); // Single dimension
                    b.Write((byte)4); b.Write("pWordLib.dat.IOperate"); b.Write(2);
                    if (count == 0) return;
                    string group = op switch {
                        Operation.Subtract or Operation.Sum => "Math",
                        Operation.Min or Operation.Max or Operation.Average => "Math.Statistics",
                        _ => "math"
                    };
                    Value((Action<int>)(j => Class(j, $"pWordLib.dat.{group}.{op}", 2,
                        new() { ["Operator+changed"] = false, ["Operator+symbol"] = null })));
                })
            });
        }
    }
}


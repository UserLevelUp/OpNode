namespace OpNode2Lib;

public sealed record Master(string Title, Node Root);

public sealed class Workbook
{
    readonly List<Master> masters;
    public IReadOnlyList<Master> Masters => masters;
    public int Index { get; private set; }
    public Master Current => masters[Index];
    public event EventHandler? Changed;

    public Workbook() : this([new Master("MASTER", Node.Master())]) { }
    public Workbook(IEnumerable<Master> items, int index = 0)
    {
        masters = items.ToList();
        if (index < 0 || index >= masters.Count) throw new InvalidDataException("A master is required.");
        Index = index;
    }

    public void Move(int direction)
    {
        int next = Math.Clamp(Index + direction, 0, masters.Count - 1);
        if (next == Index) return;
        Index = next;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Add(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        masters.Add(new Master(title, Node.Master()));
        Move(masters.Count);
    }

    public void Rename(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        masters[Index] = Current with { Title = title };
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Delete()
    {
        if (masters.Count == 1) throw new InvalidOperationException("Keep at least one master.");
        masters.RemoveAt(Index);
        Index = Math.Min(Index, masters.Count - 1);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Workbook Copy() => new(masters.Select(m => new Master(m.Title, (Node)m.Root.Clone())), Index);

    public static Workbook Open(string path)
    {
        using var file = File.OpenRead(path);
        return Pwd.Read(file);
    }

    public bool ContainsPasswords => masters.Any(m => m.Root.Walk().Any(n => n.Sensitive));

    public void Save(string path, bool replace = false)
    {
        AtomicSave(path, replace, stream => Pwd.Write(this, stream));
    }

    internal static void AtomicSave(string path, bool replace, Action<FileStream> write)
    {
        var temp = Path.GetFullPath(path) + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (file) write(file);
            File.Move(temp, path, replace);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}



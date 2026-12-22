using System.Diagnostics;
using System.Xml;
using System.Xml.Xsl;
using OpNode2Lib;

namespace OpNode2;

internal sealed partial class MainForm
{
    enum Format { Json, Rough, Xml, Transform }
    const string ProtectedFilter = $"Protected OpNode (*{ProtectedBook.Extension})|*{ProtectedBook.Extension}";
    const string LegacyFilter = "Legacy pWord, unencrypted (*.pwd)|*.pwd";
    const string XmlFilter = "XML or well-formed HTML|*.xml;*.html;*.htm";
    const string JsonFilter = "JSON (*.json)|*.json";
    internal string? LastExport { get; private set; }
    char[]? session;
    void Forget()
    {
        StopRecovery();
        autosave.Enabled = false;
        if (session != null) Array.Clear(session);
        session = null;
    }

    bool CanLeave()
    {
        if (!dirty) return true;
        string message = recovery == null ? "Save changes first?" :
            "Save changes to the main document? The encrypted recovery copy will remain on disk.";
        var answer = MessageBox.Show(this,message, "OpNode 2", MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return answer == DialogResult.No;
        bool saved = false;
        Guard(() => saved = Save(false));
        return saved;
    }

    internal void LoadCopy(Workbook workbook, string? from)
    {
        Forget();
        Book = workbook;
        dirty = false;
        undo.Clear();
        clipboard = null;
        LastExport = path = null;
        source = from;
        ResetEditor();
        RefreshTree(Book.Current.Root);
        if (source != null) status.Text = "Working copy • Save creates a new file";
    }

    void New() { if (CanLeave()) LoadCopy(new Workbook(),null); }

    internal static OpenFileDialog OpenDocumentDialog() => new() {
        Filter = $"OpNode and pWord|*{ProtectedBook.Extension};*{ProtectedBook.PreviousExtension};*.pwd",
        RestoreDirectory = true
    };

    internal static SaveFileDialog SaveDocumentDialog() => new() {
        Filter = ProtectedFilter + "|" + LegacyFilter,
        DefaultExt = ProtectedBook.Extension.TrimStart('.'),
        AddExtension = true, RestoreDirectory = true, Title = "Save a new copy"
    };

    void Open()
    {
        if (!CanLeave()) return;
        using var dialog = OpenDocumentDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var file = dialog.FileName;
        if (ProtectedBook.UsesProtectedExtension(file))
        {
            using var prompt = new PassphraseDialog(false);
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            LoadCopy(ProtectedBook.Open(file,prompt.Secret.Text), file);
        }
        else LoadCopy(Workbook.Open(file), file);
    }

    bool Save(bool saveAs)
    {
        if (saveAs || path == null || (session == null && Book.ContainsPasswords))
        {
            using var dialog = SaveDocumentDialog();
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            var file = dialog.FileName;
            if (File.Exists(file)) throw new IOException("Choose a new file name. Existing files are preserved.");
            bool protect = dialog.FilterIndex == 1;
            if (!file.EndsWith(protect ? ProtectedBook.Extension : ".pwd",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Match the file extension to the selected format.");
            if (protect)
            {
                using var prompt = new PassphraseDialog(true);
                if (prompt.ShowDialog(this) != DialogResult.OK) return false;
                SaveNewProtected(file,prompt.Secret.Text);
                return true;
            }
            else
            {
                if (Book.ContainsPasswords) throw new InvalidOperationException("Marked passwords require protected .opnode storage.");
                if (!Confirm("Save all values in a legacy .pwd file without encryption?")) return false;
                Book.Save(file);
                Forget();
                path = file;
            }
        }
        else
        {
            if (!Confirm("Replace this session's saved copy?\n" + path)) return false;
            if (session != null) ProtectedBook.Save(Book,path,session,replace:true);
            else Book.Save(path,replace:true);
        }
        Saved();
        return true;
    }

    internal void SaveNewProtected(string file, ReadOnlySpan<char> passphrase)
    {
        // No recovery writes are armed until a new encrypted destination has been created.
        string full = Path.GetFullPath(file);
        if (!full.EndsWith(ProtectedBook.Extension, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a new .opnode file.");
        ProtectedBook.Save(Book,full,passphrase);
        Forget();
        session = passphrase.ToArray();
        path = full;
        autosave.Enabled = true;
        Saved();
    }

    void Saved()
    {
        dirty = false;
        Caption();
        status.Text = session == null ? "Saved • Unencrypted" : "Saved • Protected";
    }

    void Import(bool json)
    {
        using var dialog = new OpenFileDialog { Filter = json ? JsonFilter : XmlFilter, RestoreDirectory = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        ImportText(File.ReadAllText(dialog.FileName),json);
    }

    // consumer: pword.interchange.order
    internal void ImportText(string text, bool json)
    {
        Node[] nodes = json ? PWordJson.Deserialize(text) : [NodeXml.Read(text)];
        var parent = Selected;
        Change(() => { parent.Nodes.AddRange(nodes); return parent; });
        views[parent].Expand();
    }

    void Export(Format format)
    {
        using var dialog = new SaveFileDialog { Filter = format switch {
            Format.Xml => XmlFilter, Format.Transform => "Text result|*.txt", _ => JsonFilter
        }, DefaultExt = format == Format.Xml ? "xml" : format == Format.Transform ? "txt" : "json", RestoreDirectory = true };
        if (!Confirm("This export is unencrypted. It can include passwords and private values. JSON converts attachments to Base64 text. Continue?")) return;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string output;
        if (format == Format.Transform)
        {
            using var style = new OpenFileDialog { Filter = "XSLT|*.xslt;*.xsl", RestoreDirectory = true };
            if (style.ShowDialog(this) != DialogResult.OK) return;
            using var reader = XmlReader.Create(style.FileName, new XmlReaderSettings { XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit });
            var transform = new XslCompiledTransform();
            transform.Load(reader,XsltSettings.Default,null);
            using var target = new Utf8TextWriter();
            transform.Transform(NodeXml.Document(Selected),null,target);
            output = target.ToString();
        }
        else if (format == Format.Xml) output = NodeXml.Document(Selected).OuterXml;
        else output = PWordJson.Serialize(Selected,format == Format.Json ? JsonExportFormat.Json : JsonExportFormat.JsonRough);
        WriteExport(dialog.FileName,output);
    }

    internal void WriteExport(string file, string output)
    {
        var full = Path.GetFullPath(file);
        if (!new[]{".json",".xml",".txt",".html",".htm"}.Contains(Path.GetExtension(full),StringComparer.OrdinalIgnoreCase))
            throw new IOException("Choose a supported document extension.");
        using (var target = new StreamWriter(new FileStream(full,FileMode.CreateNew,FileAccess.Write))) target.Write(output);
        LastExport = full;
        status.Text = "Exported " + Path.GetFileName(full);
    }

    private sealed class Utf8TextWriter : StringWriter
    {
        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
    }

    void Reopen()
    {
        if (!File.Exists(LastExport)) throw new FileNotFoundException("No previous export is available.");
        Start(LastExport);
    }

    static void Start(string file) =>
        Process.Start(new ProcessStartInfo(file) { UseShellExecute = true, Verb = "open" })?.Dispose();

    void OpenLink()
    {
        if (!Selected.Sensitive && Uri.TryCreate(Selected.Value,UriKind.Absolute,out var uri) &&
            uri.Scheme is "https" or "http" && Confirm("Open " + uri.Host + " in your browser?")) Start(uri.AbsoluteUri);
    }

    void Attach()
    {
        var node = Selected;
        using var dialog = new OpenFileDialog { RestoreDirectory = true };
        if (dialog.ShowDialog(this) != DialogResult.OK || (node.Tag != null && !Confirm("Replace this value with a file?"))) return;
        if (new FileInfo(dialog.FileName).Length > 64 * 1024 * 1024) throw new IOException("Attachment exceeds 64 MiB.");
        var bytes = File.ReadAllBytes(dialog.FileName);
        Change(() => {
            node.Operation = Operation.None;
            node.Tag = bytes;
            node.AttachmentName = Path.GetFileName(dialog.FileName);
            return node;
        });
    }

    void Extract()
    {
        if (Selected.Tag is not byte[] bytes || !Confirm("Save the attachment without encryption?")) return;
        using var dialog = new SaveFileDialog { FileName = Path.GetFileName(Selected.AttachmentName) ?? "attachment.bin", RestoreDirectory = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var file = new FileStream(dialog.FileName,FileMode.CreateNew,FileAccess.Write);
        file.Write(bytes);
    }
}

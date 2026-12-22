using System.Security.Cryptography;

namespace OpNode2Lib;

// One encrypted snapshot per opt-in session. No file paths are taken from a loaded document.
public sealed class RecoveryCopy
{
    public string FileName { get; }
    byte[]? lastDigest;
    long lastLength;

    public RecoveryCopy(string savedCopy)
    {
        string full = Path.GetFullPath(savedCopy);
        if (!ProtectedBook.UsesProtectedExtension(full) || !File.Exists(full))
            throw new IOException("Save a protected copy first.");
        FileName = Path.Combine(Path.GetDirectoryName(full)!,
            $"{Path.GetFileNameWithoutExtension(full)}.recovery-{Guid.NewGuid():N}{ProtectedBook.Extension}");
    }

    // consumer: pword.protection.portable
    public void Update(Workbook book, ReadOnlySpan<char> passphrase)
    {
        var data = ProtectedBook.Encrypt(book,passphrase);
        var digest = SHA256.HashData(data);
        Workbook.AtomicSave(FileName, lastDigest != null, file => {
            file.Write(data);
            file.Flush(flushToDisk:true);
            if (lastDigest == null) return; // first publication is create-only
            using var existing = File.OpenRead(FileName);
            if (existing.Length != lastLength ||
                !SHA256.HashData(existing).AsSpan().SequenceEqual(lastDigest))
                throw new IOException("The recovery file was changed by another program.");
        });
        lastDigest = digest;
        lastLength = data.Length;
    }
}

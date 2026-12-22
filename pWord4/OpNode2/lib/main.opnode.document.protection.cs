using System.Security.Cryptography;

namespace OpNode2Lib;

// defines: pword.protection.portable
// Version 1 fixes the KDF parameters. Authenticate the complete header before decoding any records.
public static class ProtectedBook
{
    public const string Extension = ".opnode";
    public const string PreviousExtension = ".opn2";

    public static bool UsesProtectedExtension(string path) =>
        path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(PreviousExtension, StringComparison.OrdinalIgnoreCase);

    // Both file extensions use this same versioned envelope.
    static ReadOnlySpan<byte> Magic => "OPN2ENC\x01"u8;
    const int Header = 8 + 16 + 12, Tag = 16;
    public const int MinimumLength = 15;

    static AesGcm Cipher(ReadOnlySpan<char> passphrase, ReadOnlySpan<byte> salt)
    {
        Span<byte> key = stackalloc byte[32];
        try
        {
            Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, key, 600_000, HashAlgorithmName.SHA256);
            return new AesGcm(key, Tag);
        }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    // publish: pword.protection.portable
    public static void Save(Workbook book, string path, ReadOnlySpan<char> passphrase, bool replace = false)
    {
        byte[] data = Encrypt(book,passphrase);
        Workbook.AtomicSave(path, replace, file => file.Write(data));
    }

    internal static byte[] Encrypt(Workbook book, ReadOnlySpan<char> passphrase)
    {
        if (passphrase.Trim().Length < MinimumLength)
            throw new ArgumentException("Use at least 15 characters, preferably several random words.");
        using var plain = new MemoryStream();
        try
        {
            Pwd.WritePayload(book, plain);
            int size = checked((int)plain.Length);
            if (size > 128 * 1024 * 1024) throw new InvalidDataException("Document exceeds 128 MiB.");
            byte[] data = new byte[Header + size + Tag];
            Magic.CopyTo(data);
            RandomNumberGenerator.Fill(data.AsSpan(8, Header-8));
            using var aes = Cipher(passphrase, data.AsSpan(8,16));
            aes.Encrypt(data.AsSpan(24,12), plain.GetBuffer().AsSpan(0,size),
                data.AsSpan(Header,size), data.AsSpan(Header+size), data.AsSpan(0,Header));
            return data;
        }
        finally { CryptographicOperations.ZeroMemory(plain.GetBuffer()); }
    }

    // consumer: pword.protection.portable
    public static Workbook Open(string path, ReadOnlySpan<char> passphrase)
    {
        using var input = File.OpenRead(path);
        if (input.Length < Header + Tag || input.Length > 128 * 1024 * 1024 + Header + Tag)
            throw new InvalidDataException("Invalid protected file length.");
        var data = new byte[(int)input.Length];
        input.ReadExactly(data);
        if (!data.AsSpan().StartsWith(Magic)) throw new InvalidDataException("Unknown protected file format.");
        var plain = new byte[data.Length-Header-Tag];
        try
        {
            using var aes = Cipher(passphrase, data.AsSpan(8,16));
            aes.Decrypt(data.AsSpan(24,12), data.AsSpan(Header,plain.Length),
                data.AsSpan(Header + plain.Length), plain, data.AsSpan(0,Header));
            using var stream = new MemoryStream(plain, writable:false);
            return Pwd.Read(stream);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new CryptographicException("Wrong passphrase or damaged file.");
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }
}

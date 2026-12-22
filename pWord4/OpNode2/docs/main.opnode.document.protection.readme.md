# Protected documents and recovery

The original myPword source displays a placeholder for a node called password. Its Encrypt Node menu is disabled. A .pwd file is unencrypted.

OpNode 2 uses a provisional, portable whole-document format. Choose **Protected OpNode (.opnode)**, the default. Every master, title, key, value, namespace, operator, attribute, attachment and password flag is inside the encrypted payload. The file name, location, size and file system timestamps remain visible. Marking a value as a password also masks it in the editor and blocks legacy .pwd saves. Existing plaintext files, backups and earlier exports are unchanged.

## Keep the passphrase

Choose a unique, long, randomly generated passphrase. The minimum is 15 characters after trimming for length. Exact characters, including spaces, matter when opening. Save the passphrase in a trusted password manager or a secure offline record kept separately from the encrypted file. Back up the file too. Verify recovery with a copy before relying on it.

The **Copy passphrase** button works only after both entries match. Nothing is copied automatically. Other applications, desktop history or clipboard sync may retain it. Clear clipboard history after use. Plain notes, email drafts, sent mail, cloud backups and mailbox access can expose it. Anyone with both the passphrase and the file can read everything. No email, key escrow, separate recovery key, reset service, certificate or Windows account binding exists.

Earlier .opn2 documents and recovery files use the same encrypted format. Open them with the original passphrase, then save a new .opnode copy if desired. No rename or conversion is required.

Open an .opnode copy with the same passphrase on another compatible Windows machine running OpNode 2. This is a format property. The tests used a fresh read with only the synthetic passphrase and file on one machine. No second Windows account or machine was used. Save As requires confirmation of a new passphrase, which may be the same as the original. Older copies keep their original passphrases.

## Automatic recovery copies

After **Save As** creates a new protected file, choose **File → Autosave encrypted recovery copy**. This opt-in applies to that session and destination. There is no shared preference. A newly opened file, a new document and a legacy .pwd save have no automatic write target.

The first snapshot is immediate. Each accepted tree edit, operation, import, master mutation and Undo then updates one encrypted file named **name.recovery-<unique ID>.opnode** in the same directory. Edits still in text boxes are excluded. The title shows Autosave while active. The asterisk and manual Save prompt still refer to the primary document. Encryption and file writing run synchronously, so a large document or slow disk can delay an edit.

The writer creates a unique recovery path without overwriting any existing file. It writes encrypted bytes to a temporary file, flushes them and checks the previous snapshot's length and SHA-256 before replacement. This catches external changes seen at the check. It is not a lock against a concurrent replacement after the check. Write failures stop autosave, show a status message and retain the edit for manual saving. The app never autosaves over the opened source or the manual save.

Open the recovery file using **File → Open** with the passphrase from when the snapshot was created. Turning autosave off, closing, switching documents or using Save As leaves the old snapshot in place. This includes a decision to discard edits at the manual save prompt. A new Save As requires fresh opt-in. Remove obsolete copies yourself after checking the desired version. The app keeps no automatic version history or independent off-device backup. A single copy on the same drive cannot protect against drive loss.

## Boundaries

* This protects stored data. A running unlocked process, UI, debugger, screenshots, memory dumps, undo history or a compromised desktop can expose values. Session credentials remain in memory for subsequent saves. The app clears its retained character array on close or file change. Managed strings and internal buffers cannot be guaranteed to be wiped.
* JSON, JSON rough, XML, XSLT output and extracted files are plaintext. The UI defaults to No on a plaintext confirmation and creates new output files only. Direct calls to the interchange library return plaintext without a prompt. They do not carry OpNode 2's password marker. Node copy can put a value on the clipboard. Names, attributes and attachment names are displayed normally. Do not put secrets in those fields.
* Encryption uses .NET AES-256-GCM with a fresh 12-byte nonce and 16-byte authentication tag. The 36-byte authenticated header includes the 8-byte version marker, a fresh 16-byte salt and nonce. PBKDF2-HMAC-SHA256 derives a 32-byte key with 600,000 iterations per save. The authenticated plaintext is a pWord-compatible record stream with OpNode 2 metadata. Authentication completes before record decoding. Protected saves write only ciphertext and its public envelope to the temporary file. A wrong password or damaged payload fails closed.
* The app uses BinaryWriter to emit a fixed set of legacy-compatible records. Its reader uses NrbfDecoder to inspect data and constructs known nodes explicitly. It does not use BinaryFormatter.Deserialize. Old pWord still uses BinaryFormatter, so avoid opening untrusted .pwd files with it. See [Microsoft’s NRBF guidance](https://learn.microsoft.com/en-us/dotnet/standard/serialization/binaryformatter-migration-guide/read-nrbf-payloads).
* This is a new format without an independent security audit. Use test material until the workflow is reviewed. See [Microsoft's AesGcm guidance](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.encrypt?view=net-11.0) and [OWASP's PBKDF2 guidance](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html#pbkdf2).

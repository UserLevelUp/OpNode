using OpNode2Lib;

namespace OpNode2;

internal sealed partial class MainForm
{
    readonly ToolStripMenuItem autosave = new("Autosave encrypted recovery copy") {
        Enabled = false, ToolTipText = "First save a new protected .opnode document."
    };
    RecoveryCopy? recovery;
    internal string? RecoveryPath => recovery?.FileName;
    internal string? RecoveryError { get; private set; }

    void ToggleRecovery()
    {
        if (recovery != null)
        {
            StopRecovery();
            Caption();
            status.Text = "Autosave off • Last recovery file retained";
            return;
        }
        if (session == null || path == null) return;
        Guard(() => {
            recovery = new RecoveryCopy(path);
            RecoveryError = null;
            autosave.Checked = true;
            autosave.ToolTipText = recovery.FileName;
            AutosaveRecovery();
        });
    }

    void StopRecovery()
    {
        recovery = null;
        RecoveryError = null;
        autosave.Checked = false;
        tips.SetToolTip(status,null);
        autosave.ToolTipText = "Requires a new protected save. Keeps an encrypted recovery file beside it.";
    }

    // A failed recovery write must not roll back a completed edit or clear the manual save prompt.
    void AutosaveRecovery()
    {
        if (recovery == null || session == null) return;
        try
        {
            recovery.Update(Book,session);
            status.Text = "Recovery saved • " + Path.GetFileName(recovery.FileName);
            tips.SetToolTip(status,recovery.FileName);
        }
        catch (Exception error)
        {
            StopRecovery();
            RecoveryError = error.Message;
            status.Text = "Autosave stopped • " + RecoveryError;
            tips.SetToolTip(status,status.Text);
        }
        Caption();
    }
}

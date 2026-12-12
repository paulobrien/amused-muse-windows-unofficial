using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

// Per-window approval only. WebView2 never stores a microphone grant on disk.
sealed class MicrophoneSession
{
    public enum Decision { Deny, Ask, Allow }
    public bool Approved { get; private set; }
    public int Revision { get; private set; }

    public Decision Request(string origin,bool foreground,bool userInitiated,bool busy)
    {
        if (!foreground || !userInitiated || busy || !Connected.IsMuse(origin)) return Decision.Deny;
        return Approved ? Decision.Allow : Decision.Ask;
    }

    public bool Approve(int revision)
    {
        if (revision!=Revision) return false;
        Approved=true;
        return true;
    }

    public void Revoke() { Revision++; Approved=false; }

    public void DocumentChanged(string address)
    {
        // A pending consent dialog must never approve a different document.
        Revision++;
        if (!Connected.IsMuse(address)) Approved=false;
    }
}

sealed partial class Connected
{
    readonly MicrophoneSession microphone = new MicrophoneSession();
    readonly ToolStripButton stopMic = new ToolStripButton("Stop mic") {
        Available = false, AutoToolTip=false, ToolTipText="Revoke microphone access and reload Muse. Use Send in the chat to submit a voice message."
    };
    void RevokeMicrophone()
    {
        microphone.Revoke();
        stopMic.Available=false;
    }
    CoreWebView2Notification currentNotification;
    bool asking;

    internal static bool IsMuse(string address)
    {
        return Allowed(address) && new Uri(address).IdnHost.Equals("muse.ai",StringComparison.OrdinalIgnoreCase);
    }

    internal static bool CanDrop(string address,bool isMain,bool loaded)
    {
        return loaded && isMain && IsMuse(address);
    }

    bool IsMainSite()
    {
        return !test && !popup && !resetting && shell != null && !IsDisposed && core != null && IsMuse(core.Source);
    }

    bool CanAsk()
    {
        return IsMainSite() && Visible && WindowState != FormWindowState.Minimized && Form.ActiveForm == this;
    }

    async void RequestPermission(object sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        e.State = CoreWebView2PermissionState.Deny;
        e.SavesInProfile = false;
        if (sender!=core || !IsMainSite() || !IsMuse(e.Uri)) return;
        if (e.PermissionKind == CoreWebView2PermissionKind.Notifications)
        {
            if (shell.Notifications) e.State = CoreWebView2PermissionState.Allow;
            else status.Text = "Enable notifications in the More menu first.";
            return;
        }
        if (e.PermissionKind != CoreWebView2PermissionKind.Microphone) return;
        var decision=microphone.Request(e.Uri,CanAsk(),e.IsUserInitiated,asking || shell.Dictating);
        if (decision==MicrophoneSession.Decision.Deny) return;
        if (decision==MicrophoneSession.Decision.Allow)
        {
            e.State=CoreWebView2PermissionState.Allow;
            return;
        }
        int revision=microphone.Revision;
        using (var deferral = e.GetDeferral())
        {
            asking = true;
            try
            {
                // Leave the WebView2 event stack before opening a modal Windows dialog.
                await Task.Yield();
                if (sender!=core || revision!=microphone.Revision || !CanAsk()) return;
                var answer = MessageBox.Show(this,
                    "Allow microphone access on https://muse.ai for this session?\n\n" +
                    "Audio may be sent to Muse. You can use the mic again without another prompt until you select Stop mic, leave muse.ai or quit.",
                    "Microphone access",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if (answer == DialogResult.Yes && sender==core && CanAsk() && !shell.Dictating &&
                    microphone.Approve(revision))
                {
                    stopMic.Available = true;
                    e.State = CoreWebView2PermissionState.Allow;
                }
            }
            finally { asking = false; }
        }
    }

    void ReceiveNotification(object sender, CoreWebView2NotificationReceivedEventArgs e)
    {
        e.Handled = true;
        if (sender!=core || !IsMainSite() || !IsMuse(e.SenderOrigin) || !shell.Notifications) return;
        var notification = e.Notification;
        shell.AlertArrived();
        // Avoid showing private content and never replace a pending click target.
        if (notification.IsSilent || currentNotification != null)
        {
            notification.ReportClosed();
            return;
        }
        currentNotification = notification;
        notification.CloseRequested += (s,args) => {
            if (currentNotification == notification) FinishNotification(false);
        };
        shell.Notify();
        notification.ReportShown();
    }

    void FinishNotification(bool clicked)
    {
        var current = currentNotification;
        currentNotification = null;
        if (current == null) return;
        shell.DismissToast();
        try
        {
            if (clicked && IsMainSite() && shell.Notifications) current.ReportClicked();
            current.ReportClosed();
        }
        catch (COMException) { /* Notification owner is gone. */ }
        catch (InvalidOperationException) { /* WebView has already closed. */ }
    }

    // Only suggest non-executable exports. The user always chooses a new destination.
    async void SaveDownload(object sender, CoreWebView2DownloadStartingEventArgs e)
    {
        if (sender!=core || asking || !CanAsk()) { e.Cancel = true; return; }
        int documentRevision=microphone.Revision;
        using (var deferral = e.GetDeferral())
        {
            asking = true;
            bool approved = false;
            try
            {
                var suggested = Path.GetFileName(e.ResultFilePath);
                if (!DocumentTypes.Supported(suggested))
                {
                    status.Text = "This file type requires the browser.";
                    return;
                }
                await Task.Yield();
                if (sender!=core || documentRevision!=microphone.Revision || !CanAsk()) return;
                using (var dialog = new SaveFileDialog {
                    FileName=suggested, Title="Save a file from Muse", RestoreDirectory=true,
                    OverwritePrompt=false, CheckPathExists=true, AddExtension=true,
                    DefaultExt=Path.GetExtension(suggested).Substring(1)
                })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK || sender!=core ||
                        documentRevision!=microphone.Revision || !CanAsk()) return;
                    var path = dialog.FileName;
                    if (!DocumentTypes.CanSave(suggested,path))
                    {
                        status.Text = "Choose a new filename with the original extension.";
                        return;
                    }
                    e.ResultFilePath = path;
                    approved = true;
                }
            }
            catch (Exception) { if (!IsDisposed) status.Text = "Unable to save. Try your browser."; }
            finally { e.Cancel = !approved; asking = false; }
        }
    }
}

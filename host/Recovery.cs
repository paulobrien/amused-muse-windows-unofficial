using System;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

sealed class RecoveryPlan
{
    int attempts;
    public void Success() { attempts=0; }
    public int Next(CoreWebView2WebErrorStatus reason)
    {
        if (reason!=CoreWebView2WebErrorStatus.Disconnected &&
            reason!=CoreWebView2WebErrorStatus.HostNameNotResolved &&
            reason!=CoreWebView2WebErrorStatus.CannotConnect &&
            reason!=CoreWebView2WebErrorStatus.Timeout &&
            reason!=CoreWebView2WebErrorStatus.ConnectionReset) return 0;
        if (attempts>=3) return 0;
        return new[]{3000,10000,30000}[attempts++];
    }
}

sealed partial class Connected
{
    readonly RecoveryPlan recovery=new RecoveryPlan();
    readonly Timer reconnect=new Timer();
    bool resetting,waitingForNetwork;
    void ApplyBrowserTheme()
    {
        if (core==null) return;
        try
        {
            core.Profile.PreferredColorScheme=Chrome.Mode=="Light" ? CoreWebView2PreferredColorScheme.Light :
                Chrome.Mode=="Dark" ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Auto;
        }
        catch (Exception) { /* The native palette remains available on older runtimes. */ }
    }

    void MonitorNetwork()
    {
        reconnect.Tick+=(s,e)=>ResumeHome();
        NetworkChange.NetworkAvailabilityChanged+=NetworkChanged;
    }
    void StopMonitoring()
    {
        if (shell!=null) NetworkChange.NetworkAvailabilityChanged-=NetworkChanged;
        reconnect.Dispose();
    }
    void NetworkChanged(object sender,NetworkAvailabilityEventArgs e)
    {
        if (!e.IsAvailable) return;
        try { BeginInvoke(new Action(()=>{ if (!IsDisposed && waitingForNetwork) ResumeHome(); })); }
        catch (InvalidOperationException) { }
    }
    void CancelRecovery()
    {
        waitingForNetwork=false;
        reconnect.Stop();
    }
    // Only the fixed homepage is eligible. Never repeat a form submission, a
    // provider redirect or a link, or reload a working chat on a network change.
    void ScheduleRecovery(CoreWebView2WebErrorStatus reason)
    {
        if (resetting || core==null || microphone.Approved) return;
        int delay=recovery.Next(reason);
        if (delay==0) return;
        waitingForNetwork=true;
        status.Text="Connection lost. Retrying…";
        if (NetworkInterface.GetIsNetworkAvailable())
        {
            reconnect.Interval=delay;
            reconnect.Start();
        }
    }
    void ResumeHome()
    {
        CancelRecovery();
        if (core!=null && retry.Available && !resetting && !microphone.Approved) GoHome();
    }

    internal static async Task ClearProfile(CoreWebView2 browser)
    {
        var ready=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler<CoreWebView2NavigationCompletedEventArgs> onBlank=(s,e)=>{
            if (browser.Source=="about:blank" && e.IsSuccess) ready.TrySetResult(true);
        };
        browser.NavigationCompleted+=onBlank;
        try
        {
            browser.Stop();
            browser.Navigate("about:blank");
            if (await Task.WhenAny(ready.Task,Task.Delay(8000))!=ready.Task) throw new TimeoutException();
            await browser.Profile.ClearBrowsingDataAsync();
        }
        finally { browser.NavigationCompleted-=onBlank; }
    }

    async Task<bool> ClearLocalSession()
    {
        if (core==null || starting || resetting || asking || OwnedForms.Length>0) return false;
        resetting=true;
        CancelRecovery();
        RevokeMicrophone();
        FinishNotification(false);
        retry.Available=false;
        view.AllowExternalDrop=false;
        view.Enabled=false;
        status.Text="Clearing local site data…";
        bool cleared=false;
        try
        {
            await ClearProfile(core);
            cleared=true;
        }
        catch (Exception ex) { Release.Report("Clear profile",ex); }
        resetting=false;
        if (!IsDisposed)
        {
            view.Enabled=true;
            core=null;
            await StartSite(true);
        }
        return cleared;
    }
}

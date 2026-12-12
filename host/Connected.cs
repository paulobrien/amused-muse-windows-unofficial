// The online window never loads the DMG, the preview shim or the preview profile.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed partial class Connected : ChromeForm
{
    const string MuseHome = "https://muse.ai/";
    static WebView2 CreateView() { return new WebView2 { Dock = DockStyle.Fill, AllowExternalDrop = false }; }
    WebView2 view = CreateView();
    readonly ToolStripButton retry = new ToolStripButton("Retry") { Name="Retry", Available=false };
    bool starting;
    readonly ToolStripStatusLabel status = new ToolStripStatusLabel("Opening Muse...")
        { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    readonly bool test;
    readonly bool popup;
    CoreWebView2 core;
    WindowsShell shell;
    readonly Timer timeout = new Timer { Interval = 40000 };

    [STAThread]
    internal static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--check-policy")
            return CheckPolicy() ? 0 : 1;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (Array.IndexOf(args, "--smoke") >= 0)
            Application.Run(new Connected(true,false,Array.IndexOf(args,"--retry")>=0));
        else using (var signal = new WindowSignal("Show"))
        {
            if (!signal.Primary) return 0;
            using (var main = new Connected(false,false))
            {
                main.Shown += (s,e) => signal.Listen(main,main.shell.Full);
                Application.Run(main);
            }
        }
        return Environment.ExitCode;
    }

    static bool Allowed(string url)
    {
        Uri uri;
        if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || uri.Scheme != "https" ||
            !uri.IsDefaultPort || uri.UserInfo.Length != 0) return false;
        string host = uri.IdnHost.ToLowerInvariant();
        foreach (string domain in new [] { "muse.ai", "meta.com", "facebook.com", "instagram.com" })
            if (host == domain || host.EndsWith("." + domain, StringComparison.Ordinal)) return true;
        return host == "accounts.google.com" || host == "appleid.apple.com" || host == "account.apple.com";
    }

    internal static bool CheckPolicy()
    {
        foreach (string address in new [] { MuseHome, "https://accountscenter.meta.com/", "https://www.facebook.com/" })
            if (!Allowed(address)) return false;
        foreach (string address in new [] { "file:///example", "http://muse.ai/", "https://muse.ai.example.org/",
                 "https://muse.ai@other.example/", "https://other.example@muse.ai/", "https://othermuse.ai/",
                 "https://muse.ai:9000/", "https://muse-preview.invalid/", "data:text/plain,hello", "about:blank" })
            if (Allowed(address)) return false;
        return true;
    }

    Connected(bool smoke, bool child, bool retrySmoke=false)
    {
        test = smoke;
        popup = child;
        Text = "Amused";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = child ? new Size(Chrome.Px(610), Chrome.Px(720)) : new Size(Chrome.Px(1140), Chrome.Px(760));
        MinimumSize = new Size(Chrome.Px(520), Chrome.Px(440));
        Font = Chrome.Body;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Header.SetStatus(status);
        if (!child)
        {
            Header.Add(retry,62);
            retry.Click += (s,e) => GoHome();
        }
        if (!child && !test)
        {
            string settings = Path.Combine(Release.Data,"windows.xml");
            Header.Add(stopMic,78);
            stopMic.Name = "StopMic";
            shell = new WindowsShell(this, text => status.Text = text, settings,
                GoHome,
                () => Process.Start(new ProcessStartInfo(MuseHome) { UseShellExecute = true }));
            shell.NotificationClicked += () => FinishNotification(true);
            shell.NotificationClosed += () => FinishNotification(false);
            shell.NotificationsDisabled += () => FinishNotification(false);
            stopMic.Click += (s,e) => {
                if (core != null && MessageBox.Show(this, "Revoke microphone access and reload Muse? The next use will ask again.\n\nUnsaved input may be lost. Use Send in the chat to submit a voice message first.",
                    "Stop microphone", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    RevokeMicrophone();
                    try { if (core!=null) core.Reload(); }
                    catch (Exception ex) { view.Dispose(); StartFailed(ex); }
                }
            };
            shell.AllowHide = () => !microphone.Approved;
            shell.AppearanceChanged += ApplyBrowserTheme;
            shell.ClearSite=ClearLocalSession;
            MonitorNetwork();
        }
        Header.Complete();
        Controls.Add(view);
        Controls.Add(Header);
        FormClosed += (s,e) => { StopMonitoring(); microphone.Revoke(); FinishNotification(false); timeout.Dispose(); };
        if (!child) Shown += async (s,e) =>
        {
            if (test)
            {
                Environment.ExitCode = 2;
                timeout.Tick += (sender,ev) => Close();
                timeout.Start();
                // Exercise the same user-initiated retry with an uninitialized
                // control in the private smoke profile. Never stop a real browser.
                if (retrySmoke)
                {
                    retry.Available=true;
                    retry.PerformClick();
                    return;
                }
            }
            await StartSite(false);
        };
    }

    // Only navigate to the fixed homepage. Never replay requests, restore a failed
    // sign-in URL or reload a working document after a transient process event.
    async void GoHome()
    {
        if (starting || resetting || IsDisposed || popup) return;
        CancelRecovery();
        if (core==null) { await StartSite(true); return; }
        try { core.Navigate(MuseHome); }
        catch (Exception ex) { StartFailed(ex); }
    }

    async Task StartSite(bool replace)
    {
        starting=true;
        retry.Available=false;
        status.Text="Opening Muse...";
        try
        {
            if (replace)
            {
                FinishNotification(false);
                view.Dispose();
                view=CreateView();
                Controls.Add(view);
                view.BringToFront();
                RevokeMicrophone();
            }
            var folder = Path.Combine(Release.Data, test ? "PublicTest" : "Web");
            var env = await CoreWebView2Environment.CreateAsync(null, folder);
            if (IsDisposed) return;
            Release.Runtime=env.BrowserVersionString;
            await Prepare(env);
            if (IsDisposed) return;
            if (test)
            {
                if (!core.Profile.IsInPrivateModeEnabled) { Close(); return; }
                core.NavigationCompleted += PublicTest;
            }
            core.Navigate(MuseHome);
        }
        catch (Exception ex) { if (!IsDisposed) StartFailed(ex); }
        finally { starting=false; }
    }

    void StartFailed(Exception ex)
    {
        RevokeMicrophone();
        core=null;
        if (!test) Release.Report("Start",ex);
        Failure("Could not open Muse. Retry or open in browser.");
    }

    void Failure(string message)
    {
        if (test) { Environment.ExitCode = 1; Close(); return; }
        status.Text = message;
        retry.Available = !popup;
    }

    // ProcessFailed also covers background helpers, subframes and brief stalls.
    // Only the loss of the browser or the main renderer warrants a page-wide error.
    internal static string ProcessFailureMessage(CoreWebView2ProcessFailedKind kind, bool child)
    {
        switch (kind)
        {
            case CoreWebView2ProcessFailedKind.BrowserProcessExited:
                return child ? "Browser stopped. Close this window." : "Browser stopped. Retry to reopen Muse.";
            case CoreWebView2ProcessFailedKind.RenderProcessExited:
                return child ? "Page stopped. Close this window and try again." :
                    "Page stopped. Retry to return to Home.";
            default:
                return null;
        }
    }

    void ProcessFailed(object sender, CoreWebView2ProcessFailedEventArgs e)
    {
        if (IsDisposed || Disposing || sender!=core) return;
        var kind = e.ProcessFailedKind;
        var message = ProcessFailureMessage(kind, popup);
        if (message == null) return;
        if (shell!=null) shell.ClearAlerts();
        if (!test) Release.Report(kind.ToString(),null);
        if (kind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            core = null;
        RevokeMicrophone();
        Failure(message);
    }

    async Task Prepare(CoreWebView2Environment env)
    {
        var options = env.CreateCoreWebView2ControllerOptions();
        options.IsInPrivateModeEnabled = test;
        await view.EnsureCoreWebView2Async(env, options);
        core = view.CoreWebView2;
        ApplyBrowserTheme();
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsWebMessageEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
        ulong latestNavigation=0;
        bool homeNavigation=false;
        core.NavigationStarting += (s,e) =>
        {
            if (s!=core) { e.Cancel=true; return; }
            if (resetting) { e.Cancel=e.Uri!="about:blank"; return; }
            latestNavigation=e.NavigationId;
            homeNavigation=e.Uri==MuseHome && !e.IsRedirected;
            CancelRecovery();
            if (popup && e.Uri == "about:blank") return;
            if (!Allowed(e.Uri))
            {
                e.Cancel = true;
                status.Text = "Outside the supported sites. Use your browser for this flow.";
            }
            else
            {
                if (!IsMuse(e.Uri)) view.AllowExternalDrop=false;
                status.Text = "Loading...";
                retry.Available=false;
            }
        };
        core.SourceChanged += (s,e) =>
        {
            if (s!=core || resetting) return;
            if (e.IsNewDocument)
            {
                view.AllowExternalDrop=false;
                microphone.DocumentChanged(core.Source);
                stopMic.Available=microphone.Approved;
                FinishNotification(false);
                if (shell!=null) shell.ClearAlerts();
            }
            status.Text = Allowed(core.Source) ? new Uri(core.Source).GetLeftPart(UriPartial.Authority) : "Waiting...";
        };
        core.NavigationCompleted += (s,e) =>
        {
            if (s!=core || resetting || e.NavigationId!=latestNavigation) return;
            view.AllowExternalDrop=CanDrop(core.Source,!popup && !test && shell!=null,e.IsSuccess);
            if (e.IsSuccess && Allowed(core.Source))
            {
                recovery.Success();
                retry.Available=false;
                status.Text = new Uri(core.Source).GetLeftPart(UriPartial.Authority);
            }
            else if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
            {
                Failure(popup ? "Could not load page. Close this window and try again." :
                    "Could not load page. Retry or open in browser.");
                if (shell!=null && homeNavigation) ScheduleRecovery(e.WebErrorStatus);
            }
        };
        core.NewWindowRequested += OpenPopup;
        core.WindowCloseRequested += (s,e) => { if (popup) BeginInvoke(new Action(Close)); };
        core.LaunchingExternalUriScheme += (s,e) => e.Cancel = true;
        core.PermissionRequested += RequestPermission;
        core.DownloadStarting += SaveDownload;
        core.NotificationReceived += ReceiveNotification;
        if (shell != null) view.KeyDown += (s,e) => {
            if (e.KeyData == (Keys.Alt|Keys.M))
            {
                e.Handled = true;
                BeginInvoke(new Action(shell.OpenMenu));
            }
            if (e.KeyData == Keys.Escape && shell.IsQuick)
            {
                e.Handled = true;
                BeginInvoke(new Action(shell.Hide));
            }
        };
        core.ProcessFailed += ProcessFailed;
    }

    async void OpenPopup(object sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        if (sender!=core || test || popup || resetting || !e.IsUserInitiated || !(Allowed(e.Uri) || e.Uri == "about:blank"))
        {
            e.Handled = true;
            status.Text = "Popup unavailable. Try your browser.";
            return;
        }
        using (var pending = e.GetDeferral())
        {
            var child = new Connected(false, true);
            try
            {
                child.Show(this);
                await child.Prepare(core.Environment);
                e.NewWindow = child.core;
            }
            catch (Exception)
            {
                e.Handled = true;
                child.Dispose();
                if (!IsDisposed) status.Text = "Popup unavailable. Try your browser.";
            }
        }
    }

    // Isolated, signed-out launch only. No DOM access, sign-in or persistent profile.
    async void PublicTest(object sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        core.NavigationCompleted -= PublicTest;
        try
        {
            if (e.IsSuccess && e.HttpStatusCode == 200 && new Uri(core.Source).Host == "muse.ai")
            {
                await Task.Delay(4500);
                if (IsDisposed || core==null || new Uri(core.Source).Host != "muse.ai" ||
                    retry.Available || status.Text!="https://muse.ai" || view.Top<Header.Bottom) return;
                Environment.ExitCode = 0;
            }
        }
        catch (Exception) { Environment.ExitCode = 1; }
        finally { if (!IsDisposed) Close(); }
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed class Preview : ChromeForm
{
    const string Origin = "https://muse-preview.invalid/";
    const string Policy = "default-src 'none'; script-src 'self' 'unsafe-inline' blob:; " +
        "style-src 'self' 'unsafe-inline'; font-src 'self' data:; img-src 'self' data: blob:; " +
        "media-src 'self' blob: data:; connect-src 'self' blob: data:; worker-src blob:; " +
        "form-action 'none'; object-src 'none'; frame-src 'none'; base-uri 'none'";
    static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill, AllowExternalDrop = false };
    readonly bool smoke;
    readonly bool timing;
    readonly bool composer;
    readonly ToolStripStatusLabel state = new ToolStripStatusLabel("Loading local bundle...")
        { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    readonly ToolStripButton settings = new ToolStripButton("Settings") { Enabled = false };
    readonly ToolStripButton theme = new ToolStripButton("Switch theme") { Enabled = false };
    readonly ToolStripButton draft = new ToolStripButton("Quick draft") { Enabled = false };
    DraftPad pad;
    CoreWebView2 core;
    int navigation;

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Preview(Array.IndexOf(args, "--smoke") >= 0, Array.IndexOf(args, "--timing") >= 0,
            Array.IndexOf(args, "--composer-test") >= 0));
        return Environment.ExitCode;
    }

    Preview(bool test, bool measure, bool compose)
    {
        timing = measure;
        composer=compose;
        smoke = test || measure || compose;
        Text = "Muse 16.1 - Offline preview";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Chrome.Px(1140), Chrome.Px(760));
        MinimumSize = new Size(Chrome.Px(720), Chrome.Px(480));
        Font = Chrome.Body;
        Header.SetStatus(state);
        Header.Add(draft,86);
        draft.Click += (s,e) => {
            if (pad==null || pad.IsDisposed)
                pad=new DraftPad(null,()=>true,RestoreDraft) { StartPosition=FormStartPosition.CenterScreen };
            if (!pad.Visible) pad.Show(this);
            pad.Activate();
        };
        FormClosed += (s,e) => { if (pad!=null) pad.Dispose(); };
        Header.Add(settings,80);
        Header.Add(theme,104);
        theme.Click += async (s,e) =>
        {
            try { await SwitchTheme(); }
            catch (Exception ex) { if (!IsDisposed) Fail(ex.Message); }
        };
        settings.Click += async (s, e) =>
        {
            try { await OpenSettings(); }
            catch (Exception ex) { if (!IsDisposed) Fail(ex.Message); }
        };
        Header.Add(new ToolStripButton("Restart preview", null, (s, e) => {
            if (core != null) core.Navigate(Origin);
        }),112);
        Header.Complete();
        Controls.Add(web);
        Controls.Add(Header);
        Shown += async (s, e) =>
        {
            try { await Start(); }
            catch (Exception ex) { Fail(ex.ToString()); }
        };
    }

    void Fail(string reason)
    {
        Environment.ExitCode = 1;
        if (smoke)
        {
            File.WriteAllText(Path.Combine(Home, "smoke-error.txt"), reason);
            Close();
        }
        else
        {
            state.Text = "Could not start the preview";
            MessageBox.Show(this, reason, "WebView2", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void Serve(object sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        Uri uri = new Uri(e.Request.Uri);
        if (uri.GetLeftPart(UriPartial.Authority) + "/" == Origin && e.Request.Method == "GET")
        {
            string path = uri.AbsolutePath == "/" ? "index.html" : uri.AbsolutePath.Substring(1);
            if (Regex.IsMatch(path, @"\A(index\.html|metaconfig\.json|i18n/[A-Za-z_]+\.json)\z"))
            {
                string file = Path.Combine(Home, "web", path);
                if (File.Exists(file))
                {
                    string mime = path.EndsWith(".html") ? "text/html" : "application/json";
                    string headers = "Content-Type: " + mime + "; charset=utf-8\r\nCache-Control: no-store\r\n" +
                        "Content-Security-Policy: " + Policy + "\r\nReferrer-Policy: no-referrer\r\n";
                    e.Response = core.Environment.CreateWebResourceResponse(
                        new MemoryStream(File.ReadAllBytes(file), false), 200, "OK", headers);
                    return;
                }
            }
        }
        e.Response = core.Environment.CreateWebResourceResponse(null, 403, "Offline", "");
    }

    async Task Start()
    {
        if (!File.Exists(Path.Combine(Home, "web", "index.html")))
            throw new FileNotFoundException("Run python tools/build_preview.py to extract the application.");
        string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MuseWebPreview", composer ? "ComposerTest" : timing ? "Timing" : smoke ? "Smoke" : "Profile");
        var env = await CoreWebView2Environment.CreateAsync(null, profile);
        await web.EnsureCoreWebView2Async(env);
        core = web.CoreWebView2;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsWebMessageEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.All);
        core.WebResourceRequested += Serve;
        core.NavigationStarting += (s, e) => {
            e.Cancel = !e.Uri.StartsWith(Origin, StringComparison.Ordinal);
            if (!e.Cancel)
            {
                navigation++;
                settings.Enabled = false;
                theme.Enabled = false;
                draft.Enabled = false;
                state.Text = "Loading local bundle...";
            }
        };
        core.NewWindowRequested += (s, e) => e.Handled = true;
        core.PermissionRequested += (s, e) => e.State = CoreWebView2PermissionState.Deny;
        core.DownloadStarting += (s, e) => e.Cancel = true;
        core.LaunchingExternalUriScheme += (s, e) => e.Cancel = true;
        using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("boot.js")))
            await core.AddScriptToExecuteOnDocumentCreatedAsync(
                (timing ? "window.__previewTiming = true;\n" : "") + reader.ReadToEnd());
        core.NavigationCompleted += async (s, e) =>
        {
            if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
            if (!e.IsSuccess) { Fail("Navigation error: " + e.WebErrorStatus); return; }
            try
            {
                if (timing) await MeasureStartup();
                else await CheckPage(navigation);
            }
            catch (Exception ex) { if (!IsDisposed) Fail(ex.ToString()); }
        };
        core.Navigate(Origin);
    }

    async Task MeasureStartup()
    {
        var samples = new System.Collections.Generic.List<string>();
        foreach (var seconds in new [] { 2, 5, 15, 30 })
        {
            int elapsed;
            if (!int.TryParse(await core.ExecuteScriptAsync("Math.round(performance.now())"), out elapsed))
                throw new InvalidOperationException("Cannot read the page clock.");
            await Task.Delay(Math.Max(0, seconds * 1000 - elapsed));
            if (IsDisposed) return;
            samples.Add(await core.ExecuteScriptAsync("window.previewTiming()"));
        }
        File.WriteAllText(Path.Combine(Home, "startup-timing.json"), "[" + String.Join(",\n", samples) + "]");
        Environment.ExitCode = await core.ExecuteScriptAsync(ChatReady) == "true" ? 0 : 2;
        Close();
    }

    // Only this local host calls the extracted interface. The signed-in app
    // has neither this script nor the resource mapping for the DMG.
    async Task<bool> RestoreDraft(string text)
    {
        if (core==null || !draft.Enabled || String.IsNullOrWhiteSpace(text) ||
            !core.Source.StartsWith(Origin,StringComparison.Ordinal)) return false;
        int current=navigation;
        string literal=System.Web.HttpUtility.JavaScriptStringEncode(text,true);
        string result=await core.ExecuteScriptAsync("window.endoHatch.restoreComposerText("+literal+", {isDictationUsed:false})");
        return current==navigation && result=="true";
    }

    Task<string> OpenSettings()
    {
        return core.ExecuteScriptAsync("window.endoHatch?.openSettingsTab('appearance')");
    }

    // Use the original application preference API. Leave the shipped CSS and DOM intact.
    Task<string> SwitchTheme()
    {
        return core.ExecuteScriptAsync(
            "(() => { const dark = !document.documentElement.classList.contains('dark'); " +
            "window.endoHatch.setTheme(dark, dark ? 'dark' : 'light'); return dark; })()");
    }

    async Task<bool> WaitFor(string expression, int current, int attempts)
    {
        for (int i = 0; i < attempts; i++)
        {
            await Task.Delay(250);
            if (IsDisposed || current != navigation) return false;
            if (await core.ExecuteScriptAsync(expression) == "true") return true;
        }
        return false;
    }

    const string ChatReady =
        "(() => {const r = window.previewReport?.(); return !!(r?.initialized && r.desktop && " +
        "r.modules === 988 && !r.loading && r.controls > 0 && !r.errors.length && " +
        "r.views.includes('hatch-dock-rail') && r.views.includes('hatch-nav-chat'))})()";

    async Task CheckPage(int current)
    {
        bool ok = await WaitFor(ChatReady, current, 48);
        if (IsDisposed || current != navigation) return;
        settings.Enabled = ok;
        theme.Enabled = ok;
        draft.Enabled = ok;
        state.Text = ok ? "Offline preview" :
            "Could not verify startup. Restart the preview to try again.";
        if (!smoke) return;
        await Task.Delay(1600);
        if (composer)
        {
            if (!ok) { Environment.ExitCode=2; Close(); return; }
            draft.PerformClick();
            pad.AppendWords("Windows draft rehearsal\r\nCheck \"quotes\" & apostrophes.");
            await Task.Delay(150);
            using (var image=new Bitmap(pad.Width,pad.Height))
            {
                pad.DrawToBitmap(image,new Rectangle(Point.Empty,pad.Size));
                image.Save(Path.Combine(Home,"composer-pad.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            pad.InsertPreview();
            bool visible=await WaitFor("Array.from(document.querySelectorAll('textarea,input,[contenteditable=true]')).some(x=>{const t=x.value||x.textContent||'';return x.getClientRects().length && t.includes('Windows draft rehearsal') && t.includes('Check \"quotes\" & apostrophes.')})",current,12);
            bool accepted=!pad.Visible && pad.Draft=="";
            File.WriteAllText(Path.Combine(Home,"composer-test.txt"),"accepted="+accepted+" visible="+visible);
            await CapturePage("composer-test");
            Environment.ExitCode=ok && accepted && visible ? 0 : 2;
            Close();
            return;
        }
        await CapturePage("smoke");
        ok = ok && await core.ExecuteScriptAsync(ChatReady) == "true";
        if (ok)
        {
            await OpenSettings();
            ok = await WaitFor("document.body.innerText.includes('Appearance') && " +
                "document.body.innerText.includes('Theme color') && window.previewReport().errors.length === 0",
                current, 20);
            await Task.Delay(700);
            await CapturePage("settings");
            if (ok)
            {
                var dark = await SwitchTheme();
                ok = (dark == "true" || dark == "false") && await WaitFor(
                    "document.documentElement.classList.contains('dark') === " + dark +
                    " && window.previewReport().actions.includes('themeChanged')" +
                    " && window.previewReport().errors.length === 0", current, 16);
                await Task.Delay(450);
                await CapturePage("theme");
                await SwitchTheme();
            }
        }
        Environment.ExitCode = ok ? 0 : 2;
        Close();
    }

    async Task CapturePage(string name)
    {
        string report = await core.ExecuteScriptAsync("window.previewReport?.()");
        File.WriteAllText(Path.Combine(Home, name + ".json"), report);
        using (Stream output = File.Create(Path.Combine(Home, name + ".png")))
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, output);
    }
}

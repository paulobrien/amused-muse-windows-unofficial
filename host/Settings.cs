using System;
using System.Drawing;
using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Updates
{
    internal const string Repository="paulobrien/amused-muse-windows-unofficial";
    internal const string Releases="https://github.com/"+Repository+"/releases";
    internal static bool Due(long last,long now) { return last<=0 || last>now || now-last>=TimeSpan.TicksPerDay; }

    // The only value taken from a public release is a validated numeric version.
    // Never execute or follow an asset URL from a response.
    internal static Version Newer(string json,Version current)
    {
        var list=new JavaScriptSerializer().Deserialize<Entry[]>(json);
        if (list==null) throw new FormatException();
        Version best=null;
        foreach (var item in list)
        {
            if (item==null || item.draft || !Regex.IsMatch(item.tag_name ?? "",@"\Av\d{1,6}\.\d{1,6}\.\d{1,6}\z")) continue;
            Version candidate;
            if (Version.TryParse(item.tag_name.Substring(1),out candidate) &&
                candidate>current && (best==null || candidate>best)) best=candidate;
        }
        return best;
    }

    internal sealed class UnpublishedFeedException : Exception { }
    public sealed class Entry { public bool draft { get;set; } public string tag_name { get;set; } }

    internal static async Task<Version> Check()
    {
        using (var http=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false,UseCookies=false }))
        {
            http.Timeout=TimeSpan.FromSeconds(12);
            http.MaxResponseContentBufferSize=2000000;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Amused/"+Release.Version);
            using (var response=await http.GetAsync("https://api.github.com/repos/"+Repository+"/releases?per_page=20"))
            {
                if (response.StatusCode==System.Net.HttpStatusCode.NotFound) throw new UnpublishedFeedException();
                response.EnsureSuccessStatusCode();
                return Newer(await response.Content.ReadAsStringAsync(),new Version(Release.Version));
            }
        }
    }
}

sealed class SettingsDialog : CompanionDialog
{
    sealed class Switch : CheckBox
    {
        public Switch(string label,bool value,Rectangle bounds)
        {
            Text=AccessibleName=label;
            Checked=value;
            Bounds=bounds;
            Cursor=Cursors.Hand;
            AutoSize=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.Clear(Chrome.Bar);
            bool selected=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            var rect=new Rectangle(0,0,Width-1,Height-1);
            if (selected) Chrome.Box(g,rect,6,Chrome.Hover,Focused ? Chrome.Accent : Color.Empty);
            Chrome.Text(g,Text,Chrome.Body,Box(8,0,345,36),Chrome.TextColor(selected),false);
            var track=Box(373,9,35,18);
            Chrome.Box(g,track,10,Checked ? Chrome.Accent : Color.Empty,Checked ? Chrome.Accent : Chrome.Hint);
            Chrome.Box(g,Box(Checked ? 393 : 376,12,12,12),6,Checked ? Chrome.OnAccent : Chrome.Hint,Color.Empty);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
    }

    readonly Switch startHidden,pinMain,pinQuick,auto;
    readonly Label result;
    readonly SoftButton update;
    readonly Func<Task<string>> check;
    public string Mode { get;private set; }
    public bool ResetRequested { get;private set; }

    public SettingsDialog(DesktopPreferences prefs,Func<Task<string>> checkUpdates,string updateMessage)
        :base("Amused settings",550)
    {
        check=checkUpdates;
        Mode=prefs.Appearance;
        Controls.Add(LabelAt("WINDOWS",24,66,310,22,Chrome.Small,Chrome.Hint));
        Controls.Add(LabelAt("Appearance",24,92,220,34,Chrome.Body,Chrome.Ink));
        var style=new SoftButton(Mode+"   ›",false) { Name="Theme",Bounds=Box(286,92,144,34),AccessibleName="Cycle appearance" };
        style.Click+=(s,e)=>{
            Mode=Mode=="System" ? "Light" : Mode=="Light" ? "Dark" : "System";
            style.Text=Mode+"   ›";
        };
        Controls.Add(style);
        startHidden=new Switch("Start minimised to tray",prefs.StartHidden,Box(16,135,422,36));
        pinMain=new Switch("Keep full window on top",prefs.PinMain,Box(16,173,422,36));
        pinQuick=new Switch("Keep Quick Chat on top",prefs.PinQuick,Box(16,211,422,36));
        auto=new Switch("Check GitHub daily for updates",prefs.CheckUpdates,Box(16,283,422,36));
        Controls.AddRange(new Control[]{startHidden,pinMain,pinQuick,auto,
            LabelAt("UPDATES   ·   v"+Release.Version,24,256,350,22,Chrome.Small,Chrome.Hint)});
        result=LabelAt(updateMessage,24,322,250,46,Chrome.Small,Chrome.Hint);
        update=new SoftButton("Check now",false) {Bounds=Box(286,328,144,34)};
        update.Click+=async (s,e)=>{
            if (update.Text=="View releases")
            {
                try { Process.Start(new ProcessStartInfo(Updates.Releases) {UseShellExecute=true}); }
                catch {result.Text="Could not open your browser.";}
                return;
            }
            update.Enabled=false;
            result.Text="Checking GitHub…";
            string msg=await check();
            if (!IsDisposed) { result.Text=msg; update.Enabled=true; UpdateCaption(); }
        };
        UpdateCaption();
        var reset=new SoftButton("Sign out…",false) { Name="Reset",Bounds=Box(286,408,144,34) };
        reset.Click+=(s,e)=>{ ResetRequested=true; DialogResult=DialogResult.Abort; };
        var cancel=new SoftButton("Cancel",false) { Bounds=Box(232,490,95,34),DialogResult=DialogResult.Cancel };
        var save=new SoftButton("Save",true) { Bounds=Box(335,490,95,34),DialogResult=DialogResult.OK };
        Controls.AddRange(new Control[]{result,update,
            LabelAt("PRIVACY",24,377,260,22,Chrome.Small,Chrome.Hint),
            LabelAt("Sign out locally and clear this app’s browser data.",24,402,247,50,Chrome.Body,Chrome.Ink),
            reset,cancel,save});
        AcceptButton=save;
        CancelButton=cancel;
    }

    void UpdateCaption() { update.Text=result.Text.StartsWith("New version") ? "View releases" : "Check now"; }
    public void Apply(DesktopPreferences p)
    {
        p.Appearance=Mode; p.StartHidden=startHidden.Checked;
        p.PinMain=pinMain.Checked; p.PinQuick=pinQuick.Checked; p.CheckUpdates=auto.Checked;
    }
}

sealed partial class WindowsShell
{
    readonly Timer updateTimer=new Timer {Interval=60*60*1000};
    string updateMessage="Checks include published beta builds. Downloads are manual.";
    bool checking,clearing;
    public event Action AppearanceChanged;
    public Func<Task<bool>> ClearSite;
    internal Func<bool> AskDiscard { get; set; }

    bool ConfirmDiscard()
    {
        if (pad==null || pad.IsDisposed || !pad.HasWork) return true;
        if (AskDiscard!=null) return AskDiscard();
        if (!pad.Visible) pad.Show();
        pad.Activate();
        return MessageBox.Show(pad,"Discard your Quick draft and staged file list? Your original files will stay on disk.",
            "Unsaved Quick draft",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }

    void ScheduleChecks()
    {
        updateTimer.Tick+=(s,e)=>AutoCheck();
        updateTimer.Start();
        AutoCheck();
    }
    async void AutoCheck()
    {
        if (disposed || checking || !prefs.CheckUpdates || !Updates.Due(prefs.LastCheck,DateTime.UtcNow.Ticks)) return;
        var result=await CheckUpdates();
        if (!disposed && prefs.CheckUpdates && result.StartsWith("New version"))
        {
            notice(result);
            menu.DropDown.Items["Settings"].Text="Settings · Update available";
            trayMenu.Items["Settings"].Text="Settings · Update available";
            if (prefs.Notifications) toasts.Show(form,true,()=>EditSettings(),()=>EditSettings(),()=>{},()=>{});
        }
    }
    async Task<string> CheckUpdates()
    {
        if (checking) return "Check already in progress.";
        checking=true;
        try
        {
            Version version=await Updates.Check();
            updateMessage=version==null ? "No newer published build found." : "New version "+version+" available.";
        }
        catch (Updates.UnpublishedFeedException) { updateMessage="Release feed is not public yet."; }
        catch (Exception) { updateMessage="GitHub unavailable. Try again later."; }
        finally { checking=false; }
        if (!disposed)
        {
            prefs.LastCheck=DateTime.UtcNow.Ticks;
            Save();
        }
        return updateMessage;
    }

    async void EditSettings()
    {
        if (clearing || FocusChild()) return;
        if (!form.Visible) Full();
        bool reset=false;
        using (var dialog=new SettingsDialog(prefs,CheckUpdates,updateMessage))
        {
            var answer=dialog.ShowDialog(form);
            if (answer==DialogResult.OK)
            {
                dialog.Apply(prefs);
                form.TopMost=quick ? prefs.PinQuick : prefs.PinMain;
                Chrome.SetMode(prefs.Appearance);
                form.BackColor=Chrome.Bar;
                Chrome.Window(form.Handle);
                form.Invalidate(true);
                if (pad!=null && !pad.IsDisposed) pad.RefreshTheme();
                if (launcher!=null) launcher.Invalidate();
                if (AppearanceChanged!=null) AppearanceChanged();
                Save();
                AutoCheck();
            }
            reset=dialog.ResetRequested;
        }
        if (!reset || ClearSite==null || disposed) return;
        if (MessageBox.Show(form,"Clear sign-in, site storage, cookies and cache for this app? This includes sign-in providers. The page will close and unsent input may be lost.\n\nYour online chats, other browsers and Windows settings will stay unchanged.",
            "Sign out and clear web data",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes ||
            !ConfirmDiscard()) return;
        bool success=await ClearSession();
        if (!disposed) MessageBox.Show(form,success ? "Local web data cleared." : "Could not confirm data removal. Try again or sign out on muse.ai.",
            "Amused",MessageBoxButtons.OK,success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    internal async Task<bool> ClearSession()
    {
        // Prevent new edits while clearing. Keep the draft if WebView2 cannot sign out.
        if (pad!=null && !pad.IsDisposed) pad.Hide();
        clearing=true;
        ClearAlerts();
        bool success=false;
        try { success=await ClearSite(); }
        catch (Exception ex) { Release.Report("Clear web data",ex); }
        finally { clearing=false; }
        if (success && pad!=null) { pad.Dispose(); pad=null; }
        return success;
    }
}

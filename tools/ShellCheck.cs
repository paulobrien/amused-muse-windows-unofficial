using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Speech.Synthesis;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// Executed separately, with local test content only. Never use the interactive profile.
static class ShellCheck
{
    static string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ShellCheck");
    static string log = Path.Combine(folder,"result.txt");

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);

    static void ClickMaximize(ChromeForm window,bool cancel)
    {
        var button=window.Header.Items["Maximize"].Bounds;
        int x=cancel ? button.Left-10 : button.Left+button.Width/2;
        SendMessage(window.Handle,0xa1,(IntPtr)9,IntPtr.Zero);
        SendMessage(window.Handle,0x202,IntPtr.Zero,(IntPtr)(x | ((button.Height/2)<<16)));
    }

    static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        File.AppendAllText(log,"PASS " + label + Environment.NewLine);
    }

    static void CheckMicrophoneSession()
    {
        const string site="https://muse.ai/";
        var mic=new MicrophoneSession();
        Func<MicrophoneSession.Decision> press=()=>mic.Request(site,true,true,false);
        Check(press()==MicrophoneSession.Decision.Ask && press()==MicrophoneSession.Decision.Ask,
            "No stored consent on first use or after declining");
        int pending=mic.Revision;
        mic.DocumentChanged(site);
        Check(!mic.Approve(pending),"Discard a prompt after navigation");
        Check(mic.Approve(mic.Revision) && press()==MicrophoneSession.Decision.Allow &&
            press()==MicrophoneSession.Decision.Allow,"Approve once for repeated mic button presses");
        Check(mic.Request(site,false,true,false)==MicrophoneSession.Decision.Deny &&
            mic.Request(site,true,false,false)==MicrophoneSession.Decision.Deny &&
            mic.Request(site,true,true,true)==MicrophoneSession.Decision.Deny &&
            mic.Request("https://accounts.google.com/",true,true,false)==MicrophoneSession.Decision.Deny,
            "Approval still requires foreground, direct action, free mic and exact site");
        mic.DocumentChanged(site+"chat");
        Check(press()==MicrophoneSession.Decision.Allow,"Same-site document retains consent");
        mic.Revoke();
        mic.DocumentChanged(site);
        Check(!mic.Approved && press()==MicrophoneSession.Decision.Ask,"Stop mic followed by reload prompts next time");
        mic.Approve(mic.Revision);
        mic.DocumentChanged("https://www.meta.com/");
        mic.DocumentChanged(site);
        Check(press()==MicrophoneSession.Decision.Ask,"Leaving the site clears consent");
    }

    static void Capture(Control control,string name)
    {
        using (var bitmap = new Bitmap(control.Width,control.Height))
        {
            control.DrawToBitmap(bitmap,new Rectangle(Point.Empty,control.Size));
            bitmap.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static async Task CaptureDemo(TitleBar strip,WebView2 web)
    {
        // Both surfaces come from the isolated host. No desktop or account capture.
        using (var stream=new MemoryStream())
        {
            await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
            stream.Position=0;
            using (var page=Image.FromStream(stream))
            using (var shot=new Bitmap(strip.Width,strip.Height+web.Height))
            {
                strip.DrawToBitmap(shot,new Rectangle(Point.Empty,strip.Size));
                using (var g=Graphics.FromImage(shot)) g.DrawImage(page,0,strip.Height,web.Width,web.Height);
                shot.Save(Path.Combine(folder,"amused.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }

    // Exercise native download events and HTML file handling entirely offline.
    static async Task CheckFiles(CoreWebView2 core)
    {
        var path=Path.Combine(folder,Guid.NewGuid().ToString("N")+".txt");
        var done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler<CoreWebView2DownloadStartingEventArgs> handle=(s,e)=>{
            e.Handled=true;
            e.ResultFilePath=path;
            var op=e.DownloadOperation;
            op.StateChanged+=(sender,args)=>{
                if (op.State!=CoreWebView2DownloadState.InProgress)
                    done.TrySetResult(op.State==CoreWebView2DownloadState.Completed);
            };
        };
        core.DownloadStarting+=handle;
        try
        {
            string result=await core.ExecuteScriptAsync(@"(()=>{
                const input=document.createElement('input');
                input.type='file';
                const transfer=new DataTransfer();
                transfer.items.add(new File(['Amused sample'],'amused.txt',{type:'text/plain'}));
                input.files=transfer.files;
                const a=document.createElement('a');
                a.href=URL.createObjectURL(input.files[0]); a.download='amused.txt';
                a.click();
                return input.files[0].name==='amused.txt' && input.files[0].size===13;
            })()");
            Check(result=="true","Offline attachment input accepts a synthetic text file");
            Check(await Task.WhenAny(done.Task,Task.Delay(8000))==done.Task && await done.Task &&
                File.ReadAllText(path)=="Amused sample","WebView2 writes the exact synthetic attachment bytes");
        }
        finally { core.DownloadStarting-=handle; }
    }

    static void CheckOfflinePolicies()
    {
        Check(Connected.CheckPolicy(),"Allow supported account navigation and reject unrelated destinations");
        foreach (var kind in new[] {
            CoreWebView2ProcessFailedKind.GpuProcessExited,
            CoreWebView2ProcessFailedKind.UtilityProcessExited,
            CoreWebView2ProcessFailedKind.FrameRenderProcessExited,
            CoreWebView2ProcessFailedKind.RenderProcessUnresponsive
        })
            Check(Connected.ProcessFailureMessage(kind,false)==null,"Preserve page status on "+kind);
        Check(Connected.ProcessFailureMessage(CoreWebView2ProcessFailedKind.RenderProcessExited,false).Contains("Home") &&
            Connected.ProcessFailureMessage(CoreWebView2ProcessFailedKind.RenderProcessExited,true).Contains("Close") &&
            Connected.ProcessFailureMessage(CoreWebView2ProcessFailedKind.BrowserProcessExited,false).Contains("Retry"),
            "Offer distinct recovery for page, popup and browser exits");
        Check(Connected.CanDrop("https://muse.ai/chat",true,true) &&
            !Connected.CanDrop("https://muse.ai/",false,true) &&
            !Connected.CanDrop("https://muse.ai/",true,false) &&
            !Connected.CanDrop("https://accounts.google.com/",true,true) &&
            !Connected.CanDrop("file:///test",true,true),"External drops require a loaded main Muse document");
        Check(DocumentTypes.Supported("notes.PDF") && !DocumentTypes.Supported("notes.pdf.exe") &&
            !DocumentTypes.Supported("notes\u202E.exe.txt"),"Download name filtering");
        Check(Connected.IsMuse("https://muse.ai/chat") && !Connected.IsMuse("https://test.muse.ai") &&
            !Connected.IsMuse("http://muse.ai") && !Connected.IsMuse("https://muse.ai.example/"),
            "Device prompts require the primary HTTPS origin");
        string voicePath=Path.Combine(folder,"voice-settings.xml");
        var optionsTest=new DesktopPreferences { Voice=DesktopPreferences.SuggestedVoice, Floating=true,
            LauncherBounds=new Rectangle(50,65,112,112) };
        Check(optionsTest.Save(voicePath) && DesktopPreferences.Load(voicePath).Voice==optionsTest.Voice &&
            DesktopPreferences.Load(voicePath).LauncherBounds==optionsTest.LauncherBounds,
            "Remember voice shortcut and launcher location");
        optionsTest.Voice=optionsTest.Shortcut;
        Check(optionsTest.Save(voicePath) && DesktopPreferences.Load(voicePath).Voice==Keys.None,
            "Ignore duplicate dictation binding on load");
        string existing=Path.Combine(folder,"existing.txt");
        File.WriteAllText(existing,"Sample");
        var target=Path.Combine(folder,Guid.NewGuid().ToString("N"));
        Check(DocumentTypes.CanSave("file.txt",target+".TXT") &&
            !DocumentTypes.CanSave("file.txt",target+".pdf") && !DocumentTypes.CanSave("file.txt",existing),
            "Only save to a new name with the original extension");
        string cleanPath=Path.Combine(folder,Guid.NewGuid().ToString("N")+".xml");
        Check(DesktopPreferences.Load(cleanPath).CheckUpdates,"New installs check for updates by default");
        string legacy=Path.Combine(folder,"legacy.xml");
        File.WriteAllText(legacy,"<windows><shortcut>0</shortcut></windows>");
        var migrated=DesktopPreferences.Load(legacy);
        Check(migrated.CheckUpdates,"Older profiles without an update preference use the new default");
        migrated.CheckUpdates=false;
        Check(migrated.Save(legacy) && !DesktopPreferences.Load(legacy).CheckUpdates,"Preserve an update opt-out across launches");
        migrated.CheckUpdates=true;
        Check(migrated.Save(legacy) && DesktopPreferences.Load(legacy).CheckUpdates,"Remember re-enabled update checks");
        string malformed=Path.Combine(folder,"malformed.xml");
        File.WriteAllText(malformed,"<windows><shortcut>");
        var defaults=DesktopPreferences.Load(malformed);
        Check(!defaults.CheckUpdates && !defaults.Notifications && !defaults.StartHidden &&
            !defaults.Floating && defaults.Voice==Keys.None && defaults.PinQuick && !defaults.PinMain,
            "Unreadable preferences keep the window visible and suppress automatic checks");
    }

    static void CheckMonitorLayouts()
    {
        // Simulate a second monitor left of and above the primary one, with
        // a 12 px horizontal and 8 px vertical sizing frame on each side.
        var monitor=new Rectangle(-1920,-240,1920,1080);
        foreach (var work in new[] {
            new Rectangle(-1920,-240,1920,1032), new Rectangle(-1920,-192,1920,1032),
            new Rectangle(-1872,-240,1872,1080), new Rectangle(-1920,-240,1872,1080), monitor
        })
        {
            var frame=ChromeForm.MaximizedFrame(monitor,work,new Size(work.Width+24,work.Height+16));
            frame.Offset(monitor.Location);
            frame.Inflate(-12,-8);
            Check(frame==work,"Monitor-relative maximise respects reserved space "+work);
        }
    }

    static void CheckMaximized(ChromeForm window,string action)
    {
        var screen=Screen.FromControl(window);
        var client=window.RectangleToScreen(window.ClientRectangle);
        File.AppendAllText(log,"Maximize: monitor="+screen.Bounds+" work="+screen.WorkingArea+
            " window="+window.Bounds+" client="+client+"\n");
        Check(window.WindowState==FormWindowState.Maximized && screen.WorkingArea==client,
            action+" fills the work area without covering the taskbar");
    }

    static void CheckReleaseAndRecovery()
    {
        var v=new Version("0.4.0");
        string releases="[{\"tag_name\":\"v0.4.1\",\"prerelease\":true},{\"tag_name\":\"v9.0.0\",\"draft\":true},{\"tag_name\":\"v1.2.3/redirect\"}]";
        Check(Updates.Newer(releases,v)==new Version("0.4.1"),"Only numeric published release tags qualify");
        Check(Updates.Newer(releases,new Version("0.4.1"))==null && Updates.Newer("[]",v)==null,"No downgrade or duplicate update");
        Check(Updates.Due(0,10) && Updates.Due(100,100+TimeSpan.TicksPerDay) && !Updates.Due(100,101),"Daily check schedule");
        var plan=new RecoveryPlan();
        Check(plan.Next(CoreWebView2WebErrorStatus.CertificateExpired)==0 && plan.Next(CoreWebView2WebErrorStatus.OperationCanceled)==0,"No certificate or cancelled retries");
        var offline=CoreWebView2WebErrorStatus.Disconnected;
        Check(plan.Next(offline)==3000 && plan.Next(offline)==10000 && plan.Next(offline)==30000 && plan.Next(offline)==0,"Bounded network retries");
        plan.Success();
        Check(plan.Next(offline)==3000,"Connection recovery resets backoff");
        Check(DesktopAlerts.Document(false).GetElementsByTagName("action").Length==3 &&
            DesktopAlerts.Document(true).GetElementsByTagName("action").Length==2,"Windows notification action payloads");
    }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "signal")
        {
            using (var secondary = new WindowSignal("ShellCheck"))
                return secondary.Primary ? 1 : 0;
        }
        Directory.CreateDirectory(folder);
        File.WriteAllText(log,"");
        try { return Run(args); }
        catch (Exception ex) { File.AppendAllText(log,"FAIL "+ex+Environment.NewLine); return 1; }
    }

    static int Run(string[] args)
    {
        bool screenshots=args.Length==1 && args[0]=="--screenshots";
        if (args.Length>0 && !screenshots && !(args.Length==1 && args[0]=="--ci"))
            throw new ArgumentException("Expected --ci, --screenshots or no arguments");
        CheckMicrophoneSession();
        CheckReleaseAndRecovery();
        CheckOfflinePolicies();
        CheckMonitorLayouts();
        string cache = Release.PrepareComponents(folder);
        string loader = Path.Combine(cache,"WebView2Loader.dll");
        string reference = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WebView2Loader.dll");
        Check(File.ReadAllBytes(loader).Length==File.ReadAllBytes(reference).Length,"Extract isolated runtime support files");
        File.WriteAllText(loader,"incomplete test file");
        Release.PrepareComponents(folder);
        Check(System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(reference),File.ReadAllBytes(loader)),
            "Repair corrupt test loader byte for byte");
        if (args.Length==1 && args[0]=="--ci") return 0;
        int exit = 1;
        using (var startup=new ChromeForm { WindowState=FormWindowState.Maximized })
        {
            startup.Header.Complete();
            startup.Controls.Add(startup.Header);
            startup.Show();
            CheckMaximized(startup,"Starting maximised");
            startup.Close();
        }
        using (var window = new ChromeForm { Size=new Size(Chrome.Px(1000),Chrome.Px(700)), MinimumSize=new Size(Chrome.Px(520),Chrome.Px(440)),
            Text="Amused shell check", Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath) })
        using (var primary = new WindowSignal("ShellCheck"))
        {
            var web = new WebView2 { Dock=DockStyle.Fill };
            var strip = window.Header;
            strip.SetStatus(new ToolStripStatusLabel("https://muse.ai"));
            var stopMic=new ToolStripButton("Stop mic") { Name="StopMic", Available=false };
            strip.Add(stopMic,78);
            window.Controls.Add(web);
            window.Controls.Add(strip);
            var path = Path.Combine(folder,"settings.xml");
            File.WriteAllText(path,"<windows><shortcut>0</shortcut><main x='15' y='20' width='920' height='610'/></windows>");
            Check(DesktopPreferences.Load(path).Main.Width==Chrome.Px(920),"Migrate previous window size to system DPI");
            // Keep the test window offline. The settings demo below uses fresh app defaults.
            var prefs = new DesktopPreferences { Shortcut=Keys.None, ToTray=true, CheckUpdates=false };
            Check(prefs.Save(path),"Write isolated preferences");
            var shell = new WindowsShell(window,s => File.AppendAllText(log,s+"\n"),path,()=>{},()=>{});
            strip.Complete();
            var deadline = new Timer { Interval=60000 };
            deadline.Tick += (s,e) => { File.AppendAllText(log,"Timeout\n"); shell.AskDiscard=()=>true; shell.Quit(); };
            window.Shown += async (s,e) => {
                deadline.Start();
                try
                {
                    Check(primary.Primary,"Primary owns the test window signal");
                    var activated = new TaskCompletionSource<bool>();
                    primary.Listen(window,()=> { shell.Full(); activated.TrySetResult(true); });
                    var env = await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"InPrivate"));
                    var options = env.CreateCoreWebView2ControllerOptions();
                    options.IsInPrivateModeEnabled=true;
                    await web.EnsureCoreWebView2Async(env,options);
                    var core = web.CoreWebView2;
                    Release.Runtime=env.BrowserVersionString;
                    var loaded = new TaskCompletionSource<bool>();
                    int loads=0;
                    core.NavigationCompleted += (o,a) => { loads++; loaded.TrySetResult(a.IsSuccess); };
                    using (var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("sample.html")))
                        core.NavigateToString(reader.ReadToEnd());
                    Check(await loaded.Task && core.Profile.IsInPrivateModeEnabled,"InPrivate test document");
                    bool theme=Chrome.Dark;
                    if (screenshots)
                    {
                        var originalBounds=window.Bounds;
                        window.Bounds=WindowsShell.Fit(new Rectangle(originalBounds.Location,
                            new Size(Chrome.Px(1400),Chrome.Px(930))),Screen.FromControl(window).WorkingArea,window.MinimumSize);
                        Chrome.Dark=true;
                        await Task.Delay(350);
                        await CaptureDemo(strip,web);
                        window.Bounds=originalBounds;
                        await Task.Yield();
                    }
                    await CheckFiles(core);
                    await core.ExecuteScriptAsync("document.getElementById('draft').value='unsent test'");
                    var normal = window.Bounds;

                    Check(strip.Hit(new Point(Chrome.Px(130),Chrome.Px(20)))==2 &&
                        strip.Hit(new Point(strip.Items["Maximize"].Bounds.Left+10,Chrome.Px(20)))==9 &&
                        strip.Hit(new Point(Chrome.Px(130),1))==12,"Drag, maximize and resize hit targets");
                    ClickMaximize(window,true);
                    Check(window.WindowState==FormWindowState.Normal,"Cancel maximize outside button");
                    for(int cycle=0; cycle<2; cycle++)
                    {
                        if (cycle==0) ClickMaximize(window,false);
                        else SendMessage(window.Handle,0xa3,(IntPtr)2,IntPtr.Zero);
                        await Task.Delay(250);
                        CheckMaximized(window,cycle==0 ? "Maximise button" : "Title bar double-click");
                        if (cycle==1)
                        {
                            shell.Compact();
                            Check(shell.IsQuick && window.WindowState==FormWindowState.Normal,"Leave maximised mode for Quick Chat");
                            shell.Full();
                            await Task.Delay(150);
                            CheckMaximized(window,"Returning from Quick Chat");
                        }
                        ClickMaximize(window,false);
                        await Task.Delay(250);
                        Check(window.WindowState==FormWindowState.Normal && window.Bounds==normal,"Restore original bounds");
                    }
                    var more = (ToolStripDropDownButton)strip.Items["More"];
                    // Inspect the menu synchronously before a focus change can dismiss it.
                    shell.OpenMenu();
                    var keys=(ToolStripMenuItem)more.DropDown.Items["QuickShortcut"];
                    Check(more.DropDown.Visible && keys!=null && more.DropDown.Items["Settings"]!=null &&
                        more.DropDown.Items["About"]!=null && more.DropDown.Items["Draft"]!=null &&
                        more.DropDown.Items["Launcher"]!=null,"Window menu exposes the main controls");
                    if (screenshots)
                    {
                        keys.ShortcutKeyDisplayString=QuickKey.Label(DesktopPreferences.DefaultKeys);
                        keys.Select();
                        Capture(more.DropDown,"menu");
                    }
                    more.HideDropDown();
                    using (var settings=new SettingsDialog(new DesktopPreferences(),()=>Task.FromResult("No newer published build found."),"Checks include published beta builds. Downloads are manual."))
                    {
                        settings.Show(window);
                        await Task.Delay(160);
                        if (screenshots) Capture(settings,"settings");
                        var beta=new DesktopPreferences();
                        ((Button)settings.Controls["Theme"]).PerformClick();
                        foreach (Control item in settings.Controls) if (item is CheckBox) ((CheckBox)item).Checked=!((CheckBox)item).Checked;
                        settings.Apply(beta);
                        string file=Path.Combine(folder,"beta.xml");
                        Check(beta.Save(file),"Save beta settings");
                        beta=DesktopPreferences.Load(file);
                        Check(beta.Appearance=="Light" && beta.StartHidden && beta.PinMain && !beta.PinQuick && !beta.CheckUpdates,"Appearance, pinning, updates and hidden startup round trip");
                        settings.Close();
                    }
                    Check(!DesktopPreferences.Load(path).Floating && DesktopPreferences.Load(path).Voice==Keys.None,
                        "Launcher and global dictation opt in");
                    more.DropDown.Items["Launcher"].PerformClick();
                    Check(DesktopPreferences.Load(path).Floating,"Launcher preference enabled");
                    shell.CountAlert();
                    shell.CountAlert();
                    Check(shell.AlertCount==2 && window.Text.StartsWith("(2)"),"Count private background alerts");
                    shell.ClearAlerts();
                    Check(shell.AlertCount==0 && window.Text=="Amused shell check","Reset alert indicator");
                    more.DropDown.Items["Launcher"].PerformClick();
                    Check(!DesktopPreferences.Load(path).Floating,"Launcher disabled");
                    using (var pad=new DraftPad(()=>{},()=>false))
                    {
                        pad.Show();
                        await Task.Delay(130);
                        Check(!pad.Listening && pad.Draft=="" && pad.FileCount==0,"Draft starts empty and microphone off");
                        pad.AppendWords("Review the meeting notes.");
                        pad.AppendWords("What should we do next?");
                        var sample=Path.Combine(folder,"Meeting notes.txt");
                        File.WriteAllText(sample,"Local test fixture");
                        pad.Stage(new[]{sample,sample,folder,Application.ExecutablePath,Path.Combine(folder,"missing.txt")});
                        Check(pad.FileCount==1,"Stage once and reject missing, folder and executable inputs");
                        var itinerary=Path.Combine(folder,"Itinerary.md");
                        File.WriteAllText(itinerary,"Visit the harbour");
                        pad.Stage(new[]{itinerary});
                        Check(pad.FileCount==2 && pad.HasWork,"Staging multiple local files");
                        if (screenshots) Capture(pad,"quick-draft");
                        for(int i=0;i<10;i++)
                        {
                            var file=Path.Combine(folder,"sample-"+i+".txt");
                            File.WriteAllText(file,"Sample");
                            pad.Stage(new[]{file});
                        }
                        Check(pad.FileCount==10,"Staging stops at ten distinct files");
                        pad.Close();
                        Check(!pad.Visible && !pad.IsDisposed && pad.Draft=="Review the meeting notes. What should we do next?",
                            "Closing Quick draft preserves local edits while running");
                        pad.Show();
                        foreach (Control c in pad.Controls) if (c.Text=="Clear") ((Button)c).PerformClick();
                        Check(pad.FileCount==0 && pad.Draft.Length==0 && File.Exists(sample),"Clear draft leaves files intact");
                    }
                    using (var voiceDialog=new ShortcutDialog(Keys.None,k=>true,true))
                    {
                        voiceDialog.Show(window);
                        await Task.Delay(100);
                        foreach (Control c in voiceDialog.Controls) if (c.Text=="Default") ((Button)c).PerformClick();
                        Check(voiceDialog.Choice==DesktopPreferences.SuggestedVoice,"Voice shortcut default");
                        voiceDialog.Close();
                    }
                    using (var about=new AboutDialog(window.Icon))
                    {
                        about.Show(window);
                        await Task.Delay(160);
                        Button toggle=null;
                        TextBox license=null;
                        foreach (Control control in about.Controls)
                        {
                            if (control.Text=="WebView2 licence") toggle=control as Button;
                            if (control is TextBox) license=(TextBox)control;
                        }
                        toggle.PerformClick();
                        Check(about.Text=="About Amused" && strip.Items["Brand"].Text=="Amused" &&
                            Application.ProductName=="Amused" && license.Visible && license.Text.Contains("Microsoft Corporation") &&
                            Release.Version==Application.ProductVersion,"About version and embedded licence");
                        toggle.PerformClick();
                        Check(!license.Visible && about.CancelButton!=null,"About returns from licence");
                        about.Close();
                    }
                    using (var dialog=new ShortcutDialog(DesktopPreferences.DefaultKeys,k=>true))
                    {
                        dialog.Show(window);
                        await Task.Delay(160);
                        Check(dialog.Header.Items["Close"].Placement==ToolStripItemPlacement.Main &&
                            dialog.AcceptButton!=null && dialog.CancelButton!=null,"Shortcut editor controls");
                        dialog.Close();
                    }
                    shell.Compact();
                    Check(shell.IsQuick && window.TopMost && window.Width <= normal.Width,"Quick Chat window");
                    Check(strip.Items["Quick"].Available && strip.Items["More"].Available &&
                        strip.Items["Close"].Placement == ToolStripItemPlacement.Main,"Compact toolbar accessible");
                    window.Width=window.MinimumSize.Width;
                    stopMic.Available=true;
                    Check(strip.Items["Status"].Width>=Chrome.Px(88) && stopMic.Placement==ToolStripItemPlacement.Main &&
                        strip.Items["Close"].Placement==ToolStripItemPlacement.Main,"Narrowest window fits microphone and origin");
                    stopMic.Available=false;
                    Chrome.Dark=theme;
                    window.Bounds = WindowsShell.Fit(new Rectangle(50,50,550,520),
                        Screen.FromControl(window).WorkingArea,window.MinimumSize);
                    var compact = window.Bounds;
                    shell.Full();
                    Check(!shell.IsQuick && !window.TopMost && window.Bounds==normal,"Restore full placement");
                    shell.Compact();
                    Check(window.Bounds==compact,"Remember Quick Chat size");
                    shell.AllowHide = () => false;
                    shell.Hide();
                    Check(window.Visible,"Hide guard for microphone permission");
                    shell.AllowHide = () => true;
                    window.Close();
                    Check(!window.Visible && !window.IsDisposed,"Close to tray");
                    var psi = new ProcessStartInfo(Application.ExecutablePath,"signal") { UseShellExecute=false, CreateNoWindow=true };
                    using (var child=Process.Start(psi))
                    {
                        await Task.WhenAny(activated.Task,Task.Delay(5000));
                        Check(activated.Task.IsCompleted && child.WaitForExit(2500) && child.ExitCode==0 &&
                            window.Visible && !shell.IsQuick,"Second process restores existing window");
                    }
                    Check(loads==1 && await core.ExecuteScriptAsync("document.getElementById('draft').value === 'unsent test'")=="true",
                        "One navigation and draft intact through resize, hide and second launch");
                    using (var one=new QuickKey(()=>{}))
                    using (var two=new QuickKey(()=>{}))
                    {
                        var first = Keys.Control|Keys.Shift|Keys.Alt|Keys.D8;
                        var second = Keys.Control|Keys.Shift|Keys.Alt|Keys.D9;
                        Check(one.TryBind(first) && two.TryBind(second),"Register two temporary chords");
                        Check(!two.TryBind(first) && two.Binding==second && !one.TryBind(second),"Conflict preserves old chord");
                        Check(one.TryBind(Keys.None) && two.TryBind(first),"Release and rebind");
                        Check(!two.TryBind(Keys.A) && !two.TryBind(Keys.Control),"Reject incomplete shortcuts");
                    }
                    var data = DesktopPreferences.Load(path);
                    Check(data.ToTray && !data.Notifications && data.Shortcut==Keys.None && data.Main==normal &&
                        data.Compact==compact,"Preference round trip");
                    var area = new Rectangle(-1280,0,1280,720);
                    Check(area.Contains(WindowsShell.Fit(new Rectangle(4000,-900,3000,1500),area,window.MinimumSize)),
                        "Clamp to a remaining monitor");
                    using (var audio = new MemoryStream())
                    using (var synthesizer=new SpeechSynthesizer())
                    using (var samplePad=new DraftPad(()=>{},()=>true))
                    {
                        synthesizer.SetOutputToWaveStream(audio);
                        synthesizer.Speak("Good morning. How are you today?");
                        synthesizer.SetOutputToNull();
                        audio.Position=0;
                        samplePad.Show(window);
                        samplePad.Activate();
                        await Task.Delay(120);
                        samplePad.BeginHold(()=>true,audio);
                        Check(samplePad.Listening,"Synthetic stream starts the same dictation controls");
                        for(int poll=0; poll<100 && samplePad.Listening; poll++) await Task.Delay(60);
                        Check(!samplePad.Listening && !String.IsNullOrWhiteSpace(samplePad.Draft),
                            "Local dictation from synthetic speech populates draft and releases input");
                        File.AppendAllText(log,"Synthetic result "+samplePad.Draft+"\n");
                        audio.Position=0;
                        string before=samplePad.Draft;
                        samplePad.BeginHold(()=>true,audio);
                        samplePad.Hide();
                        Check(!samplePad.Listening && samplePad.Draft==before,"Hiding cancels capture without replacing earlier text");
                    }
                    var cookie=core.CookieManager.CreateCookie("sample","synthetic","example.invalid","/");
                    core.CookieManager.AddOrUpdateCookie(cookie);
                    Check((await core.CookieManager.GetCookiesAsync("https://example.invalid/")).Count>0,"Test-only site data exists");
                    await Connected.ClearProfile(core);
                    Check((await core.CookieManager.GetCookiesAsync("https://example.invalid/")).Count==0,"Local sign-out clears isolated cookies");
                    more.DropDown.Items["Draft"].PerformClick();
                    DraftPad livePad=null;
                    foreach(Form f in Application.OpenForms) if (f is DraftPad) livePad=(DraftPad)f;
                    livePad.Stage(new[]{Path.Combine(folder,"Meeting notes.txt")});
                    Check(livePad.HasWork && livePad.Draft=="","Staged files alone require a discard prompt");
                    livePad.AppendWords("Do not lose this sample");
                    livePad.Hide();
                    shell.AskDiscard=()=>false;
                    shell.Quit();
                    Check(!window.IsDisposed && livePad.HasWork,"Cancelling quit protects even a hidden draft");
                    shell.ClearSite=()=>Task.FromResult(false);
                    Check(!await shell.ClearSession() && !livePad.IsDisposed && livePad.HasWork,
                        "Failed sign-out preserves draft and files");
                    shell.ClearSite=()=>Task.FromResult(true);
                    Check(await shell.ClearSession() && livePad.IsDisposed,"Confirmed successful sign-out removes the draft");
                    exit = 0;
                }
                catch (Exception ex) { File.AppendAllText(log,ex.ToString()); }
                finally { deadline.Stop(); shell.AskDiscard=()=>true; shell.Quit(); }
            };
            Application.Run(window);
            deadline.Dispose();
            shell.Dispose();
            if (!window.IsDisposed) exit=1;
        }
        return exit;
    }
}

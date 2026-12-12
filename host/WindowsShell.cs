using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;

// Only a show-window signal crosses process boundaries. No URLs or app data.
sealed class WindowSignal : IDisposable
{
    readonly EventWaitHandle signal;
    RegisteredWaitHandle listener;
    public readonly bool Primary;

    public WindowSignal(string channel)
    {
        string name = @"Local\MuseWindowsCompanion." + WindowsIdentity.GetCurrent().User.Value + "." + channel;
        signal = new EventWaitHandle(false, EventResetMode.AutoReset, name, out Primary);
        if (!Primary) signal.Set();
    }

    public void Listen(Form window, Action show)
    {
        listener = ThreadPool.RegisterWaitForSingleObject(signal, (state, timedOut) => {
            try { window.BeginInvoke(show); }
            catch (InvalidOperationException) { /* window is closing */ }
        }, null, Timeout.Infinite, false);
    }

    public void Dispose()
    {
        if (listener != null) listener.Unregister(null);
        signal.Dispose();
    }
}

sealed class DesktopPreferences
{
    public const Keys DefaultKeys = Keys.Control | Keys.Alt | Keys.Space;
    public const Keys SuggestedVoice = Keys.Control | Keys.Alt | Keys.D;
    public Keys Shortcut = DefaultKeys;
    public Keys Voice;
    public bool ToTray, Notifications, Maximized, Floating;
    public bool StartHidden, PinMain;
    public bool CheckUpdates=true;
    public bool PinQuick=true;
    public string Appearance="System";
    public long LastCheck;
    public Rectangle Main, Compact, LauncherBounds;

    static Rectangle ReadBounds(XElement element,int dpi)
    {
        if (element==null || dpi<=0) return Rectangle.Empty;
        double ratio=(double)Chrome.Px(96)/dpi;
        Func<string,int> read = key => (int)Math.Round((int)element.Attribute(key)*ratio);
        return new Rectangle(read("x"),read("y"),read("width"),read("height"));
    }

    static XElement BoundsElement(string name, Rectangle bounds)
    {
        return new XElement(name, new XAttribute("x",bounds.X), new XAttribute("y",bounds.Y),
            new XAttribute("width",bounds.Width), new XAttribute("height",bounds.Height));
    }

    public static DesktopPreferences Load(string file)
    {
        if (!File.Exists(file)) return new DesktopPreferences();
        try
        {
            var x = XElement.Load(file);
            var shortcut = (Keys)(int)x.Element("shortcut");
            var voice = (Keys)((int?)x.Element("voice") ?? 0);
            // Earlier, DPI-virtualized builds stored coordinates in 96 DPI units.
            int dpi=(int?)x.Attribute("dpi") ?? 96;
            return new DesktopPreferences {
                Shortcut = QuickKey.Valid(shortcut) ? shortcut : Keys.None,
                Voice = QuickKey.Valid(voice) && voice!=shortcut ? voice : Keys.None,
                Floating = (bool?)x.Element("floating") ?? false,
                StartHidden = (bool?)x.Element("startHidden") ?? false,
                PinMain = (bool?)x.Element("pinMain") ?? false,
                PinQuick = (bool?)x.Element("pinQuick") ?? true,
                CheckUpdates = (bool?)x.Element("checkUpdates") ?? true,
                LastCheck = (long?)x.Element("lastCheck") ?? 0,
                Appearance = Chrome.ValidMode((string)x.Element("appearance")),
                LauncherBounds = ReadBounds(x.Element("launcher"),dpi),
                ToTray = (bool?)x.Element("tray") ?? false,
                Notifications = (bool?)x.Element("notifications") ?? false,
                Maximized = (bool?)x.Element("maximized") ?? false,
                Main = ReadBounds(x.Element("main"),dpi), Compact = ReadBounds(x.Element("compact"),dpi)
            };
        }
        // An unreadable preferences file may contain an opt-out. Avoid contacting GitHub in that case.
        catch (Exception) { return new DesktopPreferences { CheckUpdates=false }; }
    }

    public bool Save(string file)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var document=new XElement("windows", new XAttribute("dpi",Chrome.Px(96)), new XElement("shortcut",(int)Shortcut),
                new XElement("voice",(int)Voice), new XElement("floating",Floating), BoundsElement("launcher",LauncherBounds),
                new XElement("startHidden",StartHidden), new XElement("pinMain",PinMain), new XElement("pinQuick",PinQuick),
                new XElement("appearance",Appearance), new XElement("checkUpdates",CheckUpdates), new XElement("lastCheck",LastCheck),
                new XElement("tray",ToTray), new XElement("notifications",Notifications),
                new XElement("maximized",Maximized), BoundsElement("main", Main),
                BoundsElement("compact", Compact));
            // Windows can briefly lock a file between successive atomic replacements.
            for (int attempt=0; ; attempt++)
            {
                try
                {
                    document.Save(file+".tmp");
                    if (File.Exists(file)) File.Replace(file+".tmp",file,null);
                    else File.Move(file+".tmp",file);
                    break;
                }
                catch (IOException ex)
                {
                    int code=ex.HResult & 0xffff;
                    // Sharing or lock violation, or ReplaceFile's ERROR_UNABLE_TO_REMOVE_REPLACED.
                    if (attempt>=2 || (code!=32 && code!=33 && code!=1175)) throw;
                    Thread.Sleep(15*(attempt+1));
                }
            }
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

// A message-only window keeps the shortcut independent of form handle recreation.
sealed class QuickKey : NativeWindow, IDisposable
{
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    int activeId;
    public Keys Binding { get; private set; }
    readonly Action pressed;
    public QuickKey(Action callback)
    {
        pressed = callback;
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
    }

    public static bool Valid(Keys keys)
    {
        Keys key = keys & Keys.KeyCode;
        return keys == Keys.None || ((keys & ~(Keys.KeyCode|Keys.Control|Keys.Shift|Keys.Alt)) == 0 &&
            (keys & (Keys.Control|Keys.Alt)) != 0 &&
            (key == Keys.Space || (key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9)));
    }

    public static string Label(Keys keys)
    {
        return keys == Keys.None ? "Off" : new KeysConverter().ConvertToString(keys);
    }

    public bool TryBind(Keys keys)
    {
        if (!Valid(keys)) return false;
        if (keys == Binding) return true;
        int next = activeId == 1 ? 2 : 1;
        if (keys != Keys.None)
        {
            uint mods = 0x4000; // MOD_NOREPEAT
            if ((keys & Keys.Alt) != 0) mods |= 1;
            if ((keys & Keys.Control) != 0) mods |= 2;
            if ((keys & Keys.Shift) != 0) mods |= 4;
            if (!RegisterHotKey(Handle,next,mods,(uint)(keys & Keys.KeyCode))) return false;
        }
        // Keep the old binding until the replacement succeeds.
        if (activeId != 0) UnregisterHotKey(Handle,activeId);
        activeId = keys == Keys.None ? 0 : next;
        Binding = keys;
        return true;
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x312 && activeId != 0 && message.WParam.ToInt32() == activeId) pressed();
        else base.WndProc(ref message);
    }

    public void Dispose()
    {
        TryBind(Keys.None);
        DestroyHandle();
    }
}

sealed partial class WindowsShell : IDisposable
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "MuseWindowsCompanion";
    readonly Form form;
    readonly string file;
    readonly NotifyIcon tray;
    readonly DesktopAlerts toasts=new DesktopAlerts();
    Icon alertIcon;
    readonly QuickKey hotkey, voiceKey;
    readonly string title;
    Launcher launcher;
    DraftPad pad;
    int alertsSinceVisit;
    public bool Dictating { get { return pad!=null && pad.Listening; } }
    readonly ToolStripButton sizeButton;
    readonly ToolStripDropDownButton menu;
    readonly Action<string> notice;
    readonly DesktopPreferences prefs;
    readonly CompanionMenu trayMenu;
    readonly Action home, browser;
    bool quick, quitting, disposed, shortcutDialog;
    IntPtr previous;
    uint previousProcess;
    public bool IsQuick { get { return quick; } }
    public bool Notifications { get { return prefs.Notifications; } }
    public Func<bool> AllowHide = () => true;
    public event Action NotificationClicked;
    public event Action NotificationClosed;
    public event Action NotificationsDisabled;

    public WindowsShell(ChromeForm window, Action<string> setStatus, string settingsFile, Action goHome, Action openBrowser)
    {
        form = window;
        title=window.Text;
        home=goHome;
        browser=openBrowser;
        notice = setStatus;
        file = settingsFile;
        prefs = DesktopPreferences.Load(file);
        Chrome.SetMode(prefs.Appearance);
        form.BackColor=Chrome.Bar;
        form.TopMost=prefs.PinMain;
        if (!prefs.Main.IsEmpty)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Bounds = Fit(prefs.Main, Screen.FromRectangle(prefs.Main).WorkingArea, form.MinimumSize);
        }
        if (prefs.Maximized) form.WindowState = FormWindowState.Maximized;
        sizeButton = new ToolStripButton("Quick Chat", null, (s,e) => {
            if (quick) Full(); else Compact();
        });
        menu = new ToolStripDropDownButton("More") {
            Name="More", ShowDropDownArrow=false, AccessibleName="More options",
            ToolTipText="More options (Alt+M)", DropDown=new CompanionMenu()
        };
        sizeButton.Name="Quick";
        window.Header.Add(sizeButton,114);
        window.Header.Add(menu,46);
        hotkey = new QuickKey(ToggleQuick);
        voiceKey = new QuickKey(()=>ShowDraft(true,null));
        trayMenu = new CompanionMenu();
        Populate(menu.DropDown);
        Populate(trayMenu);
        tray = new NotifyIcon {
            Text = "Amused", Icon = form.Icon, ContextMenuStrip = trayMenu, Visible = true
        };
        tray.MouseClick += (s,e) => { if (e.Button == MouseButtons.Left) Full(); };
        tray.BalloonTipClicked += (s,e) => {
            Full();
            if (NotificationClicked != null) NotificationClicked();
        };
        tray.BalloonTipClosed += (s,e) => { if (NotificationClosed != null) NotificationClosed(); };
        form.Shown += (s,e) => {
            if (!hotkey.TryBind(prefs.Shortcut))
                notice("Shortcut unavailable. Choose another in More > Quick Chat shortcut.");
            if (!voiceKey.TryBind(prefs.Voice))
                notice("Dictation shortcut unavailable. Choose another in More.");
            if (prefs.Floating) ShowLauncher();
            UpdateShortcutHint();
            if (prefs.StartHidden) form.BeginInvoke(new Action(Hide));
            ScheduleChecks();
        };
        form.Activated += (s,e) => ClearAlerts();
        form.FormClosing += OnClosing;
        form.FormClosed += (s,e) => Dispose();
    }

    public static Rectangle Fit(Rectangle requested, Rectangle area, Size minimum)
    {
        int w = Math.Min(area.Width, Math.Max(minimum.Width,requested.Width));
        int h = Math.Min(area.Height, Math.Max(minimum.Height,requested.Height));
        return new Rectangle(Math.Max(area.Left, Math.Min(area.Right-w,requested.Left)),
            Math.Max(area.Top, Math.Min(area.Bottom-h,requested.Top)),w,h);
    }

    void Save()
    {
        if (!prefs.Save(file)) notice("Windows preferences could not be saved.");
    }

    void Remember()
    {
        if (form.WindowState == FormWindowState.Minimized) return;
        bool maximized = form.WindowState == FormWindowState.Maximized;
        Rectangle bounds = maximized ? form.RestoreBounds : form.Bounds;
        if (bounds.IsEmpty) return;
        if (quick) prefs.Compact = bounds;
        else { prefs.Main = bounds; prefs.Maximized = maximized; }
    }

    bool FocusChild()
    {
        if (disposed || shortcutDialog || clearing) return true;
        foreach (var child in form.OwnedForms)
            if (child.Visible) { child.Activate(); return true; }
        return false;
    }

    void ShowWindow(bool compact)
    {
        if (FocusChild()) return;
        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
        if (quick != compact)
        {
            Remember();
            quick = compact;
            form.WindowState = FormWindowState.Normal;
            var target = quick ? prefs.Compact : prefs.Main;
            var area = quick ? Screen.FromPoint(Cursor.Position).WorkingArea : Screen.FromRectangle(target).WorkingArea;
            if (quick && (target.IsEmpty || !area.IntersectsWith(target)))
            {
                int w = target.IsEmpty ? Chrome.Px(560) : target.Width;
                int h = target.IsEmpty ? Chrome.Px(640) : target.Height;
                target = new Rectangle(area.Left+(area.Width-w)/2, area.Top+(area.Height-h)/2,w,h);
            }
            form.Bounds = Fit(target,area,form.MinimumSize);
            form.TopMost = quick ? prefs.PinQuick : prefs.PinMain;
            sizeButton.Text = quick ? "Expand" : "Quick Chat";
            if (!quick && prefs.Maximized) form.WindowState = FormWindowState.Maximized;
            Save();
        }
        else if (form.WindowState == FormWindowState.Normal)
            form.Bounds = Fit(form.Bounds,Screen.FromRectangle(form.Bounds).WorkingArea,form.MinimumSize);
        form.Show();
        form.Activate();
        SetForegroundWindow(form.Handle);
    }

    public void Full() { ShowWindow(false); }

    public void Compact()
    {
        IntPtr current = GetForegroundWindow();
        uint pid;
        GetWindowThreadProcessId(current,out pid);
        if (pid != CurrentProcessId)
        {
            previous = current;
            previousProcess = pid;
        }
        ShowWindow(true);
    }

    public void ToggleQuick()
    {
        if (quick && form.Visible && form.WindowState != FormWindowState.Minimized && form.ContainsFocus)
            Hide();
        else Compact();
    }

    static readonly int CurrentProcessId = Process.GetCurrentProcess().Id;

    public void Hide()
    {
        if (FocusChild()) return;
        if (!AllowHide()) { notice("Stop microphone access before hiding Amused."); return; }
        Remember();
        Save();
        form.Hide();
        uint pid;
        if (quick && previous != IntPtr.Zero && IsWindowVisible(previous) &&
            GetWindowThreadProcessId(previous,out pid) != 0 && pid == previousProcess)
            SetForegroundWindow(previous);
        previous = IntPtr.Zero;
    }

    public void Quit() { quitting = true; form.Close(); }
    internal int AlertCount { get { return alertsSinceVisit; } }

    static Icon MarkedIcon(Icon logo)
    {
        using (var bitmap=new Bitmap(32,32))
        {
            using (var g=Graphics.FromImage(bitmap))
            {
                g.DrawIcon(logo,new Rectangle(0,0,32,32));
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.White,16,0,16,16);
                g.FillEllipse(Brushes.Crimson,18,2,12,12);
            }
            IntPtr handle=bitmap.GetHicon();
            try { using (var temp=Icon.FromHandle(handle)) return (Icon)temp.Clone(); }
            finally { DestroyIcon(handle); }
        }
    }

    void RefreshAlerts()
    {
        if (disposed) return;
        if (launcher!=null) launcher.SetCount(alertsSinceVisit);
        if (alertsSinceVisit>0 && alertIcon==null) alertIcon=MarkedIcon(form.Icon);
        tray.Icon=alertsSinceVisit>0 ? alertIcon : form.Icon;
        form.Text=alertsSinceVisit==0 ? title : "("+alertsSinceVisit+") "+title;
        tray.Text=alertsSinceVisit==0 ? "Amused   "+QuickKey.Label(hotkey.Binding) :
            "Amused   "+alertsSinceVisit+" new "+(alertsSinceVisit==1 ? "alert" : "alerts");
    }

    internal void ClearAlerts()
    {
        if (alertsSinceVisit==0) return;
        alertsSinceVisit=0;
        RefreshAlerts();
    }

    internal void CountAlert()
    {
        alertsSinceVisit=Math.Min(999,alertsSinceVisit+1);
        RefreshAlerts();
    }

    public void AlertArrived()
    {
        if (prefs.Notifications && !disposed && (!form.ContainsFocus || !form.Visible ||
            form.WindowState==FormWindowState.Minimized)) CountAlert();
    }

    public void Notify()
    {
        if (prefs.Notifications && !disposed)
            toasts.Show(form,false,
                ()=>{ Full(); if (NotificationClicked!=null) NotificationClicked(); },
                ()=>{ Compact(); if (NotificationClicked!=null) NotificationClicked(); },
                ()=>{ if (NotificationClosed!=null) NotificationClosed(); },
                ()=>tray.ShowBalloonTip(5000,"Amused","You have a new notification. Open Amused to view it.",ToolTipIcon.Info));
    }

    public void DismissToast() { toasts.Dispose(); }

    void ShowLauncher()
    {
        if (launcher!=null || disposed) return;
        launcher=new Launcher(form.Icon,prefs.LauncherBounds,ToggleQuick,paths=>ShowDraft(false,paths),
            point=>trayMenu.Show(point),bounds=>{ prefs.LauncherBounds=bounds; Save(); });
        launcher.SetCount(alertsSinceVisit);
        launcher.Show();
    }

    void ToggleLauncher()
    {
        if (launcher==null) ShowLauncher();
        else { launcher.Dispose(); launcher=null; }
        prefs.Floating=launcher!=null;
        Save();
    }

    void ShowDraft(bool dictate,string[] paths)
    {
        if (FocusChild()) return;
        if (pad==null || pad.IsDisposed) pad=new DraftPad(Compact,()=>AllowHide() && !disposed);
        if (!pad.Visible)
        {
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            pad.Location=new Point(area.Right-pad.Width-Chrome.Px(28),area.Top+Math.Max(0,(area.Height-pad.Height)/2));
            pad.Show();
        }
        pad.Activate();
        SetForegroundWindow(pad.Handle);
        if (paths!=null) pad.Stage(paths);
        if (dictate) pad.Dictate(voiceKey.Binding);
    }

    void OnClosing(object sender, FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !quitting && prefs.ToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        if (e.CloseReason==CloseReason.UserClosing && (clearing || !ConfirmDiscard()))
        {
            e.Cancel=true;
            quitting=false;
            return;
        }
        Remember();
        Save();
    }

    public void OpenMenu() { menu.ShowDropDown(); }

    void Populate(ToolStripDropDown parent)
    {
        var items=parent.Items;
        items.Add(new MenuRow("Home","\uE80F",home));
        items.Add(new MenuRow("Open in browser","\uE8A7",browser));
        items.Add(new ToolStripSeparator());
        var resize=new MenuRow("Quick Chat","\uE8F2",() => { if (quick) Full(); else Compact(); });
        items.Add(resize);
        items.Add(new MenuRow("Hide to tray","\uE73F",Hide));
        var shortcut=new MenuRow("Quick Chat shortcut\u2026","\uE765",()=>EditShortcut(false)) { Name="QuickShortcut" };
        items.Add(shortcut);
        items.Add(new ToolStripSeparator());
        items.Add(new MenuRow("Quick draft & dictation","\uE720",()=>ShowDraft(false,null)) { Name="Draft" });
        var voice=new MenuRow("Dictation shortcut\u2026","\uE720",()=>EditShortcut(true));
        items.Add(voice);
        var floating=new MenuRow("Floating launcher","\uE8A7",ToggleLauncher,true) { Name="Launcher" };
        items.Add(floating);
        items.Add(new ToolStripSeparator());
        var toTray = new MenuRow("Close to tray","\uE8BB",() => {
            prefs.ToTray = !prefs.ToTray; Save();
        },true);
        var alerts = new MenuRow("Allow notifications","\uEA8F",() => {
            prefs.Notifications = !prefs.Notifications;
            if (!prefs.Notifications) { ClearAlerts(); DismissToast(); }
            if (!prefs.Notifications && NotificationsDisabled!=null) NotificationsDisabled();
            Save();
        },true);
        var start = new MenuRow("Start at sign-in","\uE768",() => ChangeStartup(!StartupEnabled()),true);
        items.AddRange(new ToolStripItem[] {toTray, alerts, start});
        items.Add(new ToolStripSeparator());
        items.Add(new MenuRow("Settings","\uE713",EditSettings) { Name="Settings" });
        var about=new MenuRow("About Amused","\uE946",() => {
            if (FocusChild()) return;
            if (!form.Visible) Full();
            using (var dialog=new AboutDialog(form.Icon)) dialog.ShowDialog(form);
        });
        about.Name="About";
        items.Add(about);
        items.Add(new MenuRow("Quit Amused","\uE7E8",Quit));
        parent.Opening += (s,e) => {
            resize.Text=quick ? "Show full window" : "Quick Chat";
            toTray.Checked = prefs.ToTray;
            floating.Checked = prefs.Floating;
            voice.ShortcutKeyDisplayString=voiceKey.Binding==prefs.Voice ? QuickKey.Label(prefs.Voice) : "Unavailable";
            alerts.Checked = prefs.Notifications;
            start.Checked = StartupEnabled();
            shortcut.ShortcutKeyDisplayString = hotkey.Binding == prefs.Shortcut ?
                QuickKey.Label(hotkey.Binding) : "Unavailable";
        };
    }

    static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }
    static bool StartupEnabled()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && String.Equals(key.GetValue(RunName) as string,Command,StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception) { return false; }
    }

    void ChangeStartup(bool enabled)
    {
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) key.SetValue(RunName,Command);
                else if (StartupEnabled()) key.DeleteValue(RunName,false);
            }
            notice(enabled ? "Startup requested. Windows startup settings also apply." : "Startup disabled.");
        }
        catch (Exception) { notice("Could not change startup. Check Windows settings."); }
    }

    void UpdateShortcutHint()
    {
        sizeButton.ToolTipText = "Quick Chat shortcut: " + QuickKey.Label(hotkey.Binding);
        RefreshAlerts();
    }

    void EditShortcut(bool dictation)
    {
        if (FocusChild()) return;
        if (!form.Visible) Full();
        shortcutDialog = true;
        try
        {
            var binding=dictation ? voiceKey : hotkey;
            using (var dialog = new ShortcutDialog(dictation ? prefs.Voice : prefs.Shortcut,
                k=> (k==Keys.None || k!=(dictation ? prefs.Shortcut : prefs.Voice)) && binding.TryBind(k),dictation))
            {
                if (dialog.ShowDialog(form)!=DialogResult.OK) return;
                if (dictation) prefs.Voice=dialog.Choice;
                else prefs.Shortcut=dialog.Choice;
                UpdateShortcutHint();
                Save();
            }
        }
        finally { shortcutDialog = false; }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        hotkey.Dispose();
        voiceKey.Dispose();
        if (launcher!=null) launcher.Dispose();
        if (pad!=null) pad.Dispose();
        updateTimer.Dispose();
        toasts.Dispose();
        tray.Visible = false;
        tray.Dispose();
        if (alertIcon!=null) alertIcon.Dispose();
        trayMenu.Dispose();
        menu.DropDown.Dispose();
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// Shared Windows visuals. The page and its WebView2 user profile stay independent.
static class Chrome
{
    public static string Mode="System";
    public static string ValidMode(string value) { return value=="Light" || value=="Dark" ? value : "System"; }
    public static void SetMode(string mode) { Mode=ValidMode(mode); Dark=ReadTheme(); }
    public static bool Dark = ReadTheme();
    public static readonly float Scale = ReadScale();
    public static readonly Font Body = Face(14,false), Strong = Face(14,true), Small = Face(12,false);
    public static readonly Font Symbol = new Font("Segoe MDL2 Assets", Px(16), FontStyle.Regular,GraphicsUnit.Pixel);
    public static readonly Font Caption = new Font("Segoe MDL2 Assets", Px(10), FontStyle.Regular,GraphicsUnit.Pixel);
    public static readonly Font Title = Face(20,true);

    public static int Px(int units) { return (int)Math.Round(units*Scale); }
    static float ReadScale()
    {
#if SHELL_TEST
        if (Environment.GetEnvironmentVariable("AMUSED_TEST_SCALE")=="100") return 1;
        if (Environment.GetEnvironmentVariable("AMUSED_TEST_SCALE")=="150") return 1.5f;
#endif
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
    }
    static Font Face(int size,bool bold)
    {
        return new Font(bold ? "Segoe UI Semibold" : "Segoe UI",Px(size),FontStyle.Regular,GraphicsUnit.Pixel);
    }
    public static bool ReadTheme()
    {
        if (Mode!="System") return Mode=="Dark";
        return Object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme",1),0);
    }
    static Color Tone(int dark,int light,Color contrast)
    {
        return SystemInformation.HighContrast ? contrast : Color.FromArgb((Dark ? dark : light) | unchecked((int)0xff000000));
    }
    public static Color Bar { get { return Tone(0x1c1c1e,0xf6f6f8,SystemColors.Window); } }
    public static Color Panel { get { return Tone(0x272729,0xfdfdfe,SystemColors.Menu); } }
    public static Color Ink { get { return Tone(0xf3f3f5,0x202124,SystemColors.WindowText); } }
    public static Color Hint { get { return Tone(0xb4b4bb,0x60636c,SystemColors.GrayText); } }
    public static Color Hover { get { return Tone(0x39393d,0xe9ebef,SystemColors.Highlight); } }
    public static Color Border { get { return Tone(0x454548,0xd8dadf,SystemColors.WindowText); } }
    public static Color Line { get { return Tone(0x363638,0xe5e6eb,SystemColors.GrayText); } }
    public static Color Accent { get { return Tone(0x83caff,0x0067c0,SystemColors.Highlight); } }
    public static Color OnAccent { get { return Tone(0x121a21,0xffffff,SystemColors.HighlightText); } }
    public static Color Error { get { return Tone(0xffa4a7,0xb31526,SystemColors.WindowText); } }
    public static Color TextColor(bool hover) { return hover && SystemInformation.HighContrast ? SystemColors.HighlightText : Ink; }

    public static GraphicsPath Round(Rectangle rect,int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Min(Math.Min(rect.Width,rect.Height),Px(radius)*2);
        if (d < 2) { p.AddRectangle(rect); return p; }
        p.AddArc(rect.Left,rect.Top,d,d,180,90);
        p.AddArc(rect.Right-d,rect.Top,d,d,270,90);
        p.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);
        p.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);
        p.CloseFigure();
        return p;
    }
    public static void Box(Graphics g, Rectangle rect,int radius,Color color,Color stroke)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Round(rect,radius))
        {
            if (!color.IsEmpty) using (var b = new SolidBrush(color)) g.FillPath(b,p);
            if (!stroke.IsEmpty) using (var pen = new Pen(stroke)) g.DrawPath(pen,p);
        }
        g.SmoothingMode = old;
    }
    public static void Text(Graphics g,string s,Font font,Rectangle bounds,Color color,bool center)
    {
        if (bounds.Width <= 0) return;
        TextRenderer.DrawText(g,s,font,bounds,color,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|
            TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|
            (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    public static void Window(IntPtr hwnd)
    {
        int dark = Dark ? 1 : 0, round = 2;
        DwmSetWindowAttribute(hwnd,20,ref dark,4);
        DwmSetWindowAttribute(hwnd,33,ref round,4);
        if (!SystemInformation.HighContrast)
        {
            int caption = ColorTranslator.ToWin32(Bar);
            DwmSetWindowAttribute(hwnd,35,ref caption,4);
        }
    }
}

// Retain the system sizing frame, shadows, system menu and maximize hit target.
class ChromeForm : Form
{
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    public TitleBar Header { get; private set; }
    bool maximizePressed;

    public ChromeForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Chrome.Bar;
        Header = new TitleBar(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Chrome.Window(Handle);
    }

    // Keep WinForms and Windows in agreement about the size of the non-client area
    // so restoring a maximized window never adds a second caption's height.
    protected override CreateParams CreateParams
    {
        get
        {
            var p=base.CreateParams;
            p.Style &= ~0x00C00000; // WS_CAPTION
            return p;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MinMaxInfo
    {
        public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }

    // The captionless sizing frame defaults to the entire monitor on maximise.
    // Only the invisible resize border should extend beyond its work area.
    internal static Rectangle MaximizedFrame(Rectangle monitor,Rectangle work,Size outerSize)
    {
        int dx=(outerSize.Width-work.Width)/2;
        int dy=(outerSize.Height-work.Height)/2;
        return new Rectangle(work.Left-monitor.Left-dx,work.Top-monitor.Top-dy,outerSize.Width,outerSize.Height);
    }

    public void SystemCommand(int command)
    {
        SendMessage(Handle,0x112,(IntPtr)command,IntPtr.Zero);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture) maximizePressed=false;
        base.OnMouseCaptureChanged(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg==0x24 && MaximizeBox && FormBorderStyle==FormBorderStyle.Sizable) // WM_GETMINMAXINFO
        {
            base.WndProc(ref m); // Preserve WinForms' minimum and maximum tracking sizes.
            var screen=Screen.FromHandle(m.HWnd);
            var work=screen.WorkingArea;
            var frame=MaximizedFrame(screen.Bounds,work,SizeFromClientSize(work.Size));
            var info=(MinMaxInfo)Marshal.PtrToStructure(m.LParam,typeof(MinMaxInfo));
            info.MaxPosition=frame.Location;
            info.MaxSize=new Point(frame.Width,frame.Height);
            Marshal.StructureToPtr(info,m.LParam,false);
            m.Result=IntPtr.Zero;
            return;
        }
        // Report HTMAXBUTTON for Windows Snap. Without a stock caption the
        // button needs its own click handling, including dragging off to cancel.
        if (Header!=null && m.Msg==0xa1 && m.WParam==(IntPtr)9)
        {
            Capture=true;
            maximizePressed=true;
            m.Result=IntPtr.Zero;
            return;
        }
        if (maximizePressed && (m.Msg==0x200 || m.Msg==0x202))
        {
            int xy=unchecked((int)m.LParam.ToInt64());
            Header.MaxHover=Header.Hit(new Point((short)xy,(short)(xy>>16)))==9;
            if (m.Msg==0x202)
            {
                bool activate=Header.MaxHover;
                maximizePressed=false;
                Capture=false;
                Header.MaxHover=false;
                if (activate) Header.Items["Maximize"].PerformClick();
            }
            m.Result=IntPtr.Zero;
            return;
        }
        if (m.Msg==0xa3 && m.WParam==(IntPtr)2 && MaximizeBox && Header!=null)
        {
            Header.Items["Maximize"].PerformClick();
            m.Result=IntPtr.Zero;
            return;
        }
        if (m.Msg==0x84 && Header != null) // WM_NCHITTEST
        {
            var xy = unchecked((int)m.LParam.ToInt64());
            var screen = new Point((short)xy,(short)(xy>>16));
            Point p = PointToClient(screen);
            if (p.Y>=0 && p.Y<Header.Height && p.X>=0 && p.X<ClientSize.Width)
            {
                m.Result=(IntPtr)Header.Hit(p);
                return;
            }
        }
        if (Header!=null && (m.Msg==0xa0 || m.Msg==0x2a2 || m.Msg==0x200))
            Header.MaxHover = m.Msg==0xa0 && m.WParam.ToInt32()==9;
        if (m.Msg==0x1a && Header != null && !IsDisposed)
        {
            Chrome.Dark=Chrome.ReadTheme();
            BackColor=Chrome.Bar;
            Chrome.Window(Handle);
            Header.Invalidate();
        }
        base.WndProc(ref m);
    }
}

sealed class TitleBar : ToolStrip
{
    readonly ChromeForm owner;
    readonly ToolStripButton max;
    readonly ToolStripStatusLabel brand;
    bool maxHover;
    public bool MaxHover
    {
        get { return maxHover; }
        set { if (value!=maxHover) { maxHover=value; Invalidate(); } }
    }

    public TitleBar(ChromeForm form)
    {
        owner=form;
        Dock=DockStyle.Top;
        GripStyle=ToolStripGripStyle.Hidden;
        LayoutStyle=ToolStripLayoutStyle.HorizontalStackWithOverflow;
        CanOverflow=false;
        ShowItemToolTips=true;
        AutoSize=false;
        Height=Chrome.Px(46);
        Padding=new Padding(Chrome.Px(10),0,0,0);
        Font=Chrome.Body;
        Renderer=new BarRenderer(this);
        brand=new ToolStripStatusLabel("Amused") { Name="Brand", AccessibleName="Amused" };
        Add(brand,98);
        max = new ToolStripButton("Maximize",null,(s,e)=>ToggleMax());
        owner.Resize += (s,e) => {
            max.Text=owner.WindowState==FormWindowState.Maximized ? "Restore" : "Maximize";
            Invalidate();
        };
    }

    public void Add(ToolStripItem item,int width)
    {
        item.Margin=Padding.Empty;
        item.Padding=Padding.Empty;
        item.AutoSize=false;
        item.Size=new Size(Chrome.Px(width),Height);
        item.Overflow=ToolStripItemOverflow.Never;
        Items.Add(item);
    }

    public void SetStatus(ToolStripStatusLabel state)
    {
        state.Name="Status";
        state.AutoToolTip=false;
        state.ToolTipText=state.Text;
        state.TextChanged += (s,e) => { state.ToolTipText=state.Text; PerformLayout(); };
        Add(state,100);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (Items.Count>1)
        {
            var label=Items["Status"] ?? Items["DialogTitle"];
            if (label!=null)
            {
                var quick=Items["Quick"];
                var mic=Items["StopMic"];
                if (quick!=null)
                {
                    bool narrow=Width<Chrome.Px(610) && ((mic!=null && mic.Available) || label.Text!="https://muse.ai");
                    quick.Width=Chrome.Px(narrow ? 36 : 114);
                    var more=Items["More"];
                    if (more!=null) more.Width=Chrome.Px(narrow ? 36 : 46);
                }
                int remaining=ClientSize.Width-Padding.Horizontal;
                foreach (ToolStripItem item in Items)
                    if (item!=label && item.Available) remaining-=item.Width+item.Margin.Horizontal;
                label.Width=Math.Max(1,remaining);
            }
        }
        base.OnLayout(e);
    }

    public void Complete(bool dialog=false)
    {
        if (dialog)
        {
            brand.Name="DialogTitle";
            brand.Text=brand.AccessibleName=owner.Text;
            Height=brand.Height=Chrome.Px(54);
        }
        else
        {
            Add(new ToolStripButton("Minimize",null,(s,e)=>owner.SystemCommand(0xf020)) { Name="Minimize" },46);
            max.Name="Maximize";
            Add(max,46);
        }
        Add(new ToolStripButton("Close",null,(s,e)=>owner.Close()) { Name="Close" },46);
    }

    void ToggleMax() { owner.SystemCommand(owner.WindowState==FormWindowState.Maximized ? 0xf120 : 0xf030); }

    public int Hit(Point p)
    {
        if (owner.FormBorderStyle==FormBorderStyle.Sizable && owner.WindowState!=FormWindowState.Maximized && p.Y<Chrome.Px(5))
            return p.X<Chrome.Px(10) ? 13 : p.X>Width-Chrome.Px(10) ? 14 : 12;
        var item=GetItemAt(p);
        if (item==max) return 9;
        if (item==brand && owner.ShowIcon && p.X<Chrome.Px(40)) return 3;
        if (item==null || item is ToolStripStatusLabel) return 2;
        return 1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        MaxHover=false;
        base.OnMouseMove(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg==0x84 && owner!=null)
        {
            int xy=unchecked((int)m.LParam.ToInt64());
            if (Hit(PointToClient(new Point((short)xy,(short)(xy>>16))))!=1)
            {
                m.Result=(IntPtr)(-1);
                return;
            }
        }
        base.WndProc(ref m);
    }

    sealed class BarRenderer : ToolStripRenderer
    {
        readonly TitleBar bar;
        public BarRenderer(TitleBar b) { bar=b; }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Chrome.Bar);
            using (var p=new Pen(Chrome.Line))
                e.Graphics.DrawLine(p,0,bar.Height-1,bar.Width,bar.Height-1);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {}
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {}
        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) {}
        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) {}
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var g=e.Graphics;
            var item=e.Item;
            int w=item.Width,h=item.Height;
            var area=new Rectangle(0,0,w,h);
            string name=item.Name;
            bool selected=item.Selected || item.Pressed;
            if (name=="DialogTitle")
            {
                area.X=Chrome.Px(14);
                Chrome.Text(g,item.Text,Chrome.Title,area,Chrome.Ink,false);
                return;
            }
            if (name=="Brand")
            {
                int d=Chrome.Px(21);
                if (bar.owner.Icon!=null) g.DrawIcon(bar.owner.Icon,new Rectangle(Chrome.Px(5),(h-d)/2,d,d));
                Chrome.Text(g,item.Text,Chrome.Strong,new Rectangle(Chrome.Px(34),0,w-Chrome.Px(34),h),Chrome.Ink,false);
                return;
            }
            if (name=="Status")
            {
                int x=Chrome.Px(10);
                using (var pen=new Pen(Chrome.Border)) g.DrawLine(pen,0,h/2-Chrome.Px(8),0,h/2+Chrome.Px(8));
                string label=item.Text;
                if (label.StartsWith("https://",StringComparison.Ordinal))
                {
                    Chrome.Text(g,"\uE72E",Chrome.Caption,new Rectangle(x,0,Chrome.Px(14),h),Chrome.Hint,true);
                    label=label.Substring(8);
                    x+=Chrome.Px(19);
                }
                Chrome.Text(g,label,Chrome.Small,new Rectangle(x,0,w-x-Chrome.Px(5),h),Chrome.Hint,false);
                return;
            }
            if (name=="Maximize" || name=="Close" || name=="Minimize")
            {
                selected |= item==bar.max && bar.MaxHover;
                if (selected)
                    using (var b=new SolidBrush(name=="Close" ? Color.FromArgb(196,43,28) : Chrome.Hover))
                        g.FillRectangle(b,area);
                string glyph=name=="Minimize" ? "\uE921" : name=="Close" ? "\uE8BB" :
                    bar.owner.WindowState==FormWindowState.Maximized ? "\uE923" : "\uE922";
                Chrome.Text(g,glyph,Chrome.Caption,area,selected && name=="Close" ? Color.White : Chrome.TextColor(selected),true);
                return;
            }
            bool more=name=="More";
            bool quick=name=="Quick";
            Color ink=item.Enabled ? Chrome.TextColor(selected) : Chrome.Hint;
            Rectangle box=Rectangle.Inflate(area,-Chrome.Px(3),-Chrome.Px(7));
            if (selected || quick || name=="StopMic" || name=="Retry")
                Chrome.Box(g,box,7,selected ? Chrome.Hover : Chrome.Panel,quick || name=="Retry" ? Chrome.Border : Color.Empty);
            if (more)
            {
                Chrome.Text(g,"\uE712",Chrome.Symbol,area,ink,true);
                return;
            }
            if (quick)
            {
                string icon=item.Text=="Expand" ? "\uE740" : "\uE8F2";
                if (w<=Chrome.Px(46))
                {
                    Chrome.Text(g,icon,Chrome.Symbol,area,ink,true);
                    return;
                }
                int left=(w-TextRenderer.MeasureText(g,item.Text,Chrome.Small,Size.Empty,TextFormatFlags.NoPadding).Width-Chrome.Px(22))/2;
                Chrome.Text(g,icon,Chrome.Symbol,new Rectangle(left,0,Chrome.Px(16),h),ink,true);
                Chrome.Text(g,item.Text,Chrome.Small,new Rectangle(left+Chrome.Px(22),0,w-left-Chrome.Px(22),h),ink,false);
                return;
            }
            Chrome.Text(g,item.Text,Chrome.Small,area,name=="StopMic" ? Chrome.Error : ink,true);
        }
    }
}

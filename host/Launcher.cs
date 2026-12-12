using System;
using System.Drawing;
using System.Windows.Forms;

// Independent of the main window so it remains reachable while Amused is hidden.
sealed class Launcher : Form
{
    readonly Icon logo;
    readonly ToolTip tip=new ToolTip();
    Point down, origin;
    bool hover, moving, dragOver;
    int count;
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { var p=base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; }
    }

    internal Launcher(Icon icon, Rectangle saved, Action quick, Action<string[]> stage,
        Action<Point> menu, Action<Rectangle> remember)
    {
        logo=icon;
        Text=AccessibleName="Amused Quick Chat";
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        ShowInTaskbar=false;
        TopMost=true;
        DoubleBuffered=true;
        Cursor=Cursors.Hand;
        int d=Chrome.Px(56);
        var screen=saved.IsEmpty ? Screen.FromPoint(Cursor.Position) : Screen.FromRectangle(saved);
        var area=screen.WorkingArea;
        if (saved.IsEmpty) saved.Location=new Point(area.Right-d-Chrome.Px(24),area.Bottom-d-Chrome.Px(24));
        saved.Size=new Size(d,d);
        Bounds=WindowsShell.Fit(saved,area,saved.Size);
        using (var path=Chrome.Round(ClientRectangle,19)) Region=new Region(path);
        tip.SetToolTip(this,"Click for Quick Chat. Drag to move. Drop files for a draft. Right-click for options.");
        MouseEnter += (s,e)=>{ hover=true; Invalidate(); };
        MouseLeave += (s,e)=>{ hover=false; Invalidate(); };
        MouseDown += (s,e)=>{
            if (e.Button!=MouseButtons.Left) return;
            down=Cursor.Position;
            origin=Location;
            moving=false;
            Capture=true;
        };
        MouseMove += (s,e)=>{
            if (!Capture || e.Button!=MouseButtons.Left) return;
            var now=Cursor.Position;
            if (!moving && Math.Abs(now.X-down.X)+Math.Abs(now.Y-down.Y)<Chrome.Px(5)) return;
            moving=true;
            var r=new Rectangle(origin.X+now.X-down.X,origin.Y+now.Y-down.Y,Width,Height);
            Bounds=WindowsShell.Fit(r,Screen.FromPoint(now).WorkingArea,Size);
        };
        MouseUp += (s,e)=>{
            if (e.Button==MouseButtons.Right) { menu(Cursor.Position); return; }
            if (e.Button!=MouseButtons.Left) return;
            Capture=false;
            if (moving) remember(Bounds);
            else quick();
            moving=false;
        };
        AllowDrop=true;
        DragEnter += (s,e)=>{ e.Effect=DraftPad.FileDropEffect(e); dragOver=e.Effect!=DragDropEffects.None; Invalidate(); };
        DragLeave += (s,e)=>{ dragOver=false; Invalidate(); };
        DragDrop += (s,e)=>{
            dragOver=false;
            Invalidate();
            if (DraftPad.FileDropEffect(e)!=DragDropEffects.None) stage((string[])e.Data.GetData(DataFormats.FileDrop,false));
        };
    }

    internal void SetCount(int n) { count=n; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.Clear(Chrome.Panel);
        Chrome.Box(g,new Rectangle(0,0,Width-1,Height-1),19,hover ? Chrome.Hover : Chrome.Panel,dragOver ? Chrome.Accent : Chrome.Border);
        int d=Chrome.Px(40);
        if (dragOver) Chrome.Text(g,"+",Chrome.Title,ClientRectangle,Chrome.Accent,true);
        else g.DrawIcon(logo,new Rectangle((Width-d)/2,(Height-d)/2,d,d));
        if (count==0) return;
        var badge=new Rectangle(Width-Chrome.Px(24),Chrome.Px(3),Chrome.Px(21),Chrome.Px(21));
        Chrome.Box(g,badge,11,Chrome.Accent,Chrome.Bar);
        Chrome.Text(g,count>9 ? "9+" : count.ToString(),Chrome.Small,badge,Chrome.OnAccent,true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tip.Dispose();
        base.Dispose(disposing);
    }
}

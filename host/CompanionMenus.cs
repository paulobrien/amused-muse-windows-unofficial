using System;
using System.Drawing;
using System.Windows.Forms;

sealed class CompanionMenu : ContextMenuStrip
{
    public CompanionMenu()
    {
        Font=Chrome.Body;
        ShowImageMargin=false;
        ShowCheckMargin=false;
        MinimumSize=new Size(Chrome.Px(316),0);
        Padding=new Padding(Chrome.Px(5),Chrome.Px(6),Chrome.Px(5),Chrome.Px(6));
        Renderer = new MenuPainter();
        ShowItemToolTips=false;
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width<10 || Height<10) return;
        using (var path=Chrome.Round(ClientRectangle,10)) Region=new Region(path);
    }
    sealed class MenuPainter : ToolStripRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Chrome.Panel);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Chrome.Box(e.Graphics,new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),10,Color.Empty,Chrome.Border);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int m=Chrome.Px(9), y=e.Item.Height/2;
            using (var pen=new Pen(Chrome.Line)) e.Graphics.DrawLine(pen,m,y,e.Item.Width-m,y);
        }
    }
}

sealed class MenuRow : ToolStripMenuItem
{
    readonly string glyph;
    readonly bool toggle;
    public MenuRow(string title,string icon,Action action,bool isToggle=false) : base(title)
    {
        glyph=icon;
        toggle=isToggle;
        AutoSize=false;
        Size=GetPreferredSize(Size.Empty);
        Margin=Padding.Empty;
        Click += (s,e) => action();
    }
    public override Size GetPreferredSize(Size proposed)
    {
        return new Size(Chrome.Px(316),Chrome.Px(38));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        var rect=Rectangle.Inflate(new Rectangle(0,0,Width-1,Height-1),-Chrome.Px(5),-Chrome.Px(1));
        if (Selected) Chrome.Box(g,rect,6,Chrome.Hover,Color.Empty);
        Color ink=Chrome.TextColor(Selected);
        int left=Chrome.Px(46);
        Chrome.Text(g,glyph,Chrome.Symbol,new Rectangle(Chrome.Px(14),0,Chrome.Px(21),Height),ink,true);
        int tail=Chrome.Px(toggle ? 58 : 14);
        if (!String.IsNullOrEmpty(ShortcutKeyDisplayString))
            tail+=TextRenderer.MeasureText(g,ShortcutKeyDisplayString,Chrome.Small).Width;
        Chrome.Text(g,Text,Chrome.Body,new Rectangle(left,0,Width-left-tail,Height),ink,false);
        if (toggle)
        {
            int w=Chrome.Px(32), h=Chrome.Px(17), pad=Chrome.Px(3);
            var track=new Rectangle(Width-w-Chrome.Px(17),(Height-h)/2,w,h);
            Chrome.Box(g,track,9,Checked ? Chrome.Accent : Color.Empty,Checked ? Chrome.Accent : Chrome.Hint);
            var knob=new Rectangle(Checked ? track.Right-h+pad : track.Left+pad,track.Top+pad,h-2*pad,h-2*pad);
            Chrome.Box(g,knob,6,Checked ? Chrome.OnAccent : Chrome.Hint,Color.Empty);
        }
        else if (!String.IsNullOrEmpty(ShortcutKeyDisplayString))
        {
            TextRenderer.DrawText(g,ShortcutKeyDisplayString,Chrome.Small,new Rectangle(0,0,Width-Chrome.Px(17),Height),
                Selected ? ink : Chrome.Hint,TextFormatFlags.VerticalCenter|TextFormatFlags.Right|TextFormatFlags.NoPadding);
        }
    }
}

sealed class AboutDialog : CompanionDialog
{
    public AboutDialog(Icon icon) : base("About Amused",323)
    {
        var logo=new PictureBox { Bounds=Box(24,24,52,52),SizeMode=PictureBoxSizeMode.Zoom,Image=icon.ToBitmap() };
        var details = new Panel { Bounds=Box(0,54,454,196) };
        details.Controls.AddRange(new Control[] {
            logo,
            LabelAt("Amused",92,21,335,30,Chrome.Title,Chrome.Ink),
            LabelAt("Version "+Release.Version+"   \u00b7   Windows x64",92,51,336,24,Chrome.Body,Chrome.Hint),
            LabelAt("UNOFFICIAL companion for muse.ai. Independent of Meta. Sign-in and preferences stay on this PC.",24,92,406,48,Chrome.Body,Chrome.Ink),
            LabelAt("Microsoft Edge WebView2   "+Release.Runtime,24,151,406,24,Chrome.Small,Chrome.Hint)
        });
        logo.Disposed += (s,e) => logo.Image.Dispose();
        var license=new TextBox { Multiline=true,ReadOnly=true,Text=Release.License.Replace("\r\n","\n").Replace("\n","\r\n"),
            Bounds=Box(24,72,406,176),AccessibleName="Microsoft WebView2 licence",
            BackColor=Chrome.Bar,ForeColor=Chrome.Ink,BorderStyle=BorderStyle.None,
            ScrollBars=ScrollBars.Vertical,Visible=false,Font=Chrome.Small };
        var toggle=new SoftButton("WebView2 licence",false) { Bounds=Box(24,260,160,34) };
        var done=new SoftButton("Done",true) { Bounds=Box(342,260,88,34),DialogResult=DialogResult.OK };
        toggle.Click += (s,e) => {
            details.Visible=!details.Visible;
            license.Visible=!details.Visible;
            toggle.Text=license.Visible ? "Back" : "WebView2 licence";
            if (license.Visible) { license.Select(0,0); license.Focus(); }
        };
        Controls.AddRange(new Control[] {details,license,toggle,done});
        AcceptButton=CancelButton=done;
    }
}

sealed class ShortcutDialog : CompanionDialog
{
    readonly ChordField field;
    readonly Label error;
    public Keys Choice { get { return field.KeysValue; } }

    public ShortcutDialog(Keys current, Func<Keys,bool> register, bool dictation=false)
        : base(dictation ? "Dictation shortcut" : "Quick Chat shortcut",272)
    {
        field=new ChordField { Bounds=Box(24,120,406,48), KeysValue=current, TabIndex=0 };
        error=LabelAt("",24,174,412,26,Chrome.Small,Chrome.Error);
        var reset = new SoftButton("Default",false) { Bounds=Box(24,211,82,34) };
        var off = new SoftButton("Disable",false) { Bounds=Box(114,211,82,34) };
        var cancel = new SoftButton("Cancel",false) { Bounds=Box(246,211,88,34), DialogResult=DialogResult.Cancel };
        var save = new SoftButton("Save",true) { Bounds=Box(342,211,88,34) };
        reset.Click += (s,e) => { field.KeysValue=dictation ? DesktopPreferences.SuggestedVoice : DesktopPreferences.DefaultKeys; field.Focus(); error.Text=""; };
        off.Click += (s,e) => { field.KeysValue=Keys.None; field.Focus(); error.Text=""; };
        save.Click += (s,e) => {
            if (!register(Choice)) { error.Text="That shortcut is in use. Try another combination."; field.Focus(); }
            else DialogResult=DialogResult.OK;
        };
        field.KeyDown += (s,e) => {
            if (QuickKey.Valid(e.KeyData)) { field.KeysValue=e.KeyData; error.Text=""; }
            else if (e.KeyCode!=Keys.ControlKey && e.KeyCode!=Keys.Menu && e.KeyCode!=Keys.ShiftKey)
                error.Text="Use Ctrl or Alt with a letter, number or Space.";
            e.SuppressKeyPress=true;
        };
        Controls.AddRange(new Control[] {
            field, reset, off, cancel, save, error,
            LabelAt(dictation ? "Set Ctrl or Alt with a letter, number or Space.\nHold the shortcut to use your mic in Quick draft." :
                "Press Ctrl or Alt with a letter, number or Space.\nYou can also include Shift.",24,67,406,42,Chrome.Body,Chrome.Hint)
        });
        AcceptButton=save;
        CancelButton=cancel;
        Shown += (s,e) => field.Focus();
    }

    sealed class ChordField : Control
    {
        Keys value;
        public Keys KeysValue
        {
            get { return value; }
            set { this.value=value; AccessibleName="Shortcut: "+QuickKey.Label(value); Invalidate(); }
        }
        public ChordField()
        {
            Cursor=Cursors.Hand;
            TabStop=true;
            DoubleBuffered=true;
            AccessibleRole=AccessibleRole.Text;
        }
        protected override bool IsInputKey(Keys key)
        {
            return QuickKey.Valid(key) || base.IsInputKey(key);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            Chrome.Box(g,new Rectangle(0,0,Width-1,Height-1),8,Chrome.Panel,Focused ? Chrome.Accent : Chrome.Border);
            int left=Chrome.Px(11);
            foreach (var key in QuickKey.Label(value).Split('+'))
            {
                int w=TextRenderer.MeasureText(g,key,Chrome.Small).Width+Chrome.Px(13);
                var rect=new Rectangle(left,Chrome.Px(11),w,Chrome.Px(26));
                Chrome.Box(g,rect,5,Chrome.Hover,Chrome.Border);
                Chrome.Text(g,key,Chrome.Small,rect,Chrome.Ink,true);
                left+=w+Chrome.Px(6);
            }
            Chrome.Text(g,"\uE765",Chrome.Symbol,new Rectangle(Width-Chrome.Px(42),0,Chrome.Px(34),Height),Chrome.Hint,true);
        }
    }

}

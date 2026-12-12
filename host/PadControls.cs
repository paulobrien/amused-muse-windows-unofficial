using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

class CompanionDialog : ChromeForm
{
    protected CompanionDialog(string title,int height)
    {
        Text = title;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterParent;
        AutoScaleMode=AutoScaleMode.None;
        ShowIcon=false;
        ShowInTaskbar=MinimizeBox=MaximizeBox=false;
        Size=new Size(Chrome.Px(460),Chrome.Px(height));
        BackColor=Chrome.Bar;
        Font=Chrome.Body;
        Header.Complete(true);
        Controls.Add(Header);
    }
    protected static Rectangle Box(int x,int y,int w,int h)
    {
        return new Rectangle(Chrome.Px(x),Chrome.Px(y),Chrome.Px(w),Chrome.Px(h));
    }
    protected static Label LabelAt(string text,int x,int y,int w,int h,Font font,Color ink)
    {
        return new Label { Text=text,Bounds=Box(x,y,w,h),TextAlign=ContentAlignment.MiddleLeft,Font=font,ForeColor=ink };
    }
}

sealed class SoftButton : Button
{
    readonly bool primary;
    bool hover;
    public SoftButton(string text,bool accent)
    {
        primary=accent;
        Text=text;
        FlatStyle=FlatStyle.Flat;
        FlatAppearance.BorderSize=0;
        Cursor=Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover=true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Chrome.Bar);
        var area=new Rectangle(0,0,Width-1,Height-1);
        if (!Enabled)
        {
            Chrome.Box(e.Graphics,area,6,Chrome.Bar,Chrome.Line);
            Chrome.Text(e.Graphics,Text,Chrome.Body,area,Chrome.Hint,true);
            return;
        }
        Color bg=primary ? Chrome.Accent : hover ? Chrome.Hover : Chrome.Panel;
        if (primary && hover) bg=ControlPaint.Light(bg,.15f);
        Chrome.Box(e.Graphics,area,6,bg,Focused ? Chrome.Ink : primary ? Chrome.Accent : Chrome.Border);
        Chrome.Text(e.Graphics,Text,Chrome.Body,area,primary ? Chrome.OnAccent : Chrome.TextColor(hover),true);
    }
}

static class DocumentTypes
{
    static readonly string[] ExportTypes = {
        ".txt",".md",".csv",".tsv",".json",".pdf",".docx",".xlsx",".pptx",
        ".jpg",".jpeg",".png",".webp",".gif",".mp4",".m4a",".mp3",".wav",".webm"
    };

    internal static bool CanSave(string suggested,string destination)
    {
        return Supported(suggested) && Supported(destination) &&
            String.Equals(Path.GetExtension(destination),Path.GetExtension(suggested),StringComparison.OrdinalIgnoreCase) &&
            !File.Exists(destination) && !Directory.Exists(destination);
    }

    internal static bool Supported(string file)
    {
        if (String.IsNullOrWhiteSpace(file)) return false;
        string name = Path.GetFileName(file);
        return name.Length > 0 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
            name.IndexOfAny(new [] {'\u202e','\u202d','\u2066','\u2067','\u2068','\u2069'}) < 0 &&
            Array.Exists(ExportTypes, ext => name.EndsWith(ext,StringComparison.OrdinalIgnoreCase));
    }
}

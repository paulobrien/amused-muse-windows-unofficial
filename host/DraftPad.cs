using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Threading.Tasks;
using System.Windows.Forms;

// The pad has no WebView, account access or network client. Its draft only
// leaves via an explicit copy, drag or an insert in the offline preview.
sealed class DraftPad : CompanionDialog
{
    readonly TextBox editor;
    readonly Label hint, filesHint;
    readonly ListBox files;
    readonly SoftButton hold, copy, clear, browse, remove;
    readonly bool preview;
    readonly Func<bool> canListen;
    readonly Timer tick = new Timer { Interval=45 };
    SpeechRecognitionEngine engine;
    Func<bool> held;
    DateTime deadline;
    bool finishing;
    string recognised="";
    Point startDrag;
    bool dragging;
    internal string Draft { get { return editor.Text; } }
    internal int FileCount { get { return files.Items.Count; } }
    internal bool Listening { get { return engine!=null; } }
    internal bool HasWork { get { return Listening || FileCount>0 || !String.IsNullOrWhiteSpace(Draft); } }
    internal void RefreshTheme()
    {
        BackColor=Chrome.Bar;
        editor.BackColor=files.BackColor=Chrome.Panel;
        editor.ForeColor=files.ForeColor=filesHint.ForeColor=Chrome.Ink;
        foreach (Control c in Controls) if (c is Label && c!=filesHint) c.ForeColor=Chrome.Hint;
        if (IsHandleCreated) Chrome.Window(Handle);
        Invalidate(true);
    }

    internal void InsertPreview() { if (preview) copy.PerformClick(); }

    public DraftPad(Action chat,Func<bool> available,Func<string,Task<bool>> insert=null)
        : base(insert==null ? "Quick draft" : "Quick draft · Offline preview",insert==null ? 473 : 312)
    {
        preview=insert!=null;
        canListen=available;
        TopMost=true;
        KeyPreview=true;
        StartPosition=FormStartPosition.Manual;
        editor=new TextBox { Bounds=Box(36,82,382,98), Multiline=true, AcceptsReturn=true,
            Font=Chrome.Body,BackColor=Chrome.Panel,ForeColor=Chrome.Ink,BorderStyle=BorderStyle.None,
            ScrollBars=ScrollBars.None,AccessibleName="Draft text",TabIndex=0,MaxLength=100000 };
        hold=new SoftButton("Hold to dictate",false) { Bounds=Box(24,206,132,34), TabIndex=1 };
        hint=LabelAt("Local dictation. Release to review.",166,202,268,42,Chrome.Small,Chrome.Hint);
        filesHint=LabelAt("Drop files here to stage them locally.",24,251,406,28,Chrome.Body,Chrome.Ink);
        files=new ListBox { Bounds=Box(36,289,382,64),Font=Chrome.Body,BackColor=Chrome.Panel,
            ForeColor=Chrome.Ink,BorderStyle=BorderStyle.None,IntegralHeight=false,TabIndex=2,
            AccessibleName="Staged files. Drag to attach or press Delete to remove." };
        files.DrawMode=DrawMode.OwnerDrawFixed;
        files.ItemHeight=Chrome.Px(30);
        files.DrawItem += (s,e) => {
            if (e.Index<0 || e.Index>=FileCount) return;
            bool selected=(e.State & DrawItemState.Selected)!=0;
            using (var fill=new SolidBrush(Chrome.Panel)) e.Graphics.FillRectangle(fill,e.Bounds);
            var row=Rectangle.Inflate(e.Bounds,-1,-Chrome.Px(1));
            if (selected) Chrome.Box(e.Graphics,row,5,Chrome.Hover,Color.Empty);
            var glyph=new Rectangle(row.Left+Chrome.Px(6),row.Top,Chrome.Px(20),row.Height);
            Chrome.Text(e.Graphics,"\uE8A5",Chrome.Symbol,glyph,Chrome.TextColor(selected),true);
            var label=new Rectangle(glyph.Right+Chrome.Px(6),row.Top,row.Width-Chrome.Px(40),row.Height);
            Chrome.Text(e.Graphics,files.Items[e.Index].ToString(),Chrome.Body,label,Chrome.TextColor(selected),false);
        };
        browse=new SoftButton("Add files",false) { Bounds=Box(24,372,94,33), TabIndex=3 };
        remove=new SoftButton("Remove",false) { Bounds=Box(126,372,88,33),Enabled=false,TabIndex=4 };
        clear=new SoftButton("Clear",false) { Bounds=Box(222,372,72,33),TabIndex=5 };
        copy=new SoftButton("Copy text",true) { Bounds=Box(302,372,128,33), TabIndex=6 };
        var chatButton=new SoftButton("Open Quick Chat",false) { Bounds=Box(24,415,148,34),TabIndex=7 };
        Controls.AddRange(new Control[] {editor,hold,hint,filesHint,files,browse,remove,clear,copy,chatButton,
            LabelAt("Paste or drag into a chat to share.",181,414,248,36,Chrome.Small,Chrome.Hint)});
        chatButton.Click += (s,e) => { if (!Listening && chat!=null) chat(); };
        clear.Click += (s,e) => { if (!Listening) { editor.Clear(); files.Items.Clear(); UpdateFiles(); editor.Focus(); } };
        editor.TextChanged += (s,e) => UpdateButtons();
        editor.GotFocus += (s,e) => Invalidate();
        editor.LostFocus += (s,e) => Invalidate();
        copy.Click += async (s,e) => {
            if (Listening || String.IsNullOrWhiteSpace(editor.Text)) return;
            if (preview)
            {
                editor.ReadOnly=true;
                hold.Enabled=copy.Enabled=clear.Enabled=false;
                try
                {
                    string draft=editor.Text;
                    if (await insert(draft))
                    {
                        if (!IsDisposed && editor.Text==draft) { editor.Clear(); Hide(); }
                    }
                    else hint.Text="Open Chat in the preview, then retry.";
                }
                catch (Exception) { if (!IsDisposed) hint.Text="Could not insert. Draft kept here."; }
                finally { if (!IsDisposed) { editor.ReadOnly=false; hold.Enabled=true; UpdateButtons(); } }
                return;
            }
            try { Clipboard.SetText(editor.Text); hint.Text="Copied. Paste when ready."; }
            catch (ExternalException) { hint.Text="Clipboard busy. Try again."; }
        };
        hold.MouseDown += (s,e) => { if (e.Button==MouseButtons.Left) BeginHold(()=>hold.Capture && (MouseButtons & MouseButtons.Left)!=0); };
        hold.MouseUp += (s,e) => EndHold();
        hold.MouseCaptureChanged += (s,e) => { if (!hold.Capture) EndHold(); };
        hold.KeyDown += (s,e) => { if (e.KeyCode==Keys.Space) { e.SuppressKeyPress=true; BeginHold(()=>hold.Focused && Down(Keys.Space)); } };
        hold.KeyUp += (s,e) => { if (e.KeyCode==Keys.Space) EndHold(); };
        tick.Tick += (s,e) => {
            if (finishing) { if (DateTime.UtcNow>=deadline) ResetSpeech("Dictation timed out. Try again."); }
            else if (!Visible || !ContainsFocus || !canListen() || !held() || DateTime.UtcNow>=deadline) EndHold();
        };
        Deactivate += (s,e) => EndHold();
        KeyDown += (s,e) => {
            if (e.KeyCode!=Keys.Escape) return;
            e.SuppressKeyPress=true;
            if (Listening) ResetSpeech("Cancelled. Draft unchanged.");
            else Hide();
        };
        FormClosing += (s,e) => {
            if (e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); }
        };
        VisibleChanged += (s,e) => { if (!Visible && Listening) ResetSpeech("Cancelled. Draft unchanged."); };
        browse.Click += (s,e) => {
            using (var dialog=new OpenFileDialog {Multiselect=true,Title="Stage files in Quick draft",RestoreDirectory=true})
                if (dialog.ShowDialog(this)==DialogResult.OK) Stage(dialog.FileNames);
        };
        files.SelectedIndexChanged += (s,e) => UpdateButtons();
        remove.Click += (s,e) => RemoveFile();
        files.KeyDown += (s,e) => { if(e.KeyCode==Keys.Delete) RemoveFile(); };
        files.MouseDown += (s,e) => { startDrag=e.Location; dragging=e.Button==MouseButtons.Left && files.IndexFromPoint(e.Location)>=0; };
        files.MouseUp += (s,e) => dragging=false;
        files.MouseMove += (s,e) => {
            if (!dragging || e.Button!=MouseButtons.Left || files.SelectedItem==null || Listening) return;
            if (Math.Abs(e.X-startDrag.X)+Math.Abs(e.Y-startDrag.Y)<Chrome.Px(8)) return;
            dragging=false;
            var item=(StagedFile)files.SelectedItem;
            if (!Usable(item.Path)) { filesHint.Text="File unavailable. Remove it and add it again."; return; }
            var data=new DataObject();
            data.SetData(DataFormats.FileDrop,new[]{item.Path});
            files.DoDragDrop(data,DragDropEffects.Copy);
        };
        if (preview)
        {
            foreach (Control control in Controls)
                if (control!=copy && control!=clear && control.Top>=Chrome.Px(251)) control.Visible=false;
            clear.Bounds=Box(24,254,80,34);
            copy.Bounds=Box(261,254,169,34);
            copy.Text="Insert into preview";
            Controls.Add(LabelAt("Sample text only",112,254,144,34,Chrome.Small,Chrome.Hint));
            UpdateButtons();
            return;
        }
        foreach (Control target in new Control[] {this,editor,files})
        {
            target.AllowDrop=true;
            target.DragEnter += (s,e) => e.Effect=FileDropEffect(e);
            target.DragDrop += (s,e) => { if (FileDropEffect(e)!=DragDropEffects.None) Stage((string[])e.Data.GetData(DataFormats.FileDrop,false)); };
        }
        UpdateFiles();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (editor==null) return;
        Chrome.Box(e.Graphics,Box(24,70,406,122),8,Chrome.Panel,editor.Focused ? Chrome.Accent : Chrome.Border);
        if (preview) return;
        Chrome.Box(e.Graphics,Box(24,279,406,82),8,Chrome.Panel,Chrome.Border);
        if (FileCount==0) Chrome.Text(e.Graphics,"No files added",Chrome.Small,Box(35,288,380,22),Chrome.Hint,false);
    }

    internal static DragDropEffects FileDropEffect(DragEventArgs e)
    {
        return e.Data!=null && e.Data.GetDataPresent(DataFormats.FileDrop,false) ?
            e.AllowedEffect & DragDropEffects.Copy : DragDropEffects.None;
    }

    sealed class StagedFile
    {
        public string Path;
        public override string ToString() { return System.IO.Path.GetFileName(Path); }
    }

    static bool Usable(string path)
    {
        try
        {
            if (String.IsNullOrWhiteSpace(path) || path.Length<4 || path[1]!=':' || path[2]!='\\' ||
                path.IndexOf(':',2)>=0 || !DocumentTypes.Supported(path) ||
                new DriveInfo(path.Substring(0,1)).DriveType==DriveType.Network) return false;
            var flags=File.GetAttributes(path);
            return (flags & (FileAttributes.Directory|FileAttributes.ReparsePoint))==0;
        }
        catch (Exception) { return false; }
    }

    internal void Stage(string[] paths)
    {
        if (paths==null || Listening) return;
        int added=0;
        foreach (string path in paths)
        {
            if (FileCount>=10) break;
            if (!Usable(path)) continue;
            string full=Path.GetFullPath(path);
            bool duplicate=false;
            foreach (StagedFile item in files.Items)
                if (String.Equals(item.Path,full,StringComparison.OrdinalIgnoreCase)) duplicate=true;
            if (duplicate) continue;
            files.SelectedIndex=files.Items.Add(new StagedFile { Path=full });
            added++;
        }
        UpdateFiles();
        if (added!=paths.Length) filesHint.Text="Skipped duplicates, unsupported or excess files.";
    }

    void RemoveFile()
    {
        int index=files.SelectedIndex;
        if (index<0 || Listening) return;
        files.Items.RemoveAt(index);
        if (FileCount>0) files.SelectedIndex=Math.Min(index,FileCount-1);
        UpdateFiles();
    }

    void UpdateFiles()
    {
        files.Visible=FileCount>0;
        filesHint.Text=FileCount==0 ? "Drop files here to stage them locally." : "Staged locally ("+FileCount+"/10)   ·   Drag to a chat to attach";
        UpdateButtons();
        Invalidate();
    }

    void UpdateButtons()
    {
        copy.Enabled=!Listening && !String.IsNullOrWhiteSpace(editor.Text);
        clear.Enabled=!Listening && (FileCount>0 || editor.TextLength>0);
        browse.Enabled=!Listening && FileCount<10;
        remove.Enabled=!Listening && files.SelectedIndex>=0;
    }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    static bool Down(Keys key) { return (GetAsyncKeyState((int)key)&0x8000)!=0; }
    public void Dictate(Keys binding)
    {
        if (binding==Keys.None) return;
        BeginHold(()=>Down(binding & Keys.KeyCode) &&
            ((binding & Keys.Control)==0 || Down(Keys.ControlKey)) &&
            ((binding & Keys.Alt)==0 || Down(Keys.Menu)) &&
            ((binding & Keys.Shift)==0 || Down(Keys.ShiftKey)));
    }

    internal static SpeechRecognitionEngine LocalEngine()
    {
        var list=SpeechRecognitionEngine.InstalledRecognizers();
        if (list.Count==0) throw new InvalidOperationException("No recognizer installed.");
        var selected=list[0];
        foreach (var r in list) if (r.Culture.Equals(System.Globalization.CultureInfo.CurrentCulture)) selected=r;
        var audio=new SpeechRecognitionEngine(selected);
        try { audio.LoadGrammar(new DictationGrammar()); return audio; }
        catch { audio.Dispose(); throw; }
    }

    internal void BeginHold(Func<bool> pressed,Stream sample=null)
    {
        if (Listening || !Visible || !ContainsFocus || !pressed()) return;
        if (!canListen()) { hint.Text="Stop web microphone access first."; return; }
        try
        {
            var input=LocalEngine();
            engine=input;
            recognised="";
            held=pressed;
            input.SpeechRecognized += (s,e) => {
                if (engine==input && !String.IsNullOrWhiteSpace(e.Result.Text))
                    recognised=(recognised+" "+e.Result.Text).Trim();
            };
            input.RecognizeCompleted += (s,e) => {
                if (engine!=input) return;
                string words=recognised;
                bool failed=e.Error!=null || e.Cancelled;
                BeginInvoke(new Action(()=> {
                    if (engine!=input) return;
                    ResetSpeech(failed ? "Dictation failed. Check microphone access." :
                        words.Length==0 ? "No words heard. Hold and try again." : "Review your text before sharing.");
                    if (!failed && words.Length>0) AppendWords(words);
                }));
            };
            if (!pressed() || !ContainsFocus) { ResetSpeech("Hold until Listening appears."); return; }
            if (sample==null) input.SetInputToDefaultAudioDevice();
            else input.SetInputToWaveStream(sample);
            input.RecognizeAsync(RecognizeMode.Multiple);
            editor.ReadOnly=true;
            hold.Text="Listening…";
            hint.Text="Release to finish. Esc cancels. Max 60s.";
            hint.ForeColor=Chrome.Accent;
            deadline=DateTime.UtcNow.AddSeconds(60);
            tick.Start();
            UpdateButtons();
        }
        catch (Exception) { ResetSpeech("Check Windows speech and microphone settings, or use Win+H in the draft."); }
    }

    internal void AppendWords(string words)
    {
        if (String.IsNullOrWhiteSpace(words)) return;
        editor.SelectionStart=editor.TextLength;
        editor.SelectionLength=0;
        editor.AppendText((editor.TextLength>0 && !Char.IsWhiteSpace(editor.Text[editor.TextLength-1]) ? " " : "")+words.Trim());
    }

    void EndHold()
    {
        if (!Listening || finishing) return;
        finishing=true;
        deadline=DateTime.UtcNow.AddSeconds(4);
        hold.Text="Finishing…";
        try { engine.RecognizeAsyncStop(); }
        catch (Exception) { ResetSpeech("Dictation stopped. Please retry."); }
    }

    void ResetSpeech(string message)
    {
        tick.Stop();
        var old=engine;
        engine=null;
        held=null;
        finishing=false;
        recognised="";
        if (old!=null) old.Dispose();
        hold.Text="Hold to dictate";
        hint.Text=message;
        hint.ForeColor=Chrome.Hint;
        editor.ReadOnly=false;
        UpdateButtons();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            if (Listening) ResetSpeech("");
            tick.Dispose();
        }
        base.Dispose(disposing);
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    sealed class AccentOption : RadioButton {
        public readonly int Index;
        bool hover;
        public AccentOption(int index){
            Index=index;Text=Ui.AccentNames[index];AccessibleName=Text;Cursor=Cursors.Hand;
            AutoSize=false;Bounds=new Rectangle(index*136,106,128,40);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
        }
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnCheckedChanged(EventArgs e){Invalidate();base.OnCheckedChanged(e);}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Ui.Background);g.SmoothingMode=SmoothingMode.AntiAlias;
            Color color=Ui.Accents[Index];float s=g.DpiX/96f;
            bool focus=Focused&&ShowFocusCues;
            Ui.Surface(g,ClientRectangle,Ui.ControlRadius*s,Checked?Ui.Mix(Ui.Panel,color,hover?26:18):hover?Ui.Hover:Ui.Elevated,
                focus?Ui.Text:Color.Empty,(focus?2:1)*s);
            ColorSwatch.Draw(g,new RectangleF(13*s,(Height-16*s)/2,16*s,16*s),color,false,false,s);
            if(Checked)using(Pen p=new Pen(Ui.Background,1.7f*s)){
                p.LineJoin=LineJoin.Round;g.DrawLines(p,new[]{new PointF(17*s,Height/2),new PointF(20*s,Height/2+3*s),new PointF(25*s,Height/2-3*s)});
            }
            TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(38*s),0,Width-(int)(40*s),Height),Checked?color:Ui.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
    }

    public sealed class SettingsForm : AppForm {
        protected override string HeaderTitle {get{return Strings.Settings;}}
        protected override bool ScrollWholeWindow {get{return false;}}
        public HotkeyPicker Hotkey,LanguagePicker;
        public string SelectedLanguage {get{return LanguagePicker.SelectedItem=="English"?"en":"ru";}}
        public TextBox Folder;
        public CheckBox OpenFolder,CursorCapture;
        public int AccentIndex {get;private set;}
        public SettingsForm(Preferences p) {
            Ui.Style(this);Text=Strings.SettingsTitle;ClientSize=new Size(584,590);
            FormBorderStyle=FormBorderStyle.None;DoubleBuffered=true;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
            var close=new ActionButton{IconKind="close",Quiet=true,AccessibleName=Strings.Discard,
                Bounds=new Rectangle(524,15,40,40),Anchor=AnchorStyles.Top|AnchorStyles.Right,TabIndex=3,DialogResult=DialogResult.Cancel};
            Controls.Add(close);
            new HintLabel(this,new Rectangle(314,13,200,44),584).Bind(close,Strings.Close,"Esc");
            var scroll=new DarkScrollPanel{Bounds=new Rectangle(16,66,558,442),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,TabIndex=0,TabStop=false};
            Panel content=new Panel{Bounds=new Rectangle(8,0,536,440)};
            scroll.Controls.Add(content);Controls.Add(scroll);
            content.Controls.Add(Ui.Label(Strings.Language,0,6,312,24,Ui.Section,Ui.Text,true));
            content.Controls.Add(Ui.Label(Strings.LanguageHint,0,31,312,23,Ui.Caption,Ui.Secondary,false));
            LanguagePicker=new HotkeyPicker(Strings.Language,"Русский","English"){
                Bounds=new Rectangle(326,10,210,42),TabIndex=0,SelectedItem=p.Language=="en"?"English":"Русский"};
            content.Controls.Add(LanguagePicker);
            content.Controls.Add(Ui.Label(Strings.Accent,0,72,532,26,Ui.Section,Ui.Text,true));
            for(int i=0;i<Ui.Accents.Length;i++){
                var option=new AccentOption(i){TabIndex=i+1};
                option.CheckedChanged+=(s,e)=>{if(option.Checked)AccentIndex=option.Index;};
                content.Controls.Add(option);option.Checked=p.AccentIndex==i;
            }
            content.Controls.Add(Ui.Label(Strings.Capture,0,171,260,24,Ui.Section,Ui.Text,true));
            content.Controls.Add(Ui.Label(Strings.ShortcutLabel,0,199,324,26,Ui.Caption,Ui.Secondary,false));
            Hotkey=new HotkeyPicker{Bounds=new Rectangle(326,176,210,42),TabIndex=5,SelectedItem=p.Hotkey};
            content.Controls.Add(Hotkey);
            content.Controls.Add(Ui.Label(Strings.Folder,0,248,536,26,Ui.Section,Ui.Text,true));
            Folder=new TextBox{Text=p.SaveFolder,AccessibleName=Strings.FolderPath};
            content.Controls.Add(new FieldFrame(Folder,new Rectangle(0,281,412,42)){TabIndex=6});
            Button browse=Ui.Button(Strings.Browse,422,281,114,42,false);browse.TabIndex=7;
            browse.Click+=(s,e)=>{using(FolderBrowserDialog d=new FolderBrowserDialog()){
                d.Description=Strings.ChooseFolder;
                if(System.IO.Directory.Exists(Folder.Text))d.SelectedPath=Folder.Text;
                if(d.ShowDialog(this)==DialogResult.OK)Folder.Text=d.SelectedPath;
            }};content.Controls.Add(browse);
            OpenFolder=new DarkCheckBox{Text=Strings.OpenFolder,Checked=p.OpenFolderAfterSave,Bounds=new Rectangle(2,350,532,40),TabIndex=8};content.Controls.Add(OpenFolder);
            CursorCapture=new DarkCheckBox{Text=Strings.Cursor,Checked=p.CaptureCursor,Bounds=new Rectangle(2,398,532,40),TabIndex=9};content.Controls.Add(CursorCapture);
            foreach(Control field in content.Controls){
                Control target=field is FieldFrame?field.Controls[0]:field;
                target.GotFocus+=(s,e)=>{
                    if(field.Top<scroll.ScrollOffset)scroll.ScrollTo(field.Top);
                    else if(field.Bottom>scroll.ScrollOffset+scroll.Height)scroll.ScrollTo(field.Bottom-scroll.Height);
                };
            }
            Button cancel=Ui.Button(Strings.Cancel,282,528,120,40,false);cancel.TabIndex=1;cancel.DialogResult=DialogResult.Cancel;Controls.Add(cancel);CancelButton=cancel;
            Button save=Ui.Button(Strings.Save,412,528,148,40,true);save.TabIndex=2;save.DialogResult=DialogResult.OK;Controls.Add(save);AcceptButton=save;
            cancel.Anchor=save.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
            // Windows can cap a scaled form's height before anchor layout runs.
            // Keep both actions in view and let only the settings list scroll.
            Layout+=(sender,args)=>{
                int bottom=ClientSize.Height-(int)Math.Round(save.Height*.55);
                save.Top=bottom-save.Height;
                cancel.Top=bottom-cancel.Height;
                scroll.Height=Math.Max(1,save.Top-scroll.Top-save.Height/2);
            };
            PerformLayout();
        }
    }
}

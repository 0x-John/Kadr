using System;
using System.Drawing;
using System.Windows.Forms;

namespace LocalShot {
    public sealed class HelpForm : AppForm {
        protected override bool ScrollWholeWindow {get{return false;}}
        public readonly string CaptureHotkey;
        public HelpForm(string hotkey){
            CaptureHotkey=hotkey;Ui.Style(this);Text=Strings.HelpTitle;ClientSize=new Size(640,660);
            MinimumSize=new Size(480,360);StartPosition=FormStartPosition.CenterParent;MaximizeBox=MinimizeBox=false;
            Label title=Ui.Label(Strings.Shortcuts,24,20,592,36,Ui.Title,Ui.Text,true);title.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;Controls.Add(title);
            Label subtitle=Ui.Label(Strings.HelpIntro,24,60,592,24,Ui.Body,Ui.Secondary,false);Controls.Add(subtitle);
            DarkScrollPanel scroll=new DarkScrollPanel{Location=new Point(16,100),Size=new Size(608,492),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,TabIndex=0};Controls.Add(scroll);
            FlowLayoutPanel list=new FlowLayoutPanel{Location=new Point(0,0),Size=new Size(580,2000),AutoSize=false,FlowDirection=FlowDirection.TopDown,WrapContents=false,TabStop=false};scroll.Controls.Add(list);
            Section(list,Strings.Selection);
            Row(list,hotkey,Strings.Capture);Row(list,"Ctrl+O",Strings.OpenFromHome);Row(list,Strings.Mouse,Strings.DragSelect);
            Row(list,"V",Strings.Select);Row(list,Strings.SpaceMouse,Strings.MoveSelection);
            Row(list,Strings.CtrlMouse,Strings.Reselect);Row(list,"Ctrl+A",Strings.SelectAll);
            Row(list,"← ↑ ↓ →",Strings.Nudge);
            Section(list,Strings.Tools);
            Row(list,"B / L / A",Strings.DrawingTools);Row(list,"R / O / H / T",Strings.ShapeTools);
            Row(list,"X / M",Strings.PrivacyTools);
            Row(list,Strings.Wheel,Strings.AdjustStrength);
            Row(list,Strings.CtrlWheel,Strings.TextSize);Row(list,Strings.ShiftMouse,Strings.Constrain);
            Row(list,"Enter / Shift+Enter",Strings.FinishText);
            Section(list,Strings.Actions);
            Row(list,"Ctrl+C / Enter",Strings.CopyAndClose);
            Row(list,"Ctrl+S",Strings.SaveAs);Row(list,"Ctrl+Shift+S",Strings.QuickSave);
            Row(list,"Ctrl+Z",Strings.Undo);Row(list,"Ctrl+Y / Ctrl+Shift+Z",Strings.Redo);
            Row(list,"Ctrl+D / Ctrl+P",Strings.PinPrint);Row(list,"Esc / F1",Strings.DismissHelp);
            Section(list,Strings.Panels);
            Row(list,"Tab / Shift+Tab",Strings.ChooseButton);Row(list,"Enter / Space",Strings.PressButton);
            Row(list,Strings.MouseWheel,Strings.MoveZoom);
            Row(list,Strings.RightClick,Strings.OpenMenu);Row(list,"Ctrl+C / Esc",Strings.CopyPinned);
            Button close=Ui.Button(Strings.Done,464,608,152,36,true);close.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;close.DialogResult=DialogResult.OK;close.TabIndex=1;Controls.Add(close);CancelButton=close;AcceptButton=close;
            Action layout=()=>{
                list.SuspendLayout();list.Width=Math.Max(240,scroll.ClientSize.Width-24*(int)Math.Ceiling(scroll.DeviceDpi/96f));
                int height=0;foreach(Control row in list.Controls){row.Width=list.Width-row.Margin.Horizontal;height+=row.Height+row.Margin.Vertical;}
                list.Height=height;list.ResumeLayout();scroll.AutoScrollMinSize=new Size(0,height);
            };
            scroll.Resize+=(s,e)=>layout();Shown+=(s,e)=>{layout();scroll.Focus();};
        }
        static void Section(FlowLayoutPanel list,string text){Label l=Ui.Label(text,0,0,580,26,Ui.Section,Ui.Accent,true);l.Margin=new Padding(8,10,0,4);list.Controls.Add(l);}
        static void Row(FlowLayoutPanel list,string key,string text){list.Controls.Add(new ShortcutRow(key,text){Width=list.Width,Height=48,Margin=new Padding(0,0,0,4)});}
    }
    public sealed class ShortcutRow : Control {
        readonly string keys,description;
        public ShortcutRow(string key,string text){keys=key;description=text;DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);AccessibleName=key+": "+text;}
        protected override void OnResize(EventArgs e){
            base.OnResize(e);if(description==null||Width<1)return;
            {
                float scale=DeviceDpi/96f;
                using(Font f=Ui.Pixels(Ui.Body*scale)){
                    int width=Math.Max(1,Width-(int)(250*scale));
                    int height=TextRenderer.MeasureText(description,f,new Size(width,Int32.MaxValue),TextFormatFlags.WordBreak).Height+(int)(12*scale);
                    int wanted=Math.Max((int)(36*scale),height);if(Height!=wanted)Height=wanted;
                }
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;float s=g.DpiX/96f;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int start=(int)(8*s),column=(int)(226*s);
            using(Font font=Ui.Pixels(Ui.Caption*s,true)){
                int w=Math.Min(column-start,TextRenderer.MeasureText(keys,font).Width+(int)(14*s));
                Rectangle badge=new Rectangle(start,(Height-(int)(26*s))/2,w,(int)(26*s));
                Ui.Keycap(g,keys,font,badge,s,Ui.Text,Ui.Panel);
            }
            using(Font f=Ui.Pixels(Ui.Body*s))TextRenderer.DrawText(g,description,f,new Rectangle(column,0,Math.Max(1,Width-column-(int)(16*s)),Height),Ui.Secondary,TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter);
        }
    }
}

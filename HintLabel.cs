using System;
using System.Drawing;
using System.Windows.Forms;

namespace LocalShot {
    // One non-focusable label per open dialog. No popup window, no polling.
    sealed class HintLabel : Control {
        readonly Timer delay=new Timer{Interval=420};
        string title="",shortcut="";
        readonly Rectangle slot;
        readonly int logicalWidth;
        public HintLabel(Form owner,Rectangle slot,int logicalWidth){
            this.slot=slot;this.logicalWidth=logicalWidth;
            TabStop=false;Visible=false;Enabled=false;
            SetStyle(ControlStyles.Selectable,false);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
            AccessibleRole=AccessibleRole.ToolTip;
            owner.Controls.Add(this);owner.Deactivate+=(s,e)=>Dismiss();
            owner.VisibleChanged+=(s,e)=>Dismiss();
            delay.Tick+=(s,e)=>{delay.Stop();if(!IsDisposed&&owner.Visible){BringToFront();Show();}};
        }
        public void Bind(Control control,string label,string key=""){
            control.MouseEnter+=(s,e)=>Schedule(label,key);
            control.MouseLeave+=(s,e)=>Dismiss();
            control.MouseDown+=(s,e)=>Dismiss();
            control.KeyDown+=(s,e)=>Dismiss();
        }
        public void Schedule(string label,string key=""){
            Dismiss();
            float s=Parent.ClientSize.Width/(float)logicalWidth;
            title=label;shortcut=key;AccessibleName=label;
            Bounds=Rectangle.Round(new RectangleF(slot.Left*s,slot.Top*s,slot.Width*s,slot.Height*s));
            delay.Start();
        }
        public void Dismiss(){if(!IsDisposed&&!Disposing){delay.Stop();Hide();}}
        protected override void Dispose(bool disposing){if(disposing)delay.Dispose();base.Dispose(disposing);}
        protected override void OnPaint(PaintEventArgs e){
            float s=Parent.ClientSize.Width/(float)logicalWidth;
            e.Graphics.Clear(Ui.Background);
            int w=Math.Min(Width,Measure(title,shortcut,s));
            PaintBox(e.Graphics,new Rectangle((Width-w)/2,0,w,Height),title,shortcut,s,false);
        }
        static int WidthOf(string t,Font f){return TextRenderer.MeasureText(t,f,Size.Empty,Ui.Line).Width;}
        public static int Measure(string title,string key,float s){
            using(Font name=Ui.Pixels(Ui.Body*s,true))
            using(Font badge=Ui.Pixels(Ui.Caption*s,true))
                return WidthOf(title,name)+(int)Math.Ceiling(30*s)+(key.Length==0?0:WidthOf(key,badge)+(int)Math.Ceiling(30*s));
        }
        public static void PaintBox(Graphics g,Rectangle box,string title,string key,float s,bool rounded){
            int pad=(int)(14*s);
            if(rounded)Ui.FloatingSurface(g,box,10*s,s);
            int right=box.Right-pad;
            if(key.Length>0)using(Font font=Ui.Pixels(Ui.Caption*s,true)){
                int w=WidthOf(key,font)+(int)(16*s);
                Rectangle badge=new Rectangle(right-w,box.Top+(int)(10*s),w,(int)(24*s));
                Ui.Keycap(g,key,font,badge,s,Ui.Accent,Ui.Elevated);
                right=badge.Left-(int)(10*s);
            }
            using(Font name=Ui.Pixels(Ui.Body*s,true)){
                Rectangle line=new Rectangle(box.Left+pad,box.Top,Math.Max(1,right-box.Left-pad),(int)(44*s));
                TextRenderer.DrawText(g,title,name,line,Ui.Text,Ui.Line|TextFormatFlags.EndEllipsis);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    // A custom scrollbar leaves the Windows display settings and system theme untouched.
    public sealed class DarkScrollPanel : Panel {
        readonly Dictionary<Control,int> contentTops=new Dictionary<Control,int>();
        int offset,minimumHeight,contentHeight,dragStart,dragOffset;
        bool dragging,hovered,arranging;
        double wheelRemainder;
        public DarkScrollPanel(){
            AutoScroll=false;TabStop=true;DoubleBuffered=true;
            AccessibleRole=AccessibleRole.Pane;AccessibleName=Strings.Scrollable;
            SetStyle(ControlStyles.ResizeRedraw,true);
        }
        public int ScrollOffset {get{return offset;}}
        public int MaximumOffset {get{return Math.Max(0,contentHeight-ClientSize.Height);}}
        public new Point AutoScrollPosition {get{return new Point(0,-offset);}set{ScrollTo(value.Y);}}
        public new Size AutoScrollMinSize {get{return new Size(0,minimumHeight);}set{minimumHeight=value.Height;UpdateExtent();}}
        float Units {get{return DeviceDpi/96f;}}
        RectangleF Track {get{float u=Units;return new RectangleF(Width-14*u,4*u,12*u,Math.Max(1,Height-8*u));}}
        RectangleF Thumb {
            get {
                RectangleF track=Track;float h=Math.Min(track.Height,Math.Max(32*Units,track.Height*ClientSize.Height/Math.Max(1,contentHeight)));
                float y=track.Top+(track.Height-h)*offset/Math.Max(1,MaximumOffset);
                float width=(hovered||dragging?8:6)*Units;
                return new RectangleF(track.X+(track.Width-width)/2,y,width,h);
            }
        }
        protected override void OnControlAdded(ControlEventArgs e){
            base.OnControlAdded(e);contentTops[e.Control]=e.Control.Top+offset;
            e.Control.SizeChanged+=ChildSizeChanged;HookWheel(e.Control);UpdateExtent();
        }
        protected override void OnControlRemoved(ControlEventArgs e){
            e.Control.SizeChanged-=ChildSizeChanged;UnhookWheel(e.Control);contentTops.Remove(e.Control);base.OnControlRemoved(e);UpdateExtent();
        }
        void HookWheel(Control c){c.MouseWheel+=ChildWheel;c.ControlAdded+=NestedAdded;foreach(Control child in c.Controls)HookWheel(child);}
        void UnhookWheel(Control c){c.MouseWheel-=ChildWheel;c.ControlAdded-=NestedAdded;foreach(Control child in c.Controls)UnhookWheel(child);}
        void NestedAdded(object sender,ControlEventArgs e){HookWheel(e.Control);}
        void ChildSizeChanged(object sender,EventArgs e){if(!arranging)UpdateExtent();}
        void ChildWheel(object sender,MouseEventArgs e){
            HandledMouseEventArgs handled=e as HandledMouseEventArgs;if(handled!=null&&handled.Handled)return;
            Wheel(e.Delta);if(handled!=null)handled.Handled=true;
        }
        void Wheel(int delta){
            int lines=SystemInformation.MouseWheelScrollLines;
            double amount=lines<0?ClientSize.Height-32:Math.Max(1,lines)*16*Units;
            wheelRemainder+=-delta/120.0*amount;int pixels=(int)wheelRemainder;wheelRemainder-=pixels;ScrollTo(offset+pixels);
        }
        void UpdateExtent(){
            if(contentTops==null||arranging)return;
            contentHeight=minimumHeight;foreach(Control c in Controls){int top;if(contentTops.TryGetValue(c,out top))contentHeight=Math.Max(contentHeight,top+c.Height);}
            ScrollTo(offset);Invalidate();
        }
        public void ScrollTo(int position){
            offset=Math.Max(0,Math.Min(MaximumOffset,position));
            arranging=true;try{foreach(Control c in Controls){int top;if(contentTops.TryGetValue(c,out top))c.Top=top-offset;}}finally{arranging=false;}
            Invalidate();
        }
        protected override void OnResize(EventArgs e){base.OnResize(e);UpdateExtent();}
        protected override void OnMouseWheel(MouseEventArgs e){Wheel(e.Delta);HandledMouseEventArgs handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);if(MaximumOffset==0)return;
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            RectangleF track=Track;using(Brush b=new SolidBrush(Ui.Panel))Ui.Round(g,b,new RectangleF(track.X+track.Width/2-1,track.Top,2,track.Height),1);
            using(Brush b=new SolidBrush(dragging?Ui.Accent:hovered||Focused?Ui.Secondary:Ui.Muted))Ui.Round(g,b,Thumb,4*Units);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);Focus();if(e.Button!=MouseButtons.Left||MaximumOffset==0||!Track.Contains(e.Location))return;
            RectangleF thumb=Thumb;
            if(e.Y>=thumb.Top&&e.Y<=thumb.Bottom){dragging=true;dragStart=e.Y;dragOffset=offset;Capture=true;}
            else ScrollTo(offset+(e.Y<thumb.Top?-1:1)*(ClientSize.Height-32));Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);bool hover=Track.Contains(e.Location);
            if(hover!=hovered){hovered=hover;Invalidate();}
            Cursor=hover||dragging?Cursors.Hand:Cursors.Default;
            if(dragging){float travel=Track.Height-Thumb.Height;ScrollTo(dragOffset+(int)Math.Round((e.Y-dragStart)*MaximumOffset/Math.Max(1,travel)));}
        }
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;Invalidate();}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){dragging=false;Invalidate();}}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override bool IsInputKey(Keys key){return key==Keys.Down||key==Keys.Up||key==Keys.PageDown||key==Keys.PageUp||key==Keys.Home||key==Keys.End||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){
            int y=offset;
            if(e.KeyCode==Keys.Down)y+=(int)(32*Units);else if(e.KeyCode==Keys.Up)y-=(int)(32*Units);
            else if(e.KeyCode==Keys.PageDown)y+=ClientSize.Height-32;else if(e.KeyCode==Keys.PageUp)y-=ClientSize.Height-32;
            else if(e.KeyCode==Keys.Home)y=0;else if(e.KeyCode==Keys.End)y=MaximumOffset;
            else{base.OnKeyDown(e);return;}
            ScrollTo(y);e.Handled=true;e.SuppressKeyPress=true;
        }
    }
}

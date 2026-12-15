using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    // Use real menu items so selection, keyboard traversal and outside clicks stay native.
    public sealed class HotkeyPicker : Button {
        readonly string[] options;
        readonly ToolStripDropDown list;
        int selected;
        bool hot,closingClick;
        public string SelectedItem {
            get{return options[selected];}
            set{int i=Array.IndexOf(options,value);SetIndex(i<0?0:i);}
        }
        public bool DroppedDown {get{return list.Visible;}set{if(value)Open();else list.Close();}}
        public HotkeyPicker():this(Strings.CaptureKey,"PrintScreen","Ctrl+Shift+S","Ctrl+Alt+S"){}
        internal HotkeyPicker(string caption,params string[] choices){
            options=choices;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
            BackColor=Ui.Background;ForeColor=Ui.Text;Cursor=Cursors.Hand;Font=Ui.Type(Ui.Body);
            AccessibleName=caption;AccessibleRole=AccessibleRole.ButtonDropDown;
            list=new ToolStripDropDown{AutoSize=false,Padding=Padding.Empty,Margin=Padding.Empty,
                Renderer=new ChoiceRenderer(),BackColor=Ui.Elevated,DropShadowEnabled=true,LayoutStyle=ToolStripLayoutStyle.VerticalStackWithOverflow};
            foreach(string label in options){
                int index=list.Items.Count;
                var entry=new ToolStripMenuItem(label){Margin=Padding.Empty,Padding=Padding.Empty,AutoSize=false,
                    Overflow=ToolStripItemOverflow.Never,Font=Font,AccessibleName=label};
                entry.Click+=(s,e)=>SetIndex(index);
                list.Items.Add(entry);
            }
            list.Opened+=(s,e)=>DarkMenu.StylePopup(list.Handle,3);
            list.Closed+=(s,e)=>{
                closingClick=e.CloseReason==ToolStripDropDownCloseReason.AppClicked&&ClientRectangle.Contains(PointToClient(Cursor.Position));
                hot=ClientRectangle.Contains(PointToClient(Cursor.Position));Invalidate();
            };
            SetIndex(0);
        }
        void SetIndex(int i){
            selected=i;Text=options[i];AccessibleDescription=Text;
            for(int j=0;j<list.Items.Count;j++)((ToolStripMenuItem)list.Items[j]).Checked=j==i;
            Invalidate();
        }
        void Open(){
            if(!Enabled||list.Visible||IsDisposed)return;
            closingClick=false;Focus();
            float s=DeviceDpi/96f;
            int inset=(int)Math.Round(6*s),row=(int)Math.Round(36*s);
            list.Padding=new Padding(inset);
            list.Size=new Size(Width,row*options.Length+2*inset);
            foreach(ToolStripItem item in list.Items)item.Size=new Size(Width-2*inset,row);
            int y=Height+inset;
            if(PointToScreen(new Point(0,y)).Y+list.Height>Screen.FromControl(this).WorkingArea.Bottom)y=-list.Height-inset;
            list.Show(this,new Point(0,y));list.Items[selected].Select();Invalidate();
        }
        protected override void OnClick(EventArgs e){
            base.OnClick(e);
            if(closingClick){closingClick=false;return;}
            if(list.Visible)list.Close();else Open();
        }
        protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hot=false;closingClick=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.F4||key==(Keys.Alt|Keys.Down)||key==Keys.Enter||key==Keys.Space){Open();return true;}
            if(key>=Keys.A&&key<=Keys.Z){
                for(int offset=1;offset<=options.Length;offset++){
                    int next=(selected+offset)%options.Length;
                    if(char.ToUpperInvariant(options[next][0])==(char)key){SetIndex(next);return true;}
                }
            }
            if(key==Keys.Up||key==Keys.Down||key==Keys.Home||key==Keys.End){
                int index=key==Keys.Home?0:key==Keys.End?options.Length-1:selected+(key==Keys.Down?1:-1);
                SetIndex(Math.Max(0,Math.Min(index,options.Length-1)));return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Parent==null?Ui.Background:Parent.BackColor);
            float s=g.DpiX/96f;bool focus=Focused||list.Visible;
            Ui.Surface(g,ClientRectangle,Ui.ControlRadius*s,list.Visible?Ui.Active:hot||focus?Ui.Elevated:Ui.Panel,Color.Empty);
            if(Focused&&ShowFocusCues&&!list.Visible)Ui.FocusLine(g,ClientRectangle,s);
            TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(14*s),0,Width-(int)(50*s),Height),
                Enabled?(list.Visible?Ui.Accent:Ui.Text):Ui.Disabled,Ui.Line|TextFormatFlags.EndEllipsis);
            float x=Width-21*s,y=Height/2f,d=(list.Visible?-1:1)*s;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(Pen pen=new Pen(focus?Ui.Accent:Ui.Secondary,1.7f*s)){
                pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
                g.DrawLines(pen,new[]{new PointF(x-5*s,y-2*d),new PointF(x,y+2*d),new PointF(x+5*s,y-2*d)});
            }
        }
        protected override void Dispose(bool disposing){if(disposing&&list!=null)list.Dispose();base.Dispose(disposing);}

        sealed class ChoiceRenderer : ToolStripRenderer {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
                using(Brush b=new SolidBrush(Ui.Elevated))e.Graphics.FillRectangle(b,e.ToolStrip.ClientRectangle);
            }
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){}
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
                var item=(ToolStripMenuItem)e.Item;Graphics g=e.Graphics;float s=g.DpiX/96f;
                Rectangle bounds=new Rectangle(Point.Empty,item.Size);
                // Keep the entire row clickable while separating the painted backgrounds.
                bounds.Inflate(0,-(int)Math.Round(2*s));
                if(item.Selected)Ui.Surface(g,bounds,7*s,item.Checked?Ui.Active:Ui.Mix(Ui.Elevated,Ui.Secondary,13),Color.Empty);
                TextRenderer.DrawText(g,item.Text,item.Font,new Rectangle((int)(9*s),0,item.Width-(int)(40*s),item.Height),
                    item.Checked?Ui.Accent:Ui.Text,Ui.Line);
                if(item.Checked){
                    g.SmoothingMode=SmoothingMode.AntiAlias;float x=item.Width-20*s,y=item.Height*.5f;
                    using(Pen p=new Pen(Ui.Accent,1.9f*s)){
                        p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                        g.DrawLines(p,new[]{new PointF(x-6*s,y),new PointF(x-2*s,y+4*s),new PointF(x+6*s,y-5*s)});
                    }
                }
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){}
            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){}
        }
    }
}

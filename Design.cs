using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LocalShot {
    // Native window movement, system menu, keyboard navigation and DPI scaling are retained.
    public class AppForm : Form {
        protected virtual string HeaderTitle {get{return null;}}
        protected override void WndProc(ref Message m){
            base.WndProc(ref m);
            if(m.Msg==0x84&&m.Result==(IntPtr)1&&HeaderTitle!=null){
                Point point=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
                if(point.Y<66*DeviceDpi/96&&GetChildAtPoint(point)==null)m.Result=(IntPtr)2;
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            if(HeaderTitle==null)return;
            Graphics g=e.Graphics;float s=g.DpiX/96f;
            Glyph.Draw(g,"capture",new RectangleF(18*s,16*s,38*s,38*s),Ui.Accents[0],2.65f);
            using(Font font=Ui.Pixels(Ui.Title*s,true))
                TextRenderer.DrawText(g,HeaderTitle,font,Rectangle.Round(new RectangleF(62*s,0,290*s,67*s)),Ui.Text,Ui.Line);
        }
        protected virtual bool ScrollWholeWindow {get{return true;}}
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            try {
                int on=1,bg=ColorTranslator.ToWin32(Ui.Background),text=ColorTranslator.ToWin32(Ui.Text),corners=2;
                if(DwmSetWindowAttribute(Handle,20,ref on,4)!=0)DwmSetWindowAttribute(Handle,19,ref on,4);
                DwmSetWindowAttribute(Handle,35,ref bg,4);DwmSetWindowAttribute(Handle,36,ref text,4);
                DwmSetWindowAttribute(Handle,33,ref corners,4);
                if(HeaderTitle!=null){int none=-2;DwmSetWindowAttribute(Handle,34,ref none,4);}
            } catch(DllNotFoundException) { } catch(EntryPointNotFoundException) { }
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            Rectangle area=Screen.FromControl(this).WorkingArea;
            if(Width>area.Width||Height>area.Height){
                if(ScrollWholeWindow){AutoScroll=true;AutoScrollMinSize=ClientSize;}
                Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
            }
            Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,Left)),Math.Max(area.Top,Math.Min(area.Bottom-Height,Top)));
        }
    }

    public class ActionButton : Button {
        public bool Primary,Quiet;
        public string IconKind="",Badge="";
        protected bool hovered,pressed;
        public ActionButton() {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;UseVisualStyleBackColor=false;
        }
        protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hovered=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){pressed=e.Button==MouseButtons.Left;Invalidate();base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space){pressed=true;Invalidate();}base.OnKeyDown(e);}
        protected override void OnKeyUp(KeyEventArgs e){pressed=false;Invalidate();base.OnKeyUp(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){pressed=false;Invalidate();base.OnLostFocus(e);}
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g=e.Graphics;g.Clear(Parent==null?Ui.Background:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=g.DpiX/96f;
            Color fill=!Enabled?Ui.Panel:Primary?(pressed?Ui.AccentPressed:hovered?Ui.AccentHover:Ui.Accent):(pressed?Ui.Panel:hovered?Ui.Hover:Ui.Elevated);
            if(Quiet)fill=pressed?Ui.Hover:hovered?Ui.Elevated:Ui.Background;
            Color fg=!Enabled?Ui.Disabled:Primary?Ui.AccentForeground:Quiet&&!hovered?Ui.Secondary:Ui.Text;
            if(IconKind=="close"&&hovered){fg=Ui.Text;fill=Color.FromArgb(188,49,76);}
            bool focus=Focused&&ShowFocusCues;
            Color edge=focus&&!Primary?Ui.Accent:Color.Empty;
            Ui.Surface(g,ClientRectangle,(IconKind.Length>0&&!Quiet?11:Ui.ControlRadius)*s,fill,edge,(focus&&!Primary?2:1)*s);
            int left=(int)(16*s),right=(int)(16*s);
            if(IconKind.Length>0){
                if(Text.Length==0)left=(int)((Width-20*s)/2);
                Glyph.Draw(g,IconKind,new RectangleF(left,(Height-20*s)/2,20*s,20*s),Primary||Quiet?fg:Ui.Accent,1.9f);
                if(Text.Length==0)return;
                left+=(int)(28*s);
                if(!Quiet)Glyph.Draw(g,"next",new RectangleF(Width-32*s,(Height-16*s)/2,16*s,16*s),Ui.Muted,1.8f);
            }
            if(Badge.Length>0){
                using(Font f=Ui.Pixels(Ui.Caption*s,true)){
                    int w=TextRenderer.MeasureText(Badge,f).Width+(int)(12*s);
                    Rectangle badge=new Rectangle(Width-right-w,(Height-(int)(26*s))/2,w,(int)(26*s));
                    using(Brush b=new SolidBrush(Primary?Color.FromArgb(32,Ui.AccentForeground):Ui.Elevated))Ui.Round(g,b,badge,5*s);
                    TextRenderer.DrawText(g,Badge,f,badge,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                    right+=w+(int)(12*s);
                }
            }
            TextRenderer.DrawText(g,Text,Font,new Rectangle(left,0,Width-left-right,Height),fg,
                Ui.Line|TextFormatFlags.EndEllipsis|
                (IconKind.Length==0&&Badge.Length==0?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
            if(Primary&&focus)Ui.Surface(g,Rectangle.Inflate(ClientRectangle,-(int)(4*s),-(int)(4*s)),5*s,Color.Empty,Ui.AccentForeground,2*s);
        }
    }

    public sealed class SurfacePanel : Panel {
        public SurfacePanel(){DoubleBuffered=true;BackColor=Ui.Panel;SetStyle(ControlStyles.ResizeRedraw,true);}
        protected override void OnPaintBackground(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Parent==null?Ui.Background:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=g.DpiX/96f;RectangleF r=new RectangleF(.5f,.5f,Width-1,Height-1);
            using(Brush b=new SolidBrush(BackColor))Ui.Round(g,b,r,12*s);
            using(Pen p=new Pen(Ui.Border,1))using(GraphicsPath path=Ui.RoundPath(r,12*s))g.DrawPath(p,path);
        }
    }

    public sealed class FieldFrame : Panel {
        readonly Control field;
        bool over;
        public FieldFrame(Control input,Rectangle bounds){
            Bounds=bounds;field=input;BackColor=Ui.Panel;DoubleBuffered=true;
            input.BackColor=Ui.Panel;input.ForeColor=Ui.Text;input.Font=Ui.Type(Ui.Body);
            input.TabIndex=0;Controls.Add(input);TabStop=false;
            input.GotFocus+=(s,e)=>UpdateFill();input.LostFocus+=(s,e)=>UpdateFill();EnabledChanged+=(s,e)=>Invalidate();
            if(input is TextBox)((TextBox)input).BorderStyle=BorderStyle.None;
            MouseEnter+=HoverChanged;MouseLeave+=HoverChanged;
            input.MouseEnter+=HoverChanged;input.MouseLeave+=HoverChanged;
            MouseDown+=(s,e)=>field.Focus();Cursor=Cursors.IBeam;
            LayoutField();
        }
        void HoverChanged(object sender,EventArgs args){
            bool hot=ClientRectangle.Contains(PointToClient(Cursor.Position));if(hot!=over){over=hot;UpdateFill();}
        }
        void UpdateFill(){
            field.BackColor=field.ContainsFocus||over?Ui.Elevated:Ui.Panel;
            Invalidate();
        }
        void LayoutField(){if(field==null)return;int pad=Math.Max(8,(int)Math.Round(12*DeviceScale));field.SetBounds(pad,Math.Max(1,(Height-field.PreferredSize.Height)/2),Math.Max(1,Width-pad*2),field.PreferredSize.Height);}
        float DeviceScale {get{return DeviceDpi/96f;}}
        protected override void OnResize(EventArgs e){base.OnResize(e);LayoutField();}
        protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);LayoutField();}
        protected override void OnPaintBackground(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Parent==null?Ui.Background:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            bool focus=field!=null&&field.ContainsFocus;
            Ui.Surface(g,ClientRectangle,Ui.ControlRadius*DeviceScale,field.BackColor,Color.Empty);
            if(focus)Ui.FocusLine(g,ClientRectangle,DeviceScale);
        }
    }

    public sealed class DarkCheckBox : CheckBox {
        bool hovered;
        public DarkCheckBox(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;AutoSize=false;}
        protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hovered=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
        protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Parent==null?Ui.Background:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=g.DpiX/96f;
            RectangleF box=new RectangleF(Width-44*s,(Height-22*s)/2,38*s,22*s);
            Ui.Surface(g,box,11*s,Checked?(hovered?Ui.AccentHover:Ui.Accent):hovered?Ui.Edge:Ui.Border,Color.Empty);
            using(Brush b=new SolidBrush(Checked?Ui.AccentForeground:Ui.Secondary))
                g.FillEllipse(b,box.X+(Checked?20:4)*s,box.Y+4*s,14*s,14*s);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,Width-(int)(52*s),Height),Enabled?Ui.Text:Ui.Disabled,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
            if(Focused&&ShowFocusCues)Ui.Surface(g,RectangleF.Inflate(box,4*s,4*s),15*s,Color.Empty,Ui.Accent,2*s);
        }
    }

    public sealed class MenuVisual {
        public int Stroke;
        public string Icon;
        public string Section;
    }
    public sealed class DarkMenu : ContextMenuStrip {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
        ToolStripItem highlighted;
        public DarkMenu():base(){Setup();}
        public DarkMenu(IContainer container):base(container){Setup();}
        void Setup(){
            Renderer=new DarkMenuRenderer();BackColor=Ui.Panel;ForeColor=Ui.Text;Font=Ui.Type(Ui.Body);
            ShowImageMargin=true;ShowCheckMargin=false;DropShadowEnabled=true;
        }
        protected override void OnOpened(EventArgs e){
            base.OnOpened(e);
            // Let DWM antialias supported popup corners instead of a binary GDI region.
            StylePopup(Handle,2);
            Invalidate(true);
        }
        internal static void StylePopup(IntPtr handle,int corners){
            try{
                // DWMWA_BORDER_COLOR = DWMWA_COLOR_NONE on systems that support it.
                int none=-2;
                DwmSetWindowAttribute(handle,34,ref none,4);
                DwmSetWindowAttribute(handle,33,ref corners,4);
            }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        }
        protected override void OnPaint(PaintEventArgs e){
            // The native layout reserves a gutter beyond each item's hit rectangle.
            // Repaint it when the selection changes, including the first and last inset.
            ToolStripItem next=null;
            foreach(ToolStripItem item in Items)if(item.Selected){next=item;break;}
            if(next!=highlighted){
                highlighted=next;
                if(Padding.Right>0)Invalidate(new Rectangle(Width-Padding.Right,0,Padding.Right,Height));
                if(Padding.Top>0)Invalidate(new Rectangle(0,0,Width,Padding.Top));
                if(Padding.Bottom>0)Invalidate(new Rectangle(0,Height-Padding.Bottom,Width,Padding.Bottom));
            }
            base.OnPaint(e);
        }
        protected override void OnOpening(CancelEventArgs e){
            float scale;using(Graphics g=CreateGraphics())scale=g.DpiX/96f;
            foreach(ToolStripItem item in Items){
                ToolStripMenuItem command=item as ToolStripMenuItem;
                if(command==null)continue;
                string[] parts=Regex.Split(command.Text,@"\s{2,}");
                if(parts.Length>1){command.Text=parts[0];command.ShortcutKeyDisplayString=parts[1];}
                MenuVisual visual=command.Tag as MenuVisual;
                if(visual!=null&&visual.Stroke>0){
                    // Reserve a native shortcut column for the drawn line sample.
                    command.ShortcutKeyDisplayString=new String('\u2007',18);
                    command.AccessibleDescription=Strings.LineWidth+visual.Stroke+" px";
                }
            }
            foreach(ToolStripItem item in Items){
                MenuVisual visual=item.Tag as MenuVisual;
                if(item is ToolStripMenuItem){
                    item.AutoSize=true;
                    item.Padding=new Padding(0,(int)(8*scale),0,(int)(8*scale));
                }
                else if(visual!=null&&visual.Section!=null){item.AutoSize=false;item.Height=(int)(28*scale);}
            }
            base.OnOpening(e);
        }
    }
    sealed class DarkMenuRenderer : ToolStripProfessionalRenderer {
        public DarkMenuRenderer(){RoundedEdges=false;}
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
            using(Brush b=new SolidBrush(Ui.Panel))e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.ToolStrip.Size));
            ToolStrip strip=e.ToolStrip;
            foreach(ToolStripItem item in strip.Items){
                if(!item.Selected)continue;
                int top=item==strip.Items[0]?0:item.Bounds.Top;
                int bottom=item==strip.Items[strip.Items.Count-1]?strip.Height:item.Bounds.Bottom;
                using(Brush b=new SolidBrush(Ui.Hover))e.Graphics.FillRectangle(b,0,top,strip.Width,bottom-top);
                break;
            }
        }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){ /* The shared background already paints this area. */ }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){}
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
            if(!e.Item.Selected&&!e.Item.Pressed)return;
            using(Brush b=new SolidBrush(Ui.Hover))
                e.Graphics.FillRectangle(b,0,0,e.Item.Width,e.Item.Height);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
            e.TextColor=e.Item.Enabled?Ui.Text:Ui.Disabled;
            ToolStripMenuItem item=e.Item as ToolStripMenuItem;
            MenuVisual visual=e.Item.Tag as MenuVisual;
            if(visual!=null&&visual.Icon!=null&&item!=null&&e.Text==item.Text){
                float side=Math.Min(e.TextRectangle.X-8,18*e.Graphics.DpiX/96f);
                Glyph.Draw(e.Graphics,visual.Icon,new RectangleF((e.TextRectangle.X-side)/2,(e.Item.Height-side)/2,side,side),
                    !item.Enabled?Ui.Disabled:item.Selected||visual.Icon=="capture"&&item.Owner.Items[0]==item?Ui.Accent:Ui.Secondary,2.1f);
            }
            if(visual!=null&&visual.Stroke>0&&item!=null&&e.Text==item.ShortcutKeyDisplayString)return;
            if(item!=null&&e.Text==item.ShortcutKeyDisplayString){
                if(visual!=null){
                    float scale=e.Graphics.DpiX/96f;
                    using(Font f=Ui.Pixels(Ui.Caption*scale,true)){
                        int width=TextRenderer.MeasureText(e.Text,f).Width+(int)(10*scale);
                        var badge=new Rectangle(e.Item.Width-width-(int)(14*scale),(e.Item.Height-(int)(24*scale))/2,width,(int)(24*scale));
                        Ui.Keycap(e.Graphics,e.Text,f,badge,scale,!item.Enabled?Ui.Disabled:item.Selected||visual.Icon=="capture"&&item.Owner.Items[0]==item?Ui.Accent:Ui.Secondary,item.Selected?Ui.Background:Ui.Elevated);
                    }
                    return;
                }
                e.TextColor=Ui.Secondary;
            }
            Rectangle textBounds=new Rectangle(e.TextRectangle.X,0,e.TextRectangle.Width,e.Item.Height);
            TextFormatFlags flags=(e.TextFormat&~TextFormatFlags.Bottom)|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
            TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,textBounds,e.TextColor,flags);
            if(visual!=null&&visual.Stroke>0){
                float s=e.Graphics.DpiX/96f;using(Pen p=new Pen(e.Item.Enabled?Ui.Secondary:Ui.Disabled,visual.Stroke*s)){p.StartCap=p.EndCap=LineCap.Round;e.Graphics.DrawLine(p,e.Item.Width-82*s,e.Item.Height/2f,e.Item.Width-24*s,e.Item.Height/2f);}
            }
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
            Rectangle r=e.ImageRectangle;r.Y=(e.Item.Height-r.Height)/2;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(Pen p=new Pen(Ui.Accent,1.8f)){p.LineJoin=LineJoin.Round;e.Graphics.DrawLines(p,new PointF[]{new PointF(r.Left+2,r.Top+r.Height*.5f),new PointF(r.Left+r.Width*.4f,r.Bottom-3),new PointF(r.Right-1,r.Top+2)});}
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
            MenuVisual visual=e.Item.Tag as MenuVisual;
            if(visual!=null&&visual.Section!=null){
                float s=e.Graphics.DpiX/96f;
                using(Font f=Ui.Pixels(Ui.Caption*s,true))TextRenderer.DrawText(e.Graphics,visual.Section,f,new Rectangle((int)(32*s),0,e.Item.Width-(int)(40*s),e.Item.Height),Ui.Accent,TextFormatFlags.VerticalCenter);
            }else using(Pen p=new Pen(Ui.Border,1))e.Graphics.DrawLine(p,12,e.Item.Height/2,e.Item.Width-12,e.Item.Height/2);
        }
    }
    public sealed class AlertForm : AppForm {
        public AlertForm(string title,string message){
            Ui.Style(this);Text=title;ClientSize=new Size(520,260);FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
            Controls.Add(Ui.Label(title,24,20,472,32,Ui.Title,Ui.Text,true));
            Panel panel=new DarkScrollPanel{Bounds=new Rectangle(24,64,472,124)};
            Label content=Ui.Label(message,0,0,448,120,Ui.Body,Ui.Secondary,false);
            content.AutoSize=true;content.MaximumSize=new Size(448,0);panel.Controls.Add(content);Controls.Add(panel);
            Button ok=Ui.Button(Strings.OK,344,204,152,36,true);ok.DialogResult=DialogResult.OK;Controls.Add(ok);AcceptButton=CancelButton=ok;
        }
    }
}

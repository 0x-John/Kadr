using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    public static class Ui {
        public static readonly Color Background = Color.FromArgb(16,23,29);
        public static readonly Color Panel = Color.FromArgb(25,35,44);
        public static readonly Color Elevated = Color.FromArgb(34,47,58);
        public static readonly Color Hover = Color.FromArgb(39,57,69);
        public static readonly Color Border = Color.FromArgb(52,71,84);
        public static readonly Color Text = Color.FromArgb(249,247,252);
        public static readonly Color Secondary = Color.FromArgb(186,202,214);
        public static readonly Color Muted = Color.FromArgb(148,169,184);
        public static readonly Color Disabled = Color.FromArgb(114,113,134);
        public static readonly Color Danger = Color.FromArgb(255,118,140);
        public static readonly Color AccentForeground = Color.FromArgb(8,36,37);
        public static readonly Color[] Accents = {Color.FromArgb(88,230,206),Color.FromArgb(126,199,255),Color.FromArgb(193,170,255),Color.FromArgb(255,178,132)};
        public static string[] AccentNames {get{return new[]{Strings.Teal,Strings.Sky,Strings.Lilac,Strings.Peach};}}
        public static Color Accent {get; private set;}
        public static Color AccentHover {get; private set;}
        public static Color AccentPressed {get; private set;}
        public static Color Active {get; private set;}
        static Ui(){ApplyAccent(0);}
        public static Color Mix(Color a,Color b,int percent){
            int k=100-percent;
            return Color.FromArgb((a.R*k+b.R*percent)/100,(a.G*k+b.G*percent)/100,(a.B*k+b.B*percent)/100);
        }
        public static void ApplyAccent(int index){
            Accent=Accents[index>=0&&index<Accents.Length?index:0];
            AccentHover=Mix(Accent,Color.White,22);AccentPressed=Mix(Accent,AccentForeground,15);Active=Mix(Panel,Accent,17);
        }
        public const int ControlRadius=8,PanelRadius=12,Spacing=4;
        // Logical sizes at 96 dpi. Controls use points; manually drawn overlays use scaled pixels.
        public const int Caption=13,Body=14,Section=16,Title=24;
        public const string FontFamily="Segoe UI";
        static readonly string Medium=FindMedium();
        static string FindMedium(){
            using(Font f=new Font("Segoe UI Semibold",10))return f.Name=="Segoe UI Semibold"?f.Name:FontFamily;
        }
        public static Font Type(float px,bool emphasis=false){return Face(px*.75f,emphasis,GraphicsUnit.Point);}
        public static Font Pixels(float px,bool emphasis=false){return Face(px,emphasis,GraphicsUnit.Pixel);}
        static Font Face(float size,bool emphasis,GraphicsUnit units){
            return new Font(emphasis?Medium:FontFamily,size,emphasis&&Medium==FontFamily?FontStyle.Bold:FontStyle.Regular,units);
        }
        public static readonly Color Edge=Color.FromArgb(68,88,103);
        public static readonly Color HotEdge=Color.FromArgb(108,137,156);
        public const TextFormatFlags Line=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
        // Keep the entire stroke inside the client area and align both edges to physical pixels.
        public static void Surface(Graphics g,RectangleF bounds,float radius,Color fill,Color stroke,float weight=1){
            if(bounds.Width<2||bounds.Height<2)return;
            GraphicsState saved=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
            float w=stroke.IsEmpty?0:Math.Max(1,(float)Math.Round(weight));
            RectangleF r=RectangleF.Inflate(bounds,-w/2,-w/2);
            using(var path=RoundPath(r,Math.Max(1,radius-w/2))){
                if(!fill.IsEmpty)using(Brush b=new SolidBrush(fill))g.FillPath(b,path);
                if(w>0)using(Pen p=new Pen(stroke,w))g.DrawPath(p,path);
            }
            g.Restore(saved);
        }
        public static void FocusLine(Graphics g,Rectangle bounds,float s){
            float h=Math.Max(2,2*s);
            Surface(g,new RectangleF(bounds.Left+8*s,bounds.Bottom-h,bounds.Width-16*s,h),h/2,Accent,Color.Empty);
        }
        // Shadow falls off over a few logical pixels. No bitmap blur or cached screen data.
        public static void FloatingSurface(Graphics g,RectangleF bounds,float radius,float s){
            for(int i=3;i>=1;i--){
                float spread=(i-1)*s;
                RectangleF shadow=RectangleF.Inflate(bounds,spread,spread);
                shadow.Offset(0,2*s);
                Surface(g,shadow,radius+spread,Color.FromArgb(32-6*i,0,0,0),Color.Empty);
            }
            Surface(g,bounds,radius,Panel,Color.Empty);
        }
        public static void Keycap(Graphics g,string label,Font font,Rectangle bounds,float scale,Color text,Color fill){
            Surface(g,bounds,6*scale,fill,Color.Empty);
            TextRenderer.DrawText(g,label,font,bounds,text,Line|TextFormatFlags.HorizontalCenter);
        }
        public static Font Font(float size, FontStyle style) { return new Font(FontFamily,size,style,GraphicsUnit.Point); }
        public static Font PixelFont(float size,FontStyle style){return new Font(FontFamily,size,style,GraphicsUnit.Pixel);}
        public static void Round(Graphics g, Brush brush, RectangleF r, float radius) {
            using (GraphicsPath path = RoundPath(r,radius)) g.FillPath(brush,path);
        }
        public static GraphicsPath RoundPath(RectangleF r, float radius) {
            GraphicsPath p = new GraphicsPath(); float d = Math.Min(radius*2,Math.Min(r.Width,r.Height));
            p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90); p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.X,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
        }
        public static Label Label(string text, int x, int y, int w, int h, float size, Color color, bool bold) {
            return new Label { Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=Type(size,bold),ForeColor=color,BackColor=Color.Transparent };
        }
        public static Button Button(string text, int x,int y,int w,int h, bool primary) {
            return new ActionButton {Text=text,Location=new Point(x,y),Size=new Size(w,h),Primary=primary,Font=Type(Body,true),ForeColor=primary?AccentForeground:Text,BackColor=primary?Accent:Panel};
        }
        public static void Style(Form f) { f.BackColor=Background; f.ForeColor=Text; f.Font=Type(Body); f.AutoScaleDimensions=new SizeF(96,96);f.AutoScaleMode=AutoScaleMode.Dpi; f.StartPosition=FormStartPosition.CenterScreen; f.Icon=Brand.Icon; }
        public static DarkMenu Menu(System.ComponentModel.IContainer container=null){return container==null?new DarkMenu():new DarkMenu(container);}
        public static DialogResult Alert(string message,string title,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None){return Alert(null,message,title,buttons,icon);}
        public static DialogResult Alert(IWin32Window owner,string message,string title,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None){
            using(AlertForm form=new AlertForm(title,message)){Form parent=owner as Form;if(parent!=null)form.TopMost=parent.TopMost;return form.ShowDialog(owner);}
        }
    }

}

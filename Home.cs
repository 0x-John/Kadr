using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    public sealed class HomeForm : AppForm {
        private readonly ShotApp app;
        readonly HintLabel hints;
        internal string CaptureHotkey {get{return app.Settings.Hotkey;}}
        public HomeForm(ShotApp host) {
            app=host;Ui.Style(this);Text="Kadr";ClientSize=new Size(572,354);
            FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;DoubleBuffered=true;
            hints=new HintLabel(this,new Rectangle(214,297,212,44),572);
            var capture=new CaptureButton{Text=Strings.Capture,Badge=CaptureHotkey,Bounds=new Rectangle(22,72,528,138),TabIndex=0,AccessibleName=Strings.CaptureLabel+CaptureHotkey};
            capture.Click+=(s,e)=>app.Capture(false);Controls.Add(capture);AcceptButton=capture;
            Add(Strings.OpenImage,"image",22,224,274,50,1,()=>app.OpenImage(),false);
            Add(Strings.Folder,"folder",306,224,244,50,2,()=>app.OpenSavedFolder(),false);
            Add(Strings.Shortcuts,"keyboard",16,299,196,40,3,()=>ShotApp.ShowHelp(this),true);
            Add(Strings.Tray,"tray",428,299,128,40,4,Hide,true);
            Add(Strings.Settings,"settings",309,15,145,40,5,()=>app.ShowSettings(),true).AccessibleName=Strings.Settings;
            Add("","min",466,15,40,40,6,()=>WindowState=FormWindowState.Minimized,true).AccessibleName=Strings.Minimize;
            Add("","close",512,15,40,40,7,Hide,true).AccessibleName=Strings.CloseTray;
            FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
        }
        ActionButton Add(string label,string icon,int x,int y,int w,int h,int index,Action action,bool quiet){
            var b=(ActionButton)Ui.Button(label,x,y,w,h,false);b.IconKind=icon;b.Quiet=quiet;b.TabIndex=index;
            b.Font=Ui.Type(Ui.Body,!quiet);
            b.Click+=(s,e)=>action();Controls.Add(b);
            switch(icon){
                case "close":hints.Bind(b,Strings.CloseTray,"Esc");break;
                case "min":hints.Bind(b,Strings.Minimize);break;
                case "keyboard":hints.Bind(b,Strings.Help,"F1");break;
                case "image":hints.Bind(b,Strings.OpenFile,"Ctrl+O");break;
                case "folder":hints.Bind(b,Strings.SavedShots);break;
                case "tray":hints.Bind(b,Strings.MinTray,"Esc");break;
                case "settings":hints.Bind(b,Strings.AppSettings);break;
            }
            return b;
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Escape){Hide();return true;}
            if(key==Keys.F1){ShotApp.ShowHelp(this);return true;}
            if(key==(Keys.Control|Keys.O)){app.OpenImage();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override string HeaderTitle {get{return "Kadr";}}
    }

    // One static, resolution-independent landscape. No animation, external files or running timer.
    sealed class CaptureButton : ActionButton {
        static void Hill(Graphics g,Color from,Color to,params float[] a){
            using(GraphicsPath path=new GraphicsPath()){
                for(int j=0;j<a.Length-2;j+=6)path.AddBezier(a[j],a[j+1],a[j+2],a[j+3],a[j+4],a[j+5],a[j+6],a[j+7]);
                path.AddLine(a[a.Length-2],a[a.Length-1],535,145);path.AddLine(535,145,a[0],145);path.CloseFigure();
                using(var brush=new LinearGradientBrush(new Point(230,0),new Point(540,0),from,to))g.FillPath(brush,path);
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.Clear(Ui.Background);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            float sx=Width/528f,sy=Height/138f;
            var state=g.Save();g.ScaleTransform(sx,sy);
            Color sky=pressed?Ui.AccentPressed:hovered?Ui.AccentHover:Ui.Accent;
            Color dusk=Ui.Mix(sky,Color.FromArgb(43,117,186),56);
            Color ridge=Ui.Mix(sky,Color.FromArgb(19,113,138),55);
            using(GraphicsPath card=Ui.RoundPath(new RectangleF(0,0,528,138),16)){
                using(var gradient=new LinearGradientBrush(new Point(0,0),new Point(529,0),sky,dusk)){
                    gradient.InterpolationColors=new ColorBlend{Colors=new[]{Ui.Mix(sky,Color.White,25),sky,dusk},Positions=new[]{0f,.52f,1f}};
                    g.FillRectangle(gradient,0,0,528,138);
                }

                for(int i=2;i>=0;i--){
                    float r=28+13*i;
                    using(Brush sun=new SolidBrush(Color.FromArgb(i==0?248:40,226,255,248)))g.FillEllipse(sun,420-r,63-r,r*2,r*2);
                }
                Hill(g,ridge,Color.FromArgb(39,118,151),248,139,320,112,337,58,381,74,427,91,460,31,535,51);
                Hill(g,Ui.Mix(ridge,Color.FromArgb(30,109,129),65),Color.FromArgb(27,80,113),271,139,343,112,366,78,428,93,460,102,514,69,535,68);
                Hill(g,Color.FromArgb(42,114,129),Color.FromArgb(16,56,89),314,139,385,132,415,86,467,86,502,86,511,61,535,56);
                Hill(g,Color.FromArgb(19,65,82),Color.FromArgb(10,31,51),389,139,438,110,477,133,535,82);
                // Mask the outside once after painting the landscape. A GDI clip would
                // leave a jagged edge or a thin line of sky around the dark hills.
                using(var outer=new GraphicsPath(FillMode.Alternate))
                using(var bg=new SolidBrush(Ui.Background)){
                    outer.AddRectangle(new RectangleF(-2,-2,532,142));
                    outer.AddPath(card,false);g.FillPath(bg,outer);
                }
            }
            using(Pen p=new Pen(Color.FromArgb(242,Color.White),2)){
                p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
                for(int i=0;i<4;i++){
                    var corner=g.Save();g.TranslateTransform(i%2==0?359:480,i<2?24:110);g.ScaleTransform(i%2==0?1:-1,i<2?1:-1);
                    g.DrawLine(p,0,11,0,4);g.DrawArc(p,0,0,8,8,180,90);g.DrawLine(p,4,0,11,0);g.Restore(corner);
                }
            }
            using(Brush star=new SolidBrush(Color.FromArgb(240,255,255,230))){
                foreach(PointF point in new[]{new PointF(323,52),new PointF(343,37),new PointF(502,33)}){
                    float r=point.X==323?6:3,x=point.X,y=point.Y;
                    g.FillPolygon(star,new[]{new PointF(x,y-r),new PointF(x+1,y-1),new PointF(x+r,y),new PointF(x+1,y+1),new PointF(x,y+r),new PointF(x-1,y+1),new PointF(x-r,y),new PointF(x-1,y-1)});
                }
            }
            var arrow=new[]{new PointF(468,95),new PointF(494,106),new PointF(484,110),new PointF(491,120),new PointF(486,124),new PointF(478,114),new PointF(474,123)};
            using(Pen p=new Pen(Ui.Background,2.7f)){p.LineJoin=LineJoin.Round;g.DrawPolygon(p,arrow);}g.FillPolygon(Brushes.White,arrow);
            Glyph.Draw(g,"capture",new RectangleF(25,36,28,28),Ui.AccentForeground,2.1f);
            if(Focused&&ShowFocusCues)using(Pen focus=new Pen(Ui.AccentForeground,2))using(var path=Ui.RoundPath(new Rectangle(4,4,520,130),13))g.DrawPath(focus,path);
            g.Restore(state);
            using(Font title=Ui.Pixels(Ui.Title*sx,true))
            using(Font key=Ui.Pixels(Ui.Body*sx,true)){
                TextRenderer.DrawText(g,Text,title,Rectangle.Round(new RectangleF(64*sx,30*sy,273*sx,38*sy)),Ui.AccentForeground,TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                int w=TextRenderer.MeasureText(Badge,key).Width+(int)(15*sx);
                Rectangle badge=Rectangle.Round(new RectangleF(27*sx,78*sy,w,28*sy));
                using(Brush b=new SolidBrush(Color.FromArgb(32,Ui.AccentForeground)))Ui.Round(g,b,badge,7*sx);
                TextRenderer.DrawText(g,Badge,key,badge,Ui.AccentForeground,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
            }
        }
    }
}

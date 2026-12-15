using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LocalShot {
    public static class Brand {
        // Read the native icon group from the actual application, including when a test host loads it.
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern uint PrivateExtractIcons(string file,int index,int cx,int cy,out IntPtr icon,out uint id,uint count,uint flags);
        private static Icon Load(int size){
            string file=typeof(Brand).Assembly.Location;
            IntPtr handle;uint id;
            if(PrivateExtractIcons(file,0,size,size,out handle,out id,1,0)==1&&handle!=IntPtr.Zero){
                try{return (Icon)Icon.FromHandle(handle).Clone();}finally{Native.DestroyIcon(handle);}
            }
            return Icon.ExtractAssociatedIcon(file);
        }
        static readonly Lazy<Icon> large=new Lazy<Icon>(()=>Load(48));
        static readonly Lazy<Icon> small=new Lazy<Icon>(()=>Load(SystemInformation.SmallIconSize.Width));
        public static Icon Icon {get{return large.Value;}}
        public static Icon TrayIcon {get{return small.Value;}}
        public static void MenuIcons(ContextMenuStrip menu,params string[] kinds){
            for(int i=0;i<kinds.Length;i++)if(kinds[i]!=null)menu.Items[i].Tag=new MenuVisual{Icon=kinds[i]};
        }
    }

    // One 24-unit grid for commands in the toolbar, tray, fields and popups.
    public static class Glyph {
        static void Line(Graphics g,Pen p,params float[] xy){
            PointF[] points=new PointF[xy.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new PointF(xy[2*i],xy[2*i+1]);
            g.DrawLines(p,points);
        }
        static void Box(Graphics g,Pen p,float x,float y,float w,float h,float radius){
            using(GraphicsPath path=Ui.RoundPath(new RectangleF(x,y,w,h),radius))g.DrawPath(p,path);
        }
        public static void Draw(Graphics g,string kind,RectangleF bounds,Color color,float stroke){
            GraphicsState state=g.Save();
            g.TranslateTransform(bounds.X,bounds.Y);g.ScaleTransform(bounds.Width/24,bounds.Height/24);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
            using(Pen p=new Pen(color,stroke))using(Brush b=new SolidBrush(color)){
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(kind){
                    case "capture":case "camera":
                        for(int i=0;i<4;i++){
                            g.DrawLine(p,3,9,3,6);g.DrawArc(p,3,3,6,6,180,90);g.DrawLine(p,6,3,9,3);
                            g.TranslateTransform(12,12);g.RotateTransform(90);g.TranslateTransform(-12,-12);
                        }break;
                    case "select":Line(g,p,4,3,20,10,13,12,18,19,15,21,10,14,6,20,4,3);break;
                    case "pen":
                        Line(g,p,15,5,4,16,3,21,8,20,19,9);g.DrawBezier(p,15,5,19,0,24,5,19,9);g.DrawLine(p,14,6,18,10);g.DrawLine(p,13,21,21,21);break;
                    case "line":g.DrawLine(p,5,19,19,5);g.FillEllipse(b,2,17,5,5);g.FillEllipse(b,17,2,5,5);break;
                    case "arrow":g.DrawLine(p,4,20,20,4);Line(g,p,8,4,20,4,20,16);break;
                    case "rectangle":Box(g,p,3,4,18,16,2);break;
                    case "redact":
                        Line(g,p,3.5f,6,12,2.5f,20.5f,6);
                        g.DrawBezier(p,3.5f,6,3.5f,15,5,18,12,22);g.DrawBezier(p,20.5f,6,20.5f,15,19,18,12,22);
                        Ui.Round(g,b,new RectangleF(7,10,10,4),1);break;
                    case "ellipse":g.DrawEllipse(p,2.5f,4,19,16);break;
                    case "marker":Line(g,p,14,3,6,11,6,14,4,16,8,20,10,18,13,18,21,10,14,3);g.DrawLine(p,6,11,13,18);g.DrawLine(p,2,21,12,21);break;
                    case "text":Line(g,p,4,8,4,4,20,4,20,8);g.DrawLine(p,12,4,12,20);g.DrawLine(p,8,20,16,20);break;
                    case "width":p.Width=1.5f;g.DrawLine(p,3,5,21,5);p.Width=3;g.DrawLine(p,3.75f,11.5f,20.25f,11.5f);p.Width=5;g.DrawLine(p,4.75f,19,19.25f,19);break;
                    case "undo":case "redo":
                        if(kind=="redo"){g.TranslateTransform(24,0);g.ScaleTransform(-1,1);}
                        Line(g,p,9,3,3,9,9,15);g.DrawLine(p,3,9,15,9);g.DrawArc(p,10,9,11,11,270,180);g.DrawLine(p,15,20,10,20);break;
                    case "copy":
                        Box(g,p,8,8,13,13,3);g.DrawArc(p,3,11,5,5,90,90);g.DrawLine(p,3,14,3,6);g.DrawArc(p,3,3,6,6,180,90);g.DrawLine(p,6,3,14,3);g.DrawArc(p,11,3,5,5,270,90);break;
                    case "save":Line(g,p,3,5,5,3,16,3,21,8,21,19,19,21,5,21,3,19,3,5);Line(g,p,8,3,8,9,15,9,15,3);Line(g,p,7,21,7,14,17,14,17,21);break;
                    case "pin":Line(g,p,13,2,22,11,19,11,15,15,14,20,4,10,9,9,13,5,13,2);g.DrawLine(p,9,15,3,21);break;
                    case "print":Line(g,p,6,8,6,3,18,3,18,8);Line(g,p,6,17,3,17,3,8,21,8,21,17,18,17);Box(g,p,6,14,12,7,1);g.FillEllipse(b,16,10,2,2);break;
                    case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,5,19,19,5);break;
                    case "min":g.DrawLine(p,4,12,20,12);break;
                    case "next":Line(g,p,9,6,15,12,9,18);break;
                    case "help":g.DrawEllipse(p,2,2,20,20);g.DrawBezier(p,9,9,9,4,19,6,14,11);g.DrawBezier(p,14,11,12,12,12,12,12,13.5f);g.FillEllipse(b,10.8f,16,2.4f,2.4f);break;
                    case "folder":Line(g,p,2,10,2,6,4,4,9,4,12,7,20,7,22,9,22,18,20,20,4,20,2,18,2,10,21,10);break;
                    case "image":Box(g,p,3,3,18,18,3);g.DrawEllipse(p,7,7,3,3);Line(g,p,4,18,9,13,12,16,17,11,21,15);break;
                    case "settings":
                        for(int i=0;i<3;i++){float y=5+7*i,x=i==1?15:9;g.DrawLine(p,3,y,x-3,y);g.DrawLine(p,x+3,y,21,y);g.DrawEllipse(p,x-2.5f,y-2.5f,5,5);}break;
                    case "keyboard":
                        Box(g,p,1.5f,5,21,14,2);for(int y=8;y<=11;y+=3)for(int x=5;x<=18;x+=4)g.FillRectangle(b,x,y,1.8f,1.8f);
                        g.DrawLine(p,8,15.5f,16,15.5f);break;
                    case "tray":case "quick":
                        g.DrawLine(p,12,3,12,15);Line(g,p,7,10,12,15,17,10);Line(g,p,3,16,3,20,21,20,21,16);break;
                    case "exit":Line(g,p,11,3,4,3,4,21,11,21);Line(g,p,16,7,21,12,16,17);g.DrawLine(p,10,12,21,12);break;
                    case "home":Line(g,p,2,11,12,3,22,11);Line(g,p,5,9,5,21,10,21,10,15,14,15,14,21,19,21,19,9);break;
                    case "repeat":g.DrawArc(p,4,4,16,16,210,302);Line(g,p,4,3,4,9,10,9);break;
                    case "lock":Box(g,p,5,10,14,11,2);g.DrawArc(p,8,3,8,8,180,180);g.DrawLine(p,8,7,8,10);g.DrawLine(p,16,7,16,10);g.DrawLine(p,12,14,12,17);break;
                    case "zoomIn":case "zoomOut":g.DrawEllipse(p,3,3,14,14);g.DrawLine(p,15,15,21,21);g.DrawLine(p,7,10,13,10);if(kind=="zoomIn")g.DrawLine(p,10,7,10,13);break;
                    case "opacity":case "solid":g.DrawEllipse(p,3,3,18,18);g.FillPie(b,3,3,18,18,90,kind=="opacity"?180:360);break;
                    case "cover":Ui.Round(g,b,new RectangleF(2,6,20,12),2);break;
                    case "blur":for(int i=0;i<3;i++)using(Pen ring=new Pen(Color.FromArgb(240-i*70,color),2))g.DrawEllipse(ring,9-i*3,9-i*3,6+i*6,6+i*6);break;
                    case "pixels":for(int i=0;i<9;i++)if(i!=2&&i!=4&&i!=8)g.FillRectangle(b,2+i%3*7,2+i/3*7,5,5);break;
                }
            }
            g.Restore(state);
        }
    }
}

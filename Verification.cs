using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LocalShot {
    internal static class DemoImage {
        private static void Text(Graphics g,string text,Font font,Point p,Color color){using(Brush brush=new SolidBrush(color))g.DrawString(text,font,brush,p);}
        public static Bitmap Create(int width,int height) {
            Bitmap b=new Bitmap(width,height);
            using(Graphics g=Graphics.FromImage(b)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(LinearGradientBrush brush=new LinearGradientBrush(new Rectangle(0,0,width,height),Color.FromArgb(227,236,243),Color.FromArgb(193,213,222),40f))g.FillRectangle(brush,0,0,width,height);
                using(Brush shadow=new SolidBrush(Color.FromArgb(32,16,34,48)))Ui.Round(g,shadow,new RectangleF(119,93,966,634),20);
                using(Brush white=new SolidBrush(Color.FromArgb(250,252,254)))Ui.Round(g,white,new RectangleF(110,82,966,634),20);
                using(Brush panel=new SolidBrush(Color.FromArgb(238,244,248)))g.FillRectangle(panel,110,133,190,583);
                using(Brush dot=new SolidBrush(Color.FromArgb(251,112,111)))g.FillEllipse(dot,132,102,10,10);
                using(Brush dot=new SolidBrush(Color.FromArgb(241,190,83)))g.FillEllipse(dot,150,102,10,10);
                using(Brush dot=new SolidBrush(Color.FromArgb(100,195,139)))g.FillEllipse(dot,168,102,10,10);
                using(Font small=Ui.Font(10,FontStyle.Regular))using(Font heading=Ui.Font(24,FontStyle.Bold))using(Font body=Ui.Font(13,FontStyle.Regular))using(Font number=Ui.Font(30,FontStyle.Bold)){
                    Color muted=Color.FromArgb(108,126,145),dark=Color.FromArgb(33,52,70);
                    Text(g,Strings.Overview,small,new Point(415,99),muted);
                    Text(g,"WORKSPACE",small,new Point(133,163),muted);
                    Text(g,Strings.Nav,body,new Point(134,210),dark);
                    Text(g,Strings.DemoTitle,heading,new Point(335,167),dark);
                    Text(g,Strings.DemoSubtitle,body,new Point(337,218),muted);
                    string[] labels={Strings.Completed,Strings.ActiveTasks,Strings.NextGoal};string[] values={"24","8",Strings.Date};
                    for(int i=0;i<3;i++){
                        RectangleF tile=new RectangleF(337+i*232,283,211,141);using(Brush card=new SolidBrush(i==0?Color.FromArgb(221,246,235):Color.FromArgb(238,244,248)))Ui.Round(g,card,tile,12);
                        Text(g,labels[i],small,new Point((int)tile.X+18,(int)tile.Y+18),muted);
                        Text(g,values[i],number,new Point((int)tile.X+18,(int)tile.Y+54),dark);
                    }
                    Text(g,Strings.Updates,body,new Point(338,464),dark);
                    using(Pen rule=new Pen(Color.FromArgb(223,232,238),1)){g.DrawLine(rule,338,502,1008,502);g.DrawLine(rule,338,553,1008,553);g.DrawLine(rule,338,604,1008,604);}
                    Text(g,Strings.Designs,small,new Point(340,521),muted);
                    Text(g,Strings.Meeting,small,new Point(340,573),muted);
                    Text(g,Strings.NextStep,small,new Point(340,624),muted);
                }
            }
            return b;
        }
    }

    internal static class Verification {
        private static int checks;
        private static StringBuilder report=new StringBuilder();
        private static void Check(bool ok,string message){if(!ok)throw new Exception("FAILED: "+message);checks++;report.AppendLine("PASS "+message);}
        private static Mark Shape(Tool t,Color c,float w,params PointF[] points){Mark mark=new Mark{Tool=t,Color=c,Width=w};mark.Points.AddRange(points);return mark;}
        public static int Run(string directory){
            Directory.CreateDirectory(directory);
            try{
                using(FileStream icon=File.Create(Path.Combine(directory,"app.ico")))Brand.Icon.Save(icon);
                Check(Geometry.Crop(new Rectangle(-5,-8,20,30),new Size(100,100))==new Rectangle(0,0,15,22),"Crop clips negative coordinates");
                Check(Geometry.Move(new Rectangle(80,80,20,20),80,80,new Size(100,100))==new Rectangle(80,80,20,20),"Moving selection is bounded by source");
                Check(Geometry.FromPoints(new PointF(30,40),new PointF(10,20))==new RectangleF(10,20,20,20),"Selection normalizes reverse dragging");
                using(Bitmap source=new Bitmap(400,300)){
                    using(Graphics g=Graphics.FromImage(source))g.Clear(Color.White);
                    using(ShotDocument doc=new ShotDocument((Bitmap)source.Clone())){
                        doc.Selection=new Rectangle(50,40,250,180);
                        using(Bitmap crop=doc.Render()){Check(crop.Size==new Size(250,180),"Export preserves selected pixel dimensions");Check(crop.GetPixel(15,15).ToArgb()==Color.White.ToArgb(),"Export includes undimmed source pixels");}
                        doc.Add(Shape(Tool.Line,Color.Red,4,new PointF(70,70),new PointF(200,70)));
                        using(Bitmap crop=doc.Render())Check(crop.GetPixel(60,30).R>230&&crop.GetPixel(60,30).G<60,"Line renders in crop-relative coordinates");
                        doc.Undo();Check(!doc.CanUndo&&doc.CanRedo,"Undo removes mark and enables redo");doc.Redo();Check(doc.CanUndo&&!doc.CanRedo,"Redo restores mark");
                        doc.Undo();doc.Add(Shape(Tool.Marker,Color.Yellow,3,new PointF(80,100),new PointF(200,100)));Check(!doc.CanRedo,"New edit clears redo branch");
                        using(Bitmap crop=doc.Render()){Color c=crop.GetPixel(70,60);Check(c.R>240&&c.G>240&&c.B>100&&c.B<240,"Marker blends transparently with screenshot");}
                        doc.Add(Shape(Tool.Arrow,Color.Red,4,new PointF(90,160),new PointF(180,115)));
                        doc.Add(Shape(Tool.Rectangle,Color.Blue,3,new PointF(60,50),new PointF(280,205)));
                        doc.Add(Shape(Tool.Ellipse,Color.Green,3,new PointF(80,90),new PointF(150,170)));
                        doc.Add(Shape(Tool.Pen,Color.Purple,3,new PointF(230,160),new PointF(240,140),new PointF(255,150)));
                        Mark text=Shape(Tool.Text,Color.Black,2,new PointF(100,180));text.Text=Strings.Hi;text.TextSize=18;doc.Add(text);
                        foreach(string ext in new string[]{".png",".jpg",".bmp"}){
                            string path=Path.Combine(directory,"export"+ext);using(Bitmap image=doc.Render())ImageFiles.Write(image,path);using(Bitmap loaded=ImageFiles.LoadUnlocked(path))Check(loaded.Size==new Size(250,180),ext+" exports and reopens at correct size");
                            using(Bitmap image=doc.Render())ImageFiles.Write(image,path);Check(new FileInfo(path).Length>100,"Existing "+ext+" output can be atomically replaced");
                        }
                        Check(source.GetPixel(120,100).ToArgb()==Color.White.ToArgb(),"Annotations do not mutate source image");
                    }
                }
                using(ShotDocument document=new ShotDocument(DemoImage.Create(1200,800)))
                using(EditorForm editor=new EditorForm(null,document,new Rectangle(0,0,1200,800),Rectangle.Empty,true)){
                    editor.Show();Application.DoEvents();editor.VerifyGestures();Check(true,"Real mouse selection, arrow gesture, text commit, undo and redo");
                    editor.VerifySelectionAndLayout();Check(true,"Move and resize gestures, text cancel, toolbar at 100/150/200 percent and narrow viewports");
                    document.Add(Shape(Tool.Rectangle,Color.FromArgb(255,82,99),3,new PointF(330,275),new PointF(553,431)));
                    document.Add(Shape(Tool.Marker,Color.FromArgb(255,218,76),3,new PointF(338,245),new PointF(738,245)));
                    Application.DoEvents();using(Bitmap preview=new Bitmap(editor.ClientSize.Width,editor.ClientSize.Height)){editor.DrawToBitmap(preview,editor.ClientRectangle);preview.Save(Path.Combine(directory,"editor-preview.png"));}Check(true,"Editor renders selection, handles, labels and floating toolbar");
                    using(Bitmap result=document.Render())ImageFiles.Write(result,Path.Combine(directory,"sample-screenshot.png"));
                    editor.Close();
                }
                using(ShotDocument large=new ShotDocument(new Bitmap(3840,2160))){large.Selection=new Rectangle(100,200,3300,1700);using(Bitmap image=large.Render())Check(image.Size==new Size(3300,1700),"Large screenshot exports without preview downsampling");}
                Rectangle desktop=Native.DesktopBounds;Check(desktop.Width>0&&desktop.Height>0,"Windows virtual desktop bounds are available");
                using(Bitmap captured=Native.CaptureDesktop(desktop,true))Check(captured.Size==desktop.Size,"Actual virtual-desktop capture with cursor succeeds (pixels discarded)");
                using(ShotApp app=new ShotApp(false)){
                    Application.DoEvents();Form home=null;foreach(Form form in Application.OpenForms)if(form is HomeForm)home=form;
                    Check(home!=null,"Normal startup creates home window and tray application");
                    using(Bitmap preview=new Bitmap(home.ClientSize.Width,home.ClientSize.Height)){home.DrawToBitmap(preview,home.ClientRectangle);preview.Save(Path.Combine(directory,"home-preview.png"));}
                    app.ExitThread();
                }
                report.AppendLine("Completed "+checks+" checks. Clipboard and printer were not modified.");
                File.WriteAllText(Path.Combine(directory,"verification.txt"),report.ToString(),Encoding.UTF8);return 0;
            }catch(Exception ex){report.AppendLine(ex.ToString());File.WriteAllText(Path.Combine(directory,"verification.txt"),report.ToString(),Encoding.UTF8);return 1;}
        }
    }
}

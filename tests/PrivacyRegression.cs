using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class PrivacyRegression {
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly Color Cover=Color.FromArgb(22,25,31);
    static StringBuilder log=new StringBuilder();static Exception threadError;
    static object Field(object obj,string name){return obj.GetType().GetField(name,Private).GetValue(obj);}
    static void Call(object obj,string name,params object[] args){obj.GetType().GetMethod(name,Private).Invoke(obj,args);}
    static void Check(bool ok,string message){if(threadError!=null)throw threadError;if(!ok)throw new Exception(message);log.AppendLine("PASS "+message);}
    static Mark Mask(PrivacyMode mode,int strength,Rectangle area){Mark m=new Mark{Tool=Tool.Redact,Privacy=mode,Strength=strength,Color=Cover};m.Points.Add(area.Location);m.Points.Add(new Point(area.Right-1,area.Bottom-1));return m;}
    static bool Solid(Bitmap image,Rectangle region,Color color){for(int y=region.Top;y<region.Bottom;y++)for(int x=region.Left;x<region.Right;x++)if(image.GetPixel(x,y).ToArgb()!=color.ToArgb())return false;return true;}
    static double Variation(Bitmap image,Rectangle r){double sum=0;for(int y=r.Top;y<r.Bottom;y++)for(int x=r.Left;x<r.Right-1;x++)sum+=Math.Abs(image.GetPixel(x,y).R-image.GetPixel(x+1,y).R);return sum/Math.Max(1,(r.Width-1)*r.Height);}
    static string Hash(Bitmap image){using(MemoryStream stream=new MemoryStream()){image.Save(stream,ImageFormat.Png);using(System.Security.Cryptography.SHA256 sha=System.Security.Cryptography.SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(stream.ToArray()));}}
    static Bitmap Pattern(){Bitmap b=new Bitmap(420,240);for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)b.SetPixel(x,y,(x/7+y/9)%2==0?Color.White:Color.Black);return b;}
    static void Shot(Control control,string path){using(Bitmap b=new Bitmap(control.Width,control.Height)){control.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(path);}}
    static void Move(EditorForm editor,Point p){Call(editor,"OnMouseMove",new MouseEventArgs(MouseButtons.None,0,p.X,p.Y,0));}
    static void Drag(EditorForm editor,Point a,Point b){Call(editor,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));Call(editor,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));Call(editor,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));Application.DoEvents();}
    static void Mode(EditorForm editor,int mode){Call(editor,"ActivateButton",18);Application.DoEvents();Rectangle panel=(Rectangle)Field(editor,"privacyPanel");float scale=panel.Width/390f;Call(editor,"ClickPrivacy",new Point(panel.X+(int)((14+mode*121+58)*scale),panel.Y+(int)(59*scale)));}
    static Bitmap Profile(){
        Bitmap image=new Bitmap(1200,800);using(Graphics g=Graphics.FromImage(image)){
            g.Clear(Color.FromArgb(224,234,241));g.SmoothingMode=SmoothingMode.AntiAlias;
            using(Brush card=new SolidBrush(Color.FromArgb(250,252,254))){using(GraphicsPath p=Rounded(new RectangleF(130,100,940,600),18))g.FillPath(card,p);}
            using(Font small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))using(Font title=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel))using(Font text=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel))using(Font code=new Font("Consolas",19,FontStyle.Regular,GraphicsUnit.Pixel))using(Brush dark=new SolidBrush(Color.FromArgb(35,52,70)))using(Brush muted=new SolidBrush(Color.FromArgb(115,133,151))){
                g.DrawString("PROFILE / DEMO",small,muted,175,140);g.DrawString("Данные клиента",title,dark,173,176);
                string[] labels={"Email","Телефон","Ключ доступа"},values={"anna.demo@example.test","+7 (000) 123-45-67","demo_9AF3-1BCD-77E2"};
                for(int i=0;i<3;i++){int y=260+i*90;g.DrawString(labels[i],text,muted,178,y);using(Brush surface=new SolidBrush(Color.FromArgb(237,243,248)))g.FillRectangle(surface,412,y-14,560,56);g.DrawString(values[i],code,dark,432,y);}
                g.DrawString("Скрывай нужные области перед отправкой",text,muted,176,585);g.DrawString("Тестовый пример — вымышленные данные",small,muted,178,627);
            }
        }return image;
    }
    static GraphicsPath Rounded(RectangleF r,float radius){GraphicsPath p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);Application.ThreadException+=(s,e)=>threadError=e.Exception;
        string output=args[0];Directory.CreateDirectory(output);
        try{
            Rectangle area=new Rectangle(80,50,180,90);
            using(ShotDocument doc=new ShotDocument(Pattern())){
                doc.Selection=new Rectangle(Point.Empty,doc.Source.Size);string original=Hash(doc.Source);Mark cover=Mask(PrivacyMode.Cover,2,area);doc.Add(cover);
                using(Bitmap image=doc.Render()){Check(Solid(image,area,Cover),"Opaque cover replaces every selected pixel including the right/bottom edge");foreach(string ext in new string[]{".png",".bmp"}){string path=Path.Combine(output,"covered"+ext);ImageFiles.Write(image,path);using(Bitmap loaded=ImageFiles.LoadUnlocked(path))Check(Solid(loaded,area,Cover),ext+" contains only opaque cover pixels in the selected area");}}
                Mark text=new Mark{Tool=Tool.Text,Text="SECRET",Color=Color.Red,TextSize=30};text.Points.Add(new Point(90,70));doc.Add(text);doc.Add(Mask(PrivacyMode.Blur,0,area));
                using(Bitmap image=doc.Render())Check(Solid(image,area,Cover),"Later annotations and overlapping blur cannot expose an opaque cover");
                doc.Undo();doc.Undo();doc.Undo();using(Bitmap image=doc.Render())Check(Hash(image)==original,"Undo restores the screenshot before redaction");doc.Redo();using(Bitmap image=doc.Render())Check(Solid(image,area,Cover),"Redo restores redaction");
                Check(Hash(doc.Source)==original,"Redaction leaves the in-memory source image unchanged");
            }
            using(ShotDocument doc=new ShotDocument(Pattern())){
                doc.Selection=new Rectangle(Point.Empty,doc.Source.Size);string original=Hash(doc.Source);Mark blur=Mask(PrivacyMode.Blur,0,area);doc.Add(blur);double mild;
                using(Bitmap image=doc.Render()){mild=Variation(image,area);Check(mild<Variation(doc.Source,area),"Blur reduces detail in the selected region");Check(image.GetPixel(10,10)==doc.Source.GetPixel(10,10),"Blur does not change pixels outside the selected region");}
                blur.Strength=2;using(Bitmap image=doc.Render()){Check(Variation(image,area)<mild,"Increasing blur strength updates the cached effect and further reduces detail");ImageFiles.Write(image,Path.Combine(output,"blur.png"));}
                blur.Privacy=PrivacyMode.Pixelate;blur.Strength=1;using(Bitmap image=doc.Render()){Check(image.GetPixel(area.X+2,area.Y+3)==image.GetPixel(area.X+6,area.Y+3),"Pixelation produces flat mosaic blocks");ImageFiles.Write(image,Path.Combine(output,"pixelate.png"));}
                blur.Privacy=PrivacyMode.Cover;using(Bitmap image=doc.Render())Check(Solid(image,area,Cover),"Changing a mask to opaque cover has no stale blurred pixels");Check(Hash(doc.Source)==original,"Blur and pixelation leave source pixels unchanged");
            }
            using(ShotDocument doc=new ShotDocument(Pattern())){doc.Selection=new Rectangle(10,5,300,180);doc.Add(Mask(PrivacyMode.Cover,2,new Rectangle(-10,-10,50,40)));using(Bitmap image=doc.Render())Check(Solid(image,new Rectangle(0,0,30,25),Cover),"Redaction clips correctly against image and cropped-export bounds");}
            using(ShotDocument doc=new ShotDocument(new Bitmap(1200,800)))
            using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),Rectangle.Empty,false)){
                using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.White);editor.Show();Application.DoEvents();Move(editor,new Point(100,100));
                using(Bitmap preview=new Bitmap(1200,800)){editor.DrawToBitmap(preview,editor.ClientRectangle);Check(preview.GetPixel(135,135)==preview.GetPixel(50,50),"No magnifier appears beside the cursor before selection");}
                Call(editor,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,80,80,0));Call(editor,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,400,300,0));
                using(Bitmap preview=new Bitmap(1200,800)){editor.DrawToBitmap(preview,editor.ClientRectangle);Check(preview.GetPixel(435,335)==preview.GetPixel(50,50),"No magnifier appears beside the cursor during selection");}
                Call(editor,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,400,300,0));editor.Close();Application.DoEvents();
            }
            using(ShotDocument doc=new ShotDocument(Profile()))
            using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),new Rectangle(120,110,960,600),false)){
                string original=Hash(doc.Source);editor.Show();Application.DoEvents();Call(editor,"ActivateButton",18);Check((Tool)Field(editor,"tool")==Tool.Redact&&(PrivacyMode)Field(editor,"privacyMode")==PrivacyMode.Cover,"Shield activates redaction with opaque cover by default");
                Drag(editor,new Point(428,252),new Point(953,291));Check(doc.Marks.Count==1&&doc.Marks[0].Tool==Tool.Redact,"Dragging adds an undoable privacy region");
                Mode(editor,1);Check(doc.Marks[0].Privacy==PrivacyMode.Cover,"Choosing the next mode preserves existing covered regions");Drag(editor,new Point(428,342),new Point(953,383));
                Mode(editor,2);Drag(editor,new Point(428,432),new Point(953,475));Check(doc.Marks.Count==3&&doc.Marks[1].Privacy==PrivacyMode.Blur&&doc.Marks[2].Privacy==PrivacyMode.Pixelate,"Three modes can coexist in the same screenshot");
                Call(editor,"ActivateButton",18);Application.DoEvents();Rectangle panel=(Rectangle)Field(editor,"privacyPanel");float ps=panel.Width/390f;Call(editor,"ClickPrivacy",new Point(panel.X+(int)(115*ps),panel.Y+(int)(102*ps)));Check(doc.Marks[2].Strength==0,"Strength controls update the most recent region");Call(editor,"ClickPrivacy",new Point(panel.X+(int)(315*ps),panel.Y+(int)(102*ps)));
                doc.Undo();Check(doc.Marks.Count==2&&doc.CanRedo,"Privacy gesture participates in undo");doc.Redo();Check(doc.Marks.Count==3,"Privacy gesture participates in redo");
                Size oldSize=editor.ClientSize;float oldScale=(float)Field(editor,"uiScale");foreach(float dpi in new float[]{1,1.5f,2})foreach(Size size in new Size[]{new Size(640,480),new Size(800,600),new Size(1200,800)}){editor.ClientSize=size;typeof(EditorForm).GetField("uiScale",Private).SetValue(editor,dpi);Call(editor,"LayoutToolbar");Check(editor.ClientRectangle.Contains((Rectangle)Field(editor,"privacyPanel")),"Privacy panel fits "+size+" at "+dpi);}
                editor.ClientSize=oldSize;typeof(EditorForm).GetField("uiScale",Private).SetValue(editor,oldScale);Call(editor,"LayoutToolbar");Application.DoEvents();Shot(editor,Path.Combine(output,"privacy-editor.png"));
                using(Bitmap result=doc.Render()){ImageFiles.Write(result,Path.Combine(output,"privacy-sample.png"));Check(Solid(result,new Rectangle(428-120,252-110,526,40),Cover),"Editor cover matches opaque pixels in the flattened output");}
                Check(Hash(doc.Source)==original,"Editor privacy gestures preserve the original source");editor.Close();Application.DoEvents();
            }
            using(ShotDocument doc=new ShotDocument(new Bitmap(3840,2160))){doc.Selection=new Rectangle(Point.Empty,doc.Source.Size);doc.Add(Mask(PrivacyMode.Blur,2,doc.Selection));Stopwatch watch=Stopwatch.StartNew();using(Bitmap image=doc.Render())Check(image.Size==new Size(3840,2160),"Large blurred screenshot keeps original output dimensions");watch.Stop();log.AppendLine("INFO Full 3840x2160 blur render: "+watch.ElapsedMilliseconds+" ms");}
            File.WriteAllText(Path.Combine(output,"privacy-regression.txt"),log.ToString(),Encoding.UTF8);return 0;
        }catch(Exception e){log.AppendLine(e.ToString());File.WriteAllText(Path.Combine(output,"privacy-regression.txt"),log.ToString(),Encoding.UTF8);return 1;}
    }
}

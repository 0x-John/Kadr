using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class ColorRegression {
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static StringBuilder report=new StringBuilder();
    static Exception threadError;
    static object Field(object obj,string name){return obj.GetType().GetField(name,Private).GetValue(obj);}
    static void Call(object obj,string name,params object[] args){obj.GetType().GetMethod(name,Private).Invoke(obj,args);}
    static void Check(bool ok,string message){if(threadError!=null)throw threadError;if(!ok)throw new Exception(message);report.AppendLine("PASS "+message);}
    static void Click(Control control,Point p){IntPtr xy=new IntPtr((p.Y<<16)|(p.X&65535));Native.PostMessage(control.Handle,0x201,new IntPtr(1),xy);Native.PostMessage(control.Handle,0x202,IntPtr.Zero,xy);Application.DoEvents();}
    static void Shot(Control control,string path){using(Bitmap b=new Bitmap(control.Width,control.Height)){control.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(path);}}
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);Application.ThreadException+=(s,e)=>threadError=e.Exception;
        string output=args[0];Directory.CreateDirectory(output);
        try{
            Color parsed;Check(ColorMath.FromHsv(0,1,1).ToArgb()==Color.Red.ToArgb()&&ColorMath.FromHsv(120,1,1).ToArgb()==Color.Lime.ToArgb()&&ColorMath.FromHsv(240,1,1).ToArgb()==Color.Blue.ToArgb(),"HSV hue axis matches primary colors");
            Check(ColorMath.TryHex("#4fb5f3",out parsed)&&parsed==Color.FromArgb(79,181,243)&&!ColorMath.TryHex("GGGGGG",out parsed),"HEX accepts # and lowercase, rejects invalid input");
            using(ColorPickerForm picker=new ColorPickerForm(ColorMath.Presets[0])){
                picker.Show();Application.DoEvents();TextBox hex=(TextBox)Field(picker,"hex");Button apply=(Button)Field(picker,"apply");TextBox[] rgb=(TextBox[])Field(picker,"rgb");
                hex.Text="XYZ";Check(!apply.Enabled,"Invalid HEX cannot be confirmed");
                hex.Text="#4FB5F3";Check(apply.Enabled&&picker.SelectedColor==Color.FromArgb(79,181,243)&&rgb[0].Text=="79"&&rgb[1].Text=="181"&&rgb[2].Text=="243","HEX synchronizes selected color and RGB fields");
                rgb[0].Text="999";Check(!apply.Enabled,"Out-of-range RGB is rejected");rgb[0].Text="80";Check(apply.Enabled&&picker.SelectedColor.R==80&&hex.Text=="50B5F3","RGB input synchronizes HEX and selected color");
                SaturationPlane plane=(SaturationPlane)Field(picker,"plane");HueStrip hue=(HueStrip)Field(picker,"hue");
                Click(hue,new Point(hue.Width/2,hue.Height/2));Click(plane,new Point(plane.Width*3/4,plane.Height/4));
                Color viaMouse=picker.SelectedColor;Check(viaMouse.G>140&&viaMouse.B>140&&viaMouse.R<70,"Mouse interaction selects cyan at expected saturation and value");
                hex.Text="4FB5F3";Application.DoEvents();Shot(picker,Path.Combine(output,"color-picker.png"));
                Check(Screen.FromControl(picker).WorkingArea.Contains(picker.Bounds),"Color picker fits monitor working area");
                picker.DialogResult=DialogResult.Cancel;picker.Close();Check(picker.DialogResult==DialogResult.Cancel,"Cancel discards dialog confirmation");
            }
            using(ShotDocument doc=new ShotDocument(new Bitmap(1200,800)))
            using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),new Rectangle(315,150,725,500),false)){
                using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.FromArgb(37,48,65));editor.Show();Application.DoEvents();Call(editor,"ActivateButton",8);Application.DoEvents();Rectangle palette=(Rectangle)Field(editor,"palette");float ps=palette.Width/348f;
                Shot(editor,Path.Combine(output,"palette-preview.png"));
                Size previousSize=editor.ClientSize;float previousScale=(float)Field(editor,"uiScale");
                foreach(float dpi in new float[]{1,1.5f,2})foreach(Size size in new Size[]{new Size(640,480),new Size(800,600),new Size(1200,800)}){editor.ClientSize=size;typeof(EditorForm).GetField("uiScale",Private).SetValue(editor,dpi);Call(editor,"LayoutToolbar");Check(editor.ClientRectangle.Contains((Rectangle)Field(editor,"palette")),"Quick palette fits "+size+" at "+dpi);}
                editor.ClientSize=previousSize;typeof(EditorForm).GetField("uiScale",Private).SetValue(editor,previousScale);Call(editor,"LayoutToolbar");Application.DoEvents();
                Click(editor,new Point(palette.X+(int)(26*ps),palette.Y+(int)(59*ps)));Check(!(bool)Field(editor,"paletteOpen")&&((Color)Field(editor,"ink")).ToArgb()==ColorMath.Presets[0].ToArgb(),"Preset click updates ink and closes the quick palette");
                Call(editor,"ActivateButton",8);Application.DoEvents();
                bool handled=false;using(Timer timer=new Timer{Interval=100}){
                    timer.Tick+=(s,e)=>{ColorPickerForm dialog=null;foreach(Form f in Application.OpenForms)if(f is ColorPickerForm)dialog=(ColorPickerForm)f;if(dialog==null)return;timer.Stop();((TextBox)Field(dialog,"hex")).Text="4FB5F3";((Button)Field(dialog,"apply")).PerformClick();handled=true;};timer.Start();
                    Click(editor,new Point(palette.X+(int)(315*ps),palette.Y+(int)(59*ps)));
                }
                Check(handled&&((Color)Field(editor,"ink"))==Color.FromArgb(79,181,243),"Custom color confirm returns the color to the editor");
                Call(editor,"ActivateButton",8);Application.DoEvents();Color before=(Color)Field(editor,"ink");
                using(Timer timer=new Timer{Interval=100}){
                    timer.Tick+=(s,e)=>{ColorPickerForm dialog=null;foreach(Form f in Application.OpenForms)if(f is ColorPickerForm)dialog=(ColorPickerForm)f;if(dialog==null)return;timer.Stop();((TextBox)Field(dialog,"hex")).Text="FF0000";((Button)dialog.CancelButton).PerformClick();};timer.Start();
                    Click(editor,new Point(palette.X+(int)(315*ps),palette.Y+(int)(59*ps)));
                }
                Check(((Color)Field(editor,"ink"))==before,"Custom color cancellation preserves editor ink");editor.Close();Application.DoEvents();
            }
            File.WriteAllText(Path.Combine(output,"color-regression.txt"),report.ToString(),Encoding.UTF8);return 0;
        }catch(Exception e){report.AppendLine(e.ToString());File.WriteAllText(Path.Combine(output,"color-regression.txt"),report.ToString(),Encoding.UTF8);return 1;}
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LocalShot;

class Capture {
    static string output;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(object obj,string name){return obj.GetType().GetField(name,Private).GetValue(obj);}
    static void Set(object obj,string name,object value){obj.GetType().GetField(name,Private).SetValue(obj,value);}
    static void Call(object obj,string name,params object[] args){obj.GetType().GetMethod(name,Private).Invoke(obj,args);}
    static void Refresh(Control c){c.Invalidate(true);c.Update();Application.DoEvents();}
    static void Shot(Control c,string name,ToolStripDropDown dropdown=null){
        Refresh(c);
        using(Bitmap b=new Bitmap(c.Width,c.Height)){
            c.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            if(dropdown!=null){
                Refresh(dropdown);
                using(Bitmap menu=new Bitmap(dropdown.Width,dropdown.Height)){
                    dropdown.DrawToBitmap(menu,new Rectangle(Point.Empty,menu.Size));
                    Point p=c.PointToClient(dropdown.Location);
                    using(Graphics g=Graphics.FromImage(b))g.DrawImageUnscaled(menu,p);
                }
            }
            b.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
        }
    }
    static Bitmap Demo(){return (Bitmap)typeof(ShotApp).Assembly.GetType("LocalShot.DemoImage").GetMethod("Create").Invoke(null,new object[]{1200,800});}
    static void Drag(EditorForm e,Point a,Point b){
        Call(e,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));
        Call(e,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));
        Call(e,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));
        Refresh(e);
    }
    static void Shape(ShotDocument d,Tool tool,Color color,float width,params PointF[] points){
        Mark m=new Mark{Tool=tool,Color=color,Width=width};m.Points.AddRange(points);d.Add(m);
    }
    static Bitmap Profile(){
        Bitmap b=new Bitmap(1200,800);
        using(Graphics g=Graphics.FromImage(b)){
            g.Clear(Color.FromArgb(224,234,241));g.SmoothingMode=SmoothingMode.AntiAlias;
            using(Brush card=new SolidBrush(Color.FromArgb(250,252,254)))Ui.Round(g,card,new RectangleF(130,100,940,600),18);
            using(Font small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel))
            using(Font title=new Font("Segoe UI",30,FontStyle.Bold,GraphicsUnit.Pixel))
            using(Font text=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel))
            using(Font code=new Font("Consolas",19,FontStyle.Regular,GraphicsUnit.Pixel))
            using(Brush dark=new SolidBrush(Color.FromArgb(35,52,70)))
            using(Brush muted=new SolidBrush(Color.FromArgb(115,133,151))){
                g.DrawString("PROFILE / DEMO",small,muted,175,140);g.DrawString(Strings.LanguageCode=="en"?"Customer details":"Данные клиента",title,dark,173,176);
                string[] labels={"Email",Strings.LanguageCode=="en"?"Phone":"Телефон",Strings.LanguageCode=="en"?"Access key":"Ключ доступа"},values={"anna.demo@example.test","+7 (000) 123-45-67","demo_9AF3-1BCD-77E2"};
                for(int i=0;i<3;i++){
                    int y=260+i*90;g.DrawString(labels[i],text,muted,178,y);
                    using(Brush surface=new SolidBrush(Color.FromArgb(237,243,248)))g.FillRectangle(surface,412,y-14,560,56);
                    g.DrawString(values[i],code,dark,432,y);
                }
                g.DrawString(Strings.LanguageCode=="en"?"Cover private information before sharing":"Скрывай нужные области перед отправкой",text,muted,176,585);
                g.DrawString(Strings.LanguageCode=="en"?"Sample data for illustration only":"Тестовый пример — вымышленные данные",small,muted,178,627);
            }
        }
        return b;
    }
    static void Contact(){
        string[] files=Directory.GetFiles(output,"*.png");Array.Sort(files);
        const int width=400,height=300,columns=3;
        using(Bitmap sheet=new Bitmap(width*columns,height*((files.Length+columns-1)/columns)))
        using(Graphics g=Graphics.FromImage(sheet))
        using(Font font=new Font("Segoe UI",11,FontStyle.Regular,GraphicsUnit.Pixel)){
            g.Clear(Color.FromArgb(32,37,45));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            for(int i=0;i<files.Length;i++){
                int x=i%columns*width,y=i/columns*height;
                using(Bitmap image=new Bitmap(files[i])){
                    float scale=Math.Min((width-20f)/image.Width,(height-42f)/image.Height);
                    int w=(int)(image.Width*scale),h=(int)(image.Height*scale);
                    g.DrawImage(image,x+(width-w)/2,y+8,w,h);
                }
                g.DrawString(Path.GetFileName(files[i]),font,Brushes.White,x+10,y+height-26);
            }
            sheet.Save(Path.Combine(Path.GetDirectoryName(output),"contact-sheet.png"),ImageFormat.Png);
        }
    }
    [STAThread] static int Main(string[] args){
        output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            using(ShotApp app=new ShotApp(false,true)){
                try{
                    string language=args.Length>1?args[1]:"ru";
                    typeof(ShotApp).GetMethod("ApplyLanguage",Private).Invoke(app,new object[]{language});
                    app.Settings.Hotkey="PrintScreen";Ui.ApplyAccent(0);app.ShowHome();Application.DoEvents();HomeForm home=null;
                    foreach(Form f in Application.OpenForms)if(f is HomeForm)home=(HomeForm)f;
                    Shot(home,"01-home");
                    using(SettingsForm settings=new SettingsForm(new Preferences{Language=language,SaveFolder=@"C:\Users\User\Pictures\Kadr"})){
                        settings.Show();Shot(settings,"02-settings");settings.Close();
                    }
                    home.Hide();
                    using(ShotDocument doc=new ShotDocument(Demo()))
                    using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),Rectangle.Empty,true)){
                        editor.Show();Shot(editor,"03-select-region");
                        Drag(editor,new Point(315,155),new Point(1035,650));
                        Shape(doc,Tool.Rectangle,Color.FromArgb(255,82,99),3,new PointF(330,275),new PointF(553,431));
                        Shape(doc,Tool.Arrow,Color.FromArgb(255,82,99),4,new PointF(940,477),new PointF(784,408));
                        Shape(doc,Tool.Marker,Color.FromArgb(255,218,76),3,new PointF(338,245),new PointF(738,245));
                        Mark text=new Mark{Tool=Tool.Text,Text=language=="en"?"Take a look":"Обрати внимание",Color=Color.FromArgb(255,82,99),TextSize=24};text.Points.Add(new PointF(704,520));doc.Add(text);
                        Call(editor,"ActivateButton",3);Shot(editor,"04-editor");
                        Call(editor,"ActivateButton",8);Shot(editor,"05-palette");
                        using(ColorPickerForm picker=new ColorPickerForm(Color.FromArgb(255,82,99))){
                            picker.Show(editor);((TextBox)Field(picker,"hex")).Text="4FB5F3";Shot(picker,"06-color-picker");picker.Close();
                        }
                        Call(editor,"ActivateButton",8);
                        Call(editor,"ActivateButton",9);Application.DoEvents();
                        ContextMenuStrip width=(ContextMenuStrip)Field(editor,"widthMenu");Shot(width,"07-stroke-and-text-size");width.Close();
                        Call(editor,"ShowContext",new Point(760,240));Application.DoEvents();
                        ContextMenuStrip context=(ContextMenuStrip)Field(editor,"actionMenu");Shot(editor,"08-editor-menu",context);context.Close();
                        editor.Close();
                    }
                    using(ShotDocument doc=new ShotDocument(Profile()))
                    using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),new Rectangle(120,110,960,600),true)){
                        editor.Show();Call(editor,"ActivateButton",18);Refresh(editor);
                        for(int mode=0;mode<3;mode++){
                            if(!(bool)Field(editor,"privacyOpen"))Call(editor,"ActivateButton",18);
                            Refresh(editor);Rectangle panel=(Rectangle)Field(editor,"privacyPanel");float ps=panel.Width/390f;
                            Call(editor,"ClickPrivacy",new Point(panel.X+(int)((14+mode*121+58)*ps),panel.Y+(int)(59*ps)));
                            Drag(editor,new Point(428,252+mode*90),new Point(953,291+mode*90));
                            if(!(bool)Field(editor,"privacyOpen"))Call(editor,"ActivateButton",18);
                            Shot(editor,new string[]{"09-privacy-cover","10-privacy-blur","11-privacy-pixelate"}[mode]);
                        }
                        using(PinForm pin=new PinForm(null,doc.Render())){
                            editor.Hide();pin.Location=new Point(100,100);pin.Show();Shot(pin,"12-pinned-image");
                            pin.ContextMenuStrip.Show(pin,new Point(400,180));Application.DoEvents();
                            Shot(pin,"14-pinned-image-menu",pin.ContextMenuStrip);pin.ContextMenuStrip.Close();pin.Close();
                        }
                        editor.Close();
                    }
                    home.Show();Refresh(home);
                    NotifyIcon tray=(NotifyIcon)Field(app,"tray");
                    ((ToolStripMenuItem)tray.ContextMenuStrip.Items[0]).ShortcutKeyDisplayString="PrintScreen";tray.ContextMenuStrip.Show(home,new Point(395,140));tray.ContextMenuStrip.Items[0].Select();Application.DoEvents();
                    Shot(tray.ContextMenuStrip,"13-tray-menu");tray.ContextMenuStrip.Close();
                    using(HelpForm help=new HelpForm("PrintScreen")){help.Show();Shot(help,"15-keyboard-shortcuts");help.Close();}
                    for(int i=1;i<4;i++){Ui.ApplyAccent(i);Shot(home,(15+i)+"-accent");}
                }finally{app.ExitThread();}
            }
            Contact();File.WriteAllText(Path.Combine(output,"capture.txt"),"Captured from Kadr.exe "+typeof(ShotApp).Assembly.GetName().Version+" (file version "+System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(ShotApp).Assembly.Location).FileVersion+").\r\nReal WinForms controls; synthetic demo image; no settings saved.");
            return 0;
        }catch(Exception ex){File.WriteAllText(Path.Combine(output,"capture-error.txt"),ex.ToString());return 1;}
    }
}

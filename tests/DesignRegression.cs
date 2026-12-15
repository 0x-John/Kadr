using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class DesignRegression {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    static string output;static int count;static StringBuilder log=new StringBuilder();
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(object o,string name){return o.GetType().GetField(name,Private).GetValue(o);}
    static void Set(object o,string name,object value){o.GetType().GetField(name,Private).SetValue(o,value);}
    static void Call(object o,string name,params object[] args){o.GetType().GetMethod(name,Private).Invoke(o,args);}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);count++;log.AppendLine("PASS "+text);}
    static void Key(EditorForm e,Keys key){Message m=Message.Create(e.Handle,0x100,(IntPtr)(int)key,IntPtr.Zero);object[] args={m,key};typeof(EditorForm).GetMethod("ProcessCmdKey",Private).Invoke(e,args);Application.DoEvents();}
    static void Shot(Control c,string name){c.Invalidate(true);c.Update();Application.DoEvents();using(Bitmap b=new Bitmap(c.Width,c.Height)){c.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(Path.Combine(output,name+".png"));}}
    static void Bounds(Control parent){
        foreach(Control c in parent.Controls){
            Check(c.Left>=0&&c.Top>=0&&c.Right<=parent.ClientSize.Width+2&&c.Bottom<=parent.ClientSize.Height+2,"Child bounds: "+parent.GetType().Name+"/"+c.GetType().Name+" "+c.Bounds+" in "+parent.ClientSize);
            if(c is FieldFrame)Bounds(c);
        }
    }
    static double Luma(Color c){double[] a={c.R/255.0,c.G/255.0,c.B/255.0};for(int i=0;i<3;i++)a[i]=a[i]<=.04045?a[i]/12.92:Math.Pow((a[i]+.055)/1.055,2.4);return a[0]*.2126+a[1]*.7152+a[2]*.0722;}
    static double Contrast(Color a,Color b){return (Math.Max(Luma(a),Luma(b))+.05)/(Math.Min(Luma(a),Luma(b))+.05);}
    [STAThread] static int Main(string[] args){
        output=args[0];Directory.CreateDirectory(output);Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Exception threadError=null;Application.ThreadException+=(s,e)=>threadError=e.Exception;
        try{
            Check(new Preferences().Hotkey=="PrintScreen","New profiles default to PrintScreen");
            Check(Contrast(Ui.Text,Ui.Panel)>=7&&Contrast(Ui.Secondary,Ui.Panel)>=4.5&&Contrast(Ui.AccentForeground,Ui.Accent)>=4.5,"Primary, secondary and accent-button text meet contrast targets");
            for(int i=0;i<Ui.Accents.Length;i++){
                Ui.ApplyAccent(i);
                Check(Contrast(Ui.AccentForeground,Ui.AccentPressed)>=4.5&&Contrast(Ui.Accent,Ui.Active)>=4.5,"Accent contrast "+i);
                Preferences input=new Preferences{AccentIndex=i};
                using(SettingsForm picker=new SettingsForm(input)){
                    Check(picker.AccentIndex==i,"Saved accent loaded "+i);
                    foreach(Control field in picker.Controls)if(field is DarkScrollPanel){
                        foreach(Control c in field.Controls[0].Controls)if(c is RadioButton&&c.Text==Ui.AccentNames[(i+1)%4])((RadioButton)c).Checked=true;
                    }
                    Check(input.AccentIndex==i&&picker.AccentIndex==(i+1)%4,"Cancel is non-destructive "+i);
                }
            }
            Ui.ApplyAccent(0);
            Preferences preferences=new Preferences{Hotkey="Ctrl+Alt+S",SaveFolder=@"C:\Pictures\Тестовая папка",CaptureCursor=true,OpenFolderAfterSave=true};
            using(SettingsForm settings=new SettingsForm(preferences)){
                settings.Show();Application.DoEvents();Bounds(settings);
                Check((string)settings.Hotkey.SelectedItem=="Ctrl+Alt+S"&&settings.Folder.Text==preferences.SaveFolder&&settings.CursorCapture.Checked&&settings.OpenFolder.Checked,"Settings retain supplied values");
                settings.Hotkey.SelectedItem="PrintScreen";settings.OpenFolder.Checked=false;
                Check(preferences.Hotkey=="Ctrl+Alt+S"&&preferences.OpenFolderAfterSave,"Editing a settings dialog does not mutate preferences before Save");
                Shot(settings,"settings");using(Bitmap b=new Bitmap(settings.Width,settings.Height)){
                    settings.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));Color top=b.GetPixel(8,80);
                    Check(top.ToArgb()==Ui.Background.ToArgb(),"Combo printing stays within its own rectangle");
                }
                settings.Close();
            }
            foreach(float factor in new float[]{1,1.25f,1.5f,2}){
                using(SettingsForm settings=new SettingsForm(preferences)){
                    settings.Scale(new SizeF(factor,factor));Bounds(settings);
                    Check(settings.Hotkey.Width>0&&settings.Hotkey.Height<=settings.Hotkey.Parent.Height,"Settings field geometry at "+factor);
                }
                using(HelpForm help=new HelpForm("Ctrl+Alt+S")){
                    help.Show();Application.DoEvents();help.Scale(new SizeF(factor,factor));Application.DoEvents();
                    DarkScrollPanel scroll=null;foreach(Control c in help.Controls)if(c is DarkScrollPanel)scroll=(DarkScrollPanel)c;
                    FlowLayoutPanel list=(FlowLayoutPanel)scroll.Controls[0];
                    Check(help.CaptureHotkey=="Ctrl+Alt+S"&&list.Width>=scroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-16,"Help uses current hotkey and fills viewport at "+factor);
                    foreach(Control row in list.Controls)Check(row.Width>200&&row.Height>0,"Help content is not collapsed at "+factor);
                    Call(scroll,"OnKeyDown",new KeyEventArgs(Keys.End));Application.DoEvents();
                    Check(scroll.AutoScrollPosition.Y<0,"Help keyboard scrolling reaches lower groups at "+factor);
                    Call(scroll,"OnKeyDown",new KeyEventArgs(Keys.Home));
                    Check((GetWindowLong(scroll.Handle,-16)&0x00200000)==0,"Help has no native vertical scrollbar at "+factor);
                    Call(scroll,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,40,40,-120));
                    Check(scroll.ScrollOffset>0,"Custom scrollbar responds to wheel at "+factor);
                    scroll.ScrollTo(0);
                    RectangleF thumb=(RectangleF)typeof(DarkScrollPanel).GetProperty("Thumb",Private).GetValue(scroll,null);
                    Point start=new Point((int)(thumb.X+thumb.Width/2),(int)(thumb.Y+thumb.Height/2));
                    Call(scroll,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,start.X,start.Y,0));
                    Call(scroll,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,start.X,scroll.ClientSize.Height-8,0));
                    Call(scroll,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,start.X,scroll.ClientSize.Height-8,0));
                    Check(scroll.ScrollOffset>scroll.MaximumOffset/2,"Custom scrollbar supports dragging at "+factor);
                    scroll.ScrollTo(0);
                    if(factor==1)Shot(help,"help");help.Close();
                }
            }
            using(ShotDocument doc=new ShotDocument(new Bitmap(2880,1200)))
            using(EditorForm editor=new EditorForm(null,doc,new Rectangle(-1280,0,2880,1200),new Rectangle(80,60,800,500),true)){
                using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.White);
                editor.Show();Application.DoEvents();
                foreach(float dpi in new float[]{1,1.25f,1.5f,2})
                foreach(Rectangle viewport in new Rectangle[]{new Rectangle(0,0,640,480),new Rectangle(0,0,1280,720),new Rectangle(1280,0,1600,900)})
                foreach(int corner in new int[]{0,1,2,3}){
                    Rectangle selection=new Rectangle(viewport.Left+(corner%2==0?8:viewport.Width-208),corner<2?8:viewport.Height-148,200,140);
                    doc.Selection=selection;Set(editor,"uiScale",dpi);
                    Call(editor,"LayoutToolbarWithin",viewport);
                    foreach(string field in new string[]{"toolbar","palette","privacyPanel"})Check(viewport.Contains((Rectangle)Field(editor,field)),field+" within monitor "+viewport+" / "+dpi+" / corner "+corner);
                    List<Rectangle> buttons=(List<Rectangle>)Field(editor,"buttons");
                    bool separate=true;for(int i=0;i<buttons.Count;i++)for(int j=i+1;j<buttons.Count;j++)separate&=!buttons[i].IntersectsWith(buttons[j]);
                    Check(separate,"Toolbar targets do not overlap");
                }
                Set(editor,"uiScale",1f);doc.Selection=new Rectangle(80,60,800,500);Call(editor,"LayoutToolbar");
                Rectangle original=doc.Selection;
                Key(editor,Keys.Tab);Check((int)Field(editor,"toolbarFocus")==0,"Tab focuses first toolbar control");
                Key(editor,Keys.Right);Key(editor,Keys.Enter);Check((Tool)Field(editor,"tool")==Tool.Pen,"Toolbar keyboard navigation activates pen");
                Key(editor,Keys.Escape);Check(!editor.IsDisposed&&doc.Selection==original,"Escape leaves toolbar focus without changing screenshot");
                Call(editor,"ActivateButton",8);Key(editor,Keys.Tab);Key(editor,Keys.Enter);
                Check(!(bool)Field(editor,"paletteOpen")&&((Color)Field(editor,"ink")).ToArgb()==ColorMath.Presets[0].ToArgb(),"Palette supports keyboard selection and dismissal");
                Call(editor,"ActivateButton",18);Key(editor,Keys.Tab);Key(editor,Keys.Right);Key(editor,Keys.Enter);
                Check((PrivacyMode)Field(editor,"privacyMode")==PrivacyMode.Blur,"Privacy modes support keyboard selection");
                Key(editor,Keys.Escape);Check(!(bool)Field(editor,"privacyOpen")&&!editor.IsDisposed,"Escape closes privacy panel without closing editor");
                Call(editor,"ShowWidthMenu");ContextMenuStrip menu=(ContextMenuStrip)Field(editor,"widthMenu");Application.DoEvents();
                Check(menu is DarkMenu&&menu.Width>=220,"Width menu is themed and wide enough for samples");
                menu.Close();
                foreach(Point p in new Point[]{new Point(0,0),new Point(1900,0),new Point(0,1050),new Point(1900,1050)}){
                    Call(editor,"ShowContext",p);menu=(ContextMenuStrip)Field(editor,"actionMenu");Application.DoEvents();
                    Check(Screen.FromRectangle(menu.Bounds).WorkingArea.Contains(menu.Bounds),"Context menu stays on screen near "+p);menu.Close();
                }
                Check(doc.Marks.Count==0&&doc.Selection==original,"UI-only actions leave source selection and annotations intact");
                editor.Close();
            }
            using(PinForm pin=new PinForm(null,new Bitmap(320,240))){
                pin.Show();Application.DoEvents();Check(pin.TopMost&&pin.ContextMenuStrip is DarkMenu,"Pinned image retains TopMost and uses themed menu");
                pin.ContextMenuStrip.Items[3].PerformClick();Check(pin.ClientSize==new Size(164,124),"Pinned image still scales to 50%");
                pin.ContextMenuStrip.Items[4].PerformClick();Check(pin.Opacity==.7,"Pinned image still supports transparency");
                pin.Close();
            }
            Check(threadError==null,"No WinForms thread errors");
            log.AppendLine("Completed "+count+" checks. DPI and extra-monitor layout scenarios are simulated; Windows display configuration was not changed.");
            File.WriteAllText(Path.Combine(output,"design-regression.txt"),log.ToString());return 0;
        }catch(Exception ex){log.AppendLine(ex.ToString());File.WriteAllText(Path.Combine(output,"design-regression.txt"),log.ToString());return 1;}
    }
}

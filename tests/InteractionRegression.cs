using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using LocalShot;

class InteractionRegression {
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static StringBuilder report=new StringBuilder();
    static string path;
    static Exception error;
    static object Field(object obj,string name){return obj.GetType().GetField(name,Private).GetValue(obj);}
    static void Check(bool ok,string message){
        if(error!=null)throw error;
        if(!ok)throw new Exception(message);
        report.AppendLine("PASS "+message);
    }
    static void Pause(int ms=40){
        var watch=System.Diagnostics.Stopwatch.StartNew();
        do{Application.DoEvents();System.Threading.Thread.Sleep(5);}while(watch.ElapsedMilliseconds<ms);
    }
    static void Shot(Control control,string name,Rectangle crop,ToolStripDropDown popup=null){
        control.Invalidate(true);control.Update();
        using(Bitmap b=new Bitmap(control.Width,control.Height)){
            control.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            if(popup!=null){
                using(Bitmap layer=new Bitmap(popup.Width,popup.Height))
                using(Graphics g=Graphics.FromImage(b)){
                    popup.DrawToBitmap(layer,new Rectangle(Point.Empty,layer.Size));
                    g.DrawImageUnscaled(layer,popup.Left-control.Left,popup.Top-control.Top);
                }
            }
            using(Bitmap result=b.Clone(crop,b.PixelFormat))result.Save(Path.Combine(path,name+".png"));
        }
    }
    static void Key(Control c,Keys key){
        Native.PostMessage(c.Handle,0x100,(IntPtr)(int)key,IntPtr.Zero);
        Native.PostMessage(c.Handle,0x101,(IntPtr)(int)key,IntPtr.Zero);Pause();
    }
    static void PostedClick(Control c,Point p){
        IntPtr xy=new IntPtr((p.Y<<16)|p.X);
        Native.PostMessage(c.Handle,0x201,new IntPtr(1),xy);Native.PostMessage(c.Handle,0x202,IntPtr.Zero,xy);Pause();
    }
    static void Move(EditorForm e,int x,int y){
        typeof(EditorForm).GetMethod("OnMouseMove",Private).Invoke(e,new object[]{new MouseEventArgs(MouseButtons.None,0,x,y,0)});
    }
    static Rectangle Rect(object o,string name){return (Rectangle)Field(o,name);}
    static void Settings(){
        using(SettingsForm f=new SettingsForm(new Preferences{SaveFolder=@"C:\Users\User\Pictures\Kadr"})){
            f.Show();f.Activate();Pause();HotkeyPicker picker=f.Hotkey;picker.Focus();
            Check(f.FormBorderStyle==FormBorderStyle.None&&f.Size==f.ClientSize,"Settings uses the Kadr header only");
            var menu=(ToolStripDropDown)Field(picker,"list");
            PostedClick(picker,new Point(3,3));
            Check(menu.Visible&&menu.Items.Count==3,"Picker opens from an edge click");
            Check(menu.Left==picker.PointToScreen(Point.Empty).X&&menu.Width==picker.Width,"List spans whole field");
            Check(menu.Top>picker.PointToScreen(new Point(0,picker.Height)).Y,"Gap between picker and list");
            Check(menu.Bottom<f.OpenFolder.PointToScreen(new Point(0,8)).Y,"List clears the first switch");
            foreach(ToolStripItem item in menu.Items){
                report.AppendLine(item.Text+" "+item.Bounds);
                Check(menu.ClientRectangle.Contains(item.Bounds)&&item.Width>picker.Width*.88,"Unclipped full row");
            }
            Check(((ToolStripMenuItem)menu.Items[0]).Checked,"Current hotkey checked");
            Key(picker,Keys.Down);
            Check(menu.Items[1].Selected&&picker.SelectedItem=="PrintScreen","Arrow previews next row without committing");
            using(Bitmap b=new Bitmap(menu.Width,menu.Height)){
                menu.DrawToBitmap(b,menu.ClientRectangle);
                int x=b.Width/2,y=menu.Items[1].Bounds.Top;
                Check(b.GetPixel(x,0).ToArgb()==Ui.Elevated.ToArgb()&&b.GetPixel(0,y).ToArgb()==Ui.Elevated.ToArgb(),"Dropdown has no frame");
                for(int offset=-2;offset<2;offset++)
                    Check(b.GetPixel(x,y+offset).ToArgb()==Ui.Elevated.ToArgb(),"Gap at hovered row "+offset);
            }
            Shot(f,"21-dropdown",new Rectangle(0,0,f.Width,f.Height),menu);
            Key(picker,Keys.Escape);
            Check(!menu.Visible&&picker.SelectedItem=="PrintScreen"&&f.Visible,"Escape cancels only the list");
            Key(picker,Keys.F4);Key(picker,Keys.Down);Key(picker,Keys.Enter);
            Check(!menu.Visible&&picker.SelectedItem=="Ctrl+Shift+S"&&f.Visible,"Enter commits selection without saving settings");
            picker.DroppedDown=true;Pause();Rectangle last=menu.Items[2].Bounds;
            PostedClick(menu,new Point(last.Right-4,last.Y+last.Height/2));
            Check(!menu.Visible&&picker.SelectedItem=="Ctrl+Alt+S","Right edge chooses hotkey");
            picker.Focus();Key(picker,Keys.Home);
            Check(picker.SelectedItem=="PrintScreen","Closed field supports Home");
            f.Folder.Focus();Pause();
            Shot(f,"22-field",new Rectangle(0,0,f.Width,f.Height));
            f.Close();Check(menu.IsDisposed,"Closing settings releases popup");
        }
        foreach(bool viaEsc in new[]{true,false}){
            using(SettingsForm f=new SettingsForm(new Preferences())){
                f.Shown+=(s,e)=>f.BeginInvoke((MethodInvoker)delegate{
                    if(viaEsc)Key(f.Hotkey,Keys.Escape);
                    else foreach(Control c in f.Controls)if(c is ActionButton&&((ActionButton)c).IconKind=="close"){
                        ((ActionButton)c).PerformClick();break;
                    }
                    if(f.DialogResult==DialogResult.None)f.DialogResult=DialogResult.Abort;
                });
                Check(f.ShowDialog()==DialogResult.Cancel,"Settings cancels without saving via "+(viaEsc?"Esc":"close button"));
            }
        }
    }
    static void DialogHints(){
        using(ShotApp app=new ShotApp(false,true)){
            try{
                app.Settings.Hotkey="PrintScreen";Ui.ApplyAccent(0);app.ShowHome();Pause();
                HomeForm home=null;foreach(Form f in Application.OpenForms)if(f is HomeForm)home=(HomeForm)f;
                Control hint=(Control)Field(home,"hints");
                foreach(Control c in new List<Control>(ControlsOf(home))){
                    ActionButton button=c as ActionButton;
                    if(button==null||button.IconKind.Length==0)continue;
                    typeof(ActionButton).GetMethod("OnMouseEnter",Private).Invoke(button,new object[]{EventArgs.Empty});
                    Pause(475);Check(hint.Visible&&home.ClientRectangle.Contains(hint.Bounds)&&!hint.Bounds.IntersectsWith(button.Bounds),"Home hint "+button.IconKind);
                    foreach(Control other in home.Controls)if(other!=hint)Check(!other.Bounds.IntersectsWith(hint.Bounds),"Hint clear of "+other.AccessibleName);
                    if(button.IconKind=="min")Shot(home,"home-min",home.ClientRectangle);
                    if(button.IconKind=="close")Shot(home,"home-hint",home.ClientRectangle);
                    typeof(ActionButton).GetMethod("OnMouseLeave",Private).Invoke(button,new object[]{EventArgs.Empty});
                    Check(!hint.Visible,"Hide on leave");
                }
            }finally{app.ExitThread();}
        }
        using(ColorPickerForm picker=new ColorPickerForm(ColorMath.Presets[0])){
            picker.Show();Pause();
            var hex=(TextBox)Field(picker,"hex");
            hex.Text="XYZ";
            Check(Field(picker,"invalidField")==hex,"Color validation marks the failing input");
            Shot(picker,"invalid-field",picker.ClientRectangle);
            hex.Text="8899FF";
            typeof(ColorPickerForm).GetMethod("OnMouseMove",Private).Invoke(picker,new object[]{new MouseEventArgs(MouseButtons.None,0,38,505,0)});
            Pause(500);
            Check((int)Field(picker,"hovered")==0&&!((Control)Field(picker,"hints")).Visible,"Swatch previews inline without an overlay");
            Shot(picker,"color-hint",picker.ClientRectangle);
            picker.Close();
        }
    }
    static IEnumerable<Control> ControlsOf(Control parent){foreach(Control c in parent.Controls)yield return c;}
    static void Hints(){
        using(ShotDocument doc=new ShotDocument(new Bitmap(1100,680)))
        using(EditorForm e=new EditorForm(null,doc,new Rectangle(0,0,1100,680),new Rectangle(100,50,900,450),true)){
            using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.White);
            e.Show();e.Activate();Pause();e.Invalidate();e.Update();
            var buttons=(List<Rectangle>)Field(e,"buttons");
            foreach(int i in new[]{3,18,12}){
                Rectangle r=buttons[i];
                Move(e,r.Left+20,r.Top+20);
                Check(Rect(e,"hintBounds").IsEmpty,"No flash on a quick pass");
                Pause(390);
                Rectangle hint=Rect(e,"hintBounds");
                Check((int)Field(e,"hintIndex")==i&&!hint.IsEmpty&&!hint.IntersectsWith(Rect(e,"toolbar")),"Delayed tooltip anchored clear of toolbar "+i);
                Shot(e,"hint-"+i,new Rectangle(100,r.Top-95,900,185));
                using(Bitmap b=new Bitmap(e.Width,e.Height)){
                    e.DrawToBitmap(b,e.ClientRectangle);
                    int cx=hint.Left+hint.Width/2,cy=hint.Top+hint.Height/2;
                    foreach(Point p in new[]{new Point(cx,hint.Top),new Point(cx,hint.Bottom-1),new Point(hint.Left,cy),new Point(hint.Right-1,cy)})
                        Check(b.GetPixel(p.X,p.Y).ToArgb()==Ui.Panel.ToArgb(),"No tooltip frame at "+p);
                }
                if(i==18){
                    using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.FromArgb(22,25,30));
                    Shot(e,"hint-dark",new Rectangle(100,r.Top-95,900,185));
                    using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.White);
                }
            }
            Move(e,100,170);Check(Rect(e,"hintBounds").IsEmpty,"Leaving a button dismisses hint");
            Key(e,Keys.Tab);
            Check((int)Field(e,"hintIndex")==0,"Keyboard focus gives immediate hint");
            Shot(e,"focus",new Rectangle(0,430,1100,175));
            Key(e,Keys.Escape);
            Check(Rect(e,"hintBounds").IsEmpty&&e.Visible,"Escape clears focus hint");
            typeof(EditorForm).GetMethod("ActivateButton",Private).Invoke(e,new object[]{8});Pause();
            Rectangle palette=Rect(e,"palette");
            Move(e,palette.X+315,palette.Y+59);Pause();
            Check((int)Field(e,"paletteHover")==8,"Custom color hint on plus");
            Shot(e,"palette-hover",new Rectangle(100,490,900,190));
            typeof(EditorForm).GetMethod("ActivateButton",Private).Invoke(e,new object[]{18});Pause();
            Rectangle privacy=Rect(e,"privacyPanel");
            Move(e,privacy.X+171,privacy.Y+102);Pause(390);
            Check((int)Field(e,"hintIndex")==19,"Cover swatch describes fill");
            Shot(e,"cover-hover",new Rectangle(100,265,900,320));
            Key(e,Keys.Escape);
            foreach(float scale in new[]{1f,1.25f,1.5f,2f}){
                typeof(EditorForm).GetField("uiScale",Private).SetValue(e,scale);
                foreach(Rectangle viewport in new[]{new Rectangle(0,0,640,480),new Rectangle(0,0,1100,680)}){
                    foreach(int edge in new[]{0,1}){
                        doc.Selection=edge==0?new Rectangle(10,12,260,65):new Rectangle(viewport.Width-220,viewport.Height-118,200,100);
                        typeof(EditorForm).GetMethod("LayoutToolbarWithin",Private).Invoke(e,new object[]{viewport});
                        for(int i=0;i<19;i++){
                            typeof(EditorForm).GetMethod("ShowHint",Private).Invoke(e,new object[]{i});
                            Rectangle tip=Rect(e,"hintBounds");
                            Check(!tip.IsEmpty&&viewport.Contains(tip)&&!tip.IntersectsWith(Rect(e,"toolbar")),"Hint "+i+" fits "+viewport.Size+" at "+scale);
                        }
                    }
                }
            }
            using(Bitmap b=doc.Render())Check(b.GetPixel(10,10).ToArgb()==Color.White.ToArgb(),"Hints do not affect export");
            e.Close();
        }
    }
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException+=(s,e)=>error=e.Exception;
        path=args[0];Directory.CreateDirectory(path);
        try{
            using(var warmup=new Form()){warmup.Show();Application.DoEvents();warmup.Close();}
            Hints();Settings();DialogHints();Check(error==null,"No UI errors");return 0;
        }catch(Exception ex){report.AppendLine(ex.ToString());return 1;}
        finally{File.WriteAllText(Path.Combine(path,"report.txt"),report.ToString());}
    }
}

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LocalShot;

class ColorVisibilityRegression {
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flag);
    static object Field(object value,string name){return value.GetType().GetField(name,Private).GetValue(value);}
    static void Call(object value,string name,params object[] args){value.GetType().GetMethod(name,Private).Invoke(value,args);}
    static void Click(Control control,Point point){IntPtr xy=new IntPtr((point.Y<<16)|(point.X&65535));Native.PostMessage(control.Handle,0x201,new IntPtr(1),xy);Native.PostMessage(control.Handle,0x202,IntPtr.Zero,xy);Application.DoEvents();}
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Exception threadError=null;Application.ThreadException+=(s,e)=>threadError=e.Exception;
        string log="";Directory.CreateDirectory(args[0]);
        try{
            Rectangle desktop=Native.DesktopBounds;
            using(ShotDocument document=new ShotDocument(new Bitmap(desktop.Width,desktop.Height)))
            using(EditorForm editor=new EditorForm(null,document,desktop,new Rectangle(100,100,Math.Min(950,desktop.Width-150),Math.Min(550,desktop.Height-150)),false)){
                editor.Show();editor.Activate();Application.DoEvents();Call(editor,"ActivateButton",8);Application.DoEvents();Rectangle palette=(Rectangle)Field(editor,"palette");float scale=palette.Width/348f;
                bool handled=false,visibleAbove=false,ownerEnabledAfter=false;IntPtr hit=IntPtr.Zero;Rectangle dialogBounds=Rectangle.Empty;int ticks=0;
                using(Timer timer=new Timer{Interval=150}){
                    timer.Tick+=(s,e)=>{
                        ColorPickerForm dialog=null;foreach(Form form in Application.OpenForms)if(form is ColorPickerForm)dialog=(ColorPickerForm)form;
                        if(dialog==null){if(++ticks>20){timer.Stop();editor.Close();}return;}
                        timer.Stop();handled=true;dialogBounds=dialog.Bounds;Point header=dialog.PointToScreen(new Point(dialog.ClientSize.Width/2,Math.Min(75,dialog.ClientSize.Height/3)));
                        hit=GetAncestor(WindowFromPoint(header),2);visibleAbove=dialog.Visible&&hit==dialog.Handle;
                        log+="Editor TopMost="+editor.TopMost+"; picker TopMost="+dialog.TopMost+"; picker Visible="+dialog.Visible+"; picker HWND="+dialog.Handle+"; window actually at header="+hit+"; editor HWND="+editor.Handle+Environment.NewLine;
                        dialog.DialogResult=DialogResult.Cancel;dialog.Close();
                    };timer.Start();
                    Click(editor,new Point(palette.X+(int)(315*scale),palette.Y+(int)(59*scale)));
                }
                ownerEnabledAfter=editor.Enabled;editor.Close();Application.DoEvents();
                if(threadError!=null)throw threadError;
                if(!handled)throw new Exception("Clicking + did not open the picker.");
                if(!visibleAbove)throw new Exception("Picker exists, but is obscured by another window at its header.");
                if(!ownerEnabledAfter)throw new Exception("Editor stayed disabled after cancelling.");
                log+="PASS: + opens a visibly accessible picker above the real topmost, full-desktop editor; cancel re-enables editor. Bounds "+dialogBounds;
            }
            File.WriteAllText(Path.Combine(args[0],"color-visibility.txt"),log);return 0;
        }catch(Exception e){File.WriteAllText(Path.Combine(args[0],"color-visibility.txt"),log+e);return 1;}
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class BackgroundRegression {
    static StringBuilder log=new StringBuilder();
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);log.AppendLine("PASS "+text);}
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Directory.CreateDirectory(args[0]);
        try {
            using(ShotApp app=new ShotApp(false,true)){
                try{
                    Application.DoEvents();bool home=false;foreach(Form f in Application.OpenForms)if(f is HomeForm)home=true;
                    Check(!home,"Background startup does not create or show the home window");
                    NotifyIcon tray=(NotifyIcon)typeof(ShotApp).GetField("tray",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app);
                    Check(tray.Visible,"Background startup creates a visible tray icon");
                    app.ShowHome();Application.DoEvents();home=false;foreach(Form f in Application.OpenForms)if(f is HomeForm&&f.Visible)home=true;
                    Check(home,"User can open the home window from a background instance");
                } finally {app.ExitThread();}
            }
            using(ShotApp app=new ShotApp(false)){
                try{
                    Application.DoEvents();bool home=false;foreach(Form f in Application.OpenForms)if(f is HomeForm&&f.Visible)home=true;
                    Check(home,"Normal shortcut launch still shows the home window");
                } finally {app.ExitThread();}
            }
            File.WriteAllText(Path.Combine(args[0],"background-verification.txt"),log.ToString(),Encoding.UTF8);return 0;
        }catch(Exception ex){log.AppendLine(ex.ToString());File.WriteAllText(Path.Combine(args[0],"background-verification.txt"),log.ToString(),Encoding.UTF8);return 1;}
    }
}

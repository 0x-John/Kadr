using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using LocalShot;

class Performance {
    static StringBuilder report=new StringBuilder();
    static Process process=Process.GetCurrentProcess();
    static void Sample(string label) {
        process.Refresh();
        report.AppendFormat("{0}: working set {1:F1} MiB, private {2:F1} MiB, handles {3}\r\n", label,
            process.WorkingSet64/1048576d,process.PrivateMemorySize64/1048576d,process.HandleCount);
    }
    static void Idle(int duration){
        var watch=Stopwatch.StartNew();
        while(watch.ElapsedMilliseconds<duration){Application.DoEvents();Thread.Sleep(30);}
    }
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(ShotApp app=new ShotApp(false,true)){
            try{
                Idle(900);Sample("Background");
                var cpu=process.TotalProcessorTime;
                Idle(5000);
                report.AppendLine("5 s idle, CPU time (ms): "+(process.TotalProcessorTime-cpu).TotalMilliseconds);
                app.ShowHome();Application.DoEvents();Sample("Home");
                foreach(Form f in Application.OpenForms)if(f is HomeForm){f.Hide();break;}
                using(ShotDocument doc=new ShotDocument(new Bitmap(1920,1080)))
                using(EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1920,1080),Rectangle.Empty,true)){
                    using(Graphics g=Graphics.FromImage(doc.Source))g.Clear(Color.White);
                    editor.Show();Application.DoEvents();Sample("Editor 1920x1080");
                    int paints=0;editor.Paint+=(s,e)=>paints++;
                    var move=typeof(EditorForm).GetMethod("OnMouseMove",BindingFlags.NonPublic|BindingFlags.Instance);
                    var watch=Stopwatch.StartNew();
                    for(int i=0;i<120;i++){move.Invoke(editor,new object[]{new MouseEventArgs(MouseButtons.None,0,100+i,100,0)});editor.Update();}
                    report.AppendLine("120 moves before selection, paints: "+paints+", elapsed (ms): "+watch.ElapsedMilliseconds);
                    doc.Selection=new Rectangle(200,100,1150,600);editor.Invalidate();editor.Update();
                    watch.Restart();
                    for(int i=0;i<30;i++){editor.Invalidate();editor.Update();}
                    report.AppendLine("30 full repaints with selection (ms): "+watch.ElapsedMilliseconds);
                    editor.Close();
                }
                Idle(500);Sample("After editor");
            }finally{app.ExitThread();}
        }
        File.WriteAllText(args[0],report.ToString());return 0;
    }
}

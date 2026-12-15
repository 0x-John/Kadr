using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using LocalShot;
class MenuRegression {
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Field(EditorForm editor,string name){return typeof(EditorForm).GetField(name,Private).GetValue(editor);}
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Click(Control control,Point point){IntPtr xy=new IntPtr((point.Y<<16)|(point.X&0xffff));Native.PostMessage(control.Handle,0x201,new IntPtr(1),xy);Native.PostMessage(control.Handle,0x202,IntPtr.Zero,xy);Application.DoEvents();}
 static void ItemClick(ContextMenuStrip menu,int index){Rectangle r=menu.Items[index].Bounds;Click(menu,new Point(r.Left+r.Width/2,r.Top+r.Height/2));}
 [STAThread] static int Main(string[] args) {
  Native.EnableDpi(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
  Exception error=null; Application.ThreadException+=(s,e)=>error=e.Exception;
  Directory.CreateDirectory(args[0]);
  try {
   using (ShotDocument doc=new ShotDocument(new Bitmap(1200,800)))
   using (EditorForm editor=new EditorForm(null,doc,new Rectangle(0,0,1200,800),new Rectangle(315,150,725,500),true)) {
    editor.Show();Application.DoEvents();
    foreach(string name in new string[]{"ShowWidthMenu","ShowContext"}) {
     MethodInfo method=typeof(EditorForm).GetMethod(name,Private);ContextMenuStrip first=null;
     for(int i=0;i<5;i++) {
      method.Invoke(editor,name=="ShowContext"?new object[]{new Point(600,400)}:null);Application.DoEvents();
      ContextMenuStrip current=(ContextMenuStrip)Field(editor,name=="ShowContext"?"actionMenu":"widthMenu");if(first==null)first=current;Require(Object.ReferenceEquals(first,current),"Repeated menu opening allocated another dropdown");
      Click(editor,new Point(1000,200));Require(!current.Visible&&!current.IsDisposed,"Dismissed menu must remain hidden and reusable");
      if(error!=null)throw error;
     }
    }
    MethodInfo width=typeof(EditorForm).GetMethod("ShowWidthMenu",Private),context=typeof(EditorForm).GetMethod("ShowContext",Private);
    width.Invoke(editor,null);Application.DoEvents();ContextMenuStrip widthMenu=(ContextMenuStrip)Field(editor,"widthMenu");ItemClick(widthMenu,2);Require((float)Field(editor,"stroke")==6,"Width menu command did not set 6px stroke");
    width.Invoke(editor,null);Application.DoEvents();Require(((ToolStripMenuItem)widthMenu.Items[2]).Checked,"Width selection checkmark was not refreshed");ItemClick(widthMenu,7);Require((float)Field(editor,"textSize")==32,"Text size menu command did not set 32px");
    width.Invoke(editor,null);Application.DoEvents();Native.PostMessage(widthMenu.Handle,0x100,new IntPtr((int)Keys.Escape),IntPtr.Zero);Native.PostMessage(widthMenu.Handle,0x101,new IntPtr((int)Keys.Escape),IntPtr.Zero);Application.DoEvents();Require(!widthMenu.Visible&&!editor.IsDisposed,"Escape should dismiss the dropdown without closing the editor");
    context.Invoke(editor,new object[]{new Point(600,400)});Application.DoEvents();ContextMenuStrip actionMenu=(ContextMenuStrip)Field(editor,"actionMenu");ItemClick(actionMenu,6);Require(doc.Selection==new Rectangle(0,0,1200,800),"Context menu select-all command failed");
    context.Invoke(editor,new object[]{new Point(600,400)});Application.DoEvents();ItemClick(actionMenu,8);Application.DoEvents();Require(editor.IsDisposed&&widthMenu.IsDisposed&&actionMenu.IsDisposed,"Closing the editor must release owned menus");if(error!=null)throw error;
   }
   File.WriteAllText(Path.Combine(args[0],"menu-regression.txt"),"PASS: Both editor menus opened and dismissed by posted mouse input 5 times each; same menus reused without disposal.\r\nPASS: Mouse selection of stroke/text size, refreshed checkmarks, Escape dismissal, select-all context action, close-editor context action and disposal of owned menus.\r\nPASS: No WinForms thread exceptions. Clipboard and printer were not changed.");return 0;
  } catch(Exception ex) { File.WriteAllText(Path.Combine(args[0],"menu-regression.txt"),ex.ToString());return 1; }
 }
}

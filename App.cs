using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace LocalShot {
    internal static class Program {
        [STAThread]
        private static int Main(string[] args) {
            Native.EnableDpi(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 2 && args[0] == "--verify") return Verification.Run(args[1]);
            bool background=Array.Exists(args,a=>String.Equals(a,"--background",StringComparison.OrdinalIgnoreCase));
            bool capture=Array.Exists(args,a=>String.Equals(a,"--capture",StringComparison.OrdinalIgnoreCase));
            bool created;
            using(Mutex mutex=new Mutex(true,"Local\\LocalShot.Desktop.v1",out created)) {
                if(!created) { if(!background)Native.PostMessage(new IntPtr(0xffff),Native.ShowMessage,IntPtr.Zero,IntPtr.Zero); return 0; }
                Application.ThreadException+=(s,e)=>Report(e.Exception);
                try { Application.Run(new ShotApp(capture,background)); return 0; }
                catch(Exception e) { Report(e); return 1; }
            }
        }
        private static void Report(Exception e) {
            try { Directory.CreateDirectory(Preferences.DirectoryPath); File.AppendAllText(Path.Combine(Preferences.DirectoryPath,"errors.log"),DateTime.Now.ToString("s")+" "+e+Environment.NewLine); } catch { }
            Ui.Alert(Strings.ActionError+e.Message,"Kadr",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }

    public static class Native {
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int metric);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int RegisterWindowMessage(string text);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window,int message,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo info);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr icon,out IconInfo info);
        [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr icon,int width,int height,int step,IntPtr brush,uint flags);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
        [StructLayout(LayoutKind.Sequential)] private struct CursorInfo { public int Size,Flags; public IntPtr Cursor; public Point Position; }
        [StructLayout(LayoutKind.Sequential)] private struct IconInfo { public bool IsIcon; public int HotX,HotY; public IntPtr Mask,Color; }
        public static readonly int ShowMessage=RegisterWindowMessage("LocalShot.ShowHome.v1");
        public static void EnableDpi(){try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{try{SetProcessDPIAware();}catch{}}}
        public static Rectangle DesktopBounds { get { return new Rectangle(GetSystemMetrics(76),GetSystemMetrics(77),GetSystemMetrics(78),GetSystemMetrics(79)); } }
        public static Bitmap CaptureDesktop(Rectangle bounds,bool cursor) {
            Bitmap b=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppArgb);
            try {
                using(Graphics g=Graphics.FromImage(b)) {
                    g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size,CopyPixelOperation.SourceCopy);
                    CursorInfo c=new CursorInfo(); c.Size=Marshal.SizeOf(typeof(CursorInfo));
                    if(cursor&&GetCursorInfo(ref c)&&(c.Flags&1)!=0) {
                        IconInfo i;
                        if(GetIconInfo(c.Cursor,out i)) {
                            try { IntPtr dc=g.GetHdc(); try{DrawIconEx(dc,c.Position.X-bounds.X-i.HotX,c.Position.Y-bounds.Y-i.HotY,c.Cursor,0,0,0,IntPtr.Zero,3);}finally{g.ReleaseHdc(dc);} }
                            finally{if(i.Mask!=IntPtr.Zero)DeleteObject(i.Mask);if(i.Color!=IntPtr.Zero)DeleteObject(i.Color);}
                        }
                    }
                }
                return b;
            } catch { b.Dispose(); throw; }
        }
    }

    internal sealed class HotkeyWindow : NativeWindow, IDisposable {
        private readonly ShotApp app;
        public HotkeyWindow(ShotApp host){app=host;CreateHandle(new CreateParams{Caption="LocalShot.MessageWindow"});}
        public bool Register(string name){Native.UnregisterHotKey(Handle,1);uint modifiers=0x4000,key=0x53;if(name=="PrintScreen")key=0x2c;else modifiers|=name=="Ctrl+Alt+S"?3u:6u;return Native.RegisterHotKey(Handle,1,modifiers,key);}
        protected override void WndProc(ref Message m){if(m.Msg==0x0312)app.Hotkey();else if(m.Msg==Native.ShowMessage)app.ShowHome();base.WndProc(ref m);}
        public void Dispose(){Native.UnregisterHotKey(Handle,1);DestroyHandle();}
    }

    public sealed class ShotApp : ApplicationContext {
        public readonly Preferences Settings=Preferences.Load();
        private readonly NotifyIcon tray;
        private readonly HotkeyWindow keys;
        private HomeForm home;
        private EditorForm editor;
        private Rectangle lastRegion;
        private Rectangle lastDesktop;
        private bool capturePending,registered;
        public ShotApp(bool captureOnStart) : this(captureOnStart,false) { }
        public ShotApp(bool captureOnStart,bool background) {
            Strings.Use(Settings.Language);
            Ui.ApplyAccent(Settings.AccentIndex);
            keys=new HotkeyWindow(this);
            registered=keys.Register(Settings.Hotkey);
            ContextMenuStrip menu=BuildTrayMenu();
            tray=new NotifyIcon{Icon=Brand.TrayIcon,Text="Kadr · "+Settings.Hotkey,ContextMenuStrip=menu,Visible=true}; tray.DoubleClick+=(s,e)=>ShowHome();
            if(!registered) Notify(Strings.KeyTaken);
            if(captureOnStart) Capture(false); else if(!background)ShowHome();
        }
        private ContextMenuStrip BuildTrayMenu(){
            ContextMenuStrip menu=Ui.Menu();
            menu.Items.Add(Strings.Capture,null,(s,e)=>Capture(false));
            menu.Items.Add(Strings.Repeat,null,(s,e)=>Capture(true));
            menu.Items.Add(Strings.OpenImageMenu,null,(s,e)=>OpenImage());
            menu.Items.Add(Strings.Folder,null,(s,e)=>OpenSavedFolder());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Strings.OpenApp,null,(s,e)=>ShowHome());
            menu.Items.Add(Strings.SettingsMenu,null,(s,e)=>ShowSettings());
            menu.Items.Add(Strings.Shortcuts,null,(s,e)=>ShowHelp(home,Settings.Hotkey));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Strings.Exit,null,(s,e)=>ExitThread());
            Brand.MenuIcons(menu,"capture","repeat","image","folder",null,"home","settings","keyboard",null,"exit");
            ((ToolStripMenuItem)menu.Items[0]).ShortcutKeyDisplayString=Settings.Hotkey;
            return menu;
        }
        internal void ApplyLanguage(string language){
            Settings.Language=language;
            Strings.Use(language);
            // Keep the current menu alive until WinForms finishes the initiating click.
            using(ContextMenuStrip translated=BuildTrayMenu()){
                for(int i=0;i<translated.Items.Count;i++)
                    tray.ContextMenuStrip.Items[i].Text=translated.Items[i].Text;
            }
            foreach(Form f in Application.OpenForms){
                PinForm pin=f as PinForm;
                if(pin!=null)pin.RefreshLanguage();
            }
        }
        public void Hotkey(){if(editor!=null&&!editor.IsDisposed){if(Settings.Hotkey=="Ctrl+Shift+S")editor.SaveShot(true);return;}Capture(false);}
        public void ShowHome(){if(home==null||home.IsDisposed)home=new HomeForm(this);home.Show();home.WindowState=FormWindowState.Normal;home.Activate();}
        public void Capture(bool repeat) {
            if(capturePending||(editor!=null&&!editor.IsDisposed))return;
            capturePending=true;if(home!=null)home.Hide();
            System.Windows.Forms.Timer delay=new System.Windows.Forms.Timer{Interval=180};
            delay.Tick+=(s,e)=>{delay.Stop();delay.Dispose();try{
                Rectangle desktop=Native.DesktopBounds;
                Bitmap image=Native.CaptureDesktop(desktop,Settings.CaptureCursor);
                Rectangle initial=repeat&&desktop==lastDesktop?Geometry.Crop(lastRegion,image.Size):Rectangle.Empty;
                Edit(image,desktop,initial);
            }catch(Exception ex){Ui.Alert(Strings.CaptureError+ex.Message,"Kadr",MessageBoxButtons.OK,MessageBoxIcon.Error);}finally{capturePending=false;}};delay.Start();
        }
        public void OpenImage(){
            if(editor!=null&&!editor.IsDisposed)return;
            using(OpenFileDialog d=new OpenFileDialog{Title=Strings.OpenImage,Filter=Strings.ImageFilter}){
                if(d.ShowDialog(home)==DialogResult.OK){try{
                    Bitmap image=ImageFiles.LoadUnlocked(d.FileName); if(home!=null)home.Hide();
                    Edit(image,Rectangle.Empty,new Rectangle(Point.Empty,image.Size));
                }catch(Exception ex){Ui.Alert(Strings.OpenError+ex.Message,"Kadr");}}
            }
        }
        private void Edit(Bitmap image,Rectangle desktop,Rectangle selection){
            editor=new EditorForm(this,new ShotDocument(image),desktop,selection,false);
            editor.FormClosed+=(s,e)=>{editor=null;}; editor.Show();editor.Activate();
        }
        public void RememberRegion(Rectangle r,Rectangle desktop){if(!desktop.IsEmpty){lastRegion=r;lastDesktop=desktop;}}
        public void Notify(string message){tray.BalloonTipTitle="Kadr";tray.BalloonTipText=message;tray.ShowBalloonTip(2000);}
        public void Persist(){try{Settings.Save();}catch(Exception ex){Notify(Strings.SettingsError+ex.Message);}}
        public bool Save(Bitmap image,IWin32Window owner,bool quick){
            string path;
            try {
                if(quick) path=Path.Combine(Settings.SaveFolder,ImageFiles.NewName(Settings.Extension));
                else using(SaveFileDialog d=new SaveFileDialog{Title=Strings.SaveTitle,Filter=Strings.SaveFilter,FileName=ImageFiles.NewName(Settings.Extension),AddExtension=true,OverwritePrompt=true,FilterIndex=Settings.Extension==".jpg"?2:Settings.Extension==".bmp"?3:1}){
                    d.DefaultExt=Settings.Extension.TrimStart('.');if(Directory.Exists(Settings.SaveFolder))d.InitialDirectory=Settings.SaveFolder;
                    if(d.ShowDialog(owner)!=DialogResult.OK)return false;path=d.FileName;
                }
                ImageFiles.Write(image,path);Settings.SaveFolder=Path.GetDirectoryName(Path.GetFullPath(path));Settings.Extension=Path.GetExtension(path).ToLowerInvariant();if(Settings.Extension==".jpeg")Settings.Extension=".jpg";Persist();
                Notify(Strings.Saved+Path.GetFileName(path));
                if(Settings.OpenFolderAfterSave)try{Process.Start("explorer.exe","/select,\""+Path.GetFullPath(path)+"\"");}catch{Notify(Strings.SavedTo+Settings.SaveFolder);}
                return true;
            } catch(Exception ex){Ui.Alert(owner,Strings.SaveError+ex.Message,"Kadr",MessageBoxButtons.OK,MessageBoxIcon.Error);return false;}
        }
        public static void Copy(Bitmap image){
            using(MemoryStream png=new MemoryStream()){
                image.Save(png,ImageFormat.Png);png.Position=0;DataObject data=new DataObject();data.SetData(DataFormats.Bitmap,true,image);data.SetData("PNG",false,png);Clipboard.SetDataObject(data,true,5,100);
            }
        }
        public static bool Print(Bitmap image,IWin32Window owner){
            try { using(PrintDocument document=new PrintDocument()){
                document.DocumentName=Strings.PrintName;document.DefaultPageSettings.Landscape=image.Width>image.Height;
                document.PrintPage+=(s,e)=>{float scale=Math.Min((float)e.MarginBounds.Width/image.Width,(float)e.MarginBounds.Height/image.Height);float w=image.Width*scale,h=image.Height*scale;e.Graphics.DrawImage(image,e.MarginBounds.Left+(e.MarginBounds.Width-w)/2,e.MarginBounds.Top+(e.MarginBounds.Height-h)/2,w,h);e.HasMorePages=false;};
                using(PrintDialog d=new PrintDialog{Document=document,UseEXDialog=true}){if(d.ShowDialog(owner)!=DialogResult.OK)return false;document.Print();return true;}
            }} catch(Exception ex){Ui.Alert(owner,Strings.PrintError+ex.Message,"Kadr");return false;}
        }
        public void OpenSavedFolder(){try{Directory.CreateDirectory(Settings.SaveFolder);Process.Start("explorer.exe","\""+Settings.SaveFolder+"\"");}catch(Exception ex){Ui.Alert(ex.Message,"Kadr");}}
        public void ShowSettings(){
            using(SettingsForm d=new SettingsForm(Settings)){
                if(d.ShowDialog(home)!=DialogResult.OK)return;
                string selected=Convert.ToString(d.Hotkey.SelectedItem);
                string folder=d.Folder.Text.Trim();
                try{folder=Path.GetFullPath(Environment.ExpandEnvironmentVariables(folder));}catch{Ui.Alert(Strings.PathError,"Kadr");return;}
                if(selected!=Settings.Hotkey||!registered){
                    registered=keys.Register(selected);
                    if(!registered&&selected!=Settings.Hotkey){
                        registered=keys.Register(Settings.Hotkey);Ui.Alert(Strings.KeyError,"Kadr");return;
                    }
                }
                Settings.AccentIndex=d.AccentIndex;Ui.ApplyAccent(d.AccentIndex);
                Settings.Hotkey=selected;Settings.SaveFolder=folder;Settings.OpenFolderAfterSave=d.OpenFolder.Checked;Settings.CaptureCursor=d.CursorCapture.Checked;
                if(Settings.Language!=d.SelectedLanguage)ApplyLanguage(d.SelectedLanguage);
                ((ToolStripMenuItem)tray.ContextMenuStrip.Items[0]).ShortcutKeyDisplayString=selected;tray.Text="Kadr · "+selected;Persist();
                if(home!=null){home.Dispose();home=null;}ShowHome();
            }
        }
        public static void ShowHelp(IWin32Window owner,string hotkey=null){
            EditorForm editor=owner as EditorForm;HomeForm home=owner as HomeForm;
            if(hotkey==null)hotkey=editor!=null?editor.CaptureHotkey:home!=null?home.CaptureHotkey:Preferences.Load().Hotkey;
            using(HelpForm help=new HelpForm(hotkey)){
                Form form=owner as Form;if(form!=null)help.TopMost=form.TopMost;
                help.ShowDialog(owner);
            }
        }
        protected override void ExitThreadCore(){if(editor!=null)editor.Dispose();if(home!=null)home.Dispose();System.Collections.Generic.List<Form> forms=new System.Collections.Generic.List<Form>();foreach(Form f in Application.OpenForms)forms.Add(f);foreach(Form f in forms)f.Dispose();keys.Dispose();tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();base.ExitThreadCore();}
    }
}

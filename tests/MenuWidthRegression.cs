using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class MenuWidthRegression {
    static StringBuilder log=new StringBuilder();
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);log.AppendLine("PASS "+text);}
    static void Move(ContextMenuStrip menu,Point point){IntPtr xy=new IntPtr((point.Y<<16)|(point.X&0xffff));Native.PostMessage(menu.Handle,0x200,IntPtr.Zero,xy);Application.DoEvents();}
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Directory.CreateDirectory(args[0]);
        try{
            using(Form host=new Form{Size=new Size(400,300)}){
                host.Show();
                foreach(string kind in new string[]{"tray","editor","width"}){
                    using(DarkMenu menu=Ui.Menu()){
                        int clicks=0;
                        menu.Items.Add("Новый скриншот",null,(s,e)=>clicks++);
                        menu.Items.Add("Повторить область",null,(s,e)=>clicks++);
                        if(kind=="editor")menu.Items.Add("Быстро сохранить     Ctrl+Shift+S",null,(s,e)=>clicks++);
                        menu.Items.Add(new ToolStripSeparator());
                        ToolStripMenuItem target=new ToolStripMenuItem("Горячие клавиши");target.Click+=(s,e)=>clicks++;menu.Items.Add(target);
                        menu.Items.Add("Выход",null,(s,e)=>clicks++);
                        for(int repeat=0;repeat<3;repeat++){
                            menu.Show(host,new Point(20,20));Application.DoEvents();
                            log.AppendLine(kind+" menu="+menu.ClientSize+" display="+menu.DisplayRectangle+" padding="+menu.Padding+" item="+target.Bounds);
                            Point middle=new Point(menu.Width/2,target.Bounds.Top+target.Height/2);
                            Move(menu,middle);
                            target.Select();Application.DoEvents();
                            using(Bitmap image=new Bitmap(menu.Width,menu.Height)){
                                menu.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(args[0],kind+"-hover.png"));
                                int x=menu.ClientSize.Width-menu.Padding.Right-4;
                                Color edge=image.GetPixel(x,middle.Y);
                                Check(edge.ToArgb()==Ui.Hover.ToArgb(),kind+": hover reaches right inset");
                            }
                            Point right=new Point(menu.ClientSize.Width-menu.Padding.Right-3,middle.Y);
                            Check(Object.ReferenceEquals(menu.GetItemAt(right),target),kind+": entire highlighted row is clickable");
                            IntPtr xy=new IntPtr((right.Y<<16)|(right.X&0xffff));
                            Native.PostMessage(menu.Handle,0x201,new IntPtr(1),xy);Native.PostMessage(menu.Handle,0x202,IntPtr.Zero,xy);Application.DoEvents();
                            Check(clicks==repeat+1,kind+": right-edge click invokes exactly one command");
                            Check(!menu.Visible&&!menu.IsDisposed,kind+": selection closes reusable menu");
                        }
                    }
                }
                host.Close();
            }
            File.WriteAllText(Path.Combine(args[0],"menu-width.txt"),log.ToString());return 0;
        }catch(Exception ex){log.AppendLine(ex.ToString());File.WriteAllText(Path.Combine(args[0],"menu-width.txt"),log.ToString());return 1;}
    }
}

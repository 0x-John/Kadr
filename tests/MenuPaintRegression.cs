using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using LocalShot;

class MenuPaintRegression {
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    static StringBuilder log=new StringBuilder();static int count;
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);count++;log.AppendLine("PASS "+text);}
    static bool MenuSurface(Color c){return c.R>=14&&c.R<=50&&c.G>=19&&c.G<=65&&c.B>=28&&c.B<=85;}
    static Bitmap ScreenShot(ContextMenuStrip menu){
        Application.DoEvents();menu.Update();DwmFlush();
        Bitmap image=new Bitmap(menu.Width,menu.Height);
        using(Graphics g=Graphics.FromImage(image))g.CopyFromScreen(menu.PointToScreen(Point.Empty),Point.Empty,image.Size);
        return image;
    }
    [STAThread] static int Main(string[] args){
        string output=args[0];Directory.CreateDirectory(output);Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            using(Form host=new Form{Bounds=area,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,TopMost=true}){
                host.Paint+=(s,e)=>{
                    for(int y=0;y<host.Height;y+=32)for(int x=0;x<host.Width;x+=32)
                        using(Brush b=new SolidBrush((x/32+y/32)%2==0?Color.Magenta:Color.Lime))e.Graphics.FillRectangle(b,x,y,32,32);
                };
                host.Show();host.Update();
                using(DarkMenu menu=Ui.Menu()){
                    menu.AutoClose=false;
                    foreach(string name in new string[]{"Новый скриншот","Повторить область","Открыть изображение…","Папка со снимками"})menu.Items.Add(name);
                    menu.Items.Add(new ToolStripSeparator());
                    foreach(string name in new string[]{"Открыть Kadr","Настройки…","Горячие клавиши"})menu.Items.Add(name);
                    menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Выход");
                    Brand.MenuIcons(menu,"capture","repeat","image","folder",null,"home","settings","keyboard",null,"exit");
                    ((ToolStripMenuItem)menu.Items[0]).ShortcutKeyDisplayString="PrintScreen";
                    for(int location=0;location<2;location++){
                        menu.Show(host,location==0?new Point(80,80):new Point(80,host.ClientSize.Height-8));
                        Application.DoEvents();
                        for(int n=0;n<6;n++){
                            int index=new int[]{0,9,6}[n%3];menu.Items[index].Select();
                            Check(menu.Visible,"Menu remains visible during paint check");
                            using(Bitmap image=ScreenShot(menu)){
                                image.Save(Path.Combine(output,"position-"+location+"-step-"+n+".png"),ImageFormat.Png);
                                Check(MenuSurface(image.GetPixel(image.Width/2,1)),"Top inset is opaque after selection "+index);
                                Check(MenuSurface(image.GetPixel(image.Width/2,image.Height-2)),"Bottom inset is opaque after selection "+index);
                                Check(image.GetPixel(image.Width/2,0).ToArgb()==(index==0?Ui.Hover:Ui.Panel).ToArgb(),"No top frame");
                                Check(image.GetPixel(image.Width/2,image.Height-1).ToArgb()==(index==9?Ui.Hover:Ui.Panel).ToArgb(),"No bottom frame");
                                for(int x=12;x<image.Width-12;x+=12){
                                    Check(image.GetPixel(x,1).ToArgb()==(index==0?Ui.Hover:Ui.Panel).ToArgb(),"Top strip matches the first row at x="+x);
                                    Check(image.GetPixel(x,image.Height-2).ToArgb()==(index==9?Ui.Hover:Ui.Panel).ToArgb(),"Bottom strip matches the last row at x="+x);
                                }
                                for(int i=0;i<menu.Items.Count;i++){
                                    if(menu.Items[i] is ToolStripSeparator)continue;
                                    ToolStripItem item=menu.Items[i];Rectangle row=item.Bounds;
                                    Color expected=i==index?Ui.Hover:Ui.Panel;
                                    int cy=row.Top+row.Height/2;
                                    Check(image.GetPixel(0,cy).ToArgb()==expected.ToArgb()&&image.GetPixel(image.Width-1,cy).ToArgb()==expected.ToArgb(),"No side frame in row "+i+" after selection "+index);
                                    Check(image.GetPixel(image.Width-10,row.Top+row.Height/2).ToArgb()==expected.ToArgb(),"Whole row "+i+" has its own background after selection "+index);
                                    int top=Int32.MaxValue,bottom=-1;
                                    for(int y=row.Top+1;y<row.Bottom-1;y++)for(int x=36;x<image.Width-12;x++){
                                        Color pixel=image.GetPixel(x,y);
                                        if(pixel.R>170&&pixel.G>170&&pixel.B>170){top=Math.Min(top,y);bottom=Math.Max(bottom,y);}
                                    }
                                    if(i==0){
                                        int bright=0;
                                        for(int y=row.Top+3;y<row.Bottom-3;y++)for(int x=45;x<140;x++){
                                            Color c=image.GetPixel(x,y);if(c.R>160&&c.G>160&&c.B>160)bright++;
                                        }
                                        Check(bright>55,"Hotkey badge leaves the first command visible");
                                    }
                                    Check(bottom>=top&&Math.Abs((top+bottom)/2.0-(row.Top+(row.Height-1)/2.0))<=3,
                                        "Text is vertically centered in row "+i+" after selection "+index);
                                }
                            }
                        }
                        menu.Close();
                    }
                }
                host.Close();
            }
            log.AppendLine("Completed "+count+" checks. Images are real on-screen captures of Kadr menus over a synthetic checkerboard.");
            File.WriteAllText(Path.Combine(output,"menu-paint.txt"),log.ToString());return 0;
        }catch(Exception ex){log.AppendLine(ex.ToString());File.WriteAllText(Path.Combine(output,"menu-paint.txt"),log.ToString());return 1;}
    }
}

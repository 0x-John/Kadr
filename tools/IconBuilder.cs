// Build-time only. Each size is rendered from curves at 4x resolution.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
class IconBuilder {
    static Color C(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    static GraphicsPath Tile(float x,float y,float w,float h,float r){
        GraphicsPath p=new GraphicsPath();
        p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();return p;
    }
    static void Paint(Graphics g,int n){
        g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.ScaleTransform(n/64f,n/64f);
        using(var path=Tile(1,1,62,62,32))
        using(var bg=new LinearGradientBrush(new Point(1,0),new Point(57,60),C(0x10363d),C(0x081722)))
            g.FillPath(bg,path);
        bool compact=n<=96;
        using(var mint=new LinearGradientBrush(new Point(0,0),new Point(30,67),C(0x84ffdb),C(0x18d4cd)))
        using(var pen=new Pen(mint,compact?8:6.5f)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            using(var corners=new GraphicsPath()){
                for(int i=0;i<4;i++){
                    using(var corner=new GraphicsPath()){
                        float x=compact?12:13,end=compact?23:24;
                        corner.AddLine(x,end,x,x+6);corner.AddArc(x,x,12,12,180,90);corner.AddLine(x+6,x,end,x);
                        using(var turn=new Matrix()){turn.RotateAt(i*90,new PointF(32,32));corner.Transform(turn);}
                        corners.AddPath(corner,false);
                    }
                }
                g.DrawPath(pen,corners);
            }
        }
    }
    static byte[] Frame(int n){
        using(Bitmap big=new Bitmap(n*4,n*4,PixelFormat.Format32bppPArgb))
        using(Bitmap result=new Bitmap(n,n,PixelFormat.Format32bppArgb)){
            using(Graphics g=Graphics.FromImage(big))Paint(g,4*n);
            using(Graphics g=Graphics.FromImage(result)){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(big,new Rectangle(0,0,n,n),0,0,big.Width,big.Height,GraphicsUnit.Pixel);
            }
            using(MemoryStream buffer=new MemoryStream()){
                if(n>=64)result.Save(buffer,ImageFormat.Png);
                else{
                    BinaryWriter w=new BinaryWriter(buffer);w.Write(40);w.Write(n);w.Write(2*n);w.Write((short)1);w.Write((short)32);
                    w.Write(0);w.Write(n*n*4);w.Write(new byte[16]);
                    for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)w.Write(result.GetPixel(x,y).ToArgb());
                    w.Write(new byte[((n+31)/32)*4*n]);
                }
                return buffer.ToArray();
            }
        }
    }
    static void Main(string[] args){
        int[] sizes={16,20,24,30,32,36,40,48,60,64,72,80,96,128,256};
        using(BinaryWriter w=new BinaryWriter(File.Create(args[0]))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            List<byte[]> data=new List<byte[]>();int offset=6+sizes.Length*16;
            foreach(int n in sizes){
                byte[] frame=Frame(n);data.Add(frame);w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(frame.Length);w.Write(offset);offset+=frame.Length;
            }
            foreach(byte[] frame in data)w.Write(frame);
            File.WriteAllBytes(args[1],data[data.Count-1]);
        }
    }
}

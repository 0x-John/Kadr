using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LocalShot {
    public enum PrivacyMode { Cover, Blur, Pixelate }

    internal static class PrivacyEffects {
        public static Bitmap Create(Bitmap source,Rectangle area,PrivacyMode mode,int strength){
            strength=Math.Max(0,Math.Min(2,strength));int width,height;
            if(mode==PrivacyMode.Pixelate){int block=new int[]{10,18,30}[strength];width=Math.Max(1,(area.Width+block-1)/block);height=Math.Max(1,(area.Height+block-1)/block);}
            else {double scale=Math.Min(1,720.0/Math.Max(area.Width,area.Height));width=Math.Max(1,(int)Math.Round(area.Width*scale));height=Math.Max(1,(int)Math.Round(area.Height*scale));}
            Bitmap image=new Bitmap(width,height,PixelFormat.Format32bppArgb);
            try{
                using(Graphics g=Graphics.FromImage(image)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(source,new Rectangle(0,0,width,height),area,GraphicsUnit.Pixel);}
                if(mode==PrivacyMode.Blur){int radius=Math.Max(2,(int)Math.Round(new int[]{5,11,20}[strength]*width/(double)area.Width));BoxBlur(image,radius);}
                return image;
            }catch{image.Dispose();throw;}
        }
        // Three separable box passes approximate a Gaussian blur. The working image is
        // capped for responsive dragging; output coordinates still use original pixels.
        private static void BoxBlur(Bitmap image,int radius){
            Rectangle rectangle=new Rectangle(Point.Empty,image.Size);BitmapData data=image.LockBits(rectangle,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try{
                int width=image.Width,height=image.Height,stride=data.Stride,count=radius*2+1;byte[] source=new byte[stride*height],target=new byte[stride*height];Marshal.Copy(data.Scan0,source,0,source.Length);
                for(int pass=0;pass<3;pass++){
                    for(int y=0;y<height;y++){
                        int b=0,g=0,r=0,row=y*stride;
                        for(int k=-radius;k<=radius;k++){int pos=row+Math.Max(0,Math.Min(width-1,k))*4;b+=source[pos];g+=source[pos+1];r+=source[pos+2];}
                        for(int x=0;x<width;x++){
                            int pos=row+x*4;target[pos]=(byte)(b/count);target[pos+1]=(byte)(g/count);target[pos+2]=(byte)(r/count);target[pos+3]=255;
                            int left=row+Math.Max(0,x-radius)*4,right=row+Math.Min(width-1,x+radius+1)*4;b+=source[right]-source[left];g+=source[right+1]-source[left+1];r+=source[right+2]-source[left+2];
                        }
                    }
                    for(int x=0;x<width;x++){
                        int b=0,g=0,r=0,column=x*4;
                        for(int k=-radius;k<=radius;k++){int pos=Math.Max(0,Math.Min(height-1,k))*stride+column;b+=target[pos];g+=target[pos+1];r+=target[pos+2];}
                        for(int y=0;y<height;y++){
                            int pos=y*stride+column;source[pos]=(byte)(b/count);source[pos+1]=(byte)(g/count);source[pos+2]=(byte)(r/count);source[pos+3]=255;
                            int top=Math.Max(0,y-radius)*stride+column,bottom=Math.Min(height-1,y+radius+1)*stride+column;b+=target[bottom]-target[top];g+=target[bottom+1]-target[top+1];r+=target[bottom+2]-target[top+2];
                        }
                    }
                }
                Marshal.Copy(source,0,data.Scan0,source.Length);
            }finally{image.UnlockBits(data);}
        }
    }
}

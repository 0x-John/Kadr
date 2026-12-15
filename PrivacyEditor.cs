using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LocalShot {
    public sealed partial class EditorForm {
        private PrivacyMode privacyMode=PrivacyMode.Cover;
        private int privacyStrength=2,privacyFill;
        private bool privacyOpen;
        private int privacyHover=-1;
        private Rectangle privacyPanel;
        private Mark activePrivacy;
        private readonly string[] privacyNames={Strings.Cover,Strings.Blur,Strings.Pixelate};
        private Color PrivacyColor{get{return privacyFill==1?Color.White:privacyFill==2?ink:Color.FromArgb(22,25,31);}}
        private void ChoosePrivacyTool(){bool already=tool==Tool.Redact;tool=Tool.Redact;paletteOpen=false;privacyOpen=!already||!privacyOpen;popoverFocus=-1;notice="";HideHint();Invalidate();}
        private Mark NewPrivacyMark(Point point){activePrivacy=null;Mark mark=new Mark{Tool=Tool.Redact,Color=PrivacyColor,Privacy=privacyMode,Strength=privacyStrength};mark.Points.Add(point);return mark;}
        private void ApplyPrivacyOptions(){
            if(activePrivacy!=null&&Document.Marks.Contains(activePrivacy)){activePrivacy.Privacy=privacyMode;activePrivacy.Strength=privacyStrength;activePrivacy.Color=PrivacyColor;}
            notice="";Invalidate();
        }
        private void LayoutPrivacyPanel(){
            privacyPanel=PopoverBounds(U(390),150f/390,buttons[18].X-U(25));
        }
        private int HitPrivacy(Point point){
            float ps=privacyPanel.Width/390f,x=(point.X-privacyPanel.X)/ps,y=(point.Y-privacyPanel.Y)/ps;
            if(y>=43&&y<=76)for(int i=0;i<3;i++)if(x>=14+i*121&&x<=14+i*121+116)return i;
            if(y>=88&&y<=119){if(privacyMode==PrivacyMode.Cover){for(int i=0;i<3;i++)if(x>=143+i*64&&x<=199+i*64)return 10+i;}else for(int i=0;i<3;i++)if(x>=72+i*100&&x<=166+i*100)return 10+i;}
            return -1;
        }
        private void ClickPrivacy(Point point){int hit=HitPrivacy(point);if(hit>=0&&hit<3){if(privacyMode!=(PrivacyMode)hit)activePrivacy=null;privacyMode=(PrivacyMode)hit;}else if(hit>=10&&hit<13){if(privacyMode==PrivacyMode.Cover)privacyFill=hit-10;else privacyStrength=hit-10;}ApplyPrivacyOptions();}
        private void PrivacyText(Graphics g,string text,float x,float y,float pixels,Color color,bool bold){using(Font font=Ui.Pixels(pixels,bold))using(Brush b=new SolidBrush(color))g.DrawString(text,font,b,x,y);}
        private void DrawPrivacyPanel(Graphics g){
            GraphicsState saved=g.Save();float ps=privacyPanel.Width/390f;g.TranslateTransform(privacyPanel.X,privacyPanel.Y);g.ScaleTransform(ps,ps);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            Ui.FloatingSurface(g,new RectangleF(0,0,390,150),Ui.PanelRadius,1);
            Glyph.Draw(g,"redact",new RectangleF(15,13,18,18),Ui.Accent,1.6f);PrivacyText(g,Strings.RedactTitle,40,11,Ui.Section,Ui.Text,true);PrivacyText(g,Strings.Mode,298,13,Ui.Caption,Ui.Secondary,false);
            for(int i=0;i<3;i++){
                bool selected=(int)privacyMode==i;RectangleF r=new RectangleF(14+i*121,43,116,33);
                using(Brush b=new SolidBrush(selected?Ui.Active:privacyHover==i?Ui.Hover:Ui.Elevated))Ui.Round(g,b,r,7);
                if(popoverFocus==i)Ui.Surface(g,r,7,Color.Empty,Ui.Text,2);
                Color fg=selected?Ui.Accent:Ui.Text;
                Glyph.Draw(g,i==0?"cover":i==1?"blur":"pixels",new RectangleF(r.X+10,r.Y+8,17,17),fg,1.8f);
                PrivacyText(g,privacyNames[i],r.X+32,r.Y+7,Ui.Body,fg,selected);
            }
            if(privacyMode==PrivacyMode.Cover){
                PrivacyText(g,Strings.Fill,16,94,Ui.Caption,Ui.Secondary,false);
                Color[] fills={Color.FromArgb(22,25,31),Color.White,ink};
                for(int i=0;i<3;i++){
                    RectangleF r=new RectangleF(143+i*64,88,56,31);using(Brush b=new SolidBrush(privacyHover==10+i?Ui.Hover:Ui.Elevated))Ui.Round(g,b,r,6);
                    if(popoverFocus==i+3)Ui.Surface(g,r,6,Color.Empty,Ui.Text,2);
                    ColorSwatch.Draw(g,new RectangleF(r.X+19,r.Y+7,17,17),fills[i],privacyFill==i,false,.8f);
                }
                PrivacyText(g,Strings.CoverHelp,16,124,Ui.Caption,Ui.Secondary,false);
            }else{
                PrivacyText(g,Strings.Strength,16,94,Ui.Caption,Ui.Secondary,false);string[] levels={Strings.Low,Strings.Medium,Strings.High};
                for(int i=0;i<3;i++){
                    RectangleF r=new RectangleF(72+i*100,88,94,31);bool selected=privacyStrength==i;
                    using(Brush b=new SolidBrush(selected?Ui.Active:privacyHover==10+i?Ui.Hover:Ui.Elevated))Ui.Round(g,b,r,6);
                    if(popoverFocus==i+3)Ui.Surface(g,r,6,Color.Empty,Ui.Text,2);
                    PrivacyText(g,levels[i],r.X+23,r.Y+6,Ui.Body,selected?Ui.Accent:Color.White,selected);
                }
                PrivacyText(g,Strings.CoverAdvice,16,124,Ui.Caption,Ui.Secondary,false);
            }
            g.Restore(saved);
        }
    }
}

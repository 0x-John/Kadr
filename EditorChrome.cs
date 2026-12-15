using System;
using System.Drawing;
using System.Windows.Forms;

namespace LocalShot {
    public sealed partial class EditorForm {
        private static int NextFocus(int current,int direction,int count){return current<0?(direction>0?0:count-1):(current+direction+count)%count;}
        private bool HandleChromeKey(Keys key){
            bool tab=key==Keys.Tab||key==(Keys.Shift|Keys.Tab);
            int step=key==(Keys.Shift|Keys.Tab)||key==Keys.Left||key==Keys.Up?-1:1;
            bool arrow=key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down;
            bool activate=key==Keys.Enter||key==Keys.Space;
            if(paletteOpen&&(tab||arrow||activate&&popoverFocus>=0)){
                if(tab||arrow)popoverFocus=NextFocus(popoverFocus,step,9);
                else if(popoverFocus==8)ChooseCustomColor();
                else {ink=colors[popoverFocus];paletteOpen=false;if(tool==Tool.Redact&&privacyFill==2)ApplyPrivacyOptions();}
                Invalidate();return true;
            }
            if(privacyOpen&&(tab||arrow||activate&&popoverFocus>=0)){
                if(tab||arrow)popoverFocus=NextFocus(popoverFocus,step,6);
                else {
                    int hit=popoverFocus<3?popoverFocus:10+popoverFocus-3;
                    if(hit<3){if(privacyMode!=(PrivacyMode)hit)activePrivacy=null;privacyMode=(PrivacyMode)hit;}
                    else if(privacyMode==PrivacyMode.Cover)privacyFill=hit-10;else privacyStrength=hit-10;
                    ApplyPrivacyOptions();
                }
                Invalidate();return true;
            }
            if(tab||toolbarFocus>=0&&(arrow||activate)){
                if(activate){ActivateButton(toolbarFocus);return true;}
                int index=Array.IndexOf(toolbarOrder,toolbarFocus);
                index=NextFocus(index,step,toolbarOrder.Length);toolbarFocus=toolbarOrder[index];
                ShowHint(toolbarFocus);
                Invalidate();return true;
            }
            return false;
        }
        private void DrawShortcutFooter(Graphics g){
            Rectangle bounds=ChromeViewport();int pad=U(12),height=U(34),gap=U(16);
            string[] keys={"Ctrl+C","Ctrl+S","Ctrl+Z","F1","Esc"},labels={Strings.CopyKey,Strings.SaveKey,Strings.UndoKey,Strings.HelpKey,Strings.CloseKey};
            using(Font font=Ui.Pixels(Ui.Caption*uiScale)){
                if(tool==Tool.Redact||!String.IsNullOrEmpty(notice)){
                    string text=!String.IsNullOrEmpty(notice)?notice:Strings.RedactPrefix+privacyNames[(int)privacyMode]+Strings.ModeKey+(privacyMode==PrivacyMode.Cover?"":Strings.WheelKey)+Strings.UndoNote;
                    int w=Math.Min(bounds.Width-U(24),TextRenderer.MeasureText(text,font).Width+pad*2);
                    Rectangle r=new Rectangle(bounds.Left+(bounds.Width-w)/2,bounds.Bottom-height-U(8),w,height);
                    if(HasSelection&&(r.IntersectsWith(toolbar)||privacyOpen&&r.IntersectsWith(privacyPanel)||paletteOpen&&r.IntersectsWith(palette)))return;
                    using(Brush b=new SolidBrush(Ui.Background))Ui.Round(g,b,r,U(8));
                    TextRenderer.DrawText(g,text,font,Rectangle.Inflate(r,-pad,0),Ui.Secondary,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);return;
                }
                int count=0,total=pad*2;
                for(int i=0;i<keys.Length;i++){
                    int w=TextRenderer.MeasureText(keys[i],font).Width+U(12)+TextRenderer.MeasureText(labels[i],font).Width+U(8);
                    if(total+w+(i>0?gap:0)>bounds.Width-U(24))break;
                    total+=w+(i>0?gap:0);count++;
                }
                Rectangle panel=new Rectangle(bounds.Left+(bounds.Width-total)/2,bounds.Bottom-height-U(8),total,height);
                if(panel.IntersectsWith(toolbar)||privacyOpen&&panel.IntersectsWith(privacyPanel)||paletteOpen&&panel.IntersectsWith(palette))return;
                using(Brush b=new SolidBrush(Ui.Background))Ui.Round(g,b,panel,U(9));
                int x=panel.Left+pad;
                for(int i=0;i<count;i++){
                    int badgeW=TextRenderer.MeasureText(keys[i],font).Width+U(12);
                    Rectangle badge=new Rectangle(x,panel.Top+U(6),badgeW,U(22));
                    Ui.Keycap(g,keys[i],font,badge,uiScale,Ui.Text,Ui.Elevated);
                    x+=badgeW+U(8);int labelW=TextRenderer.MeasureText(labels[i],font).Width;
                    TextRenderer.DrawText(g,labels[i],font,new Rectangle(x,panel.Top,labelW,height),Ui.Secondary,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                    x+=labelW+gap;
                }
            }
        }
    }
}

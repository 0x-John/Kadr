using System;
using System.Drawing;
using System.Windows.Forms;

namespace LocalShot {
    public sealed partial class EditorForm {
        // Only active during an intentional hover. Paint on the editor surface so hints
        // cannot activate another window, steal the mouse, or enter the exported bitmap.
        readonly Timer hintTimer=new Timer{Interval=320};
        readonly string[] hintNames={
            Strings.Select,Strings.Pen,Strings.Line,Strings.Arrow,Strings.Rectangle,Strings.Ellipse,Strings.Marker,Strings.Text,
            Strings.StrokeColor,Strings.Sizes,Strings.Undo,Strings.Redo,Strings.Copy,Strings.SaveAs,
            Strings.Pin,Strings.Print,Strings.Shortcuts,Strings.Close,Strings.Redact};
        static readonly string[] hintKeys={
            "V / Space","B","L","A","R","O","H","T","","","Ctrl+Z","Ctrl+Y","Ctrl+C / Enter","Ctrl+S",
            "Ctrl+D","Ctrl+P","F1","Esc","X"};
        int hintIndex=-1;
        Rectangle hintBounds;
        void HideHint(){
            hintTimer.Stop();
            if(hintIndex<0)return;
            hintIndex=-1;
            Rectangle old=hintBounds;hintBounds=Rectangle.Empty;
            if(!closing&&!old.IsEmpty)Invalidate(Rectangle.Inflate(old,U(5),U(5)));
        }
        void HoverElapsed(object sender,EventArgs e){
            hintTimer.Stop();
            if(privacyOpen&&privacyHover>=10&&privacyMode==PrivacyMode.Cover&&Visible&&!closing&&!dragging){
                string title=FillName(privacyHover);
                int w=HintLabel.Measure(title,"",uiScale),h=U(44);
                int cx=privacyPanel.X+(int)((171+(privacyHover-10)*64)*privacyPanel.Width/390f);
                int y=privacyPanel.Top-h-U(6);
                if(y<chromeBounds.Top||toolbar.IntersectsWith(new Rectangle(cx-w/2,y,w,h)))y=privacyPanel.Bottom+U(6);
                Rectangle box=new Rectangle(Math.Max(chromeBounds.Left,Math.Min(chromeBounds.Right-w,cx-w/2)),y,w,h);
                if(chromeBounds.Contains(box)&&!toolbar.IntersectsWith(box)){
                    hintIndex=19;hintBounds=box;Invalidate(Rectangle.Inflate(box,U(5),U(5)));
                }
                return;
            }
            if(hover>=0&&Visible&&!closing&&!dragging&&!paletteOpen&&!privacyOpen&&
               (widthMenu==null||!widthMenu.Visible)&&(actionMenu==null||!actionMenu.Visible))
                ShowHint(hover);
        }
        void ShowHint(int index){
            HideHint();
            if(!HasSelection||index<0||index>=buttons.Count||dragging)return;
            int h=U(index==18?68:44);
            int w=HintLabel.Measure(hintNames[index],hintKeys[index],uiScale);
            if(index==18)w=Math.Max(w,U(268));
            Rectangle area=Rectangle.Inflate(chromeBounds,-U(6),-U(6));
            w=Math.Min(w,area.Width);
            int x=Math.Max(area.Left,Math.Min(area.Right-w,buttons[index].Left+(buttons[index].Width-w)/2));
            int y=toolbar.Top-U(8)-h;
            if(y<area.Top)y=toolbar.Bottom+U(8);
            if(y+h>area.Bottom||w<=0)return;
            hintBounds=new Rectangle(x,y,w,h);hintIndex=index;
            Invalidate(Rectangle.Inflate(hintBounds,U(5),U(5)));
        }
        static string FillName(int hit){return hit==10?Strings.DarkFill:hit==11?Strings.WhiteFill:Strings.StrokeColor;}
        void PaintHint(Graphics g){
            int index=hintIndex;
            if(index==19&&privacyOpen&&privacyHover>=10){
                HintLabel.PaintBox(g,hintBounds,FillName(privacyHover),"",uiScale,true);
                return;
            }
            if(index<0||index>=hintNames.Length||dragging||paletteOpen||privacyOpen)return;
            HintLabel.PaintBox(g,hintBounds,hintNames[index],hintKeys[index],uiScale,true);
            if(index==18)using(Font body=Ui.Pixels(Ui.Caption*uiScale)){
                var line=new Rectangle(hintBounds.Left+U(14),hintBounds.Top+U(37),hintBounds.Width-U(28),U(21));
                TextRenderer.DrawText(g,Strings.RedactHint,body,line,Ui.Secondary,Ui.Line|TextFormatFlags.EndEllipsis);
            }
        }
        protected override void OnMouseLeave(EventArgs e){
            base.OnMouseLeave(e);
            if(closing)return;
            if(hover>=0){hover=-1;Invalidate(toolbar);}
            if(paletteHover>=0){paletteHover=-1;Invalidate(palette);}
            if(privacyHover>=0){privacyHover=-1;Invalidate(privacyPanel);}
            if(toolbarFocus<0)HideHint();
        }
    }
}

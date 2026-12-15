using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace LocalShot {
    public sealed partial class EditorForm : Form {
        internal readonly ShotDocument Document;
        private readonly ShotApp app;
        private readonly Rectangle desktop;
        private readonly bool preview;
        private readonly System.ComponentModel.IContainer menuComponents = new System.ComponentModel.Container();
        private ContextMenuStrip widthMenu,actionMenu;
        private Tool tool=Tool.Select;
        private Color ink;
        private float stroke,textSize;
        private float scale=1,uiScale=1;
        private PointF origin;
        private Rectangle toolbar,palette,chromeBounds;
        private int toolbarFocus=-1,popoverFocus=-1,pressedButton=-1;
        internal string CaptureHotkey {get{return app==null?new Preferences().Hotkey:app.Settings.Hotkey;}}
        private readonly List<Rectangle> buttons=new List<Rectangle>();
        private readonly string[] icons={"select","pen","line","arrow","rectangle","ellipse","marker","text","color","width","undo","redo","copy","save","pin","print","help","close","redact"};
        private readonly int[] toolbarOrder={0,1,2,3,4,5,6,7,18,8,9,10,11,12,13,14,15,16,17};
        private readonly Color[] colors=ColorMath.Presets;
        private int paletteHover=-1;
        private bool paletteOpen,spaceDown,dragging;
        private int hover=-1,gesture=-10;
        private Point anchor;
        private Rectangle before;
        private Mark pending;
        private TextBox textBox;
        private Point textAnchor;
        private string notice="";
        private bool closing;

        public EditorForm(ShotApp host,ShotDocument document,Rectangle sourceDesktop,Rectangle initial,bool verification) {
            app=host;Document=document;desktop=sourceDesktop;preview=verification;
            Preferences prefs=app==null?new Preferences():app.Settings;
            ink=Color.FromArgb(prefs.Ink);stroke=prefs.Stroke;textSize=prefs.TextSize;
            privacyMode=(PrivacyMode)prefs.RedactionMode;privacyStrength=prefs.RedactionStrength;privacyFill=prefs.RedactionFill;
            Text=Strings.EditorTitle;Icon=Brand.Icon;BackColor=Ui.Background;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;KeyPreview=true;ShowInTaskbar=false;TopMost=!preview;DoubleBuffered=true;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            if(!desktop.IsEmpty)Bounds=desktop;else Bounds=preview?new Rectangle(0,0,1200,800):Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
            Document.Selection=Geometry.Crop(initial,Document.Source.Size);
            RecalculateView();
            MouseWheel+=(s,e)=>{HideHint();if(tool==Tool.Redact){if(privacyMode!=PrivacyMode.Cover){privacyStrength=Math.Max(0,Math.Min(2,privacyStrength+(e.Delta>0?1:-1)));ApplyPrivacyOptions();}return;}if((ModifierKeys&Keys.Control)!=0)textSize=Math.Max(10,Math.Min(96,textSize+(e.Delta>0?2:-2)));else stroke=Math.Max(1,Math.Min(16,stroke+(e.Delta>0?1:-1)));notice=Strings.Width+stroke+Strings.TextSizeValue+textSize+" px";Invalidate();};
            hintTimer.Tick+=HoverElapsed;
            Deactivate+=(s,e)=>{HideHint();hover=-1;spaceDown=false;paletteOpen=false;privacyOpen=false;pressedButton=-1;Invalidate();};
        }
        private int U(float value){return (int)Math.Round(value*uiScale);}
        private bool HasSelection {get{return Document.Selection.Width>1&&Document.Selection.Height>1;}}
        private void RecalculateView(){
            if(!desktop.IsEmpty){scale=1;origin=PointF.Empty;}
            else {scale=Math.Min(1,Math.Min((ClientSize.Width-80f)/Document.Source.Width,(ClientSize.Height-170f)/Document.Source.Height));origin=new PointF((ClientSize.Width-Document.Source.Width*scale)/2,(ClientSize.Height-Document.Source.Height*scale)/2-15);}
            using(Graphics g=CreateGraphics())uiScale=Math.Max(1,Math.Min(2,g.DpiX/96f));
        }
        private Point ToImage(Point p){return Geometry.Clamp(new Point((int)Math.Floor((p.X-origin.X)/scale),(int)Math.Floor((p.Y-origin.Y)/scale)),new Rectangle(Point.Empty,Document.Source.Size));}
        private RectangleF ToView(Rectangle r){return new RectangleF(origin.X+r.X*scale,origin.Y+r.Y*scale,r.Width*scale,r.Height*scale);}
        private Point ToView(Point p){return new Point((int)(origin.X+p.X*scale),(int)(origin.Y+p.Y*scale));}
        private Rectangle ImageView{get{return Rectangle.Round(new RectangleF(origin.X,origin.Y,Document.Source.Width*scale,Document.Source.Height*scale));}}

        // A single source pass, with dimming limited to the area outside the crop.
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);Graphics g=e.Graphics;
            using(Brush background=new SolidBrush(Ui.Background))g.FillRectangle(background,e.ClipRectangle);
            g.InterpolationMode=scale<1?InterpolationMode.HighQualityBicubic:InterpolationMode.NearestNeighbor;
            if(scale==1)g.DrawImageUnscaled(Document.Source,(int)origin.X,(int)origin.Y);
            else g.DrawImage(Document.Source,new RectangleF(origin.X,origin.Y,Document.Source.Width*scale,Document.Source.Height*scale));
            RectangleF r=ToView(Document.Selection);
            using(Brush shade=new SolidBrush(Color.FromArgb(153,9,16,24))){
                if(HasSelection){
                    GraphicsState outside=g.Save();
                    g.SetClip(r,CombineMode.Exclude);g.FillRectangle(shade,e.ClipRectangle);g.Restore(outside);
                }else g.FillRectangle(shade,e.ClipRectangle);
            }
            if(HasSelection){
                if(r.IntersectsWith(e.ClipRectangle)){
                    GraphicsState saved=g.Save();g.SetClip(r,CombineMode.Intersect);
                    g.TranslateTransform(origin.X,origin.Y);g.ScaleTransform(scale,scale);
                    Document.PaintAnnotations(g,pending);g.Restore(saved);
                }
                using(Pen contrast=new Pen(Color.FromArgb(210,Ui.Background),3))g.DrawRectangle(contrast,r.X,r.Y,r.Width,r.Height);
                using(Pen edge=new Pen(Ui.Accent,1))g.DrawRectangle(edge,r.X,r.Y,r.Width,r.Height);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(!dragging||gesture!=-3)DrawHandles(g,r);
                if(!dragging)LayoutToolbar();
                DrawSelectionLabel(g,r);
                if(!dragging){
                    if(Rectangle.Inflate(toolbar,U(5),U(5)).IntersectsWith(e.ClipRectangle))DrawToolbar(g);
                    if(paletteOpen&&Rectangle.Inflate(palette,U(5),U(5)).IntersectsWith(e.ClipRectangle))DrawPalette(g);
                    if(privacyOpen&&Rectangle.Inflate(privacyPanel,U(5),U(5)).IntersectsWith(e.ClipRectangle))DrawPrivacyPanel(g);
                }
            }else{
                toolbar=Rectangle.Empty;buttons.Clear();
                DrawIntro(g);
            }
            if(HasSelection&&!dragging){DrawFooter(g);if(hintIndex>=0&&Rectangle.Inflate(hintBounds,U(5),U(5)).IntersectsWith(e.ClipRectangle))PaintHint(g);}
        }
        private void DrawIntro(Graphics g){
            Rectangle area=ClientRectangle;
            if(!preview){
                Rectangle screen=Screen.FromPoint(Cursor.Position).Bounds;
                screen.Location=PointToClient(screen.Location);area=Rectangle.Intersect(area,screen);
                if(area.IsEmpty)area=ClientRectangle;
            }
            int width=Math.Min(U(492),area.Width-U(24)),height=U(56);
            Rectangle panel=new Rectangle(area.Left+(area.Width-width)/2,area.Top+U(24),width,height);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Ui.FloatingSurface(g,panel,U(14),uiScale);
            Glyph.Draw(g,"capture",new RectangleF(panel.X+U(17),panel.Y+U(17),U(22),U(22)),Ui.Accent,2);
            using(Font title=Ui.Pixels(Ui.Section*uiScale,true))using(Font body=Ui.Pixels(Ui.Caption*uiScale)){
                TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g,Strings.SelectArea,title,new Rectangle(panel.X+U(52),panel.Y,Math.Min(width-U(60),U(145)),height),Ui.Text,flags);
                if(width>U(310))TextRenderer.DrawText(g,Strings.IntroKeys,body,new Rectangle(panel.X+U(196),panel.Y,width-U(218),height),Ui.Secondary,flags|TextFormatFlags.Right);
            }
        }
        private void DrawHandles(Graphics g,RectangleF r){
            using(Brush b=new SolidBrush(Ui.Accent))using(Pen p=new Pen(Ui.Background,1.4f*uiScale))foreach(PointF point in HandlePoints(r)){
                RectangleF h=new RectangleF(point.X-U(4),point.Y-U(4),U(8),U(8));g.FillEllipse(b,h);g.DrawEllipse(p,h);
            }
        }
        private PointF[] HandlePoints(RectangleF r){return new PointF[]{new PointF(r.Left,r.Top),new PointF(r.Left+r.Width/2,r.Top),new PointF(r.Right,r.Top),new PointF(r.Right,r.Top+r.Height/2),new PointF(r.Right,r.Bottom),new PointF(r.Left+r.Width/2,r.Bottom),new PointF(r.Left,r.Bottom),new PointF(r.Left,r.Top+r.Height/2)};}
        private void DrawSelectionLabel(Graphics g,RectangleF r){
            string label=Document.Selection.Width+" × "+Document.Selection.Height+" px";
            if(scale<.999f)label+="   ·   "+(int)Math.Round(scale*100)+"%";
            using(Font font=Ui.Pixels(Ui.Caption*uiScale,true)){
                Size size=TextRenderer.MeasureText(label,font);int x=Math.Max(U(8),Math.Min(ClientSize.Width-size.Width-U(24),(int)r.Left));int y=(int)r.Top-U(33);if(y<U(8))y=(int)r.Top+U(10);
                Rectangle box=new Rectangle(x,y,size.Width+U(20),U(27));
                if(!dragging&&box.IntersectsWith(Rectangle.Inflate(toolbar,U(4),U(4)))){
                    if(toolbar.Left-box.Width-U(10)>=chromeBounds.Left+U(4))box.X=toolbar.Left-box.Width-U(10);
                    else if(toolbar.Top>chromeBounds.Top+U(38))box.Y=toolbar.Top-U(35);
                    else box.Y=toolbar.Bottom+U(8);
                }
                if(!dragging&&(paletteOpen&&palette.IntersectsWith(box)||privacyOpen&&privacyPanel.IntersectsWith(box)))return;
                using(Brush b=new SolidBrush(Ui.Panel))Ui.Round(g,b,box,U(7));TextRenderer.DrawText(g,label,font,box,Ui.Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            }
        }
        private bool GroupStart(int i){return i==18||i==8||i==10||i==12||i==16;}
        private Rectangle ChromeViewport(){
            if(preview)return ClientRectangle;
            RectangleF selected=ToView(Document.Selection);
            Point center=PointToScreen(new Point((int)(selected.Left+selected.Width/2),(int)(selected.Top+selected.Height/2)));
            Rectangle monitor=Screen.FromPoint(center).Bounds;
            monitor.Location=PointToClient(monitor.Location);
            Rectangle intersection=Rectangle.Intersect(ClientRectangle,monitor);
            return intersection.Width>0&&intersection.Height>0?intersection:ClientRectangle;
        }
        private void LayoutToolbar(){
            LayoutToolbarWithin(ChromeViewport());
        }
        private void LayoutToolbarWithin(Rectangle viewport){
            chromeBounds=viewport;
            RectangleF r=ToView(Document.Selection);int button=U(40),pad=U(7),available=Math.Max(button+pad*2,chromeBounds.Width-U(16));
            int cx=pad,cy=pad,maxRight=0;
            buttons.Clear();for(int i=0;i<icons.Length;i++)buttons.Add(Rectangle.Empty);
            foreach(int i in toolbarOrder){
                int gap=GroupStart(i)&&cx>pad?U(10):0;
                if(cx+gap+button+pad>available){cx=pad;cy+=button;gap=0;}
                cx+=gap;buttons[i]=new Rectangle(cx,cy,button,button);cx+=button;maxRight=Math.Max(maxRight,cx);
            }
            int w=maxRight+pad,h=cy+button+pad;
            int x=Math.Max(chromeBounds.Left+U(8),Math.Min(chromeBounds.Right-w-U(8),(int)(r.Left+(r.Width-w)/2)));
            int y=(int)r.Bottom+U(12);
            if(y+h>chromeBounds.Bottom-U(48))y=(int)r.Top-h-U(12);
            y=Math.Max(chromeBounds.Top+U(8),Math.Min(chromeBounds.Bottom-h-U(8),y));
            // Leave room for the tallest hint when the toolbar wraps on short displays.
            int reserve=U(82);
            if(y-chromeBounds.Top<reserve&&chromeBounds.Bottom-y-h<reserve&&chromeBounds.Height>=reserve+h+U(8)){
                y=(y-chromeBounds.Top<chromeBounds.Bottom-y-h)?chromeBounds.Bottom-h-reserve:chromeBounds.Top+reserve;
            }
            toolbar=new Rectangle(x,y,w,h);
            for(int i=0;i<buttons.Count;i++){Rectangle b=buttons[i];b.Offset(x,y);buttons[i]=b;}
            palette=PopoverBounds(U(348),94f/348,buttons[8].X+button/2-U(174));
            LayoutPrivacyPanel();
        }
        private Rectangle PopoverBounds(int desiredWidth,float ratio,int x){
            Rectangle bounds=chromeBounds.IsEmpty?ClientRectangle:chromeBounds;
            int w=Math.Min(desiredWidth,bounds.Width-U(16)),h=(int)Math.Round(w*ratio);
            RectangleF selected=ToView(Document.Selection);
            bool toolbarBelow=toolbar.Top>=selected.Bottom;
            int y=toolbarBelow?toolbar.Bottom+U(8):toolbar.Top-h-U(8);
            if(y<bounds.Top+U(8)||y+h>bounds.Bottom-U(8))y=toolbarBelow?toolbar.Top-h-U(8):toolbar.Bottom+U(8);
            y=Math.Max(bounds.Top+U(8),Math.Min(bounds.Bottom-h-U(8),y));
            return new Rectangle(Math.Max(bounds.Left+U(8),Math.Min(bounds.Right-w-U(8),x)),y,w,h);
        }
        private void DrawToolbar(Graphics g){
            GraphicsState smooth=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            Ui.FloatingSurface(g,toolbar,U(14),uiScale);
            for(int i=0;i<buttons.Count;i++){
                Rectangle r=buttons[i];bool active=i<8&&i==(int)tool||i==18&&tool==Tool.Redact;bool enabled=!(i==10&&!Document.CanUndo)&&!(i==11&&!Document.CanRedo);
                if(GroupStart(i)&&r.X>toolbar.Left+U(8)&&buttons[Array.IndexOf(toolbarOrder,i)>0?toolbarOrder[Array.IndexOf(toolbarOrder,i)-1]:i].Y==r.Y)
                    using(Pen separator=new Pen(Ui.Border,1))g.DrawLine(separator,r.Left-U(5),r.Top+U(10),r.Left-U(5),r.Bottom-U(10));
                Rectangle target=Rectangle.Inflate(r,-U(2),-U(2));
                bool popup=i==8&&paletteOpen||i==9&&widthMenu!=null&&widthMenu.Visible;
                if(active||popup||hover==i||pressedButton==i){
                    Color fill=active?(pressedButton==i?Ui.AccentPressed:hover==i?Ui.AccentHover:Ui.Accent):popup?Ui.Active:pressedButton==i?Ui.Border:Ui.Hover;
                    using(Brush b=new SolidBrush(fill))Ui.Round(g,b,target,U(9));
                }
                if(toolbarFocus==i)Ui.Surface(g,Rectangle.Inflate(target,U(1),U(1)),U(10),Color.Empty,Ui.Text,U(2));
                Color c=i==8?ink:!enabled?Ui.Disabled:active?Ui.AccentForeground:i==12?Ui.Accent:i==17?Ui.Danger:Ui.Text;
                RectangleF icon=new RectangleF(r.X+U(9),r.Y+U(9),r.Width-U(18),r.Height-U(18));
                if(i==8)ColorSwatch.Draw(g,icon,ink,false,false,uiScale);else Glyph.Draw(g,icons[i],icon,c,1.95f);
            }
            g.Restore(smooth);
        }
        private void DrawPalette(Graphics g){
            GraphicsState state=g.Save();float ps=palette.Width/348f;g.TranslateTransform(palette.X,palette.Y);g.ScaleTransform(ps,ps);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            Ui.FloatingSurface(g,new RectangleF(0,0,348,94),Ui.PanelRadius,1);
            using(Font font=Ui.Pixels(Ui.Section,true))using(Brush b=new SolidBrush(Ui.Text))g.DrawString(Strings.StrokeColor,font,b,15,12);
            string previewColor=paletteHover==8?Strings.CustomColor:"#"+ColorMath.Hex(paletteHover>=0?colors[paletteHover]:ink);
            using(Font font=Ui.Pixels(Ui.Caption,true))
            using(Brush b=new SolidBrush(paletteHover<0?Ui.Secondary:Ui.Accent))
            using(var format=new StringFormat{Alignment=StringAlignment.Far})g.DrawString(previewColor,font,b,new PointF(333,14),format);
            for(int i=0;i<colors.Length;i++)ColorSwatch.Draw(g,new RectangleF(15+i*35,48,22,22),colors[i],colors[i].ToArgb()==ink.ToArgb(),paletteHover==i,1);
            using(Brush b=new SolidBrush(paletteHover==8?Ui.Hover:Ui.Elevated))Ui.Round(g,b,new RectangleF(299,43,33,33),7);
            if(popoverFocus>=0){
                if(popoverFocus==8)Ui.Surface(g,new RectangleF(299,43,33,33),7,Color.Empty,Ui.Text,2);
                else using(Pen focus=new Pen(Ui.Text,2))g.DrawEllipse(focus,10+popoverFocus*35,43,32,32);
            }
            using(Pen p=new Pen(paletteHover==8?Ui.Accent:Color.White,1.6f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,310,59.5f,321,59.5f);g.DrawLine(p,315.5f,54,315.5f,65);}
            g.Restore(state);
        }
        private int HitPalette(Point p){float ps=palette.Width/348f,x=(p.X-palette.X)/ps,y=(p.Y-palette.Y)/ps;if(y<40||y>79)return -1;for(int i=0;i<colors.Length;i++)if(Math.Abs(x-(26+i*35))<=15)return i;return x>=296&&x<=336?8:-1;}
        private void ChooseCustomColor(){
            paletteOpen=false;paletteHover=-1;HideHint();Invalidate();
            using(ColorPickerForm picker=new ColorPickerForm(ink)){
                // Capture uses a topmost editor. The custom dialog already has a handle,
                // so explicitly put it in the same window band before showing it modally.
                picker.TopMost=this.TopMost;
                if(picker.ShowDialog(this)==DialogResult.OK){ink=picker.SelectedColor;if(tool==Tool.Redact&&privacyFill==2)ApplyPrivacyOptions();}
            }
            Invalidate();
        }
        private void DrawFooter(Graphics g){
            DrawShortcutFooter(g);
        }
        private int HitHandle(Point p){
            if(!HasSelection)return -1;PointF[] points=HandlePoints(ToView(Document.Selection));for(int i=0;i<points.Length;i++)if(Math.Abs(p.X-points[i].X)<=U(7)&&Math.Abs(p.Y-points[i].Y)<=U(7))return i;return -1;
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);HideHint();notice="";
            if(e.Button==MouseButtons.Right){CommitText();ShowContext(e.Location);return;}
            if(e.Button!=MouseButtons.Left)return;
            if(textBox!=null)CommitText();
            if(privacyOpen&&privacyPanel.Contains(e.Location)){ClickPrivacy(e.Location);return;}
            if(paletteOpen&&palette.Contains(e.Location)){
                int i=HitPalette(e.Location);if(i>=0&&i<colors.Length){ink=colors[i];paletteOpen=false;if(tool==Tool.Redact&&privacyFill==2)ApplyPrivacyOptions();}else if(i==8)ChooseCustomColor();Invalidate();return;
            }
            if(HasSelection){for(int i=0;i<buttons.Count;i++)if(buttons[i].Contains(e.Location)){toolbarFocus=-1;pressedButton=i;ActivateButton(i);return;}}
            paletteOpen=false;privacyOpen=false;if(!ImageView.Contains(e.Location))return;
            Point p=ToImage(e.Location);anchor=p;before=Document.Selection;int handle=HitHandle(e.Location);
            if((ModifierKeys&Keys.Control)!=0)gesture=-2;
            else if(HasSelection&&(tool==Tool.Select||spaceDown)){
                if(handle>=0)gesture=handle;else if(Document.Selection.Contains(p))gesture=-1;else gesture=-2;
            }else if(!HasSelection)gesture=-2;
            else if(!Document.Selection.Contains(p))return;
            else if(tool==Tool.Text){StartText(p);return;}
            else {gesture=-3;if(tool==Tool.Redact)pending=NewPrivacyMark(p);else{pending=new Mark{Tool=tool,Color=ink,Width=stroke,TextSize=textSize};pending.Points.Add(p);}}
            if(gesture==-2)Document.Selection=new Rectangle(p,Size.Empty);
            dragging=true;Capture=true;HideHint();Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(dragging){Point p=ToImage(e.Location);
                if(gesture==-2){Point q=Constrain(anchor,p,false);Document.Selection=Rectangle.Round(Geometry.FromPoints(anchor,q));}
                else if(gesture==-1)Document.Selection=Geometry.Move(before,p.X-anchor.X,p.Y-anchor.Y,Document.Source.Size);
                else if(gesture>=0){int l=before.Left,r=before.Right,t=before.Top,b=before.Bottom;if(gesture==0||gesture==6||gesture==7)l=p.X;if(gesture==2||gesture==3||gesture==4)r=p.X+1;if(gesture==0||gesture==1||gesture==2)t=p.Y;if(gesture==4||gesture==5||gesture==6)b=p.Y+1;Document.Selection=Geometry.Crop(Rectangle.FromLTRB(Math.Min(l,r),Math.Min(t,b),Math.Max(l,r),Math.Max(t,b)),Document.Source.Size);}
                else if(pending!=null){p=Geometry.Clamp(p,Document.Selection);if(tool==Tool.Pen||tool==Tool.Marker){PointF last=pending.Points[pending.Points.Count-1];if(Math.Abs(last.X-p.X)+Math.Abs(last.Y-p.Y)>=1)pending.Points.Add(p);}else{Point q=Constrain(anchor,p,tool==Tool.Line||tool==Tool.Arrow);q=Geometry.Clamp(q,Document.Selection);if(pending.Points.Count==1)pending.Points.Add(q);else pending.Points[1]=q;}}
                Invalidate();return;
            }
            int previousSwatch=paletteHover,previousPrivacy=privacyHover;
            int hit=-1;if(HasSelection)for(int i=0;i<buttons.Count;i++)if(buttons[i].Contains(e.Location)){hit=i;break;}
            int swatch=paletteOpen&&palette.Contains(e.Location)?HitPalette(e.Location):-1;if(swatch!=paletteHover){paletteHover=swatch;Invalidate(palette);}
            int privateHit=privacyOpen&&privacyPanel.Contains(e.Location)?HitPrivacy(e.Location):-1;if(privateHit!=privacyHover){privacyHover=privateHit;Invalidate(privacyPanel);}
            if(hit!=hover){hover=hit;toolbarFocus=-1;HideHint();if(hit>=0&&!paletteOpen&&!privacyOpen)hintTimer.Start();Invalidate(toolbar);}
            if(previousSwatch!=swatch||previousPrivacy!=privateHit){
                HideHint();
                if(privateHit>=10&&privacyMode==PrivacyMode.Cover)hintTimer.Start();
            }
            if(hit>=0||swatch>=0||privateHit>=0)Cursor=Cursors.Hand;
            else if(spaceDown)Cursor=Cursors.SizeAll;
            else {int h=HasSelection&&tool==Tool.Select?HitHandle(e.Location):-1;if(h==0||h==4)Cursor=Cursors.SizeNWSE;else if(h==2||h==6)Cursor=Cursors.SizeNESW;else if(h==1||h==5)Cursor=Cursors.SizeNS;else if(h==3||h==7)Cursor=Cursors.SizeWE;else if(tool==Tool.Select&&HasSelection&&Document.Selection.Contains(ToImage(e.Location)))Cursor=Cursors.SizeAll;else Cursor=tool==Tool.Text?Cursors.IBeam:Cursors.Cross;}

        }
        private Point Constrain(Point a,Point b,bool line){
            if((ModifierKeys&Keys.Shift)==0)return b;float dx=b.X-a.X,dy=b.Y-a.Y;
            if(line){double angle=Math.Round(Math.Atan2(dy,dx)/(Math.PI/4))*(Math.PI/4);double len=Math.Sqrt(dx*dx+dy*dy);return new Point(a.X+(int)Math.Round(Math.Cos(angle)*len),a.Y+(int)Math.Round(Math.Sin(angle)*len));}
            int side=(int)Math.Min(Math.Abs(dx),Math.Abs(dy));return new Point(a.X+Math.Sign(dx)*side,a.Y+Math.Sign(dy)*side);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);pressedButton=-1;Invalidate();if(!dragging)return;dragging=false;Capture=false;
            if(pending!=null){if(pending.Tool==Tool.Pen||pending.Tool==Tool.Marker||pending.Points.Count>1){Document.Add(pending);if(pending.Tool==Tool.Redact)activePrivacy=pending;}else pending.Dispose();pending=null;}
            if(!HasSelection)Document.Selection=Rectangle.Empty;LayoutToolbar();Invalidate();
        }
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(dragging&&!Capture){dragging=false;if(pending!=null)pending.Dispose();pending=null;Invalidate();}}
        private void ActivateButton(int i){
            HideHint();CommitText();popoverFocus=-1;if(i<8){tool=(Tool)i;paletteOpen=false;privacyOpen=false;activePrivacy=null;notice="";Invalidate();return;}
            switch(i){
                case 8:privacyOpen=false;paletteOpen=!paletteOpen;paletteHover=-1;Invalidate();break;
                case 9:paletteOpen=false;privacyOpen=false;ShowWidthMenu();break;
                case 10:Document.Undo();Invalidate();break;
                case 11:Document.Redo();Invalidate();break;
                case 12:CopyShot();break;case 13:SaveShot(false);break;case 14:PinShot();break;case 15:PrintShot();break;
                case 16:pressedButton=-1;ShotApp.ShowHelp(this);break;case 17:Close();break;
                case 18:ChoosePrivacyTool();break;
            }
        }
        private void ShowWidthMenu(){
            if(widthMenu==null){
                // WinForms still uses the dropdown after Closed returns. Keep it owned by
                // the editor and reusable until the form is disposed, never dispose in Closed.
                widthMenu=Ui.Menu(menuComponents);
                widthMenu.Closed+=(s,e)=>{pressedButton=-1;Invalidate();};
                foreach(int value in new int[]{1,3,6,10}){int width=value;ToolStripMenuItem item=new ToolStripMenuItem(width+" px"){Tag=new MenuVisual{Stroke=width}};item.Click+=(s,e)=>{stroke=width;Invalidate();};widthMenu.Items.Add(item);}
                widthMenu.Items.Add(new ToolStripSeparator{Tag=new MenuVisual{Section=Strings.TextSize}});
                foreach(int value in new int[]{16,24,32,48}){int size=value;ToolStripMenuItem item=new ToolStripMenuItem(Strings.TextPrefix+size+" px");item.Click+=(s,e)=>{textSize=size;Invalidate();};widthMenu.Items.Add(item);}
            }
            int[] widths={1,3,6,10},sizes={16,24,32,48};
            for(int i=0;i<widths.Length;i++)((ToolStripMenuItem)widthMenu.Items[i]).Checked=stroke==widths[i];
            for(int i=0;i<sizes.Length;i++)((ToolStripMenuItem)widthMenu.Items[i+5]).Checked=textSize==sizes[i];
            var cell=buttons[9];
            widthMenu.Show(this,new Point(cell.X,toolbar.Bottom+U(6)));
            if(widthMenu.Visible){
                Rectangle bounds=chromeBounds;
                int left=Math.Max(bounds.Left,Math.Min(bounds.Right-widthMenu.Width,cell.Left+(cell.Width-widthMenu.Width)/2));
                int top=toolbar.Bottom+U(6);
                if(top+widthMenu.Height>bounds.Bottom)top=Math.Max(bounds.Top,toolbar.Top-widthMenu.Height-U(6));
                widthMenu.Location=PointToScreen(new Point(left,top));
            }
        }
        private void ShowContext(Point p){
            if(!HasSelection)return;
            if(actionMenu==null){
                actionMenu=Ui.Menu(menuComponents);actionMenu.Items.Add(Strings.CopyMenu,null,(s,e)=>CopyShot());actionMenu.Items.Add(Strings.SaveMenu,null,(s,e)=>SaveShot(false));actionMenu.Items.Add(Strings.QuickMenu,null,(s,e)=>SaveShot(true));actionMenu.Items.Add(Strings.PinMenu,null,(s,e)=>PinShot());actionMenu.Items.Add(Strings.PrintMenu,null,(s,e)=>PrintShot());actionMenu.Items.Add(new ToolStripSeparator());actionMenu.Items.Add(Strings.SelectAllMenu,null,(s,e)=>SelectAll());actionMenu.Items.Add(Strings.UndoMenu,null,(s,e)=>{Document.Undo();Invalidate();});actionMenu.Items.Add(Strings.CloseMenu,null,(s,e)=>Close());
                Brand.MenuIcons(actionMenu,"copy","save","quick","pin","print",null,"capture","undo","close");
            }
            paletteOpen=false;privacyOpen=false;actionMenu.Items[7].Enabled=Document.CanUndo;actionMenu.Show(this,p);Invalidate();
        }
        private void StartText(Point p){
            textAnchor=p;Point v=ToView(p);int w=Math.Max(U(60),Math.Min(U(420),(int)ToView(Document.Selection).Right-v.X));int h=Math.Max(U(32),Math.Min(U(120),(int)ToView(Document.Selection).Bottom-v.Y));
            textBox=new TextBox{Multiline=true,AcceptsReturn=true,WordWrap=false,BorderStyle=BorderStyle.FixedSingle,BackColor=Ui.Panel,ForeColor=ink,Font=new Font("Segoe UI",Math.Max(10,textSize*scale),FontStyle.Regular,GraphicsUnit.Pixel),Location=v,Size=new Size(w,h)};
            textBox.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){CancelText();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Enter&&!e.Shift){CommitText();e.SuppressKeyPress=true;}};
            textBox.LostFocus+=(s,e)=>{if(!closing)CommitText();};Controls.Add(textBox);textBox.Focus();
        }
        private void CancelText(){TextBox t=textBox;textBox=null;if(t!=null){Controls.Remove(t);t.Dispose();}Focus();Invalidate();}
        private void CommitText(){if(textBox==null)return;string value=textBox.Text;CancelText();if(!String.IsNullOrWhiteSpace(value)){Mark mark=new Mark{Tool=Tool.Text,Color=ink,Width=stroke,TextSize=textSize,Text=value};mark.Points.Add(textAnchor);Document.Add(mark);}Invalidate();}
        private void SelectAll(){CommitText();Document.Selection=new Rectangle(Point.Empty,Document.Source.Size);tool=Tool.Select;Invalidate();}
        private void ClearSelection(){CommitText();Document.Selection=Rectangle.Empty;tool=Tool.Select;paletteOpen=false;privacyOpen=false;activePrivacy=null;hover=-1;buttons.Clear();toolbar=Rectangle.Empty;HideHint();Invalidate();}
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key!=Keys.Tab&&key!=(Keys.Shift|Keys.Tab))HideHint();
            if(textBox!=null){if(key==(Keys.Control|Keys.S)){CommitText();SaveShot(false);return true;}return base.ProcessCmdKey(ref msg,key);}
            if(key==Keys.Escape){if(paletteOpen||privacyOpen){paletteOpen=false;privacyOpen=false;popoverFocus=-1;Invalidate();}else if(toolbarFocus>=0){toolbarFocus=-1;HideHint();Invalidate();}else Close();return true;}
            if(key==Keys.F1){ShotApp.ShowHelp(this);return true;}
            if(key==(Keys.Control|Keys.A)){SelectAll();return true;}
            if(key==Keys.Back){ClearSelection();return true;}
            if(!HasSelection)return base.ProcessCmdKey(ref msg,key);
            if(HandleChromeKey(key))return true;
            if(key==Keys.X){ChoosePrivacyTool();return true;}
            if(key==Keys.M&&tool==Tool.Redact){activePrivacy=null;privacyMode=(PrivacyMode)(((int)privacyMode+1)%3);privacyOpen=true;ApplyPrivacyOptions();return true;}
            if(key==(Keys.Control|Keys.C)||key==Keys.Enter){CopyShot();return true;}
            if(key==(Keys.Control|Keys.S)){SaveShot(false);return true;}
            if(key==(Keys.Control|Keys.Shift|Keys.S)){SaveShot(true);return true;}
            if(key==(Keys.Control|Keys.P)){PrintShot();return true;}
            if(key==(Keys.Control|Keys.D)){PinShot();return true;}
            if(key==(Keys.Control|Keys.Z)){Document.Undo();Invalidate();return true;}
            if(key==(Keys.Control|Keys.Y)||key==(Keys.Control|Keys.Shift|Keys.Z)){Document.Redo();Invalidate();return true;}
            if(key==Keys.Space){spaceDown=true;Cursor=Cursors.SizeAll;return true;}
            Keys plain=key&Keys.KeyCode;
            if((key&Keys.Control)==0&&(plain==Keys.Left||plain==Keys.Right||plain==Keys.Up||plain==Keys.Down)){
                int step=(key&Keys.Shift)!=0?10:1;Document.Selection=Geometry.Move(Document.Selection,plain==Keys.Left?-step:plain==Keys.Right?step:0,plain==Keys.Up?-step:plain==Keys.Down?step:0,Document.Source.Size);Invalidate();return true;
            }
            if((key&Keys.Modifiers)==0){switch(plain){case Keys.V:tool=Tool.Select;break;case Keys.B:tool=Tool.Pen;break;case Keys.L:tool=Tool.Line;break;case Keys.A:tool=Tool.Arrow;break;case Keys.R:tool=Tool.Rectangle;break;case Keys.O:tool=Tool.Ellipse;break;case Keys.H:tool=Tool.Marker;break;case Keys.T:tool=Tool.Text;break;default:return base.ProcessCmdKey(ref msg,key);}Invalidate();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnKeyUp(KeyEventArgs e){if(e.KeyCode==Keys.Space)spaceDown=false;base.OnKeyUp(e);}
        private void CopyShot(){CommitText();if(!HasSelection)return;try{using(Bitmap image=Document.Render())ShotApp.Copy(image);if(app!=null)app.Notify(Strings.Copied);Close();}catch(Exception ex){Ui.Alert(this,Strings.CopyError+ex.Message,"Kadr");}}
        public void SaveShot(bool quick){CommitText();if(!HasSelection||app==null)return;using(Bitmap image=Document.Render())if(app.Save(image,this,quick))Close();}
        private void PrintShot(){CommitText();if(!HasSelection)return;using(Bitmap image=Document.Render())if(ShotApp.Print(image,this))Close();}
        private void PinShot(){CommitText();if(!HasSelection)return;Bitmap image=Document.Render();PinForm pin=new PinForm(app,image);Point position=PointToScreen(Point.Round(ToView(Document.Selection).Location));pin.Location=position;pin.Show();Close();}
        protected override void OnFormClosed(FormClosedEventArgs e){
            closing=true;hintTimer.Dispose();if(app!=null){app.RememberRegion(Document.Selection,desktop);app.Settings.Ink=ink.ToArgb();app.Settings.Stroke=stroke;app.Settings.TextSize=textSize;app.Settings.RedactionMode=(int)privacyMode;app.Settings.RedactionStrength=privacyStrength;app.Settings.RedactionFill=privacyFill;app.Persist();}Document.Dispose();base.OnFormClosed(e);
        }
        protected override void Dispose(bool disposing){if(disposing){if(pending!=null){pending.Dispose();pending=null;}menuComponents.Dispose();if(!closing){closing=true;hintTimer.Dispose();Document.Dispose();}}base.Dispose(disposing);}

        // Exercise the real editor gestures against a generated image, without touching the user's desktop or clipboard.
        internal void VerifyGestures(){
            Point a=ToView(new Point(315,150)),b=ToView(new Point(1040,650));
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));
            if(Document.Selection!=new Rectangle(315,150,725,500))throw new Exception("Editor selection gesture failed");
            tool=Tool.Arrow;a=ToView(new Point(620,460));b=ToView(new Point(780,350));
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));
            if(Document.Marks.Count!=1||Document.Marks[0].Tool!=Tool.Arrow)throw new Exception("Editor annotation gesture failed");
            tool=Tool.Text;StartText(new Point(650,525));textBox.Text=Strings.SampleText;CommitText();if(Document.Marks.Count!=2)throw new Exception("Editor text commit failed");
            Document.Undo();if(Document.Marks.Count!=1||!Document.CanRedo)throw new Exception("Editor undo failed");Document.Redo();
            LayoutToolbar();if(!ClientRectangle.Contains(toolbar))throw new Exception("Toolbar extends outside viewport");
        }
        internal void VerifySelectionAndLayout(){
            tool=Tool.Select;Rectangle previous=Document.Selection;Point a=ToView(new Point(450,230)),b=ToView(new Point(470,240));
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));
            if(Document.Selection!=new Rectangle(previous.X+20,previous.Y+10,previous.Width,previous.Height))throw new Exception("Move selection gesture failed");
            Rectangle moved=Document.Selection;a=ToView(moved.Location);b=new Point(a.X-10,a.Y-10);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,a.X,a.Y,0));OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,b.X,b.Y,0));OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,b.X,b.Y,0));
            if(Document.Selection!=new Rectangle(moved.X-10,moved.Y-10,moved.Width+10,moved.Height+10))throw new Exception("Resize selection gesture failed");
            Document.Selection=previous;int count=Document.Marks.Count;StartText(new Point(380,400));textBox.Text="cancelled";CancelText();if(Document.Marks.Count!=count)throw new Exception("Text cancel added a mark");
            Size oldSize=ClientSize;float oldUiScale=uiScale;
            foreach(float dpi in new float[]{1,1.5f,2})foreach(Size size in new Size[]{new Size(1200,800),new Size(800,600),new Size(640,480)}){ClientSize=size;uiScale=dpi;LayoutToolbar();if(!ClientRectangle.Contains(toolbar))throw new Exception("Toolbar overflow at "+size+" / "+dpi);}
            ClientSize=oldSize;uiScale=oldUiScale;LayoutToolbar();
            ClearSelection();if(HasSelection||Document.Marks.Count!=count)throw new Exception("Reselecting should retain annotations");Document.Selection=previous;LayoutToolbar();
        }
    }

    public sealed class PinForm : Form {
        private readonly ShotApp app;private readonly Bitmap image;private Point drag;private bool moving;private double zoom=1;
        public PinForm(ShotApp host,Bitmap bitmap){
            app=host;image=bitmap;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;TopMost=true;ShowInTaskbar=false;DoubleBuffered=true;Text=Strings.PinnedTitle;Icon=Brand.Icon;BackColor=Ui.Background;AutoScaleMode=AutoScaleMode.None;
            zoom=Math.Min(1,Math.Min(850.0/image.Width,650.0/image.Height));ResizeImage();Cursor=Cursors.SizeAll;
            RefreshLanguage();
            MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){drag=e.Location;moving=true;Capture=true;}};MouseMove+=(s,e)=>{if(moving){Point p=PointToScreen(e.Location);Location=new Point(p.X-drag.X,p.Y-drag.Y);}};MouseUp+=(s,e)=>{moving=false;Capture=false;};MouseWheel+=(s,e)=>{zoom=Math.Max(.1,Math.Min(4,zoom*(e.Delta>0?1.1:1/1.1)));ResizeImage();};MouseDoubleClick+=(s,e)=>{zoom=Math.Abs(zoom-1)<.01?.5:1;ResizeImage();};
        }
        internal void RefreshLanguage(){
            Text=Strings.PinnedTitle;
            if(ContextMenuStrip!=null)ContextMenuStrip.Dispose();
            ContextMenuStrip menu=Ui.Menu();menu.Items.Add(Strings.CopyMenu,null,(s,e)=>Copy());menu.Items.Add(Strings.SaveAs,null,(s,e)=>{if(app!=null)app.Save(image,this,false);});menu.Items.Add(Strings.ZoomFull,null,(s,e)=>{zoom=1;ResizeImage();});menu.Items.Add(Strings.ZoomHalf,null,(s,e)=>{zoom=.5;ResizeImage();});menu.Items.Add(Strings.Opacity,null,(s,e)=>Opacity=.7);menu.Items.Add(Strings.Opaque,null,(s,e)=>Opacity=1);menu.Items.Add(Strings.CloseMenu,null,(s,e)=>Close());Brand.MenuIcons(menu,"copy","save","zoomIn","zoomOut","opacity","solid","close");ContextMenuStrip=menu;
        }
        private void ResizeImage(){ClientSize=new Size(Math.Max(24,(int)(image.Width*zoom)+4),Math.Max(24,(int)(image.Height*zoom)+4));Invalidate();}
        protected override void OnPaint(PaintEventArgs e){e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;e.Graphics.DrawImage(image,new Rectangle(2,2,ClientSize.Width-4,ClientSize.Height-4));using(Pen p=new Pen(Ui.Border,1))e.Graphics.DrawRectangle(p,0,0,ClientSize.Width-1,ClientSize.Height-1);using(Pen p=new Pen(Ui.Accent,1))e.Graphics.DrawRectangle(p,1,1,ClientSize.Width-3,ClientSize.Height-3);}
        private void Copy(){try{ShotApp.Copy(image);}catch(Exception ex){Ui.Alert(this,ex.Message,"Kadr");}}
        protected override bool ProcessCmdKey(ref Message msg,Keys key){if(key==Keys.Escape){Close();return true;}if(key==(Keys.Control|Keys.C)){Copy();return true;}return base.ProcessCmdKey(ref msg,key);}
        protected override void Dispose(bool disposing){if(disposing){image.Dispose();if(ContextMenuStrip!=null)ContextMenuStrip.Dispose();}base.Dispose(disposing);}
    }
}

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace LocalShot {
    public static class ColorMath {
        public static readonly Color[] Presets={Color.FromArgb(255,82,99),Color.FromArgb(255,153,59),Color.FromArgb(255,223,74),Color.FromArgb(49,214,141),Color.FromArgb(48,162,255),Color.FromArgb(167,125,255),Color.White,Color.FromArgb(22,25,31)};
        public static Color FromHsv(double hue,double saturation,double value){
            hue=((hue%360)+360)%360;saturation=Math.Max(0,Math.Min(1,saturation));value=Math.Max(0,Math.Min(1,value));
            double chroma=value*saturation,x=chroma*(1-Math.Abs((hue/60)%2-1)),m=value-chroma,r=0,g=0,b=0;
            if(hue<60){r=chroma;g=x;}else if(hue<120){r=x;g=chroma;}else if(hue<180){g=chroma;b=x;}else if(hue<240){g=x;b=chroma;}else if(hue<300){r=x;b=chroma;}else{r=chroma;b=x;}
            return Color.FromArgb((int)Math.Round((r+m)*255),(int)Math.Round((g+m)*255),(int)Math.Round((b+m)*255));
        }
        public static void ToHsv(Color color,out double hue,out double saturation,out double value){
            double max=Math.Max(color.R,Math.Max(color.G,color.B)),min=Math.Min(color.R,Math.Min(color.G,color.B));
            hue=color.GetHue();value=max/255;saturation=max==0?0:(max-min)/max;
        }
        public static string Hex(Color color){return color.R.ToString("X2")+color.G.ToString("X2")+color.B.ToString("X2");}
        public static bool TryHex(string text,out Color color){
            color=Color.Empty;text=text.Trim().TrimStart('#');int rgb;
            if(text.Length!=6||!Int32.TryParse(text,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))return false;
            color=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);return true;
        }
    }

    public static class ColorSwatch {
        public static void Draw(Graphics g,RectangleF bounds,Color color,bool selected,bool hovered,float scale){
            GraphicsState state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            if(selected||hovered){RectangleF ring=bounds;ring.Inflate(3.5f*scale,3.5f*scale);using(Pen p=new Pen(selected?Ui.Accent:Color.FromArgb(115,Ui.Secondary),(selected?1.6f:1.1f)*scale))g.DrawEllipse(p,ring);}
            using(Brush b=new SolidBrush(color))g.FillEllipse(b,bounds);
            // Only almost-black colors need an edge to remain visible on the dark surface.
            if(color.GetBrightness()<.16f)using(Pen p=new Pen(Color.FromArgb(75,Ui.Secondary),.9f*scale))g.DrawEllipse(p,bounds);
            if(selected){Color contrast=color.GetBrightness()>.55f?Ui.Background:Color.White;using(Pen p=new Pen(contrast,1.65f*scale)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;float x=bounds.X,y=bounds.Y,w=bounds.Width,h=bounds.Height;g.DrawLines(p,new PointF[]{new PointF(x+w*.28f,y+h*.51f),new PointF(x+w*.44f,y+h*.67f),new PointF(x+w*.73f,y+h*.35f)});}}
            g.Restore(state);
        }
    }

    public sealed class SaturationPlane : Control {
        public double Hue,Saturation,Value;
        public event EventHandler ColorChanged;
        public SaturationPlane(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);Cursor=Cursors.Cross;TabStop=true;}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;RectangleF r=new RectangleF(.5f,.5f,Width-1,Height-1);
            using(GraphicsPath path=Ui.RoundPath(r,10)){
                GraphicsState clip=g.Save();g.SetClip(path);
                using(LinearGradientBrush horizontal=new LinearGradientBrush(new Point(0,0),new Point(Math.Max(1,Width-1),0),Color.White,ColorMath.FromHsv(Hue,1,1)))g.FillRectangle(horizontal,ClientRectangle);
                using(LinearGradientBrush vertical=new LinearGradientBrush(new Point(0,0),new Point(0,Math.Max(1,Height-1)),Color.FromArgb(0,0,0,0),Color.Black))g.FillRectangle(vertical,ClientRectangle);
                g.Restore(clip);
                Ui.Surface(g,ClientRectangle,10,Color.Empty,Focused&&ShowFocusCues?Ui.Accent:Ui.Edge,Focused&&ShowFocusCues?2:1);
            }
            float x=(float)(Saturation*(Width-1)),y=(float)((1-Value)*(Height-1)),units=Math.Max(1,g.DpiX/96);
            using(Pen shadow=new Pen(Color.FromArgb(180,0,0,0),4*units))g.DrawEllipse(shadow,x-6*units,y-6*units,12*units,12*units);
            using(Pen cursor=new Pen(Color.White,2*units))g.DrawEllipse(cursor,x-6*units,y-6*units,12*units,12*units);
        }
        private void Pick(Point p){Saturation=Math.Max(0,Math.Min(1,p.X/(double)Math.Max(1,Width-1)));Value=1-Math.Max(0,Math.Min(1,p.Y/(double)Math.Max(1,Height-1)));Invalidate();if(ColorChanged!=null)ColorChanged(this,EventArgs.Empty);}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Pick(e.Location);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&(e.Button&MouseButtons.Left)!=0)Pick(e.Location);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)Capture=false;}
        protected override bool IsInputKey(Keys key){Keys k=key&Keys.KeyCode;return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){double step=e.Shift ? .1 : .01;if(e.KeyCode==Keys.Left)Saturation-=step;else if(e.KeyCode==Keys.Right)Saturation+=step;else if(e.KeyCode==Keys.Up)Value+=step;else if(e.KeyCode==Keys.Down)Value-=step;else{base.OnKeyDown(e);return;}Saturation=Math.Max(0,Math.Min(1,Saturation));Value=Math.Max(0,Math.Min(1,Value));Invalidate();if(ColorChanged!=null)ColorChanged(this,EventArgs.Empty);e.Handled=true;}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    public sealed class HueStrip : Control {
        public double Hue;
        public event EventHandler ColorChanged;
        public HueStrip(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);Cursor=Cursors.Hand;TabStop=true;}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float units=Math.Max(1,g.DpiX/96);g.ScaleTransform(units,units);RectangleF track=new RectangleF(7,Height/units/2f-5,Width/units-14,10);
            using(LinearGradientBrush gradient=new LinearGradientBrush(new PointF(track.Left,0),new PointF(track.Right,0),Color.Red,Color.Red)){
                gradient.InterpolationColors=new ColorBlend{Colors=new Color[]{Color.Red,Color.Yellow,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta,Color.Red},Positions=new float[]{0,1/6f,2/6f,3/6f,4/6f,5/6f,1}};Ui.Round(g,gradient,track,5);
            }
            float x=track.Left+(float)(Hue/360)*track.Width,y=Height/units/2f;
            using(Brush b=new SolidBrush(Ui.Panel))g.FillEllipse(b,x-10,y-10,20,20);
            using(Pen p=new Pen(Focused?Ui.Accent:Color.White,2))g.DrawEllipse(p,x-9,y-9,18,18);
            using(Brush b=new SolidBrush(ColorMath.FromHsv(Hue,1,1)))g.FillEllipse(b,x-5.5f,y-5.5f,11,11);
        }
        private void Pick(int x){float units;using(Graphics g=CreateGraphics())units=Math.Max(1,g.DpiX/96);Hue=Math.Max(0,Math.Min(359.999,((x-7*units)/(double)Math.Max(1,Width-14*units))*360));Invalidate();if(ColorChanged!=null)ColorChanged(this,EventArgs.Empty);}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Pick(e.X);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&(e.Button&MouseButtons.Left)!=0)Pick(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)Capture=false;}
        protected override bool IsInputKey(Keys key){Keys k=key&Keys.KeyCode;return k==Keys.Left||k==Keys.Right||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode!=Keys.Left&&e.KeyCode!=Keys.Right){base.OnKeyDown(e);return;}Hue=(Hue+(e.KeyCode==Keys.Left?-1:1)*(e.Shift?10:1)+360)%360;Invalidate();if(ColorChanged!=null)ColorChanged(this,EventArgs.Empty);e.Handled=true;}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    public sealed class ColorPickerForm : Form {
        private readonly Color original;
        private Color selected;
        private readonly SaturationPlane plane;
        private readonly HueStrip hue;
        private readonly TextBox hex;
        private readonly TextBox[] rgb=new TextBox[3];
        private readonly Button apply;
        private bool updating,dragging;
        private Point dragOffset;
        private int hovered=-1,hotField=-1;
        private bool hotClose;
        readonly HintLabel hints;
        private TextBox invalidField;
        private string validation="";
        private float factor=1;
        public Color SelectedColor{get{return selected;}}
        private RectangleF Box(float x,float y,float w,float h){return new RectangleF(x*factor,y*factor,w*factor,h*factor);}
        public ColorPickerForm(Color initial){
            original=selected=initial;Ui.Style(this);AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;Text=Strings.ColorTitle;DoubleBuffered=true;
            using(Graphics g=CreateGraphics())factor=Math.Max(1,Math.Min(2,g.DpiX/96));
            Rectangle screen=Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;factor=Math.Max(.65f,Math.Min(factor,Math.Min((screen.Width-32)/440f,(screen.Height-32)/608f)));
            ClientSize=new Size((int)(440*factor),(int)(608*factor));StartPosition=FormStartPosition.Manual;Location=new Point(screen.X+(screen.Width-Width)/2,screen.Y+(screen.Height-Height)/2);
            using(GraphicsPath path=Ui.RoundPath(new RectangleF(0,0,Width,Height),16*factor))Region=new Region(path);
            plane=new SaturationPlane{Bounds=Rectangle.Round(Box(24,104,392,208)),TabIndex=0};plane.ColorChanged+=(s,e)=>FromControls();Controls.Add(plane);
            hue=new HueStrip{Bounds=Rectangle.Round(Box(17,328,406,28)),BackColor=Ui.Background,TabIndex=1};hue.ColorChanged+=(s,e)=>{plane.Hue=hue.Hue;plane.Invalidate();FromControls();};Controls.Add(hue);
            hex=Field(132,402,92,7,2);hex.CharacterCasing=CharacterCasing.Upper;hex.TextChanged+=(s,e)=>FieldsChanged(hex);Controls.Add(hex);
            for(int i=0;i<rgb.Length;i++){TextBox field=Field(253+i*57,402,38,3,3+i);rgb[i]=field;field.TextChanged+=(s,e)=>FieldsChanged(field);Controls.Add(field);}
            Button cancel=Ui.Button(Strings.Cancel,(int)(24*factor),(int)(542*factor),(int)(128*factor),(int)(42*factor),false);cancel.DialogResult=DialogResult.Cancel;cancel.TabIndex=6;Controls.Add(cancel);CancelButton=cancel;
            apply=Ui.Button(Strings.UseColor,(int)(166*factor),(int)(542*factor),(int)(250*factor),(int)(42*factor),true);apply.TabIndex=7;apply.Click+=(s,e)=>{if(validation.Length==0){DialogResult=DialogResult.OK;Close();}};Controls.Add(apply);AcceptButton=apply;
            hints=new HintLabel(this,new Rectangle(218,13,158,44),440);
            SetColor(initial,null);
        }
        private TextBox Field(int x,int y,int width,int max,int tab){
            TextBox field=new TextBox{Bounds=Rectangle.Round(Box(x,y,width,24)),BorderStyle=BorderStyle.None,BackColor=Ui.Panel,ForeColor=Ui.Text,Font=Ui.Pixels(Ui.Body*factor),MaxLength=max,TabIndex=tab};
            field.AccessibleName=new[]{"HEX",Strings.Red,Strings.Green,Strings.Blue}[tab-2];
            field.MouseEnter+=(s,e)=>SetHotField(tab-2);field.MouseLeave+=(s,e)=>SetHotField(-1);
            field.GotFocus+=(s,e)=>Invalidate();field.LostFocus+=(s,e)=>Invalidate();return field;
        }
        private void FromControls(){if(updating)return;SetColor(ColorMath.FromHsv(plane.Hue,plane.Saturation,plane.Value),null,true);}
        private void SetColor(Color color,TextBox skip,bool keepHsv){
            selected=Color.FromArgb(255,color);updating=true;
            try{
                if(!keepHsv){double h,s,v;ColorMath.ToHsv(selected,out h,out s,out v);if(s>0)plane.Hue=h;plane.Saturation=s;plane.Value=v;hue.Hue=plane.Hue;}
                if(hex!=skip)hex.Text=ColorMath.Hex(selected);
                byte[] values={selected.R,selected.G,selected.B};for(int i=0;i<3;i++)if(rgb[i]!=skip)rgb[i].Text=values[i].ToString(CultureInfo.InvariantCulture);
                validation="";invalidField=null;apply.Enabled=true;plane.Invalidate();hue.Invalidate();Invalidate();
            }finally{updating=false;}
        }
        private void SetColor(Color color,TextBox skip){SetColor(color,skip,false);}
        private void FieldsChanged(TextBox source){
            if(updating)return;Color color;invalidField=source;
            if(source==hex){if(!ColorMath.TryHex(hex.Text,out color)){Invalid(Strings.HexError);return;}}
            else{int[] values=new int[3];for(int i=0;i<3;i++)if(!Int32.TryParse(rgb[i].Text,out values[i])||values[i]<0||values[i]>255){invalidField=rgb[i];Invalid(Strings.RgbError);return;}color=Color.FromArgb(values[0],values[1],values[2]);}
            SetColor(color,source);
        }
        private void Invalid(string text){validation=text;apply.Enabled=false;Invalidate();}
        private void TextAt(Graphics g,string text,float x,float y,float pixels,Color color,bool bold){using(Font f=Ui.Pixels(pixels,bold))using(Brush b=new SolidBrush(color))g.DrawString(text,f,b,new PointF(x,y));}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);Graphics g=e.Graphics;g.Clear(Ui.Background);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.ScaleTransform(factor,factor);
            TextAt(g,Strings.StrokeColor,21,17,Ui.Title,Ui.Text,true);
            TextAt(g,"#"+ColorMath.Hex(selected),22,56,Ui.Body,Ui.Accent,true);
            if(hotClose)Ui.Surface(g,new RectangleF(382,16,38,38),8,Ui.Hover,Color.Empty);
            Glyph.Draw(g,"close",new RectangleF(391,25,20,20),hotClose?Ui.Text:Ui.Secondary,1.8f);
            using(Brush surface=new SolidBrush(Ui.Panel))Ui.Round(g,surface,new RectangleF(24,394,88,36),9);
            using(GraphicsPath clip=Ui.RoundPath(new RectangleF(24,394,88,36),9)){
                GraphicsState saved=g.Save();g.SetClip(clip);using(Brush oldColor=new SolidBrush(original))g.FillRectangle(oldColor,24,394,44,36);using(Brush newColor=new SolidBrush(selected))g.FillRectangle(newColor,68,394,44,36);g.Restore(saved);
            }
            TextAt(g,Strings.BeforeAfter,23,436,Ui.Caption,Ui.Secondary,false);TextAt(g,"HEX",123,370,Ui.Caption,Ui.Secondary,true);
            TextAt(g,"R",246,370,Ui.Caption,Ui.Secondary,true);TextAt(g,"G",303,370,Ui.Caption,Ui.Secondary,true);TextAt(g,"B",360,370,Ui.Caption,Ui.Secondary,true);
            RectangleF[] fields={new RectangleF(124,394,108,36),new RectangleF(246,394,50,36),new RectangleF(303,394,50,36),new RectangleF(360,394,56,36)};
            for(int i=0;i<fields.Length;i++){
                TextBox input=i==0?hex:rgb[i-1];
                Color edge=invalidField==input?Ui.Danger:input.Focused?Ui.Accent:i==hotField?Ui.HotEdge:Ui.Edge;
                Ui.Surface(g,fields[i],Ui.ControlRadius,Ui.Panel,edge,input.Focused||invalidField==input?2:1);
            }
            if(validation.Length>0)TextAt(g,validation,123,436,Ui.Caption,Color.FromArgb(255,144,157),false);
            TextAt(g,Strings.Palette,22,461,Ui.Body,Ui.Text,true);
            if(hovered>=0)TextAt(g,"#"+ColorMath.Hex(ColorMath.Presets[hovered]),353,461,Ui.Body,Ui.Secondary,true);
            for(int i=0;i<ColorMath.Presets.Length;i++)ColorSwatch.Draw(g,new RectangleF(27+i*51,494,22,22),ColorMath.Presets[i],ColorMath.Presets[i].ToArgb()==selected.ToArgb(),hovered==i,1);
        }
        private void SetHotField(int index){if(hotField!=index){hotField=index;Invalidate(Rectangle.Ceiling(Box(121,390,300,45)));}}
        private int HitPreset(Point point){float x=point.X/factor,y=point.Y/factor;if(y<486||y>524)return -1;for(int i=0;i<8;i++)if(Math.Abs(x-(38+i*51))<=17)return i;return -1;}
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);hints.Dismiss();if(e.Button!=MouseButtons.Left)return;float x=e.X/factor,y=e.Y/factor;
            if(x>=382&&x<=424&&y>=12&&y<=58){DialogResult=DialogResult.Cancel;Close();return;}
            if(hotField>=0){(hotField==0?hex:rgb[hotField-1]).Focus();return;}
            int swatch=HitPreset(e.Location);if(swatch>=0){SetColor(ColorMath.Presets[swatch],null);return;}
            if(y<90){dragOffset=e.Location;dragging=true;Capture=true;}
        }
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging){Point p=PointToScreen(e.Location);Location=new Point(p.X-dragOffset.X,p.Y-dragOffset.Y);return;}bool overClose=Box(382,12,42,46).Contains(e.Location);
            if(overClose!=hotClose){hotClose=overClose;
                if(hotClose)hints.Schedule(Strings.Close,"Esc");
                else hints.Dismiss();Invalidate(Rectangle.Ceiling(Box(382,12,42,46)));}
            SetHotField(e.Y<394*factor||e.Y>430*factor?-1:Box(124,394,108,36).Contains(e.Location)?0:Box(246,394,50,36).Contains(e.Location)?1:Box(303,394,50,36).Contains(e.Location)?2:Box(360,394,56,36).Contains(e.Location)?3:-1);
            int hit=HitPreset(e.Location);if(hit!=hovered){
                hovered=hit;
                Invalidate(Rectangle.Ceiling(Box(16,458,410,70)));
            }Cursor=hit>=0||Box(382,12,42,46).Contains(e.Location)?Cursors.Hand:Cursors.Default;}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hints.Dismiss();hovered=-1;hotClose=false;hotField=-1;Invalidate();}
    }
}

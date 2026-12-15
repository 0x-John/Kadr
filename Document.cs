using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace LocalShot {
    public enum Tool { Select, Pen, Line, Arrow, Rectangle, Ellipse, Marker, Text, Redact }

    public sealed class Mark : IDisposable {
        public Tool Tool;
        public Color Color;
        public float Width;
        public float TextSize = 24;
        public string Text = "";
        public List<PointF> Points = new List<PointF>();
        public PrivacyMode Privacy=PrivacyMode.Cover;
        public int Strength=2;
        private Bitmap privacyCache;
        private Rectangle cachedArea;
        private PrivacyMode cachedMode;
        private int cachedStrength;
        public Rectangle PrivacyBounds {
            get{if(Points.Count<2)return Rectangle.Empty;PointF a=Points[0],b=Points[Points.Count-1];return Rectangle.FromLTRB((int)Math.Floor(Math.Min(a.X,b.X)),(int)Math.Floor(Math.Min(a.Y,b.Y)),(int)Math.Floor(Math.Max(a.X,b.X))+1,(int)Math.Floor(Math.Max(a.Y,b.Y))+1);}
        }
        internal void PaintPrivacy(Graphics g,Bitmap source){
            Rectangle area=Geometry.Crop(PrivacyBounds,source.Size);if(area.Width<1||area.Height<1)return;
            GraphicsState saved=g.Save();
            try{
                if(Privacy==PrivacyMode.Cover){
                    // Opaque integer bounds deliberately have no soft/transparent edge.
                    g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.Default;g.CompositingMode=CompositingMode.SourceCopy;
                    using(Brush fill=new SolidBrush(Color.FromArgb(255,Color)))g.FillRectangle(fill,area);
                }else{
                    if(privacyCache==null||cachedArea!=area||cachedMode!=Privacy||cachedStrength!=Strength){Dispose();privacyCache=PrivacyEffects.Create(source,area,Privacy,Strength);cachedArea=area;cachedMode=Privacy;cachedStrength=Strength;}
                    g.InterpolationMode=Privacy==PrivacyMode.Pixelate?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
                    // Clamp texture sampling so no translucent fringe exposes source pixels.
                    using(ImageAttributes attributes=new ImageAttributes()){attributes.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(privacyCache,area,0,0,privacyCache.Width,privacyCache.Height,GraphicsUnit.Pixel,attributes);}
                }
            }finally{g.Restore(saved);}
        }
        public void Dispose(){if(privacyCache!=null){privacyCache.Dispose();privacyCache=null;}}
        public void Paint(Graphics g) {
            if (Points.Count == 0) return;
            PointF a = Points[0], b = Points[Points.Count - 1];
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(Color, Width)) {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (Tool == Tool.Pen || Tool == Tool.Marker) {
                    if (Tool == Tool.Marker) { pen.Color = Color.FromArgb(85, Color); pen.Width = Math.Max(14, Width * 6); pen.StartCap = pen.EndCap = LineCap.Flat; }
                    if (Points.Count > 1) g.DrawLines(pen, Points.ToArray());
                    else using (Brush brush = new SolidBrush(pen.Color)) g.FillEllipse(brush, a.X - pen.Width / 2, a.Y - pen.Width / 2, pen.Width, pen.Width);
                } else if (Tool == Tool.Line) g.DrawLine(pen, a, b);
                else if (Tool == Tool.Arrow) {
                    double angle = Math.Atan2(b.Y - a.Y, b.X - a.X);
                    float length = Math.Min(Math.Max(13, Width * 4), (float)Math.Sqrt((b.X-a.X)*(b.X-a.X)+(b.Y-a.Y)*(b.Y-a.Y)) * .7f);
                    float wing = length * .48f;
                    PointF shaftEnd = new PointF(b.X - (float)Math.Cos(angle) * length * .65f, b.Y - (float)Math.Sin(angle) * length * .65f);
                    g.DrawLine(pen, a, shaftEnd);
                    PointF left = new PointF(b.X - (float)Math.Cos(angle)*length - (float)Math.Sin(angle)*wing, b.Y - (float)Math.Sin(angle)*length + (float)Math.Cos(angle)*wing);
                    PointF right = new PointF(b.X - (float)Math.Cos(angle)*length + (float)Math.Sin(angle)*wing, b.Y - (float)Math.Sin(angle)*length - (float)Math.Cos(angle)*wing);
                    using (Brush brush = new SolidBrush(Color)) g.FillPolygon(brush, new PointF[] { b, left, right });
                } else if (Tool == Tool.Rectangle || Tool == Tool.Ellipse) {
                    RectangleF r = Geometry.FromPoints(a,b);
                    if (r.Width > 0 && r.Height > 0) {
                        if (Tool == Tool.Rectangle) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                        else g.DrawEllipse(pen, r);
                    }
                } else if (Tool == Tool.Text && !String.IsNullOrWhiteSpace(Text)) {
                    using (Font font = new Font("Segoe UI", TextSize, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush brush = new SolidBrush(Color))
                    using (StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone()) {
                        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                        g.DrawString(Text, font, brush, a, format);
                    }
                }
            }
        }
    }

    public static class Geometry {
        public static RectangleF FromPoints(PointF a, PointF b) { return new RectangleF(Math.Min(a.X,b.X), Math.Min(a.Y,b.Y), Math.Abs(a.X-b.X), Math.Abs(a.Y-b.Y)); }
        public static Rectangle Crop(Rectangle r, Size size) { return Rectangle.Intersect(new Rectangle(Point.Empty,size), r); }
        public static Point Clamp(Point p, Rectangle r) { return new Point(Math.Max(r.Left,Math.Min(r.Right-1,p.X)),Math.Max(r.Top,Math.Min(r.Bottom-1,p.Y))); }
        public static Rectangle Move(Rectangle r, int dx, int dy, Size size) { r.X = Math.Max(0,Math.Min(size.Width-r.Width,r.X+dx)); r.Y = Math.Max(0,Math.Min(size.Height-r.Height,r.Y+dy)); return r; }
    }

    public sealed class ShotDocument : IDisposable {
        public readonly Bitmap Source;
        public readonly List<Mark> Marks = new List<Mark>();
        private readonly Stack<Mark> redo = new Stack<Mark>();
        public Rectangle Selection;
        public ShotDocument(Bitmap image) { Source = image; }
        public bool CanUndo { get { return Marks.Count > 0; } }
        public bool CanRedo { get { return redo.Count > 0; } }
        public void Add(Mark mark) { Marks.Add(mark);foreach(Mark old in redo)old.Dispose();redo.Clear(); }
        public void Undo() { if (CanUndo) { redo.Push(Marks[Marks.Count-1]); Marks.RemoveAt(Marks.Count-1); } }
        public void Redo() { if (CanRedo) Marks.Add(redo.Pop()); }
        public Bitmap Render() {
            Rectangle crop = Geometry.Crop(Selection, Source.Size);
            if (crop.Width < 1 || crop.Height < 1) throw new InvalidOperationException(Strings.NoSelection);
            Bitmap result = new Bitmap(crop.Width, crop.Height, PixelFormat.Format32bppArgb);
            result.SetResolution(96,96);
            using (Graphics g = Graphics.FromImage(result)) {
                g.DrawImage(Source, new Rectangle(0,0,crop.Width,crop.Height), crop, GraphicsUnit.Pixel);
                g.TranslateTransform(-crop.X,-crop.Y);
                PaintAnnotations(g,null);
            }
            return result;
        }
        public void PaintAnnotations(Graphics g,Mark pending){
            foreach(Mark mark in Marks)if(mark.Tool!=Tool.Redact)mark.Paint(g);
            if(pending!=null&&pending.Tool!=Tool.Redact)pending.Paint(g);
            // Privacy areas stay above annotations; opaque covers also win over a later
            // overlapping blur/pixelation, so those effects cannot reveal a covered area.
            for(int pass=0;pass<2;pass++){
                foreach(Mark mark in Marks)if(mark.Tool==Tool.Redact&&(mark.Privacy==PrivacyMode.Cover)==(pass==1))mark.PaintPrivacy(g,Source);
                if(pending!=null&&pending.Tool==Tool.Redact&&(pending.Privacy==PrivacyMode.Cover)==(pass==1))pending.PaintPrivacy(g,Source);
            }
        }
        public void Dispose() { foreach(Mark mark in Marks)mark.Dispose();foreach(Mark mark in redo)mark.Dispose();Source.Dispose(); }
    }

    [DataContract]
    public sealed class Preferences {
        [DataMember] public string Language=Strings.DefaultLanguage;
        [DataMember] public int AccentIndex;
        [DataMember] public string Hotkey = "PrintScreen";
        [DataMember] public string SaveFolder = "";
        [DataMember] public string Extension = ".png";
        [DataMember] public int Ink = unchecked((int)0xFFFF5263);
        [DataMember] public float Stroke = 3;
        [DataMember] public float TextSize = 24;
        [DataMember] public bool OpenFolderAfterSave;
        [DataMember] public bool CaptureCursor;
        [DataMember] public int RedactionMode;
        [DataMember] public int RedactionStrength=2;
        [DataMember] public int RedactionFill;
        [OnDeserializing] private void SetNewDefaults(StreamingContext context){Language="ru";RedactionStrength=2;}
        public static string DirectoryPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LocalShot"); } }
        public static string FilePath { get { return Path.Combine(DirectoryPath,"settings.json"); } }
        public static Preferences Load() {
            Preferences p = null;
            try { using (FileStream f = File.OpenRead(FilePath)) p = (Preferences)new DataContractJsonSerializer(typeof(Preferences)).ReadObject(f); } catch { }
            if (p == null) p = new Preferences();
            if(p.Language!="ru"&&p.Language!="en")p.Language=Strings.DefaultLanguage;
            if(p.AccentIndex<0||p.AccentIndex>=Ui.Accents.Length)p.AccentIndex=0;
            if (String.IsNullOrWhiteSpace(p.SaveFolder)) p.SaveFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Kadr");
            if (p.Hotkey != "PrintScreen" && p.Hotkey != "Ctrl+Shift+S" && p.Hotkey != "Ctrl+Alt+S") p.Hotkey = "PrintScreen";
            if (p.Extension != ".png" && p.Extension != ".jpg" && p.Extension != ".bmp") p.Extension = ".png";
            if (p.Stroke < 1 || p.Stroke > 16) p.Stroke = 3;
            if (p.TextSize < 10 || p.TextSize > 96) p.TextSize = 24;
            if(p.RedactionMode<0||p.RedactionMode>2)p.RedactionMode=0;
            if(p.RedactionStrength<0||p.RedactionStrength>2)p.RedactionStrength=2;
            if(p.RedactionFill<0||p.RedactionFill>2)p.RedactionFill=0;
            if (Color.FromArgb(p.Ink).A != 255) p.Ink = Color.FromArgb(255,82,99).ToArgb();
            return p;
        }
        public void Save() {
            Directory.CreateDirectory(DirectoryPath);
            string temp = FilePath + ".tmp";
            using (FileStream f = File.Create(temp)) new DataContractJsonSerializer(typeof(Preferences)).WriteObject(f,this);
            if (File.Exists(FilePath)) File.Replace(temp,FilePath,null);
            else File.Move(temp,FilePath);
        }
    }

    public static class ImageFiles {
        public static void Write(Bitmap image, string path) {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            Directory.CreateDirectory(directory);
            // Write beside the destination, then replace atomically. A failed encode cannot destroy an existing screenshot.
            string temp = Path.Combine(directory,".localshot-" + Guid.NewGuid().ToString("N") + ".tmp");
            try {
                if (ext == ".jpg" || ext == ".jpeg") {
                    ImageCodecInfo codec = Array.Find(ImageCodecInfo.GetImageEncoders(), c => c.MimeType == "image/jpeg");
                    using (Bitmap flattened = new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb))
                    using (Graphics g = Graphics.FromImage(flattened))
                    using (EncoderParameters settings = new EncoderParameters(1)) {
                        g.Clear(Color.White); g.DrawImageUnscaled(image,0,0);
                        settings.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,95L);
                        flattened.Save(temp,codec,settings);
                    }
                } else image.Save(temp,ext == ".bmp" ? ImageFormat.Bmp : ImageFormat.Png);
                if (File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public static string NewName(string extension) { return Strings.FilePrefix + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff") + extension; }
        public static Bitmap LoadUnlocked(string path) {
            using (Image original = Image.FromFile(path)) {
                if (Array.IndexOf(original.PropertyIdList,0x0112) >= 0) {
                    int orientation = original.GetPropertyItem(0x0112).Value[0];
                    RotateFlipType[] rotations = { RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipX,RotateFlipType.Rotate180FlipNone,RotateFlipType.Rotate180FlipX,RotateFlipType.Rotate90FlipX,RotateFlipType.Rotate90FlipNone,RotateFlipType.Rotate270FlipX,RotateFlipType.Rotate270FlipNone };
                    if (orientation >= 1 && orientation <= 8) original.RotateFlip(rotations[orientation]);
                }
                return new Bitmap(original);
            }
        }
    }
}

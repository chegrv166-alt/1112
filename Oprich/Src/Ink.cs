using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Oprich
{
    public class Symbol
    {
        public string Key, Path;
        public double Fill, Stroke, Angle;
        public bool Accent;
        internal Geometry Shape;
    }
    sealed partial class Board : FrameworkElement
    {
        const int Gold = 0xe3bd79, Fine = 0xb99c71, Light = 0xf6e6c6, Paper = 0xe1d0b1, Muted = 0xbfae92,
            Shadow = 0x100d0a, Dark = 0x1b1713, Edge = 0x6a5132, Good = 0xc3dba2, Bad = 0xf1ba85, Red = 0xfe886f;
        static readonly string[] Stats = { "Доверие царя", "Церковь", "Войско", "Скрытность", "Жертвы" };
        static readonly string[] Signs = { "crown", "church", "army", "eye", "blood" };
        static readonly string[] Warnings = {
            "Потеряешь доверие Ивана — попадёшь в опалу.", "Если церковь отступится от тебя, митрополит предаст тебя анафеме.",
            "Если войску не хватит сил, рубеж падёт.", "Чем лучше скрытность, тем меньше у царя оснований подозревать тебя.",
            "Первое число показывает, сколько имён внесено в книгу. Второе — сколько нужно для обряда."
        };
        static readonly string[] Grades={"Плохо","Нормально","Хорошо","Замечательно"};
        static readonly int[] GradeColors={Bad,Paper,Good,Gold};
        string Standing(int i,int value) { return i==4 ? value+" / "+game.Book.Goal : Grades[game.Grade(i,value)]; }
        int StandingColor(int i,int value) { return i==4 ? (value>=game.Book.Goal?Gold:Light) : GradeColors[game.Grade(i,value)]; }
        static string Arrow(int i,int change)
        {
            if(i==4 && change!=0)return change>0?"+"+change:change.ToString();
            int dir=Game.Direction(i,change);
            return dir>0?"↑":dir<0?"↓":"—";
        }
        static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
        static readonly Typeface[] Faces = {
            new Typeface("Georgia"), new Typeface(new FontFamily("Georgia"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            new Typeface("Segoe UI"), new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal)
        };
        readonly Dictionary<string,BitmapSource> images = new Dictionary<string,BitmapSource>();
        readonly Dictionary<string,List<Symbol>> symbols = new Dictionary<string,List<Symbol>>();
        readonly Dictionary<int,SolidColorBrush> colors = new Dictionary<int,SolidColorBrush>();
        DrawingContext g;
        double W, H, scale, left, top;
        static string Word(int n, string a, string b, string c)
        {
            return n % 10 == 1 && n % 100 != 11 ? a : n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 10 || n % 100 > 20) ? b : c;
        }
        static string Lower(string str) { return Char.ToLower(str[0], Ru) + str.Substring(1); }
        static Color C(int rgb, byte a = 255) { return Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }
        SolidColorBrush B(int rgb, byte a = 255)
        {
            int k = rgb | (a << 24);
            SolidColorBrush b;
            if (!colors.TryGetValue(k, out b))
            {
                b = new SolidColorBrush(C(rgb,a)); b.Freeze();
                if (colors.Count < 1200) colors.Add(k,b);
            }
            return b;
        }
        Pen Stroke(int col, double w = 1, byte a = 255)
        {
            return new Pen(B(col,a),w) { StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round, LineJoin=PenLineJoin.Round };
        }
        void Box(double x, double y, double w, double h, int color, byte a = 255, double radius = 0)
        {
            if (w > 0 && h > 0) g.DrawRoundedRectangle(B(color,a),null,new Rect(x,y,w,h),radius,radius);
        }
        void Frame(double x,double y,double w,double h,int color,double thick=1,double radius=0,byte a=255)
        {
            g.DrawRoundedRectangle(null,Stroke(color,thick,a),new Rect(x,y,w,h),radius,radius);
        }
        void Line(double x,double y,double xx,double yy,int color,double thick=1,byte a=255)
        {
            g.DrawLine(Stroke(color,thick,a),new Point(x,y),new Point(xx,yy));
        }
        void Wash(double x,double y,double w,double h,int c1,int c2,byte a=255,byte b=255,bool horizontal=false)
        {
            var brush = new LinearGradientBrush(C(c1,a),C(c2,b),horizontal ? 0 : 90);
            g.DrawRectangle(brush,null,new Rect(x,y,w,h));
        }
        void Disc(double x, double y, double r, int color, int edge = -1,double thick=1)
        {
            g.DrawEllipse(color < 0 ? null : B(color),edge < 0 ? null : Stroke(edge,thick),new Point(x,y),r,r);
        }
        void Haze(double x,double y,double rx,double ry,int color,byte strength)
        {
            var brush = new RadialGradientBrush(C(color,strength),C(color,0));
            brush.GradientStops.Add(new GradientStop(C(color,(byte)(strength*.82)),.43));
            g.DrawEllipse(brush,null,new Point(x,y),rx,ry);
        }
        void Poly(int color,params Point[] pts)
        {
            var shape = new StreamGeometry();
            using (var c=shape.Open()) { c.BeginFigure(pts[0],true,true); c.PolyLineTo(pts.Skip(1).ToArray(),true,true); }
            shape.Freeze();g.DrawGeometry(B(color),null,shape);
        }
        void Diamond(double x,double y,double d,int col)
        {
            Poly(col,new Point(x-d,y),new Point(x,y-d),new Point(x+d,y),new Point(x,y+d));
        }
        void Panel(double x,double y,double w,double h)
        {
            for(int i=14;i>0;i--) Box(x-i,y+6-i,w+i*2,h+i*2,0x0d0703,18,i);
            Wash(x,y,w,h,0x2a231b,0x171411);
            Frame(x,y,w,h,0xac874f,1.4,2);
            Frame(x+4,y+4,w-8,h-8,Edge,.8,0,124);
            foreach (double cx in new[]{x+5,x+w-5}) foreach(double cy in new[]{y+5,y+h-5}) Diamond(cx,cy,2.4,Gold);
        }
        FormattedText TextBlock(string str,double size,int color,bool bold=false,bool ui=false)
        {
            return new FormattedText(str??"",Ru,FlowDirection.LeftToRight,Faces[(ui?2:0)+(bold?1:0)],size,B(color),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }
        double Measure(string text,double size,bool bold=false,bool ui=false) { return TextBlock(text,size,Paper,bold,ui).WidthIncludingTrailingWhitespace; }
        // Single line. align = 0 left, 1 centre, 2 right. Fit in the allotted space without cutting off a name.
        void T(string text,double x,double y,double size,int color=Light,double width=0,int align=0,bool bold=false,bool ui=false)
        {
            var t = TextBlock(text,size,color,bold,ui);
            if(width>0 && t.Width>width) t=TextBlock(text,size*width/t.Width,color,bold,ui);
            if(align>0) x += (width-t.Width)*align*.5;
            g.DrawText(t,new Point(x,y));
        }
        double Para(string text,double x,double y,double width,double size,int color=Paper,double max=0,bool ui=false)
        {
            FormattedText t;
            do {
                t=TextBlock(text,size,color,false,ui);
                t.MaxTextWidth=width; t.LineHeight=size*1.29;
                if(max<=0||t.Height<=max||size<=12) break;
                size-=.5;
            } while(true);
            g.DrawText(t,new Point(x,y));
            return t.Height;
        }
        void Cap(string text,double x,double y,double width=0,int align=0) { T(text.ToUpper(Ru),x,y,15,Gold,width,align,true,true); }
        void LoadArt()
        {
            foreach(var symbol in Files.Resource<Symbol[]>("Emblems.json"))
            {
                symbol.Shape=Geometry.Parse(symbol.Path); symbol.Shape.Freeze();
                if(!symbols.ContainsKey(symbol.Key))symbols[symbol.Key]=new List<Symbol>();
                symbols[symbol.Key].Add(symbol);
            }
            foreach(string name in game.Book.Agents.Select(a=>a.Portrait).Concat(new[]{"art"}).Where(n=>!String.IsNullOrEmpty(n)).Distinct())
            {
                images[name]=ReadPrint(name+".jpg");
            }
            for(int i=0;i<6;i++) Crop("art","scene"+i,i%2,i/2,2,3);
            foreach(var a in game.Book.Agents)
                if(!String.IsNullOrEmpty(a.Portrait))
                    Crop(a.Portrait,"face"+a.Id,a.Frame%a.Frames,a.Frame/a.Frames,a.Frames,a.Rows);
        }
        static BitmapImage ReadPrint(string resource)
        {
            using(var stream=Files.Open(resource))
            {
                var bmp=new BitmapImage();
                bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.StreamSource=stream;bmp.EndInit();
                bmp.Freeze();return bmp;
            }
        }
        void Crop(string source,string key,int col,int row,int cols,int rows)
        {
            var src=images[source]; int w=src.PixelWidth/cols,h=src.PixelHeight/rows;
            var bmp=new CroppedBitmap(src,new Int32Rect(col*w+2,row*h+2,w-4,h-4));bmp.Freeze();images[key]=bmp;
        }
        void Pic(string key,double x,double y,double w,double h,double pos=.5,bool round=false)
        {
            if(!images.ContainsKey(key)){Box(x,y,w,h,0x372919);Icon("crown",x+w*.25,y+h*.32,w*.5,Gold);return;}
            var img=images[key]; double k=Math.Max(w/img.PixelWidth,h/img.PixelHeight);
            double dw=img.PixelWidth*k,dh=img.PixelHeight*k;
            var area=new Rect(x,y,w,h);
            g.PushClip(round?(Geometry)new EllipseGeometry(area):new RectangleGeometry(area));
            g.DrawImage(img,new Rect(x+(w-dw)*.5,y+(h-dh)*pos,dw,dh));g.Pop();
        }
        void Icon(string key,double x,double y,double size,int color=Gold)
        {
            double k=size/(key=="logo"?246.0:32.0);
            g.PushTransform(new MatrixTransform(k,0,0,k,x,y));
            foreach(var p in symbols[key])
            {
                if(p.Angle!=0)g.PushTransform(new RotateTransform(p.Angle,16,16));
                g.DrawGeometry(p.Fill==0?null:B(p.Accent?0xc44830:color,(byte)(255*p.Fill)),p.Stroke==0?null:Stroke(color,p.Stroke),p.Shape);
                if(p.Angle!=0)g.Pop();
            }
            g.Pop();
        }
        void Seal(double x,double y,double r,string icon,bool stamped=false)
        {
            g.PushTransform(new MatrixTransform(r/50,0,0,r/50,x,y));
            var pts=new Point[56];
            for(int i=0;i<pts.Length;i++){
                double angle=i*2*Math.PI/pts.Length, radius=48+Math.Sin(5*angle)+Math.Cos(9*angle)+1.2*Math.Sin(17*angle);
                pts[i]=new Point(Math.Cos(angle)*radius,Math.Sin(angle)*radius);
            }
            g.PushTransform(new TranslateTransform(0,3));Poly(0x55150d,pts);g.Pop();
            Poly(0xb72d1a,pts);Disc(0,0,43,0x8c1f12,0xf07144,1.7);
            Disc(0,1.5,39,0xa12214,0x66170c,2);
            Haze(-9,-12,39,35,0xfb4921,205);Disc(0,0,30,-1,0xf27e49,1.4);
            for(int i=0;i<36;i++){
                double z=i*Math.PI/18;double q=i%3==0?32:34;
                Line(q*Math.Cos(z),q*Math.Sin(z),37*Math.Cos(z),37*Math.Sin(z),0xf5a26c,1.45);
            }
            if(stamped)Icon(icon,-23,-21,46,0xf07742);
            Icon(icon,-23,-23,46,stamped?0x68120b:0xffe6aa);
            g.Pop();
        }
        public BitmapSource Mark(int size)
        {
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen()){g=dc;Seal(size*.5,size*.48,size*.47,"crown");}
            var b=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
        }
        static int Tone(int i,int n) { return Game.Direction(i,n)>0?Good:Bad; }
        double Values(int[] row,double x,double y,double w,bool right=false,double size=17,bool hint=true)
        {
            double need=0;
            for(int i=0;i<5;i++)if(row[i]!=0)need+=size*1.18+3+Measure(Arrow(i,row[i]),size,true,true)+12;
            if(need==0){T("—",x,y,size,Muted,w,right?2:0);return 0;}
            double k=Math.Min(1,w/(need-12));
            if(right)x+=w-(need-12)*k;
            for(int i=0;i<5;i++){
                if(row[i]==0)continue;
                double n=size*k, glyph=n*1.18,span=glyph+3+Measure(Arrow(i,row[i]),n,true,true);
                int col=Tone(i,row[i]);
                Icon(Signs[i],x,y+1,glyph,col);
                T(Arrow(i,row[i]),x+glyph+3,y-1,n,col,0,0,true,true);
                if(hint)Hint(x,y-2,span,24,Stats[i]+(Game.Direction(i,row[i])>0?" · улучшение. ":" · ухудшение. ")+Warnings[i]);
                x+=span+12*k;
            }
            return (need-12)*k;
        }
    }
}

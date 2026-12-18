using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Oprich
{
    // One coordinate grid for the survey, settlement anchors, roads and orders.
    public class Survey
    {
        public string[] Oprich, Foreign, Lakes, Rivers, Tributaries, Roads;
        public int[][] Groves;
    }

    sealed partial class Board
    {
        const double West=-410, North=-110, East=1830, South=1590;
        // Extra parchment lies below the navigable area, behind the hand of cards.
        const double PaperSouth=South+480;
        const int Ink=0x392516, Terracotta=0x833522, Blue=0x214950, Ground=0xe7ca91;
        static BitmapSource atlas;
        static readonly Typeface Italic=new Typeface(new FontFamily("Georgia"),FontStyles.Italic,FontWeights.Normal,FontStretches.Normal);

        // Render the stationary printing plate once. Only markers, routes and the camera move.
        void PrepareAtlas()
        {
            if(atlas!=null)return;
            var survey=Files.Resource<Survey>("Survey.json");
            var v=new DrawingVisual();
            var old=g;
            const double k=1.6;
            using(var dc=v.RenderOpen()){
                g=dc;
                g.PushTransform(new MatrixTransform(k,0,0,k,-West*k,-North*k));
                PrintSurvey(survey);
                g.Pop();
            }
            g=old;
            var b=new RenderTargetBitmap((int)((East-West)*k),(int)((PaperSouth-North)*k),96,96,PixelFormats.Pbgra32);
            b.Render(v);b.Freeze();atlas=b;
        }

        static BitmapSource Grain()
        {
            const int n=512;
            var rng=new Random(1569);
            var noise=new double[n*n];
            for(int step=1;step<=128;step*=2){
                int dim=n/step;
                var field=Enumerable.Range(0,dim*dim).Select(i=>rng.NextDouble()-.5).ToArray();
                for(int y=0;y<n;y++){
                    double ty=(y%step)/(double)step;
                    int a=y/step*dim,b=(a+dim)%field.Length;
                    for(int x=0;x<n;x++){
                        double tx=(x%step)/(double)step;
                        int l=x/step,r=(l+1)%dim;
                        double m=(1-tx)*(field[a+l]*(1-ty)+field[b+l]*ty)+tx*(field[a+r]*(1-ty)+field[b+r]*ty);
                        noise[y*n+x]+=m*(step==1?80:step<8?42:25);
                    }
                }
            }
            var p=new byte[n*n*4];
            for(int i=0;i<noise.Length;i++){
                double v=noise[i];
                p[4*i]=(byte)(v<0?6:185);p[4*i+1]=(byte)(v<0?21:245);p[4*i+2]=(byte)(v<0?57:255);
                p[4*i+3]=(byte)Math.Min(160,Math.Abs(v));
            }
            var tile=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,p,n*4);tile.Freeze();return tile;
        }

        // Give the banks and borders short irregular cuts. Joined reaches use the same
        // spatial field so their endpoints still meet at any print resolution.
        static Point CoastPoint(Point p)
        {
            double x=p.X,y=p.Y;
            return new Point(x+1.6*Math.Sin(.23*y+.037*x)+.85*Math.Cos(.64*y-.15*x)+.4*Math.Sin(x+y),
                             y+1.5*Math.Sin(.25*x+.071*y)+.72*Math.Cos(.63*x-.09*y)+.43*Math.Cos(x-y));
        }
        internal static Geometry Cut(string path)
        {
            var original=Geometry.Parse(path).GetFlattenedPathGeometry(.38,ToleranceType.Absolute);
            var result=new StreamGeometry();
            using(var ctx=result.Open()){
                foreach(var f in original.Figures){
                    Point a=f.StartPoint;
                    ctx.BeginFigure(CoastPoint(a),f.IsFilled,f.IsClosed);
                    Action<Point> reach=b=>{
                        int n=Math.Max(1,(int)Math.Ceiling((b-a).Length/2.0));
                        for(int i=1;i<=n;i++)ctx.LineTo(CoastPoint(a+(b-a)*((double)i/n)),true,true);
                        a=b;
                    };
                    foreach(var part in f.Segments){
                        var lines=part as PolyLineSegment;
                        if(lines!=null)foreach(Point v in lines.Points)reach(v);
                        else reach(((LineSegment)part).Point);
                    }
                    if(f.IsClosed)reach(f.StartPoint);
                }
            }
            result.Freeze();return result;
        }

        void PrintSurvey(Survey s)
        {
            var rand=new Random(1569);
            Box(West,North,East-West,PaperSouth-North,Ground);
            foreach(string shape in s.Foreign){
                var geom=Cut(shape);
                g.DrawGeometry(B(0xb9ae7b),Stroke(0x86583b,6,104),geom);
                g.DrawGeometry(null,Stroke(0x50371d,1.3),geom);
                var p=Stroke(0x342512,3.8);p.DashStyle=new DashStyle(new[]{.25,2.7},0);
                g.DrawGeometry(null,p,geom);
            }
            // A second plate of fine red diagonal lines marks oprichnina lands even without colour.
            foreach(string shape in s.Oprich){
                var geom=Cut(shape);var r=geom.Bounds;
                g.DrawGeometry(B(0xd6936b),Stroke(0x9e4424,7,90),geom);
                g.PushClip(geom);
                for(double x=r.Left-r.Height;x<=r.Right;x+=5.2)Line(x,r.Bottom,x+r.Height,r.Top,0x79301d,.82,117);
                g.Pop();
                g.DrawGeometry(null,Stroke(Terracotta,1.5),geom);
                var pen=Stroke(0x5b2112,3.2);pen.DashStyle=new DashStyle(new[]{.18,2.0},0);
                g.DrawGeometry(null,pen,geom);
            }
            for(int i=0;i<350;i++)Haze(rand.Next(-390,1820),rand.Next(-100,1590),rand.Next(35,180),rand.Next(26,146),
                i%4==0?0x844519:0xffe6aa,(byte)rand.Next(14,50));
            var gridPen=Stroke(Ink,.85,72);gridPen.DashStyle=new DashStyle(new[]{9.0,2.0,1.0,2.0},0);
            for(int x=-490;x<2050;x+=193){
                var path=new StreamGeometry();
                using(var ctx=path.Open()){
                    ctx.BeginFigure(new Point(634+(x-634)*.77,North),false,false);
                    ctx.QuadraticBezierTo(new Point(x,781),new Point(x+(x-634)*.25,South),true,false);
                    ctx.LineTo(new Point(x+(x-634)*.25+(x-720)*.06,PaperSouth),true,false);
                }
                g.DrawGeometry(null,gridPen,path);
            }
            for(int y=-75;y<PaperSouth+80;y+=159){
                var path=new StreamGeometry();
                using(var ctx=path.Open()){
                    ctx.BeginFigure(new Point(West,y-75),false,false);
                    ctx.QuadraticBezierTo(new Point(720,y+85),new Point(East,y-81),true,false);
                }
                g.DrawGeometry(null,gridPen,path);
            }
            // Irregular grass, furrows and wooded ridges leave the immediate vicinity of towns clear.
            for(int n=0;n<3600;n++){
                int x=rand.Next(-410,1830),y=rand.Next(-110,1590);
                for(int i=0;i<3;i++)Line(x+rand.Next(-6,2),y+i*1.65,x+rand.Next(3,10),y+i*1.65-1,Ink,.7,(byte)rand.Next(37,111));
                if(n%3==0)for(int j=-1;j<2;j++)Line(x,y,x+j*2,y-rand.Next(2,5),Ink,.8,149);
            }
            foreach(var grove in s.Groves)Grove(grove[0],grove[1],grove[2],grove[3],rand);
            for(int i=0;i<254;i++){
                int x=rand.Next(-380,1780),y=rand.Next(-80,1580);
                if(x>-80&&x<1120&&y>650&&y<1270)continue;
                Grove(x,y,rand.Next(12,48),rand.Next(9,24),rand);
            }
            for(int i=0;i<140;i++){
                int x=rand.Next(-390,1780),y=rand.Next(-70,1570);
                if(game.Book.Towns.Any(t=>Math.Abs(x-t.X)<39&&Math.Abs(y-t.Y)<19))continue;
                for(int j=0;j<4;j++)Knoll(x+rand.Next(-25,25),y+rand.Next(13),rand.Next(7,18));
            }

            foreach(string shape in s.Lakes){
                var geom=Cut(shape);
                var r=geom.Bounds;
                g.DrawGeometry(B(0x96a799),Stroke(Ink,4.2,90),geom);
                g.PushClip(geom);
                for(double y=r.Top;y<r.Bottom;y+=3.8)
                    for(double x=r.Left-rand.Next(6,22);x<r.Right;x+=rand.Next(14,40))
                        Line(x,y,x+rand.Next(7,34),y-.4,rand.Next(2)==0?Blue:0xfff0ca,.9,162);
                g.DrawGeometry(null,Stroke(0xffebbe,6,161),geom);
                g.Pop();g.DrawGeometry(null,Stroke(Blue,1.4),geom);
            }
            foreach(string path in s.Tributaries){
                var shape=Cut(path);g.DrawGeometry(null,Stroke(Blue,1.4,212),shape);
            }
            for(int i=0;i<s.Rivers.Length;i++){
                var shape=Cut(s.Rivers[i]);double w=i==0?4.7:i==1||i==8||i==11?3.9:2.7;
                g.DrawGeometry(null,Stroke(Blue,w,239),shape);
                g.DrawGeometry(null,Stroke(0x9db5a8,w-1.6),shape);
                g.DrawGeometry(null,Stroke(0xf1edcc,.6,222),shape);
            }
            var roadPen=Stroke(0x563116,1.7,210);
            roadPen.DashStyle=new DashStyle(new[]{1.9,2.15},0);
            foreach(string path in s.Roads)g.DrawGeometry(null,roadPen,Geometry.Parse(path));
            Etch("Б Ѣ Л О Е    М О Р Е",534,119,20,-21,Blue);
            Etch("Ладога",245,567,16,7,Blue);
            Etch("Онѣго",426,497,12,53,Blue);
            Etch("Волховъ",236,690,13,-59,Blue);
            Etch("Волга",453,895,15,-42,Blue);
            Etch("В о л г а",869,993,16,-14,Blue);
            Etch("Днѣпръ",106,1159,15,53,Blue);
            Etch("О к а",623,1146,17,-22,Blue);
            Etch("Клязьма",681,1011,11,-7,Blue);
            Etch("К а м а",1226,972,18,21,Blue);
            Etch("Сухона",776,632,14,-28,Blue);
            Etch("Сѣв. Двина",812,448,14,39,Blue);
            Etch("Л И В О Н I Я",-72,757,18,-64,0x574522);
            Etch("Л И Т В А",16,1067,22,-56,0x574522);
            Etch("З   Е   М   Щ   И   Н   А",778,1214,20,-7,0x6a4724);
            Etch("О П Р И Ч Н И Н А",773,758,19,-13,0x762c1a);
            Etch("В О Т Ч И Н Ы    С Т Р О Г А Н О В Ы Х Ъ",1390,778,12,-23,0x762c1a);
            Etch("Д  И  К  О  Е       П  О  Л  Е",704,1431,25,4,0x66542e);
            for(int i=0;i<21000;i++){
                double x=rand.Next(-410,1830),y=rand.Next(-110,1590);
                Line(x,y,x+rand.NextDouble()*2,y-rand.NextDouble()*.8,Ink,rand.NextDouble()+.25,(byte)rand.Next(20,120));
            }
            for(int i=0;i<720;i++){
                double x=rand.Next((int)West,(int)East),y=rand.Next((int)South,(int)PaperSouth);
                for(int j=0;j<3;j++)Line(x-4,y+j*1.7,x+5,y+j*1.7-1,Ink,.7,68);
            }
            var tile=Grain();
            for(int x=-410;x<1830;x+=320)for(int y=-110;y<PaperSouth;y+=320)
                g.DrawImage(tile,new Rect(x,y,320,320));
        }

        void Etch(string name,double x,double y,double size,double tilt,int color)
        {
            var t=new FormattedText(name,Ru,FlowDirection.LeftToRight,Italic,size,B(color),1);
            g.PushTransform(new RotateTransform(tilt,x,y));
            Haze(x,y,t.Width*.9,size*1.23,0xf5d697,155);
            g.DrawText(t,new Point(x-t.Width/2,y-t.Height/2));g.Pop();
        }

        void Knoll(double x,double y,double h)
        {
            g.PushTransform(new MatrixTransform(h/15,0,0,h/15,x,y));
            g.DrawGeometry(B(0xd6ac6b,182),Stroke(Ink,1,189),Geometry.Parse("M-18 0 Q-10 -2 -5 -10 L0 -13 Q7 -11 9 -5 L18 0"));
            for(int j=0;j<6;j++)Line(-12+j*2.7,-1,-3+j*1.9,-11+Math.Abs(j-2)*1.8,Ink,.84,191);
            Line(-22,1,11,1,Ink,.75,168);g.Pop();
        }

        void Grove(int cx,int cy,int rx,int ry,Random rand)
        {
            int rows=ry/5;
            for(int i=-rows;i<=rows;i++){
                double span=rx*Math.Sqrt(1-i*i/(double)(rows*rows+1));
                for(double j=-span+rand.Next(9);j<=span;j+=rand.Next(7,14)){
                    double x=cx+j,y=cy+i*5+rand.Next(-2,3),h=rand.Next(7,17);
                    if(game.Book.Towns.Any(t=>Math.Abs(x-t.X)<17&&Math.Abs(y-t.Y)<16))continue;
                    g.PushTransform(new MatrixTransform(h/14,0,0,h/14,x,y));
                    Line(-7,1,5,0,Ink,.8,201);Line(-4,2,0,2,Ink,.64);Line(0,0,0,-12,Ink,1.2);
                    if(rand.Next(5)==0){
                        Disc(-2,-7,3,0x8e894f,Ink,.94);Disc(2,-7,3,0xb7a265,Ink,.85);
                        Disc(0,-10,3.4,0xada15c,Ink,.9);Line(-2,-9,0,-12,Ink,1);Line(0,-7,0,-1,Ink,1);
                    }else{
                        Poly(0x514b2a,new Point(0,-15),new Point(-5,-3),new Point(5,-3));
                        Poly(0xb8a568,new Point(0,-12),new Point(0,-4),new Point(4,-4));
                        for(int a=1;a<4;a++){
                            Line(0,-15+a*2.7,-a*1.65,-11+a*2.7,Ink,1.1);
                            Line(0,-15+a*2.7,a*1.6,-11+a*2.7,Ink,.8);
                        }
                    }
                    g.Pop();
                }
            }
        }
    }
}

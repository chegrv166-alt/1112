using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Oprich
{
    sealed partial class Board
    {
        void Locate(int j)
        {
            var town=game.Book.Towns[j];
            if(S.End==""){
                mapX=town.X;mapY=town.Y;zoom=1.65;LimitView();
                int i=Array.FindIndex(game.Day.Tasks,c=>c.Town==j);
                if(!traces&&i>=0){OpenCase(i);return;}
                for(int z=0;z<2&&!traces;z++)
                    if(game.Local(z).Town==j){activeZone=z;Show("local");return;}
            }
            OpenTown(j,S.End==""?"":"survey");
        }

        // An unfolded sheet uses the entire window, without the daily orders or the hand of cards.
        void SurveyPanel()
        {
            double k=Math.Max(W/(East-West)/1.14,Math.Min((H-48)/1336,(W-48)/1870)),kx=k*1.14;
            double x0=Bound(W/2-681*kx,W-East*kx,-West*kx);
            double y0=Bound(H/2-(H/k<1270?787:762)*k,H-South*k,-North*k);
            double x=W-338,y=H-232;
            g.DrawImage(atlas,new Rect(x0+West*kx,y0+North*k,(East-West)*kx,(PaperSouth-North)*k));
            Wash(0,0,W,91,Ink,Ink,150,0);Wash(0,H-91,W,91,Ink,Ink,0,158);
            Wash(0,0,80,H,Ink,Ink,129,0,true);Wash(W-80,0,80,H,Ink,Ink,0,129,true);
            Frame(12,12,W-24,H-24,Ink,2);Frame(17,17,W-34,H-34,Ink,.9);
            foreach(double a in new[]{15,W-15})foreach(double b in new[]{15,H-15})Diamond(a,b,6,Ink);
            Haze(198,107,299,157,Ground,249);
            Compass(101,108);
            T("ЗЕМЛИ",169,56,24,Ink,177,1,true);
            T("ЦАРСТВА",159,84,31,Ink,197,1,true);
            Line(172,128,343,128,Ink);
            Etch(CalendarDate.Range(S.D)+" 1569",257,144,16,0,Ink);
            var towns=game.Book.Towns;
            var latest=game.Marks().GroupBy(t=>t.Town).ToDictionary(a=>a.Key,a=>a.Last());
            var pins=towns.Select(t=>new Point(x0+t.X*kx,y0+t.Y*k)).ToArray();
            var used=pins.Select(p=>new Rect(p.X-8,p.Y-10,16,15)).ToList();
            used.Add(new Rect(x-3,y-3,321,216));
            used.Add(new Rect(30,34,331,133));
            used.Add(new Rect(W-231,0,231,96));
            var order=Enumerable.Range(0,towns.Length).OrderByDescending(j=>j==0?4:j==2?3:j<16?2:1).ToList();
            var labels=new List<Action>();
            foreach(int j in order){
                int townId=j;
                var town=towns[j];var p=pins[j];
                string id="locate:"+j;
                bool hot=Hot(id);double size=j==0?17:j<16?15:13.6;
                bool bold=j==0;
                string name=j==19?"Алекс. слобода":town.Name;
                double w=Measure(name,size,bold)+9,h=size+3;
                string tip=town.Name+" · "+game.LandName(j);
                if(latest.ContainsKey(j)){
                    var t=latest[j];tip+="\nХод "+t.Day+" · "+t.Caption;
                }
                if(S.End==""){
                    int i=Array.FindIndex(game.Day.Tasks,t=>t.Town==townId);
                    if(i>=0)tip+="\n"+game.See(i).Name;
                    for(int z=0;z<2;z++)if(game.Local(z).Town==j)tip+="\n"+game.Local(z).Title;
                }
                var options=new[]{
                    new Rect(p.X+11,p.Y-h*.6,w,h),new Rect(p.X-w-11,p.Y-h*.6,w,h),
                    new Rect(p.X-w/2,p.Y+6,w,h),new Rect(p.X-w/2,p.Y-h-15,w,h),
                    new Rect(p.X+8,p.Y-h-11,w,h),new Rect(p.X-w-8,p.Y+6,w,h),
                    new Rect(p.X-w*.5,p.Y-h-25,w,h),new Rect(p.X-w*.5,p.Y+19,w,h)
                };
                Rect label=Rect.Empty;
                foreach(var option in options){
                    if(option.X<21||option.Y<19||option.Right>W-21||option.Bottom>H-20||used.Any(r=>r.IntersectsWith(option)))continue;
                    label=option;used.Add(option);break;
                }
                labels.Add(delegate{
                    if(!label.IsEmpty){
                        var l=label;
                        if(l.Bottom<p.Y-20||l.Top>p.Y+11)Line(p.X,p.Y-6,p.X,l.Y+l.Height/2,Ink,.85);
                        Haze(l.X+w/2,l.Y+h/2,w*.78,h*1.2,0xffe6b1,254);
                        T(name,l.X,l.Y,size,hot?0x7d2314:Ink,w,1,bold||hot);
                        Add(id,l.X,l.Y,w,h,tip);
                    }
                    if(latest.ContainsKey(townId)){
                        int kind=latest[townId].Kind;
                        int color=kind==2?Terracotta:kind==0?0x3c552e:Ink;
                        Disc(p.X,p.Y-3,11,-1,color,2);
                    }
                    if(hot)Haze(p.X,p.Y-5,28,30,Light,251);
                    Hamlet(p.X,p.Y,hot?1.12:townId==0?.86:.64,townId);
                    Add(id,p.X-10,p.Y-13,20,20,tip);
                });
            }
            for(int i=labels.Count-1;i>=0;i--)labels[i]();
            Box(x+4,y+4,308,201,Ink,90);
            Box(x,y,308,201,0xf2d497,248);Frame(x,y,308,201,Ink,1.3);Frame(x+4,y+4,300,193,Ink,.7);
            T("Раздел земель",x+22,y+13,22,Ink,263,1,true);
            Line(x+23,y+49,x+285,y+49,Ink,.8);
            for(int i=0;i<3;i++){
                double row=y+61+28*i;
                Box(x+24,row+2,32,16,i==0?0xd6936b:Ground);
                if(i==2)Box(x+24,row+2,16,16,0xd6936b);
                Frame(x+24,row+2,32,16,Ink,.9);
                if(i!=1)for(int q=0;q<(i==0?6:2);q++)Line(x+25+q*4,row+17,x+34+q*4,row+3,Terracotta);
                T(i==0?"Опричнина":i==1?"Земщина":"Москва · две управы",x+68,row,16,Ink);
            }
            T("Границы показаны условно.",x+21,y+141,13,Ink,266,1,false,true);
            Button("town:"+TownIndex[0],"Листать города   ·   "+TownIndex.Length,x+14,y+160,280,34,0,"book");
            Button("close",S.End==""?"К делам":"К исходу партии",W-211,32,179,48,0,"back");
        }
    }
}

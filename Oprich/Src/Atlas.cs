using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Oprich
{
    sealed partial class Board
    {
        const double HomeX=491,HomeY=947;
        double mapX=HomeX,mapY=HomeY,zoom=1,panX,panY,returnX,returnY;
        bool canPan,panning,traces;
        int activeZone,activeTown;
        double PaperH { get {return H-Header;} }
        double FieldH { get {return PaperH-Tray;} }
        double MidY { get {return Header+FieldH*.5;} }
        double Unit { get {return Math.Min(FieldH/635,W/1390)*zoom;} }
        // A very wide window need not show empty space beyond the survey.
        double XUnit { get {return Math.Max(Unit*1.14,W/(East-West));} }
        double YUnit { get {return Math.Max(Unit,Math.Max(FieldH/(South-North),Tray/(PaperSouth-South)));} }
        bool OverField(Point p){return p.Y>=Header&&p.Y<H-Tray&&p.X>=0&&p.X<W;}
        static double Bound(double value,double lo,double hi){return Math.Max(lo,Math.Min(hi,value));}
        void LimitView()
        {
            double dx=W*.5/XUnit,dy=FieldH*.5/YUnit;
            mapX=Bound(mapX,West+dx,East-dx);mapY=Bound(mapY,North+dy,South-dy);
        }
        void Home(){mapX=HomeX;mapY=HomeY;zoom=1;LimitView();}
        void Magnify(double factor,Point p)
        {
            double x=mapX+(p.X-W*.5)/XUnit,y=mapY+(p.Y-MidY)/YUnit;
            zoom=Bound(zoom*factor,Math.Max(.48,Math.Max(W/(East-West)/1.14,FieldH/(South-North))/(Unit/zoom)),3.4);
            mapX=x-(p.X-W*.5)/XUnit;mapY=y-(p.Y-MidY)/YUnit;
            LimitView();tipOn=false;over=help=keyFocus="";InvalidateVisual();
        }
        Point Pin(Town t){return new Point(W*.5+(t.X-mapX)*XUnit,MidY+(t.Y-mapY)*YUnit);}
        bool PopupRight(int i){return Pin(game.Town(i)).X<=W*.5;}
        void FocusOrder(int i)
        {
            traces=false;
            var t=game.Town(i);var pt=Pin(t);
            if(pt.X<117||pt.X>W-117||pt.Y<Header+65||pt.Y>H-Tray-72){
                mapX=t.X;mapY=t.Y;LimitView();
            }
            // Leave room for the floating window when a seal falls close to the centre.
            pt=Pin(t);
            if(pt.X<=W*.5&&pt.X>W-778)mapX+=(pt.X-(W-778))/XUnit;
            else if(pt.X>W*.5&&pt.X<778)mapX-=(778-pt.X)/XUnit;
            LimitView();
        }

        void Map()
        {
            PrepareAtlas();LimitView();
            g.PushClip(new RectangleGeometry(new Rect(0,Header,W,PaperH)));
            g.DrawImage(atlas,new Rect(W*.5+(West-mapX)*XUnit,MidY+(North-mapY)*YUnit,
                (East-West)*XUnit,(PaperSouth-North)*YUnit));
            int bottom=(int)(H-Tray);
            Wash(0,Header,W,48,0x401b05,0x401b05,125,0);
            Wash(0,H-41,W,41,0x361a07,0x361a07,0,131);
            Wash(0,Header,72,PaperH,0x331908,0x331908,116,0,true);
            Wash(W-72,Header,72,PaperH,0x331908,0x331908,0,116,true);
            Frame(8,Header+8,W-16,PaperH-16,Ink,1.4);
            Frame(12,Header+12,W-24,PaperH-24,Ink,.7);
            for(int j=0;j<2;j++){
                double y=j==0?Header+10:H-10;
                for(int i=1;i<W/36;i++)Line(i*36,y-2,i*36,y+2,Ink,2);
            }
            if(caseId>=0)Box(0,Header,W,PaperH,0x2a180d,48);
            var towns=game.Book.Towns;
            var past=game.Marks().GroupBy(t=>t.Town).ToDictionary(t=>t.Key,t=>t.Last());
            var reserved=new List<Rect>{
                new Rect(0,Header,219,92),new Rect(0,Header+92,76,132),
                new Rect(0,bottom-142,151,142),new Rect(W-281,bottom-140,281,140),
                new Rect(W-502,Header,502,76)
            };
            if(game.HuntKnown)reserved.Add(new Rect(222,Header,190,76));
            var points=towns.Select(Pin).ToArray();
            var influence=game.LandAt(S.D);
            int[] cases=game.Day.Tasks.Select(t=>t.Town).ToArray();
            int[] local={game.Local(0).Town,game.Local(1).Town};
            if(!traces){
                foreach(var p in S.Plans)Journey(points[0],points[cases[p.Case]]);
                if(S.Writ!=null)Journey(points[0],points[local[S.Writ.Zone]]);
            }
            var important=traces?past.Keys.OrderByDescending(j=>past[j].Day).ToArray():cases.Concat(local).ToArray();
            var shown=Enumerable.Range(0,towns.Length).Where(j=>points[j].Y>Header+18&&points[j].Y<bottom-18&&
                points[j].X>18&&points[j].X<W-18).ToArray();
            foreach(int j in shown){
                var p=points[j];
                int level=influence[game.RegionOf(j)];
                if(Math.Abs(level)>=Game.LandHold)Disc(p.X,p.Y-5,17,-1,LandColor(level),2);
                if(past.ContainsKey(j))TraceArt(p.X,p.Y,past[j].Kind);
                bool big=important.Contains(j)||j<16||j==20;
                if(big||zoom>=.87||past.ContainsKey(j)){
                    Hamlet(p.X,p.Y,(j==0?1.31:big?1:.75)*Bound(.6+.4*zoom,.75,1.36),j);
                }else Disc(p.X,p.Y,2.4,Ink,Ground);
                if(important.Contains(j))reserved.Add(new Rect(p.X-17,p.Y-41,34,48));
            }
            var priority=important.Concat(past.Keys).Concat(shown).Distinct().Where(shown.Contains).ToList();
            var pins=new List<Action>();
            foreach(int j in priority){
                int ci=traces?-1:Array.IndexOf(cases,j),z=traces?-1:Array.IndexOf(local,j);
                Trace history;past.TryGetValue(j,out history);
                var pt=points[j];var town=towns[j];
                string id=ci>=0?"case:"+ci:z>=0?"local:"+z:"town:"+j;
                bool hot=Hot(id),task=ci>=0||z>=0,chosen=ci>=0&&ci==caseId;
                bool details=history!=null&&(traces||history.Day==S.D);
                bool showText=task||details||hot||zoom>=1.28||zoom>=.82&&(j<16||j==20||j==22||j==27||j==29||j==31)||j==0||town.Y<685||town.X>935;
                string tip=town.Name+" · "+game.LandName(j);
                string msg="";
                string district=game.RegionName(game.RegionOf(j))+" · "+LandStanding(influence[game.RegionOf(j)]);
                if(ci>=0){
                    var job=game.At(ci);
                    tip=town.Name+" · "+game.PlaceName(j,S.D)+"\n"+game.See(ci).Name;
                    if(job!=null)tip+=" · "+game.Agent(job.Person).Name;
                    else if(town.Far&&!game.FinalTurn)tip+=game.Running(Site.Stable)?". На ямах ждут сменные кони.":". Дальняя дорога займёт и следующий ход.";
                    msg=job!=null?game.Agent(job.Person).Name:S.Plans.Count<2?game.See(ci).Name:"Без приказа";
                }else if(z>=0){
                    tip+="\n"+game.Local(z).Title+". Местное дело без посланника.";
                    msg=S.Writ!=null&&S.Writ.Zone==z?game.LocalPick().Mark:game.Local(z).Title;
                }else if(details)msg=history.Caption;
                if(history!=null)tip+="\nХод "+history.Day+" · "+history.Caption;
                if(game.LandActive(S.D))tip+="\n"+district;
                int style=ci>=0?0:z>=0?z+1:history!=null?3+history.Kind:0;
                if(chosen)msg="";
                double size=task?20:details?18:hot||j==0?17:15;
                bool bold=task||j==0||details;
                double w=Math.Max(Measure(town.Name,size,bold)+14,msg==""?0:Measure(msg,15)+29);
                double h=size+4+(msg==""?0:25);
                Rect label=Rect.Empty;
                if(showText){
                    var options=new[]{
                        new Rect(pt.X-w*.5,pt.Y+8,w,h),
                        new Rect(pt.X+21,pt.Y-h*.58,w,h),
                        new Rect(pt.X-w-21,pt.Y-h*.58,w,h),
                        new Rect(pt.X-w*.5,pt.Y-h-(task?50:20),w,h),
                        new Rect(pt.X+21,pt.Y+8,w,h),
                        new Rect(pt.X-w-21,pt.Y+8,w,h)
                    };
                    foreach(var r in options){
                        if(r.X<16||r.Right>W-16||r.Y<Header+16||r.Bottom>bottom-16||reserved.Any(b=>b.IntersectsWith(r)))continue;
                        if(shown.Any(a=>a!=j&&r.IntersectsWith(new Rect(points[a].X-9,points[a].Y-13,18,16))))continue;
                        label=r;break;
                    }
                    if(label.IsEmpty&&(task||details)){
                        foreach(var r in options){
                            if(r.X<16||r.Right>W-16||r.Y<Header+16||r.Bottom>bottom-16||reserved.Any(b=>b.IntersectsWith(r)))continue;
                            label=r;break;
                        }
                    }
                    if(label.IsEmpty&&(task||details)){
                        label=new Rect(Bound(pt.X-w/2,18,W-18-w),Bound(pt.Y+8,Header+16,bottom-18-h),w,h);
                    }
                    if(!label.IsEmpty)reserved.Add(label);
                }
                int townId=j;
                pins.Add(delegate{
                    double x=pt.X,y=pt.Y;
                    if(hot)Haze(x,y-6,32,28,0xffedb5,225);
                    if(!task&&hot)Hamlet(x,y,1.16,townId);
                    if(!label.IsEmpty){
                        var l=label;
                        Haze(l.X+l.Width/2,l.Y+size*.58,l.Width*.77,size*.98,hot?0xffefb5:0xf9dfaa,246);
                        if(chosen)Ribbon(town.Name,l.X-6,l.Y-1,l.Width+12,l.Height+4,0x81281a,Light,19);
                        else T(town.Name,l.X,l.Y,size,hot?0x702012:0x271608,l.Width,1,bold);
                        if(msg!=""){
                            int[] palette={0x302217,0x713421,0x315046,0x445025,0x533525,0x60271c,0x474036};
                            Ribbon(msg,l.X,l.Bottom-25,l.Width,25,hot?0x654519:palette[style],Light,15);
                        }
                        Add(id,l.X,l.Y,l.Width,l.Height,tip);
                    }
                    if(task)MissionPin(ci,z,x,y,hot,chosen);
                    Add(id,x-(task?18:12),y-(task?44:16),task?36:24,task?53:23,tip);
                });
            }
            // Priority is shared by drawing, hit-testing and keyboard focus.
            for(int j=pins.Count-1;j>=0;j--)pins[j]();
            MapKey(bottom);
            g.Pop();
        }

        void MapKey(double bottom)
        {
            double yy=Header+20;
            Poly(0x251d14,new Point(0,yy),new Point(211,yy),new Point(196,yy+32),new Point(211,yy+64),new Point(0,yy+64));
            Line(0,yy+3,204,yy+3,0xab844b);Line(0,yy+61,204,yy+61,0xab844b);
            Icon("sun",20,yy+15,34);T("Ход "+(S.D+1)+" из "+game.Book.Days.Length,66,yy+7,22,Light);
            T(CalendarDate.Range(S.D),67,yy+35,15,Gold,132,0,false,true);
            zones.Add(new Hit(new Rect(0,yy,200,64),"",CalendarDate.Range(S.D)+" 1569 года. Один ход — две недели."));
            Compass(79,bottom-77);
            if(caseId>=0)return;
            string[] name={"＋","−","⌂"};
            string[] helpText={"Приблизить · колёсико вверх","Отдалить · колёсико вниз","Вернуть карту к Москве · Home"};
            for(int j=0;j<3;j++){
                double y=yy+79+j*40;
                string id="zoom:"+j;
                Box(24,y,38,38,Hot(id)?0x543a1e:0x271e13,239,2);
                Frame(26,y+2,34,34,Edge);T(name[j],24,y+3,23,Gold,38,1,true,true);
                Add(id,24,y,38,38,helpText[j]);
            }
            double x=W-189;
            if(game.HuntKnown)Button("treason",game.HuntOpen?"Измена   ·   "+game.HuntLog().Count+" из 6":"Дело об измене",233,yy,168,43,
                S.Hunt!=null?1:game.HuntOpen&&(S.D+1==S.HuntStart||S.D+1>=12)?2:0);
            if(game.LandsUnlocked)Button("lands","Борьба за земли",x-308,yy,157,43,S.Posting!=null?1:0);
            else{
                Box(x-308,yy,157,43,0x211c16,246,2);
                Frame(x-305,yy+3,151,37,Edge);
                T("Земли · с "+Game.LandUnlock+"-го хода",x-306,yy+11,15,Muted,153,1);
                zones.Add(new Hit(new Rect(x-308,yy,157,43),"","Борьба за земли откроется на седьмом ходу."));
            }
            Box(x-143,yy,135,43,Hot("survey")?0x513922:0x221b13,246,2);
            Frame(x-140,yy+3,129,37,Edge);
            Icon("pin",x-129,yy+10,23,Gold);
            T("Все земли",x-102,yy+11,16,Light,91,1);
            Add("survey",x-143,yy,135,43,"Всё царство и его города на одном листе.");
            Box(x,yy,166,43,Hot("traces")?0x513922:0x221b13,246,2);
            Frame(x+3,yy+3,160,37,Edge);
            Icon(traces?"pin":"book",x+13,yy+10,23,Gold);
            T(traces?"К делам":"Следы решений",x+42,yy+11,16,Light,115,1);
            Add("traces",x,yy,166,43,traces?"Показать текущие дела":"Показать все последствия и открыть записи городов");
            x=W-266;yy=bottom-124;
            Box(x+2,yy+4,243,103,Dark,112,3);Box(x,yy,243,103,0x291e13,246,2);
            Frame(x+3,yy+3,237,97,Edge);
            zones.Add(new Hit(new Rect(x,yy,243,103),"",""));
            if(traces){
                T("Последствия",x+15,yy+10,19,Gold);
                Para(S.History.Count==0?"Пока нет скреплённых приказов.":"Нажми на город, чтобы прочесть его летопись.",x+15,yy+40,214,16,Paper,58);
                return;
            }
            T("Местные дела",x+14,yy+9,17,Light);T(S.Writ==null?"0 / 1":"1 / 1",x+147,yy+8,17,Gold,80,2);
            Line(x+13,yy+34,x+229,yy+34,Edge);
            for(int z=0;z<2;z++){
                double y=yy+37+z*29;
                string id="local:"+z;int j=game.Local(z).Town;
                if(Hot(id))Box(x+7,y,229,28,0x5d4029);
                bool ready=S.Writ!=null&&S.Writ.Zone==z;
                Box(x+15,y+7,19,13,z==0?0xd6936b:Ground);
                if(z==0)for(int q=0;q<4;q++)Line(x+15+q*4,y+19,x+21+q*4,y+8,Terracotta,1);
                T(game.LandName(j),x+41,y+4,15,Paper,93);
                T(game.Book.Towns[j].Name,x+125,y+4,15,ready?Good:Gold,102,2,true);
                if(ready)Icon("done",x+14,y+3,20,Dark);
                Add(id,x+7,y,229,28,game.Local(z).Title+" · Одно местное распоряжение за ход, без посланника.");
            }
        }

        void Journey(Point a,Point b)
        {
            if(a==b)return;
            var path=new StreamGeometry();
            using(var ctx=path.Open()){
                ctx.BeginFigure(a,false,false);
                ctx.QuadraticBezierTo(new Point((a.X+b.X)/2,Math.Min(a.Y,b.Y)-50),b,true,true);
            }
            g.DrawGeometry(null,Stroke(0xfce3aa,4,201),path);
            var pen=Stroke(Ink,2.4);pen.DashStyle=new DashStyle(new[]{2.0,2.3},0);g.DrawGeometry(null,pen,path);
        }

        void MissionPin(int ci,int zone,double x,double y,bool hot,bool chosen)
        {
            if(ci>=0){
                var c=game.See(ci);var p=game.At(ci);
                string sign=p!=null?"done":c.Town==0?"crown":MissionCrest(c.Art);
                double r=hot?18:15;
                if(chosen){Seal(x,y-30,20,sign,false);return;}
                Haze(x,y-24,r*1.7,r*1.7,0x211003,203);
                Disc(x,y-25,r+2,0x442610);
                Disc(x,y-26,r,0xd3a35b,0xffdf96);
                Disc(x,y-26,r-2.7,p==null?(hot?0xffdf98:0xeac079):0x32271b,0x754421,1.2);
                Icon(sign,x-r*.66,y-26-r*.66,r*1.32,p==null?0x382212:Gold);
            }else{
                Line(x-3,y-6,x-3,y-41,Ink,2.2);
                Disc(x-3,y-42,2.5,Gold,Ink);
                Poly(hot?0x493217:zone==0?0x803825:0x254842,new Point(x-2,y-39),new Point(x+27,y-39),
                    new Point(x+20,y-29),new Point(x+27,y-19),new Point(x-2,y-19));
                if(S.Writ!=null&&S.Writ.Zone==zone)Icon("done",x,y-38,17,Light);
                else Diamond(x+8,y-29,4.7,Gold);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        const double Header=84,Tray=199;
        static readonly string[] Domains={"Сыск","Церковь","Войско","Посад"};
        static readonly string[] Crests={"wheat","cross","war","scale"};
        static readonly string[] Kinds={"scale","hand","rite"};
        static readonly string[] Actions={"Милость","Кара","Обряд"};
        protected override void OnRender(DrawingContext dc)
        {
            if(ActualWidth>0&&ActualHeight>0)Render(dc,ActualWidth,ActualHeight);
        }
        void Render(DrawingContext dc,double width,double height)
        {
            g=dc;zones.Clear();tips.Clear();
            scale=Math.Min(width/1316,height/848);
            W=Math.Min(1830,width/scale);H=Math.Min(1100,height/scale);
            left=(width-W*scale)/2;top=(height-H*scale)/2;
            Box(0,0,width,height,Shadow);
            g.PushTransform(new MatrixTransform(scale,0,0,scale,left,top));
            g.PushClip(new RectangleGeometry(new Rect(0,0,W,H)));
            Map();TopBar();Deck();
            if(caseId>=0)CasePanel();
            if(screen!="")
            {
                zones.Clear();tips.Clear();Box(0,0,W,H,0x0c0907,183);
                if(screen=="court") Court();
                else if(screen=="summary") Summary();
                else if(screen=="night") Night();
                else if(screen=="end") End();
                else if(screen=="log") Journal();
                else if(screen=="company") Company();
                else if(screen=="vow") Vow();
                else if(screen=="rules") Rules();
                else if(screen=="local") HearingPanel();
                else if(screen=="town") TownPanel();
                else if(screen=="survey") SurveyPanel();
                else Menu();
            }
            if(notice!=""&&sealStart<0)
            {
                double nw=Measure(notice,18)+46, ny=Header+20;
                Box((W-nw)/2,ny,nw,43,Dark,247,3);Frame((W-nw)/2,ny,nw,43,Edge);
                T(notice,(W-nw)/2,ny+10,18,Gold,nw,1);
            }
            if(tipOn&&help!=""&&!drag&&sealStart<0)
            {
                double tw=Math.Min(340,Measure(help,16,false,true)+28);
                var t=TextBlock(help,16,Light,false,true);t.MaxTextWidth=tw-22;
                double x=Math.Max(8,Math.Min(W-tw-8,pointer.X+14)),y=pointer.Y-t.Height-38;
                if(y<8)y=pointer.Y+23;
                Box(x,y,tw,t.Height+19,Shadow,250,3);Frame(x,y,tw,t.Height+19,0x90744a);
                g.DrawText(t,new Point(x+11,y+9));
            }
            if(drag&&dragWho>=0)
            {
                g.PushOpacity(.93);g.PushTransform(new RotateTransform(-6,pointer.X,pointer.Y));
                Card(dragWho,pointer.X-54,pointer.Y-145,108,149,true);g.Pop();g.Pop();
            }
            g.Pop();g.Pop();
        }

        void TopBar()
        {
            Wash(0,0,W,Header,0x261f18,0x171411);
            Line(0,Header-4,W,Header-4,Edge);Line(0,Header-1,W,Header-1,Fine);
            Icon("logo",23,17,185,0xecc88e);Add("rules",16,7,203,68,"Как играть    ·    F1");
            double x=231,unit=(W-356)/5.5;
            for(int i=0;i<5;i++)
            {
                double w=unit*(i==0||i==3?1.2:i==4?1.1:1);
                Line(x,17,x,65,Edge,1,145);
                int n=S.Values[i];bool alarm=i==3?n>=76:i<3&&n<21;
                int col=alarm?Red:i>=3?0xe2a971:Gold;
                Icon(Signs[i],x+13,23,36,col);
                double l=x+57,span=w-73;
                string num=n+(i==4?" / "+game.Book.Goal:"");
                T(Stats[i],l,22,17,Paper,span-Measure(num,21)-4);
                T(num,l,17,21,alarm?Red:Light,span,2);
                Box(l,52,span,5,0x473b2c);
                Wash(l,52,Math.Max(.1,span*Math.Min(1,n/(i==4?(double)game.Book.Goal:100))),5,col,alarm?0x9c3023:0xa98247);
                Add(i==4?"vow":"rules",x+2,10,w-4,62,Stats[i]+"   ·   "+n+". "+Warnings[i]);
                x+=w;
            }
            Line(x,17,x,65,Edge);
            IconButton("log","book",W-109,20,"Летопись");IconButton("menu","menu",W-59,20,"Меню    ·    Esc");
        }
        void IconButton(string id,string glyph,double x,double y,string helpText)
        {
            bool hot=Hot(id);if(hot)Box(x,y,42,42,0x51402c,174,3);
            Icon(glyph,x+8,y+8,26,hot?Light:Gold);Add(id,x,y,42,42,helpText);
        }
        void Ribbon(string text,double x,double y,double w,double h,int bg,int col,double font)
        {
            Poly(bg,new Point(x,y),new Point(x+w,y),new Point(x+w-6,y+h/2),new Point(x+w,y+h),
                new Point(x,y+h),new Point(x+6,y+h/2));
            T(text,x+11,y+(h-font*1.22)/2,font,col,w-22,1);
        }
        void Compass(double cx,double cy)
        {
            g.PushTransform(new TranslateTransform(cx,cy));
            const int c=0x422a17;
            Disc(0,0,29,-1,c,1.4);Disc(0,0,23,-1,c);
            for(int i=0;i<8;i++)
            {
                g.PushTransform(new RotateTransform(i*45));
                double l=i%2==0?37:24;
                Poly(c,new Point(0,-l),new Point(-6,-6),new Point(0,0));
                Line(0,-l,6,-6,c);Line(6,-6,0,0,c);g.Pop();
            }
            Disc(0,0,5,0xcfaa71,c,1.5);
            T("С",-10,-54,13,c,20,1,true);T("Ю",-10,38,13,c,20,1,true);
            T("З",-55,-8,13,c,20,1,true);T("В",35,-8,13,c,20,1,true);g.Pop();
        }
        void Deck()
        {
            double y=H-Tray;
            Wash(0,y,W,Tray,0x2b2218,0x14120f);Line(0,y,W,y,Fine);Line(0,y+4,W,y+4,Edge);
            var ids=game.Roster();
            bool ready=S.Plans.Count==2;
            T("Опричники",30,y+39,27,Hot("company")?Light:Gold);
            Icon("book",200,y+42,24);T("Свободны "+ids.Count(game.Free)+" из "+ids.Count,31,y+77,16,Muted,0,0,false,true);
            Add("company",20,y+26,216,76,"Состав отряда и биографии");
            Line(30,y+112,226,y+112,Edge);
            Icon("crown",31,y+131,26);
            Para("Царь ждёт вестей из "+game.Town(game.Day.Want).From,66,y+122,174,17,Gold,52);
            Add("case:"+game.Day.Want,26,y+117,213,66);
            double leftEdge=244,room=W-488,step=142;
            slots=(int)Math.Floor(room/step);
            bool more=ids.Count>slots;
            if(more)slots=Math.Max(1,(int)Math.Floor((room-76)/step));
            first=Math.Max(0,Math.Min(first,ids.Count-slots));
            int shown=Math.Min(ids.Count,slots);
            double start=(W-step*shown)/2+6;
            if(more)
            {
                if(first>0)Flip("scroll:-1",leftEdge,y+63,false);
                if(first+slots<ids.Count)Flip("scroll:1",W-leftEdge-36,y+63,true);
            }
            for(int i=0;i<shown;i++)
            {
                int id=ids[i+first];double x=start+i*step;
                bool pick=selected==id;
                if(dragWho==id&&drag)g.PushOpacity(.36);
                double cy=y-1-(pick?14:Hot("person:"+id)?9:0);
                Card(id,x,cy,130,184,false);
                if(dragWho==id&&drag)g.Pop();
                var a=game.Agent(id);var p=game.Job(id);
                string note=p==null?a.Name+" · "+a.Role+". "+a.Bio:game.Town(p.Case).Name+" · "+game.See(p.Case).Orders[p.Action].Name;
                Add("person:"+id,x,cy,130,184,caseId>=0?"":note);
            }
            double bx=W-235,by=y+55;
            Wash(bx,by,207,87,ready?0x9d341f:Hot("summary")?0x624829:0x493720,ready?0x622013:0x2d2216);
            Frame(bx,by,207,87,ready?0xd19662:0x98784a);Frame(bx+4,by+4,199,79,0x21180e);
            Icon(ready?"moon":"seal",bx+15,by+17,26,Gold);
            T(ready?"К докладу":"Поручения",bx+47,by+18,19,Light,102);
            T(S.Plans.Count+" / 2",bx+157,by+18,18,Gold,39,1);
            T(ready?"Сверить приказы":S.Plans.Count==1?"Осталась одна печать":"Две печати на день",bx,by+49,15,Paper,207,1,false,true);
            Add("summary",bx,by,207,87);
        }
        void Flip(string id,double x,double y,bool right)
        {
            Box(x,y,36,64,Hot(id)?Edge:0x35291c,240,2);Frame(x,y,36,64,Edge);
            T(right?"›":"‹",x,y+6,38,Gold,36,1);Add(id,x,y,36,64);
        }
        void Card(int id,double x,double y,double w,double h,bool ghost)
        {
            var a=game.Agent(id);var p=game.Job(id);
            string away=game.Away(id);bool busy=away!=null||p!=null,pick=selected==id&&!ghost;
            bool hot=!ghost&&Hot("person:"+id);
            double bottom=y+h;
            if(pick||hot) Haze(x+w/2,y+h/2,w*.82,h*.83,0xd5973f,147);
            Box(x-2,y+3,w+4,h+1,0x100b06,190,7);
            Box(x,y,w,h,pick?0x46321a:0x1d1710,255,6);
            Pic("face"+id,x+5,y+5,w-10,h*.61,.35);
            if(busy)Box(x+5,y+5,w-10,h*.62,0x151514,138);
            Wash(x+4,y+h*.405,w-8,h*.26,pick?0x46321a:0x1d1710,pick?0x46321a:0x1d1710,0,255);
            Frame(x,y,w,h,pick?0xffdc92:hot?Gold:busy?Edge:0xb18a50,pick?2.1:1.3,6);
            Frame(x+4,y+4,w-8,h-8,pick?Gold:Edge,1,3);
            foreach(double xx in new[]{x+7,x+w-7})foreach(double yy in new[]{y+7,bottom-7})Diamond(xx,yy,2.8,Gold);
            T(a.Name,x+6,bottom-77,23,Light,w-12,1);
            T(p!=null?game.Town(p.Case).Name:away??a.Role,x+6,bottom-49,16,Gold,w-12,1);
            if(!busy)
            {
                int count=a.Bonus.Count(n=>n!=0);
                double ww=Math.Min(w-17,count==1?47:100);
                Values(a.Bonus,x+(w-ww)*.5,bottom-28,ww,false,16,false);
            }
            else T(p!=null?"В пути":"До утра",x+6,bottom-29,15,Muted,w-12,1,false,true);
            if(pick){Disc(x+w-17,y+17,11,Gold,Dark);Icon("done",x+w-25,y+9,16,Dark);}
            if(!ghost&&game.Newcomers().Contains(id)&&!busy){
                Box(x+2,y,69,21,0x68451e,247,2);T("Новичок",x+2,y+1,13,Light,69,1,true,true);
            }
        }
    }
}

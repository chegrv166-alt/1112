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
        static readonly string[] Crests={"wheat","cross","war","scale","crown"};
        static string MissionCrest(int art)
        {
            return art>=0&&art<Crests.Length?Crests[art]:"pin";
        }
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
            if(screen=="prologue") Prologue();
            else{
                Map();TopBar();Deck();
                if(caseId>=0)CasePanel();
            }
            if(screen!=""&&screen!="prologue")
            {
                zones.Clear();tips.Clear();Box(0,0,W,H,0x0c0907,183);
                if(screen=="court") Court();
                else if(screen=="council") CrownPanel();
                else if(screen=="royalRecord") RoyalRecord();
                else if(screen=="summary") Summary();
                else if(screen=="night") Night();
                else if(screen=="stable"||screen=="memory") Stable();
                else if(screen=="horseshoe"||screen=="memoryNight") Horseshoe();
                else if(screen=="end") End();
                else if(screen=="log") Journal();
                else if(screen=="company") Company();
                else if(screen=="training") TrainingPanel();
                else if(screen=="inquests") InquestDesk();
                else if(screen=="evidencePrint") EvidencePrint();
                else if(screen=="treasury") TreasuryPanel();
                else if(screen=="treason") TreasonPanel();
                else if(screen=="yard") YardPanel();
                else if(screen=="vow") Vow();
                else if(screen=="rules") Rules();
                else if(screen=="local") HearingPanel();
                else if(screen=="woodcut") WoodcutPanel();
                else if(screen=="town") TownPanel();
                else if(screen=="townPrint") TownPrintPanel();
                else if(screen=="survey") SurveyPanel();
                else if(screen=="lands") LandPanel();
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
            T(CalendarDate.Year,16,10,26,Hot("rules")?Light:Gold,203,1,true);
            T(CalendarDate.Era,16,44,16,Paper,203,1);
            Add("rules",16,7,203,68,"Как играть    ·    F1");
            double x=231,unit=(W-500)/5.5;
            for(int i=0;i<5;i++)
            {
                double w=unit*(i==0||i==3?1.2:i==4?1.1:1);
                Line(x,17,x,65,Edge,1,145);
                int n=S.Values[i],col=StandingColor(i,n);
                Icon(Signs[i],x+13,23,36,col);
                double l=x+57,span=w-67;
                bool echo=i==4&&S.History.Count>=2&&S.History[S.History.Count-2].Delta[4]>0;
                T(i==4?"Книга мёртвых":Stats[i],l,15,16,echo?Gold:Paper,span);
                if(echo)Diamond(x+47,22,4,Red);
                T(Standing(i,n),l,38,19,col,span);
                Add(i==4?"vow":i==0?"council":"rules",x+2,10,w-4,62,(i==0?"Царь помнит · Открыть государеву палату. ":"")+Stats[i]+"   ·   "+Standing(i,n)+". "+Warnings[i]);
                x+=w;
            }
            Line(x,17,x,65,Edge);
            var files=game.Dossiers().ToArray();
            int open=files.Count(f=>f.Open);
            bool due=files.Any(f=>f.Open&&f.File.Last==S.D+1&&(S.Inquiry==null||S.Inquiry.File!=f.Index||S.Inquiry.Person!=-1));
            Box(W-258,16,84,50,Hot("inquests")?0x594126:due?0x692c1e:0x362a1e);
            Frame(W-258,16,84,50,due?Red:Edge);
            Icon("eye",W-252,22,21,Gold);
            T("Сыск",W-227,22,16,Light,46,1,true);
            T(due?"Срок!":S.Inquiry!=null?"К печати":"Дел "+open,W-256,44,13,due?Red:Gold,80,1,true,true);
            if(files.Length>0)Add("inquests",W-258,16,84,50,"Сыскной приказ · Одно действие за ход. "+(due?"Сегодня истекает срок.":"Собирай улики и выноси приговоры."));
            else Hint(W-258,16,84,50,"Сыск откроется после завершения хода из прежней версии.");
            Box(W-166,20,50,42,Hot("treasury")?0x51402c:0x231b13,180,3);
            Frame(W-166,20,50,42,Edge);
            T((game.TreasuryOpen?game.SilverNow.ToString():"—"),W-164,24,16,Gold,46,1,true);
            T("Казна",W-164,43,11,Paper,46,1,false,true);
            if(game.TreasuryOpen)Add("treasury",W-166,20,50,42,"Казна опричнины. Доступно для приказов: "+game.Spendable);
            else Hint(W-166,20,50,42,"Казна откроется после завершения хода из прежней версии.");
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
            var ids=game.Roster();
            bool ready=S.Plans.Count==2;
            // As with town names, soften the engraving only under the lettering.
            Haze(124,y+69,190,69,0xffe6b1,245);
            Haze(126,y+142,188,57,0xffe6b1,235);
            int heading=Hot("company")?Terracotta:Ink;
            T("Опричники",30,y+37,26,heading,162,0,true);
            Icon("book",200,y+42,24,heading);
            T("Свободны "+ids.Count(game.Free)+" из "+ids.Count,31,y+76,16,Ink,195,0,true,true);
            Add("company",20,y+26,216,76,"Состав отряда и биографии");
            Line(30,y+109,226,y+109,Ink,1,160);
            int request=Hot("council")||game.ReservedSeal||game.NeedsAnswer?Terracotta:Ink;
            Icon("crown",30,y+119,24,request);
            T(game.PaperTitle()+"  ›",59,y+121,17,request,171,0,true);
            Add("council",23,y+112,211,37,"Слова под печатью, указы и милости царя");
            T("Доклад из "+game.Town(game.Day.Want).From,30,y+152,16,Hot("case:"+game.Day.Want)?Terracotta:Ink,198);
            Add("case:"+game.Day.Want,26,y+149,210,35);
            double leftEdge=244,room=W-488,step=Math.Min(164,Math.Max(136,room/Math.Max(1,ids.Count)));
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
                Card(id,x,cy,step-12,188,false);
                if(dragWho==id&&drag)g.Pop();
                var a=game.Agent(id);var p=game.Job(id);
                string note=game.OnYard(id)?game.YardTitle(S.Yard)+" · Нажми, чтобы открыть двор.":game.OnInquiry(id)?game.InquiryTitle(S.Inquiry)+" · Нажми, чтобы открыть сыск.":game.OnLandDuty(id)?"Поручитель: "+game.RegionName(S.Posting.Region):game.OnLeave(id)?"Отпущен со двора":p==null?a.Address+"\n"+Benefit(a)+"\n"+(game.Away(id)==null?a.Bio:game.Away(id)+". Пропустит этот ход."):a.FullName+"\n"+game.Town(p.Case).Name+" · "+game.Chosen(p).Name;
                Add("person:"+id,x,cy,step-12,188,(caseId>=0?Benefit(a):note)+"\nПравая кнопка · Послужной список");
            }
            double bx=W-235,by=y+(game.TreasuryOpen?82:55);
            if(game.TreasuryOpen){
                int count=game.YardHeads().Count(h=>h>=0);
                Button("yard",S.Yard==null?"Двор   ·   "+count+" из "+Game.Plots:"Двор   ·   К печати",bx,y+26,207,46,S.Yard==null?0:1,"book");
            }
            if(ready)Wash(bx,by,207,87,Hot("summary")?0xb94628:0x9d341f,0x622013);
            else Haze(bx+103,by+43,188,88,0xffedc4,248);
            int accent=ready?Gold:Hot("summary")?Terracotta:Ink;
            Frame(bx,by,207,87,accent,1.5);Frame(bx+4,by+4,199,79,Ink);
            Icon(ready?"moon":"seal",bx+15,by+17,26,accent);
            T(ready?"К докладу":"Поручения",bx+47,by+18,19,ready?Light:accent,102,0,true);
            T(S.Plans.Count+" / 2",bx+157,by+18,18,accent,39,1,true);
            T(ready?"Сверить приказы":S.Plans.Count==1?"Осталась одна печать":"Две печати на ход",bx,by+49,15,ready?Paper:Ink,207,1,true,true);
            Add("summary",bx,by,207,87);
        }
        void Flip(string id,double x,double y,bool right)
        {
            Box(x,y,36,64,Hot(id)?Edge:0x35291c,240,2);Frame(x,y,36,64,Edge);
            T(right?"›":"‹",x,y+6,38,Gold,36,1);Add(id,x,y,36,64);
        }
    }
}

using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Oprich
{
    sealed partial class Board
    {
        void Hamlet(double x,double y,double k,int j)
        {
            g.PushTransform(new MatrixTransform(k,0,0,k,x,y));
            Haze(0,0,21,11,0xf5dfaa,243);
            int roof=game.Book.Towns[j].Land==1?0x863520:0x53432b;
            Line(-16,3,14,3,Ink,1.3);Line(-12,5,8,5,Ink,.8);
            int spire=j%3==0?3:0;
            Box(-4,-10-spire,8,10+spire,Ink);Box(-3,-9-spire,4,8+spire,0xf6d9a1);
            Box(-2,-8-spire,1.5,4,Ink);
            if(j%2==0){
                Disc(0,-11-spire,3.8,roof,Ink,.9);Line(-1,-13-spire,-2,-11-spire,Ground,.85);
            }
            Poly(roof,new Point(-4,-10-spire),new Point(0,-17-spire),new Point(4,-10-spire));
            Line(0,-16-spire,0,-20-spire,Ink,.9);Line(-1.6,-19-spire,1.6,-19-spire,Ink,.95);
            Box(-10,-5,20,7,0xf6dda9);Frame(-10,-5,20,7,Ink,1.1);
            for(int i=-2;i<3;i++)Box(i*3-1,-6,2,2,Ink);
            for(int i=-1;i<=1;i+=2){
                int a=i*9,b=i<0?-8:-7-j%3;
                Box(a-3,b,6,2-b,0xf0cd91);Frame(a-3,b,6,2-b,Ink,1.1);
                Line(a,b+2,a,b+4,Ink,1.3);
                for(int q=0;q<3;q++)Line(a+1,b+3+q*2,a+3,b+1+q*2,Ink,.7);
                Poly(roof,new Point(a-4,b),new Point(a,b-5),new Point(a+4,b));
                Line(a-4,b,a,b-5,Ink,.9);Line(a,b-5,a+4,b,Ink,.9);
            }
            Disc(0,0,2.4,Ink);Box(-2.4,0,4.8,3,Ink);
            if(j==0){
                // Moscow contains both administrations. Divide its shield, not the whole district.
                g.DrawGeometry(B(0xf4d693),Stroke(Ink,1.3),Geometry.Parse("M-5 -7 L5 -7 5 -1 Q5 3 0 5 Q-5 3 -5 -1 Z"));
                Poly(0xa04526,new Point(-4.4,-6.4),new Point(0,-6.4),new Point(0,4.2),new Point(-4.3,1));
                Line(0,-6.8,0,4.4,Ink,.7);
            }
            g.Pop();
        }

        // Each trace changes the drawing itself. The accompanying caption comes from the actual case.
        void TraceArt(double x,double y,int kind)
        {
            g.PushTransform(new TranslateTransform(x,y));
            if(kind==0){
                Haze(0,0,69,32,0x82934e,220);
                for(int j=0;j<7;j++){
                    Line(-50+j*4,5,-36+j*4,-8,0x5c5224,1.5);
                    Line(13+j*4,5,28+j*4,-5,0x5c5224,1.3);
                }
                Poly(Ink,new Point(19,-4),new Point(27,-22),new Point(34,-4));
                Poly(Ground,new Point(21,-5),new Point(27,-18),new Point(30,-5));
                for(int j=0;j<4;j++){
                    g.PushTransform(new RotateTransform(j*90+30,27,-20));
                    Line(27,-20,27,-33,Ink,1.4);Box(24,-32,3,8,Ink);g.Pop();
                }
                Disc(27,-20,2,Gold,Ink);
            }else if(kind==1){
                Haze(0,0,61,24,0x633f24,167);
                for(int side=-1;side<=1;side+=2){
                    for(int i=14;i<38;i+=4)Line(side*i,3,side*i,-8+i*.13,Ink,2);
                    Line(side*12,-1,side*40,-1,Ink,2);
                    Line(23*side,-4,23*side,-31,Ink,1.8);
                    Poly(Ink,new Point(23*side,-31),new Point(40*side,-25),new Point(23*side,-20));
                }
            }else if(kind==2){
                Haze(0,-5,65,41,0x6a1114,230);
                for(int i=0;i<11;i++){
                    g.PushTransform(new RotateTransform(32.7*i));
                    Line(0,-20,3,-24,Terracotta,1.5);Line(3,-24,0,-31,Ink,1);Line(0,-31,4,-35-i%4,Ink,.9);g.Pop();
                }
                Disc(0,-1,22,-1,Terracotta,1.7);Disc(0,-1,19,-1,Ink,1);
                Disc(29,-20,11,0x53201a);Icon("eye",20,-29,18,0xffcb97);
            }else{
                Haze(0,0,56,26,0x453526,179);
                for(int i=0;i<3;i++){
                    int a=i==0?-25:12+i*9;
                    for(int j=0;j<9;j++)Haze(a+j+Math.Sin(j)*2,-7-4*j,7+j*.8,10,0x281e1c,(byte)(145-j*11));
                    Line(a-5,3,a-6,-10,Ink,2);
                    Line(a+6,3,a+7,-7,Ink,2);
                    Line(a-7,-9,a+5,1,Ink,2);Line(a-6,3,a+7,2,Ink,2);
                }
            }
            g.Pop();
        }

        void HearingPanel()
        {
            int z=activeZone;
            var h=game.Local(z);var town=game.Book.Towns[h.Town];
            double w=912,height=518,x=(W-w)*.5,y=(H-height)*.5,l=x+34,span=w-68;
            Cover(x,y,w,height);
            Cap(game.LandName(h.Town)+"   ·   "+town.Name,l,y+28,span-178);
            HistoryNote(h.Basis,x+w-196,y+24);
            Woodcut(3+z,l+span-312,y+66,312);
            T(h.Title,l,y+62,33,Light,span-336);
            Para(h.Story,l,y+113,span-336,20,Paper,117);
            bool mine=S.Writ!=null&&S.Writ.Zone==z;
            string prompt=S.Writ==null?"Одно местное распоряжение за ход. Посланник не нужен.":
                mine?"Можно изменить распоряжение до печати.":
                "Новый выбор отменит распоряжение для города "+game.Book.Towns[game.Local(S.Writ.Zone).Town].Name+".";
            T(prompt,l,y+239,17,Gold,span);
            for(int i=0;i<2;i++){
                string id="writ:"+i;var a=h.Choices[i];
                bool chosen=mine&&S.Writ.Choice==i;
                bool poor=!game.CanPayLocal(a);
                double yy=y+276+i*68;
                Box(l,yy,span,60,poor?0x211c16:chosen?0x594126:Hot(id)?0x453324:0x32281f,255,2);
                Frame(l,yy,span,60,chosen?Gold:Edge);
                if(chosen)Icon("done",l+12,yy+17,25,Gold);
                else if(a!=game.Book.Gazette.Duties[z][S.D].Choices[i])Icon("book",l+12,yy+17,25,Gold);
                else Diamond(l+23,yy+30,5,a.Kind==2?Red:Gold);
                T(a.Text,l+46,yy+(game.TreasuryOpen&&a.Silver!=0?9:18),19,poor?Muted:Light,span-303);
                if(game.TreasuryOpen&&a.Silver!=0)T(SilverLabel(a.Silver)+(poor?" · не хватает":""),l+46,yy+34,14,poor?Red:a.Silver>0?Good:Gold,span-303);
                Values(a.Cost,l+span-241,yy+20,227,true,17);
                if(poor)Hint(l,yy,span,60,"Не хватает серебра: проверь казну.");
                else Add(id,l,yy,span,60,(a!=game.Book.Gazette.Duties[z][S.D].Choices[i]?"Открыто прежним решением. ":"")+"На карте после печати · "+a.Mark);
            }
            Button("local:"+(1-z),game.Book.Towns[game.Local(1-z).Town].Name,l,y+431,168,52);
            if(mine)Button("unwrite","Отозвать",l+174,y+431,147,52);
            if(game.TreasuryOpen)Button("treasury","Казна · "+game.Spendable,l+329,y+431,141,52);
            Button("close","К карте",l+span-172,y+431,172,52,1);
        }

        void TownPanel()
        {
            var town=game.Book.Towns[activeTown];
            var history=game.Marks().Where(t=>t.Town==activeTown).Reverse().ToArray();
            int pages=Math.Max(1,(history.Length+2)/3);
            double w=666,h=history.Length==0?336:334+Math.Min(history.Length,3)*93,
                x=(W-w)*.5,y=(H-h)*.5,l=x+33,span=w-66;
            Cover(x,y,w,h);
            Cap(game.LandName(activeTown)+"   ·   Городская летопись",l,y+27,span-36);
            T(town.Name,l,y+60,32,Light,span-87);Hamlet(x+w-81,y+98,1.8,activeTown);
            Para(town.Note,l,y+126,span,18,Paper,89);
            double yy=y+216;
            if(history.Length==0)T("Записей пока нет.",l,yy,17,Muted);
            foreach(var t in history.Skip(page*3).Take(3)){
                Line(l,yy,l+span,yy,Edge);
                T("Ход "+t.Day+"   ·   "+t.Caption,l,yy+9,20,t.Kind==2?Red:Gold,span-208);
                Values(t.Delta,l+span-202,yy+12,202,true,15);
                T(t.Case+"   ·   "+t.Action,l,yy+46,17,Light,span);
                yy+=93;
            }
            if(pages>1)Pager(l,y+h-71,span,pages);
            else Button("close","К карте",l,y+h-72,span,46,1);
        }
    }
}

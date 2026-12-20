using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Oprich
{
    sealed partial class Board
    {
        const int Vellum=0xf5e4ce, Soot=0x291e16, RollSize=6;
        int inspected=-1,servicePage;
        bool ledger;

        string Benefit(Agent a)
        {
            var bonus=game.OfficerBonus(a.Id);
            return String.Join("    ·    ",Enumerable.Range(0,5).Where(i=>bonus[i]!=0)
                .Select(i=>Stats[i]+" "+Arrow(i,bonus[i])));
        }
        void Portrait(int id,double x,double y,double side)
        {
            // Keep the entire woodcut, including the tall hats, inside a square.
            Box(x,y,side,side,Vellum);
            double m=Math.Max(1,side*.025);
            Pic("face"+id,x+m,y+m,side-2*m,side-2*m);
            Frame(x,y,side,side,0x765337,.9);
        }
        void PrinterRule(double x,double y,double w,int color)
        {
            double mid=x+w/2;
            Line(x,y,mid-13,y,color,.86);
            Line(mid+13,y,x+w,y,color,.86);
            Diamond(mid,y,3.8,color);
            Diamond(mid-8,y,1.8,color);Diamond(mid+8,y,1.8,color);
        }
        void Leaf(double x,double y,double size,int color)
        {
            g.PushTransform(new MatrixTransform(size,0,0,size,x,y));
            g.DrawGeometry(B(color),null,Geometry.Parse("M0 10 Q0 5 4 3 Q4 7 0 10 M2 13 Q4 7 9 7 Q7 11 2 13 M1 5 Q-2 2 1 -2 Q4 2 1 5 M-1 10 Q-1 5 -5 3 Q-5 7 -1 10 M-2 13 Q-4 7 -9 7 Q-7 11 -2 13"));
            Line(0,4,0,15,color,1);
            g.Pop();
        }

        void Card(int id,double x,double y,double w,double h,bool ghost)
        {
            var a=game.Agent(id);var p=game.Job(id);
            string away=game.OnLandDuty(id)?"Поручитель":game.OnLeave(id)?"В отпуске":game.Away(id);bool busy=away!=null||p!=null,pick=selected==id&&!ghost;
            bool hot=!ghost&&Hot("person:"+id);
            if(ghost){
                g.PushTransform(new MatrixTransform(w/140,0,0,h/188,x,y));
                x=0;y=0;w=140;h=188;
            }
            double bottom=y+h,mid=x+w*.5;
            if(pick||hot)Haze(mid,y+h/2,w*.82,h*.83,0xd5973f,160);
            Box(x-2,y+3,w+4,h+1,0x100b06,190,4);
            Box(x,y,w,h,pick?0xf9cf7f:0x9b7850,255,3);
            Box(x+2,y+2,w-4,h-4,Vellum,255,1.5);
            Wash(x+2,y+2,11,h-4,0x955526,0x955526,77,0,true);
            Wash(x+w-13,y+2,11,h-4,0x955526,0x955526,0,77,true);
            double side=Math.Min(109,w-14);
            Pic("face"+id,mid-side/2,y+8,side,side);
            Line(x+10,y+116,x+w-10,y+116,Soot,1.25);
            foreach(double u in new[]{x+12,x+w-12})Diamond(u,y+11,2,Soot);
            T(a.Given,x+7,y+116,15,Soot,w-14,1);
            T(a.Name,x+7,y+132,17.5,Soot,w-14,1,true);
            if(busy)Box(x+2,y+2,w-4,154,Dark,81);
            int baseColor=pick?0x68411c:hot?0x4c3824:0x241d16;
            Box(x+3,bottom-32,w-6,29,baseColor);
            if(!busy){
                var bonus=game.OfficerBonus(id);
                double wide=Math.Min(w-14,bonus.Count(n=>n!=0)==1?46:96);
                Values(bonus,mid-wide*.5,bottom-28,wide,false,16,false);
            }else{
                Icon(p!=null?"done":"moon",x+10,bottom-27,17,Gold);
                T(p==null?away:game.Town(p.Case).Name,x+30,bottom-27,15,Paper,w-39,1);
            }
            Frame(x+4,y+4,w-8,h-8,Soot,1);
            Frame(x,y,w,h,pick?0xffdb8b:hot?Gold:busy?Edge:0xae8a58,pick?2.5:1.1,3);
            if(pick){Disc(x+w-16,y+16,12,Dark,Gold,1.3);Icon("done",x+w-25,y+7,18,Gold);}
            if(!ghost&&game.Newcomers().Contains(id)&&!busy){
                Box(x+1,y+1,61,19,Soot);T("Прибыл",x+1,y+2,12.5,Light,61,1,true,true);
            }
            if(!ghost){
                int rank=Math.Min(3,game.Assignments(id)/4);
                for(int j=0;j<rank;j++)Diamond(x+10+10*j,y+107,3,Terracotta);
            }
            if(ghost)g.Pop();
        }

        void OpenRoll(int who=-1)
        {
            var ids=game.Roster();
            ledger=ids.Contains(who);servicePage=0;
            if(ledger)inspected=who;
            else if(ids.Contains(selected))inspected=selected;
            if(!ids.Contains(inspected))inspected=ids.First();
            Show("company");page=ids.IndexOf(inspected)/RollSize;
        }
        void Company()
        {
            var ids=game.Roster();int pages=(ids.Count+RollSize-1)/RollSize;
            var men=ids.Skip(page*RollSize).Take(RollSize).ToArray();
            if(!men.Contains(inspected))inspected=men.First();
            double w=1032,h=732,x=(W-w)*.5,y=(H-h)*.5;
            Cover(x,y,w,h);
            double l=x+19,top=y+18,paper=422,ph=h-36,right=l+paper+32,r=x+w-32,span=r-right;
            var a=game.Agent(inspected);
            Box(l+4,top+6,paper+1,ph,Shadow,184);
            Box(l,top,paper,ph,Vellum);
            Wash(l,top,32,ph,0xad6a2f,0xad6a2f,81,0,true);
            Wash(l+paper-43,top,43,ph,0xad6a2f,0xad6a2f,0,89,true);
            Wash(l,top,paper,58,0xb4763e,0xb4763e,62,0);
            Wash(l,top+ph-92,paper,92,0xb4763e,0xb4763e,0,95);
            Frame(l+8,top+8,paper-16,ph-16,Soot,1.65);
            Frame(l+12,top+12,paper-24,ph-24,Soot,.7);
            T("О П Р И Ч Н Ы Й    Д В О Р",l+34,top+26,15,Soot,paper-68,1,true);
            Leaf(l+51,top+27,1,Soot);Leaf(l+paper-51,top+27,1,Soot);
            PrinterRule(l+31,top+57,paper-62,Soot);
            Pic("face"+inspected,l+(paper-316)/2,top+67,316,316);
            Line(l+38,top+382,l+paper-38,top+382,Soot,1.5);
            T(a.Address,l+23,top+395,26.5,Soot,paper-46,1,true);
            T(Benefit(a),l+25,top+437,18,0x773b24,paper-50,1,true);
            PrinterRule(l+33,top+477,paper-66,0x765337);
            Para(a.Bio,l+34,top+499,paper-68,18,Soot,124);
            int count=S.History.Sum(e=>e.Plans.Count(p=>p.Person==a.Id));
            Line(l+34,top+632,l+paper-34,top+632,0x97754b,1);
            string link=ledger?"К списку опричников":"Послужной список   ·   "+count+" "+Word(count,"приказ","приказа","приказов");
            double tw=Measure(link,16,true,true);
            if(Hot("service"))Box(l+22,top+637,paper-44,39,0xd1ae7c,170);
            Icon(ledger?"back":"book",l+(paper-tw)*.5-16,top+646,22,Terracotta);
            T(link,l+39,top+646,16,Terracotta,paper-53,1,true,true);
            Add("service",l+20,top+634,paper-40,45);
            if(ledger){PersonalLedger(a,right,y,span);return;}

            Cap("Ход "+(S.D+1)+"   ·   Свободны "+ids.Count(game.Free)+" из "+ids.Count,right,y+29,span-48);
            T("Опричники",right,y+55,33,Light);
            Button("training","Чины и прокачка",r-184,y+54,184,42,1,"seal");
            double ry=y+112,row=Math.Min(103,445.0/men.Length);
            var heads=game.YardHeads();
            foreach(int id in men){
                var man=game.Agent(id);var job=game.Job(id);string away=game.OnLandDuty(id)?"Поручитель":game.OnLeave(id)?"В отпуске":game.Away(id),cmd="inspect:"+id;
                bool pick=inspected==id;
                Line(right,ry,r,ry,Edge);
                if(pick||Hot(cmd))Box(right,ry,span,row,pick?0x4c3823:0x392c1f);
                if(pick)Box(right,ry,3,row,Gold);
                double side=Math.Min(72,row-14),b=ry+row*.5;
                Portrait(id,right+13,b-side/2,side);
                double tx=right+side+29;
                T(man.FullName,tx,b-27,20.5,pick?Gold:Light,r-tx-119);
                string status=away!=null?away+"  ·  Весь ход":job!=null?game.Town(job.Case).Name+"  ·  В пути":"Свободен";
                int office=Array.IndexOf(heads,id);
                if(game.DoubleAgent(id))status+="  ·  Двойной агент";
                if(office>=0&&game.Free(id))status+="  ·  "+Game.Services[office].Name;
                T(status,tx,b+5,16,game.Free(id)?Good:Muted,r-tx-111,0,false,true);
                Values(game.OfficerBonus(id),r-124,b-9,110,true,16);
                Add(cmd,right,ry,span,row);
                ry+=row;
            }
            Line(right,ry,r,ry,Edge);
            double qy=y+h-154;
            var current=game.Job(inspected);
            if(pages>1)Pager(right,qy,span,pages);
            else{
                Cap(current==null?"Служба при царе":"Выданный приказ",right,qy-6);
                string detail=current==null?a.Service:game.Town(current.Case).Name+"  ·  "+game.Chosen(current).Name;
                Para(detail,right,qy+19,span,17,Paper,43);
            }
            SelectOfficer(a,right,y+h-88,span);
        }

        void PersonalLedger(Agent a,double x,double y,double w)
        {
            Cap("В отряде с "+a.Day+"-го хода",x,y+29);
            T("Послужной список",x,y+55,32,Light,w-34);
            Para(a.Service,x,y+107,w,18,Paper,55);
            double ry=y+182;
            var entries=Enumerable.Range(0,S.History.Count).Reverse()
                .Select(d=>Tuple.Create(d,S.History[d].Plans.FirstOrDefault(b=>b.Person==a.Id),false))
                .Where(e=>e.Item2!=null).ToList();
            var job=game.Job(a.Id);
            if(job!=null)entries.Insert(0,Tuple.Create(S.D,job,true));
            int pages=(entries.Count+3)/4;
            servicePage=Math.Max(0,Math.Min(servicePage,pages-1));
            foreach(var e in entries.Skip(servicePage*4).Take(4)){
                int d=e.Item1;var p=e.Item2;
                var order=game.Chosen(p,d);
                Line(x,ry,x+w,ry,Edge);
                T((e.Item3?"В пути":"Ход "+(d+1))+"  ·  "+game.Town(p.Case,d).Name,x,ry+7,17,Gold,w-225);
                Icon(Kinds[order.Kind],x,ry+33,19,order.Kind==2?Red:Gold);
                T(order.Name,x+27,ry+30,17,Light,w-31);
                Values(game.Impact(p,d),x+w-218,ry+9,218,true,15);
                T(e.Item3?a.Line(order.Kind,order.Voice):order.Mark,x,ry+55,16,Muted,w);
                ry+=94;
            }
            if(pages>1){
                if(servicePage>0)Button("servicepage:"+(servicePage-1),"←",x,y+575,75,43);
                if(servicePage+1<pages)Button("servicepage:"+(servicePage+1),"→",x+w-75,y+575,75,43);
                T((servicePage+1)+" / "+pages,x+81,y+585,18,Gold,w-162,1);
            }
            if(entries.Count==0){
                Cap("Приказов ещё не было",x,ry);
                ry+=50;
                for(int i=0;i<3;i++){
                    Line(x,ry,x+w,ry,Edge);
                    Icon(Kinds[i],x+4,ry+20,24,Gold);
                    T(Actions[i],x+41,ry+18,18,Gold);
                    Para(a.Line(i),x+41,ry+49,w-51,18,Light,58);
                    ry+=116;
                }
            }
            SelectOfficer(a,x,y+644,w);
        }
        void SelectOfficer(Agent a,double right,double by,double span)
        {
            string travel=game.OnYard(a.Id)?"Занят при дворе":game.OnInquiry(a.Id)?"Ведёт сыск":game.OnLeave(a.Id)?"Отпущен со двора":game.OnLandDuty(a.Id)?"Назначен поручителем":game.Detention(a.Id)!=null?game.Detention(a.Id):game.Away(a.Id)!=null?"Вернётся на новом ходу":null;var current=game.Job(a.Id);
            if(travel!=null||current==null&&S.Plans.Count==2)
                Button("close",travel??"Обе печати заняты",right,by,span,55);
            else Button("appoint",current==null?"Выбрать "+a.To:"Открыть поручение",right,by,span,55,1);
        }
    }
}

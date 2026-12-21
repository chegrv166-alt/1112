using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Oprich
{
    sealed partial class Board
    {
        void Button(string id,string label,double x,double y,double w,double h,int type=0,string glyph="")
        {
            bool hot=Hot(id);
            if(type==2)Wash(x,y,w,h,hot?0xc44027:0xa8311e,0x732014);
            else if(type==1)Wash(x,y,w,h,hot?0xffdf9f:0xe9ca90,0xbf955e);
            else Wash(x,y,w,h,hot?0x554029:0x382d21,0x282119);
            Frame(x,y,w,h,type==2?0xd37454:hot||type==1?Gold:Edge,1,1);
            int color=type==1?Dark:type==2?Light:Gold;
            double size=h>48?21:18;
            double span=Math.Min(w-20,Measure(label,size)+(glyph==""?0:34));
            double xx=x+(w-span)/2;
            if(glyph!=""){Icon(glyph,xx,y+h/2-13,26,color);xx+=34;span-=34;}
            T(label,xx,y+h/2-size*.62,size,color,span,1);Add(id,x,y,w,h);
        }
        void Cover(double x,double y,double w,double h,bool close=true)
        {
            if(close)Add("close",0,0,W,H);
            zones.Add(new Hit(new Rect(x,y,w,h),"",""));
            Panel(x,y,w,h);
            if(close)IconButton("close","close",x+w-56,y+10,"Закрыть    ·    Esc");
        }
        void HistoryNote(int basis,double x,double y)
        {
            Box(x,y,121,28,Dark,229,2);
            Icon("book",x+7,y+5,18,Gold);
            T("Основа дела",x+31,y+4,15,Light,85);
            Hint(x,y,121,28,game.Book.Origins[basis]+" Сюжет дела вымышлен.");
        }
        void CasePanel()
        {
            int i=caseId;var c=game.See(i);var town=game.Town(i);var job=game.At(i);
            double w=646,h=job==null&&S.Plans.Count<2?510:447,x=PopupRight(i)?W-w-21:21,y=Header+(H-Header-Tray-h)/2;
            double dx=x+290,cw=w-310;
            zones.Insert(0,new Hit(new Rect(0,Header,W,H-Header-Tray),"close",""));
            zones.Add(new Hit(new Rect(x,y,w,h),"",""));
            tips.RemoveAll(t=>t.Area.IntersectsWith(new Rect(x,y,w,h)));
            Panel(x,y,w,h);
            Woodcut(i,x+6,y+6,260);
            HistoryNote(c.Basis,x+w-187,y+13);
            if(i==0&&S.D==0){
                Box(x+12,y+12,143,30,Dark,238,2);
                T("Савва и Марфа",x+17,y+17,16,Hot("stable")?Light:Gold,133,1);
                Add("stable",x+12,y+12,143,30,"Вернуться к разговору на конюшне");
            }
            Box(x+5,y+136,261,217,0x15120f,150);
            Line(x+266,y+6,x+266,y+354,Edge,1,156);
            string city="town:"+c.Town;
            Icon("pin",x+21,y+143,17);
            Cap(town.Name+"   ·   "+game.PlaceName(c.Town,S.D),x+45,y+141,188);
            T("›",x+238,y+132,27,Hot(city)?Light:Gold,18,1);
            Line(x+44,y+162,x+233,y+162,Hot(city)?Gold:Edge);
            Add(city,x+13,y+136,245,32,"О городе   ·   "+town.Name+"   ·   Открыть гравюру и летопись");
            T(c.Name,x+21,y+172,27,Light,226);
            Para(c.Text,x+21,y+215,226,17.5,Paper,127);
            IconButton("close","close",x+w-51,y+7,"Закрыть дело    ·    Esc");
            Line(x+6,y+354,x+w-6,y+354,Edge);
            if(job!=null||S.Plans.Count==2)
            {
                Cap(job==null?game.NoOrder(i):"Поручение выдано",dx,y+18,160);
                if(job!=null)
                {
                    Portrait(job.Person,dx,y+70,65);
                    Add("look:"+job.Person,dx,y+70,65,65,"Послужной список");
                    T(game.Agent(job.Person).FullName,dx+80,y+78,23,Light,cw-80);
                    T(town.Far&&game.Running(Site.Stable)?"Сменные кони":town.Far?"Дальний путь":"Вернётся на новом ходу",dx+80,y+110,16,Muted);
                    T(game.Chosen(job).Name,dx,y+158,21,Light,cw);
                    Values(game.Impact(job),dx,y+196,cw);
                    Para("Приказ можно отменить до доклада царю.",dx,y+237,cw,17,Muted);
                    Button("undo:"+i,"Отозвать поручение",dx,y+290,cw,45,0,"back");
                }
                else
                {
                    T("Обе печати заняты",dx,y+103,25,Light);
                    Values(game.Unsent(i),dx,y+152,cw);
                    Para("Можно отозвать одного из посланников и поручить ему это дело.",dx,y+203,cw,19);
                }
                Button(S.Plans.Count==2?"summary":"close",S.Plans.Count==2?"Сверить поручения":"Вернуться к карте",x+20,y+372,w-40,55,1);
                return;
            }
            Cap("Выбери приказ",dx,y+18);
            var special=game.Free(selected)?game.ServiceOrder(i,selected):null;
            var orders=special==null?c.Orders:c.Orders.Concat(new[]{special}).ToArray();
            double step=Math.Min(102,264.0/orders.Length);
            for(int j=0;j<orders.Length;j++)
            {
                var o=orders[j];
                int who=o.Agent??selected;
                bool busy=o.Agent.HasValue&&!game.Free(who),pick=o.Id==action,rite=o.Kind==2;
                bool costly=game.TreasuryOpen&&o.Silver!=0,poor=!game.CanPayOrder(o);
                string cmd="order:"+o.Id;
                double yy=y+48+step*j,rh=step-5,mid=yy+rh/2;
                int col=busy?Muted:rite?Red:Gold;
                Box(dx-5,yy,cw+6,rh,(busy||poor)?0x201c18:pick?(rite?0x562820:0x493622):Hot(cmd)?0x403326:0x2d251e);
                if(pick)Box(dx-5,yy,4,rh,col);
                Line(dx-4,yy+rh-1,dx+cw,yy+rh-1,rite?0x754533:Edge,1,173);
                Icon(Kinds[o.Kind],dx+6,mid-12,24,col);
                T(o.Name,dx+40,mid-19,orders.Length>5?16:18,busy||poor?Muted:Light,cw-(costly?128:65));
                string owner=o.Agent.HasValue?game.Agent(who).Name:"";
                string helpText=Actions[o.Kind]+"   ·   "+o.Name+(o==special?" · Приказ за 8 дел.":"");
                if(costly)T(SilverLabel(o.Silver),dx+cw-106,mid-20,13,poor?Red:o.Silver>0?Good:Gold,83,2,true,true);
                if(poor&&!busy){
                    T("Не хватает серебра",dx+40,mid+2,15,Red,cw-50);
                    Hint(dx-5,yy,cw+6,rh,SilverLabel(o.Silver)+". Открой казну, чтобы проверить резерв.");
                    continue;
                }
                if(busy){
                    string why=game.OnYard(who)?"занят при дворе":game.OnInquiry(who)?"ведёт сыск":game.OnLandDuty(who)?"назначен поручителем":game.OnLeave(who)?"в отпуске":game.Job(who)!=null?"уже получил приказ":game.Detention(who)!=null?Lower(game.Detention(who)):game.Away(who)!=null?"в отъезде":"не в отряде";
                    T(owner+" · "+why,dx+40,mid+2,15,Muted,cw-46);
                    Hint(dx-5,yy,cw+6,rh,owner+" "+why+". Этот приказ доступен только ему.");
                    continue;
                }
                if(o.Agent.HasValue){
                    T("Только "+owner,dx+40,mid+2,15,Gold,141);
                    helpText+=". Нажми, чтобы выбрать исполнителя. Печать останется у тебя.";
                }
                var change=game.OrderImpact(i,o,who);
                Values(change,o.Agent.HasValue?dx+185:dx+40,mid+2,o.Agent.HasValue?cw-194:cw-49,o.Agent.HasValue,15);
                Diamond(dx+cw-12,mid-10,6,col);Diamond(dx+cw-12,mid-10,pick?2:5,Dark);
                if(costly)helpText+=" "+SilverLabel(o.Silver)+(o.Silver>0?" поступит после печати.":" будет зарезервировано.");
                int cover=game.LandCover(i,o);
                if(cover!=0)helpText+=cover<0?" В этом округе у тебя есть прикрытие.":" В этом округе управа настороже.";
                Add(cmd,dx-5,yy,cw+6,rh,helpText);
            }
            T(game.NoOrder(i),dx,y+317,17,Muted);Values(game.Unsent(i),dx+118,y+317,cw-120,true,16);
            double bx=x+w-278,by=y+431;
            var chosen=game.FindOrder(i,action)??c.Orders.First(o=>!o.Agent.HasValue);
            Para(town.Name+"  →  "+Lower(chosen.Name),x+21,by+9,bx-x-38,19,Paper,52);
            if(selected<0){T("Выбери опричника",x+22,y+374,20,Gold,w-44,1);return;}
            var a=game.Agent(selected);bool risk=chosen.Kind==2;int fg=risk?Light:Dark;
            Portrait(selected,x+20,y+363,51);
            Add("look:"+selected,x+20,y+363,51,51,"Послужной список");
            T(a.FullName,x+85,y+363,19,Gold,298);
            T("Вклад",x+w-203,y+365,14,Muted,65,2,false,true);
            Values(game.OfficerBonus(a.Id),x+w-235,y+365,211,true,16);
            if(game.RoyalBlock(i,chosen.Id,selected))T(game.ReservedSeal?"Эта печать нужна для указа. Нажми «Отправить», чтобы пересмотреть его.":"Поручителю нельзя вести обряд до следующего хода.",x+85,y+390,16.5,Red,w-105);
            else if(S.D==7&&i==0&&S.Crown==1)T("Свой приказ отменит царскую защиту Луки.",x+85,y+390,16.5,Red,w-105);
            else if(game.DoubleAgent(selected))T(risk?"Двойной агент выдаст обряд. Скрытность упадёт.":"Двойной агент отведёт подозрения.",x+85,y+390,16.5,risk?Red:Good,w-105);
            else T(a.Line(chosen.Kind,chosen.Voice),x+85,y+390,16.5,Light,w-105);
            Line(x+20,y+422,x+w-20,y+422,Edge);
            Wash(bx,by,258,60,risk?0xaf351f:Hot("send")?0xffde9c:0xe7c68d,risk?0x7d1f14:0xc39c63);
            Frame(bx,by,258,60,Hot("send")?Light:risk?0xc96550:Gold);
            T("Отправить "+a.To,bx+8,by+6,20,fg,242,1);
            T(town.Far&&game.Running(Site.Stable)?"Сменные кони":town.Far&&!game.FinalTurn?"Пропустит следующий ход":"Вернётся на новом ходу",bx+9,by+32,15,risk?Paper:0x533719,240,1,false,true);
            if(game.CanPayOrder(chosen))Add("send",bx,by,258,60);
            else { Box(bx,by,258,60,Dark,220);T("Не хватает серебра",bx,by+19,17,Red,258,1);Add("treasury",bx,by,258,60); }
        }
        void Summary()
        {
            int count=S.Plans.Count;
            double w=648,h=(count==2?753:693)+(game.TreasuryOpen?51:0),x=(W-w)/2,y=(H-h)/2,l=x+31,r=x+w-31;
            Cover(x,y,w,h);Cap("Ход "+(S.D+1)+"   ·   "+count+" из 2",l,y+27);
            T(game.PaperTitle()+"  ›",l+237,y+22,18,Hot("council")?Light:Gold,286,2,true);
            Add("council",l+220,y+10,312,40,"Проверить распоряжения государя");
            T(count==2?"Поручения выданы":"Поручения",l,y+56,32,Light,293);
            if(game.HuntKnown)Button("treason",S.Hunt!=null?"Измена   ·   К печати":game.HuntOpen?"Измена   ·   "+game.HuntLog().Count+" из 6":"Дело об измене",r-272,y+55,272,43,S.Hunt!=null?1:0,"eye");
            double yy=y+113;
            foreach(var p in S.Plans)
            {
                string id="case:"+p.Case;
                Line(l,yy,r,yy,Edge);
                if(Hot(id))Box(l,yy,r-l-55,82,0x554025,130);
                Portrait(p.Person,l+4,yy+12,55);
                T(game.Town(p.Case).Name+" · "+game.Agent(p.Person).Name,l+72,yy+12,21,Gold,295);
                T(game.Chosen(p).Name,l+72,yy+44,17,Paper,257);
                Values(game.Impact(p),l+345,yy+45,r-l-402,true,15);
                Add(id,l,yy,r-l-54,81);
                IconButton("undo:"+p.Case,"back",r-45,yy+18,"Отозвать поручение");
                yy+=83;
            }
            Cap(game.Running(Site.Scribes)?"Без приказа   ·   Потери вдвое меньше":"Без приказа",l,yy+9);yy+=37;
            for(int i=0;i<3;i++)if(game.At(i)==null){
                var c=game.See(i);string id="case:"+i;
                if(Hot(id))Box(l,yy,r-l,50,Edge,126);
                T(game.Town(i).Name+"  ·  "+(game.Steward(S.D,i)?game.NoOrder(i):c.Name),l,yy+11,19,Light,368);
                Values(game.Unsent(i),l+384,yy+13,r-l-384,true);
                Add(id,l,yy,r-l,50);Line(l,yy+49,r,yy+49,Edge);yy+=52;
            }
            T("Война   ·   "+game.Day.Front,l,yy+14,18,Muted);Values(game.War(),l+390,yy+14,r-l-390,true);
            yy+=54;
            Line(l,yy,r,yy,Edge);
            if(S.Writ!=null){
                int z=S.Writ.Zone;
                T(game.Book.Towns[game.Local(z).Town].Name+"  ·  "+game.LocalPick().Text,l,yy+13,17,Gold,343);
                Values(game.LocalChange(),l+350,yy+14,r-l-350,true,16);
                Add("local:"+z,l,yy,r-l,50,"Изменить местное распоряжение");
            }else{
                T("Местные дела",l,yy+14,17,Muted);
                for(int z=0;z<2;z++){
                    string cmd="local:"+z;
                    double a=l+178+z*205;
                    T(game.Book.Towns[game.Local(z).Town].Name,a,yy+14,17,Hot(cmd)?Light:Gold,192,1);
                    Add(cmd,a,yy,192,50,"Можно выбрать одно местное распоряжение.");
                }
            }
            if(game.Dossiers().Any()){
                yy+=51;
                Line(l,yy,r,yy,Edge);
                var due=game.Dossiers().FirstOrDefault(f=>f.Open&&f.File.Last==f.Turn);
                string msg=S.Inquiry!=null?game.InquiryTitle(S.Inquiry):due!=null?"Сегодня срок · "+due.File.Title:"Выбрать действие";
                T("Сыск   ·   "+msg,l,yy+13,17,Hot("inquests")?Light:due!=null&&S.Inquiry==null?Red:Gold,413);
                Values(game.InquiryChange(),l+420,yy+13,r-l-420,true,16);
                Add("inquests",l,yy,r-l,49,"Открыть сыскной приказ");
            }
            if(game.TreasuryOpen){
                yy+=51;Line(l,yy,r,yy,Edge);
                string msg=S.Yard==null?"Выбрать службу":game.YardTitle(S.Yard);
                T("Двор   ·   "+msg,l,yy+13,17,Hot("yard")?Light:Gold,465);
                if(S.Yard!=null){
                    int silver=game.YardIncome-Game.YardPrice(S.Yard);
                    if(silver!=0)T(SilverLabel(silver),l+470,yy+13,16,Paper,r-l-470,2);
                    else Values(game.YardChange(),l+470,yy+13,r-l-470,true,15);
                }
                Add("yard",l,yy,r-l,49,"Открыть опричный двор");
            }
            yy+=47;Line(l,yy,r,yy,Edge);
            string book=S.Memorial!=0?"Помин · "+game.NameAt(S.Memorial)+"   −1 серебро":
                "Книга мёртвых   ·   "+Standing(4,S.Values[4])+(game.PendingVictims>0?"   →   "+(S.Values[4]+game.PendingVictims):"");
            T(book,l,yy+13,17,Hot("vow")?Light:Gold,456);
            if(S.Memorial!=0)Values(game.MemorialChange(),l+465,yy+12,r-l-465,true,16);
            else T("Открыть  ›",r-122,yy+12,17,Gold,122,2);
            Add("vow",l,yy,r-l,46,"Сверить имена перед печатью");
            if(count==2){
                Line(l,yy+54,r,yy+54,Edge);Cap("Итог до доклада",l,yy+79);
                Values(game.Shift(),l+181,yy+76,r-l-181,true,19);
                if(game.TreasuryOpen){
                    Button("treasury","Казна · "+game.TreasuryTonight().Closing,l,y+h-85,164,55,0,"book");
                    Button("court","К царю с докладом",l+176,y+h-85,r-l-176,55,1,"moon");
                }else Button("court","К царю с докладом",l,y+h-85,r-l,55,1,"moon");
            }
            else {
                Para("Нажми на дело, чтобы открыть его на карте. Одно из трёх дел останется без приказа.",l,yy+60,r-l,17,Muted,64);
                Button("close","К карте",l,y+h-83,r-l,54,1);
            }
        }
        void Totals(double x,double y,double w,int[] values,int[] delta=null)
        {
            for(int i=0;i<5;i++){
                double step=w/5,xx=x+step*i;
                if(i!=0)Line(xx,y+2,xx,y+60,Edge,1,168);
                Icon(Signs[i],xx+(step-24)/2,y,24,Gold);
                T(i==0?"Царь":Stats[i],xx+3,y+28,14,Muted,step-6,1,false,true);
                T(Standing(i,values[i]),xx+3,y+49,17,StandingColor(i,values[i]),step-6,1,false,true);
                if(delta!=null)T(Arrow(i,delta[i]),xx,y+78,16,delta[i]==0?Fine:Tone(i,delta[i]),step,1,true,true);
                Hint(xx,y,step,delta==null?72:100,Stats[i]+" · "+Standing(i,values[i])+". "+Warnings[i]);
            }
        }
        void Court()
        {
            double w=1150,h=768,x=(W-w)/2,y=(H-h)/2,split=x+486,l=split+29,span=w-544;
            var options=game.Reports();var f=game.Preview(report);
            Cover(x,y,w,h,sealStart<0);
            if(sealStart<0)IconButton("sound",S.Muted?"mute":"sound",x+w-103,y+10,S.Muted?"Включить звук":"Выключить звук");
            Pic("scene4",x+5,y+5,480,214);
            Wash(x+5,y+134,480,86,Dark,Dark,0,255);Line(split,y+5,split,y+h-5,Edge);
            Cap("Ход "+(S.D+1)+"   ·   Аудиенция",x+33,y+230);
            if(sealStart<0)Button("council",game.PaperTitle(),x+217,y+260,235,44,0,"crown");
            T("Иван IV",x+32,y+263,36);
            Para(game.CourtScene(),x+33,y+320,416,19,Paper,82);
            Line(x+33,y+420,split-34,y+420,Edge);
            Para("«"+game.RoyalSpeech()+"»",x+33,y+443,416,25,Light,147);
            Cap("К концу хода   ·   с докладом",x+33,y+598);
            Totals(x+17,y+638,451,f.Values,f.Delta);
            Cap("Государева грамота",l,y+27);T("Что доложить?",l,y+57,32);
            double yy=y+112;
            for(int i=0;i<options.Count;i++){
                var opt=options[i]; bool chosen=report==i;
                double rh=options.Count==4?92:111;
                string id="say:"+i;
                Box(l,yy,span,rh-5,chosen?0x473522:Hot(id)?0x392d22:0x2b231c);
                if(chosen)Box(l,yy,4,rh-5,Gold);
                T(opt.Title,l+17,yy+9,20,chosen?Light:Gold,382);
                Values(opt.Change,l+393,yy+11,span-410,true,16);
                Para(opt.Text,l+17,yy+39,span-32,17,Paper,rh-46);
                Add(id,l,yy,span,rh-5);yy+=rh;
                if(chosen)
                {
                    double ph=options.Count==4?137:160;
                    Box(l,yy-5,span,ph,0x30271c);Box(l,yy-5,4,ph,Gold);
                    Line(l+17,yy-4,l+span-17,yy-4,Edge);
                    T("Цена ответа",l+18,yy+7,15,Gold,0,0,true,true);
                    T("До",l+185,yy+6,15,Muted,145,1,false,true);
                    T("После",l+375,yy+6,15,Muted,145,1,false,true);
                    T("Влияние",l+520,yy+6,15,Muted,80,1,false,true);
                    int row=0;
                    for(int j=0;j<5;j++)if(opt.Change[j]!=0){
                        double ay=yy+34+(options.Count==4?30:37)*row++;
                        int color=Tone(j,opt.Change[j]);
                        Icon(Signs[j],l+17,ay+1,21,Gold);T(Stats[j],l+48,ay,18,Light);
                        T(Standing(j,f.Before[j]),l+185,ay,17,Paper,145,1,false,true);
                        T("→",l+331,ay,18,Muted,44,1);
                        T(Standing(j,f.Values[j]),l+375,ay,17,StandingColor(j,f.Values[j]),145,1,false,true);
                        T(Arrow(j,opt.Change[j]),l+520,ay,18,color,80,1,true,true);
                    }
                    yy+=ph;
                }
            }
            bool lost=Game.IsDefeat(f.End);
            string caption=lost?"Поражение   ·   "+game.Book.Endings.First(o=>o.Key==f.End).Title:
                f.End==Game.LandEnding?"Четыре земли готовы поручиться. Книга может остаться закрытой.":
                f.End=="rite"?"Обряд готов. Осталось скрепить доклад.":"Стрелки показывают влияние ответа, даже если оценка осталась прежней.";
            if(!lost&&!game.FinalTurn){
                if(S.D==6&&game.Pledge!=Game.Duty.None)caption=game.Terms();
                else if(S.D==2&&game.Confessed)caption="За признание царь удержит два серебряных из ближайшей выдачи.";
                else if(S.D==7&&S.Crown==1)caption="Иван сам допросит Луку и оставит у себя копию.";
                else if(S.D==9&&game.Levy(9)&&game.At(2)==null)caption="Стрельцы возьмут скобы. Долг за железо останется на тебе.";
                else if(f.Report.Key.StartsWith("case"))caption="Иван запомнит твои слова и имя посланника.";
            }
            T(caption,l,y+639,16,lost?Red:Muted,span,0,false,true);
            if(sealStart<0){
                Button("close","К карте",l,y+684,145,54);
                Button("stamp",warning?"Принять поражение":"Скрепить печатью",l+158,y+684,span-158,54,2,"seal");
            } else {
                double t=Math.Max(0,Now-sealStart);
                double py=y+593+Math.Max(0,1-t/165)*17;
                Box(l-2,py+5,span+4,149,Shadow,192);
                Wash(l,py,span,149,0xefd6a5,0xc8a16b);
                T("Государева грамота",l+24,py+16,17,0x7e552d,0,0,true);
                T(f.Report.Title,l+24,py+48,22,0x422513,span-180);
                for(int i=0;i<3;i++)Line(l+25,py+91+i*13,l+span-165-i*48,py+91+i*13,0x805831,1.3,136);
                double a=Math.Max(0,1-t/195),squash=t<195?0:Math.Max(0,1-(t-195)/115);
                double cx=l+span-81,cy=py+77-97*a*a;
                g.PushTransform(new ScaleTransform(1+a*.46+squash*.13,1+a*.46-squash*.18,cx,cy));
                Seal(cx,cy,57,"crown",t>=195);g.Pop();
            }
        }
    }
}

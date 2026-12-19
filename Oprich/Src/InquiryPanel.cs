using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        string inquiryFrom="",pairMessage="";
        int fileNo,inquiryTab,trail,detective,sentence,firstClue,secondClue;
        bool secondPrint;

        static bool News(Dossier f,int day)
        {
            return day>0&&(f.Dates.Contains(day)||f.Closed==day||(f.Expired&&f.File.Last==day)||
                (f.EchoArrived&&f.Closed+f.Verdict.Delay==day));
        }
        Dossier LatestDispatch()
        {
            int day=S.History.Count;
            // A signed order, older news and a new petition can arrive together.
            var fresh=game.Dossiers().Where(f=>News(f,day)||f.Open&&f.File.First==f.Turn);
            return fresh.OrderByDescending(f=>f.Dates.Contains(day)||day>0&&f.Closed==day)
                .ThenByDescending(f=>f.EchoArrived).ThenByDescending(f=>f.Expired).FirstOrDefault();
        }
        void OpenDesk()
        {
            if(screen!=""&&screen!="summary"&&screen!="night"&&screen!="end")return;
            var files=game.Dossiers().ToArray();
            if(files.Length==0)return;
            var fresh=LatestDispatch();
            var urgent=files.FirstOrDefault(f=>f.Open&&f.File.Last==f.Turn);
            var active=files.FirstOrDefault(f=>f.Open);
            int i=S.Inquiry!=null?S.Inquiry.File:(screen=="night"||screen=="end"
                ?fresh??active??files.Last():urgent??active??fresh??files.Last()).Index;
            inquiryFrom=screen;
            Show("inquests");
            PickFile(i);
        }
        void PickFile(int i)
        {
            var f=game.FileAt(i);if(!f.Known)return;
            fileNo=i;
            var list=f.File.Leads;
            trail=Array.FindIndex(list,l=>f.CanSeek(l)&&!game.YardConflict(i,l.Id));
            sentence=Array.FindIndex(f.File.Rulings,r=>f.CanRule(r));
            firstClue=f.Evidence.Count-1;secondClue=-1;pairMessage="";
            secondPrint=f.Has(f.File.Illustration);
            bool read=f.Evidence.Count>0&&(S.Morning||f.Evidence.Count>=2&&!f.Solved);
            inquiryTab=!f.Open?2:read?1:trail<0?2:0;
            if(S.Inquiry!=null&&S.Inquiry.File==i){
                inquiryTab=S.Inquiry.Person<0?2:0;
                if(inquiryTab==0)trail=Array.FindIndex(list,l=>l.Id==S.Inquiry.Step);
                else sentence=Array.FindIndex(f.File.Rulings,r=>r.Id==S.Inquiry.Step);
            }
            SelectDetective(f);
        }
        void SelectDetective(Dossier f)
        {
            if(S.Inquiry!=null){
                detective=S.Inquiry.File==f.Index&&trail>=0&&f.File.Leads[trail].Id==S.Inquiry.Step?S.Inquiry.Person:-1;
                return;
            }
            int best=trail<0?-1:f.File.Leads[trail].Expert;
            detective=game.CanInvestigate(best)?best:game.Roster().Where(game.CanInvestigate).DefaultIfEmpty(-1).First();
        }
        void InquiryCommand(string cmd,int n)
        {
            if(screen!="inquests")return;
            var f=game.FileAt(fileNo);
            switch(cmd){
                case "dossier":PickFile(n);break;
                case "itabs":inquiryTab=n;break;
                case "iprint":Show("evidencePrint");break;
                case "iside":if(f.Has(f.File.Illustration))secondPrint=!secondPrint;break;
                case "itrail":trail=n;SelectDetective(f);break;
                case "iwho":detective=n;break;
                case "irule":sentence=n;break;
                case "iclue":
                    pairMessage="";
                    if(n==secondClue)secondClue=-1;
                    else if(n==firstClue){if(secondClue>=0){firstClue=secondClue;secondClue=-1;}}
                    else if(secondClue<0)secondClue=n;
                    else {firstClue=secondClue;secondClue=n;}
                    break;
                case "icompare":
                    if(firstClue<0||secondClue<0)break;
                    if(game.Connect(fileNo,f.Evidence[firstClue].Step,f.Evidence[secondClue].Step)){
                        Save();pairMessage="";
                        sentence=Array.FindIndex(f.File.Rulings,r=>r.Proof&&game.FileAt(fileNo).CanRule(r));
                    }else pairMessage="По этим двум записям выводов не сделать. Сверь другие показания.";
                    break;
                case "irecall":
                    if(game.SetInquiry(null)){Save();PickFile(fileNo);}
                    break;
                case "iseek":case "iverdict":
                    bool seek=cmd=="iseek";
                    if(seek?trail<0||detective<0:sentence<0)break;
                    var order=new InquiryOrder{File=fileNo,Person=seek?detective:-1,
                        Step=seek?f.File.Leads[trail].Id:f.File.Rulings[sentence].Id};
                    if(!game.SetInquiry(order))break;
                    if(seek&&selected==detective){
                        selected=game.Roster().Where(game.Free).DefaultIfEmpty(-1).First();
                        if(caseId>=0&&game.At(caseId)==null)action=game.See(caseId).Orders.First(o=>!o.Agent.HasValue).Id;
                    }
                    Save();break;
            }
        }
        BitmapSource InquiryPrint(int file,bool detail)
        {
            string key="inquest-"+(file+1)+"-"+(detail?2:1)+".png";
            if(!images.ContainsKey(key))images[key]=ReadPrint(key);
            return images[key];
        }
        void EvidencePrint()
        {
            var f=game.FileAt(fileNo);
            double x=(W-884)/2,y=(H-568)/2;
            Cover(x,y,884,568);
            T(f.File.Title,x+30,y+22,29,Light,775);
            g.DrawImage(InquiryPrint(fileNo,secondPrint),new Rect(x+30,y+74,824,412));
            Add("close",x+30,y+74,824,412);
            string label=secondPrint?f.File.FindLead(f.File.Illustration).Name:"К первой челобитной";
            T(label,x+30,y+506,19,Gold,500);
            if(f.Has(f.File.Illustration))Button("iside",secondPrint?"Первая гравюра":"Гравюра к улике",x+616,y+498,238,45);
        }
        void InquestDesk()
        {
            var f=game.FileAt(fileNo);
            double w=1260,h=790,x=(W-w)/2,y=(H-h)/2,l=x+25;
            Cover(x,y,w,h);
            Icon("eye",l,y+21,37);
            T("Тайный сыск",l+50,y+19,30,Light,255);
            Cap("Сыскной приказ   ·   Ход "+(S.D+1)+"   ·   "+CalendarDate.Range(S.D),x+314,y+28,454);
            if(!S.Morning&&S.End=="")Button("treasury","Казна   ·   "+game.Spendable,x+1020,y+16,164,43);
            else Cap(S.Morning?"После доклада":"Дела сданы в архив",x+829,y+27,353,2);
            Line(l,y+73,x+w-25,y+73,Edge);
            double r=x+757,span=w-784;
            FileList(l,y+93,235);
            CaseSheet(f,x+281,y+92,454);
            var labels=new[]{"Следствие","Улики · "+f.Evidence.Count,f.Open?"Приговор":"Исход"};
            double step=(span+8)/3;
            for(int t=0;t<3;t++)
                Button("itabs:"+t,labels[t],r+t*step,y+93,step-8,43,t==inquiryTab?1:0);
            if(inquiryTab==0)Investigation(f,r,y+155,span);
            else if(inquiryTab==1)Evidence(f,r,y+155,span);
            else Verdicts(f,r,y+155,span);
            InquiryFooter(f,r,y+680,span);
        }
        void FileList(double x,double y,double w)
        {
            Cap("На столе   ·   "+game.Dossiers().Count(f=>f.Open)+" из 3",x,y,w);
            for(int i=0;i<game.Book.Inquests.Length;i++){
                var f=game.FileAt(i);string id="dossier:"+i;
                double b=y+35+i*93;
                if(!f.Known){
                    Line(x,b,x+w,b,Edge,1,125);
                    T("Дело "+(i+1),x+12,b+14,18,Muted,w-24);
                    T(f.Turn<f.File.First?"Откроется на ходу "+f.File.First:"До начала сыска",x+12,b+46,15,Muted,w-24);
                    continue;
                }
                bool picked=i==fileNo,queued=S.Inquiry!=null&&S.Inquiry.File==i||game.YardConflict(i,null);
                bool urgent=f.Open&&f.File.Last==f.Turn;
                Box(x,b,w,85,picked?0x513924:Hot(id)?0x443423:0x2d251e);
                if(picked)Box(x,b,3,85,Gold);
                T(f.File.Title,x+12,b+8,18,picked?Light:Gold,w-24);
                T(game.Book.Towns[f.File.Town].Name+"   ·   Улик "+f.Evidence.Count,x+12,b+35,15,Paper,w-24);
                string status=queued?"К печати":f.Verdict!=null?"Приговор · ход "+f.Closed:
                    !f.Open?"Без ответа":urgent?"Срок сегодня":"До конца хода "+f.File.Last;
                T(status,x+12,b+58,15,queued?Good:urgent?Red:Muted,w-40);
                if(News(f,S.History.Count))Diamond(x+w-16,b+67,4,Gold);
                Add(id,x,b,w,85,News(f,S.History.Count)?"К делу подшита новая запись.":"");
            }
            Line(x,y+509,x+w,y+509,Edge);
            Para(S.End!=""?game.InquiryEpilogue():"За ход — один след или приговор. Сыскной избе во дворе можно поручить ещё один след.",x,y+526,w,17,Paper,80);
            Button("close",inquiryFrom=="end"?"К развязке":inquiryFrom=="night"?"К докладу":inquiryFrom=="summary"?"К поручениям":"К карте",x,y+621,w,49,0,"back");
        }
        void CaseSheet(Dossier f,double x,double y,double w)
        {
            double l=x+23,span=w-46;
            Box(x+3,y+5,w,672,Shadow,200);
            Box(x,y,w,672,Vellum);
            Wash(x,y,25,672,0x964e1e,0x964e1e,72,0,true);
            Frame(x+7,y+7,w-14,658,Soot,1.3);
            Frame(x+11,y+11,w-22,650,Soot,.65);
            string place=game.Book.Towns[f.File.Town].Name;
            T(place.ToUpper(Ru)+"   ·   ДЕЛО "+(fileNo+1)+"   ·   ХОДЫ "+f.File.First+"–"+f.File.Last,l,y+25,15,Terracotta,span,1,true);
            T(f.File.Title,l,y+53,29,Soot,span,1);
            g.DrawImage(InquiryPrint(fileNo,secondPrint),new Rect(l,y+103,span,204));
            Add("iprint",l,y+103,span,204,"Рассмотреть гравюру");
            if(f.Has(f.File.Illustration)){
                T(secondPrint?"←  Первая гравюра":"Гравюра к улике  →",l,y+313,15,Terracotta,span,1,true);
                Add("iside",l,y+308,span,27);
            }else PrinterRule(l+18,y+322,span-36,Terracotta);
            Para(f.File.Story,l,y+342,span,19,Soot,143);
            PrinterRule(l,y+494,span,Soot);
            T("ЧЬИ ИМЕНА В ДЕЛЕ",l,y+507,14,Terracotta,span,0,true);
            Para(f.File.People,l,y+530,span,17,Soot,47);
            string due=f.Open?(f.File.Last==f.Turn?"Сегодня решается судьба дела":"До приговора "+(f.File.Last-f.Turn)+" "+Word(f.File.Last-f.Turn,"ход","хода","ходов")):
                f.Verdict==null?"Оставлено без ответа":"Скреплено печатью";
            T(due,l,y+603,17,Terracotta,span-52,0,true);
            if(f.Verdict!=null)Seal(l+span-23,y+615,23,"seal",true);
            else Leaf(l+span-20,y+604,1.25,Terracotta);
        }
        void Investigation(Dossier f,double x,double y,double w)
        {
            if(!f.Open||f.Turn==f.File.Last){
                Cap(f.Open?"Последний приём":"Сыск окончен",x,y+5,w);
                Para(f.Open?"До печати остался один приём. Новые показания уже не поспеют. Изучи собранные улики и вынеси приговор.":f.Dispatch,x,y+45,w,20,Paper,170);
                if(f.Open&&f.Evidence.Count>0)Para("Оставишь начатое дело без ответа — потеряешь доверие царя.",x,y+224,w,18,Bad,68);
                return;
            }
            Para(f.Dispatch,x,y,w,17,Paper,67);
            for(int i=0;i<f.File.Leads.Length;i++){
                var a=f.File.Leads[i];string id="itrail:"+i;
                bool assigned=game.YardConflict(f.Index,a.Id);
                bool can=f.CanSeek(a)&&!assigned,pick=i==trail;
                double b=y+77+55*i;
                Box(x,b,w,51,pick?0x503822:can&&Hot(id)?0x453222:0x2d251e);
                if(pick)Box(x,b,3,51,Gold);
                T(a.Title,x+12,b+4,18,can?Light:Muted,w-24);
                string info=assigned?"Этот след проверяет сыскная изба":f.Has(a.Id)?"В деле · "+a.Name:
                    a.Until>0&&a.Until<f.Turn?"След оборвался":
                    !can?"Нужна улика «"+f.File.FindLead(a.Need).Name+"»":
                    a.Kind+"  ·  "+game.Agent(a.Expert).Name+(a.Until>0?"  ·  до хода "+a.Until+" вкл.":"");
                T(info,x+12,b+28,14,can?Gold:Muted,w-111);
                if(can){
                    T(a.Price==0?"Бесплатно":SilverLabel(-a.Price),x+w-108,b+28,14,Paper,96,2);
                    Add(id,x,b,w,51,"Знаток принесёт дополнительное свидетельство и сбережёт до единицы серебра.");
                }
            }
            if(trail<0){Para("Доступных следов не осталось. Сопоставь улики или вынеси приговор.",x,y+361,w,18,Gold,68);return;}
            if(S.Morning){Cap("Посланника можно выбрать утром",x,y+364,w);return;}
            var lead=f.File.Leads[trail];
            var ids=game.Roster();
            Cap("Кого послать",x,y+360,180);
            T("Знаток · "+game.Agent(lead.Expert).Name,x+187,y+359,16,Gold,w-187,2);
            for(int j=0;j<ids.Count;j++){
                int who=ids[j];double a=x+j*80;string cmd="iwho:"+who;
                bool ready=game.CanInvestigate(who);
                Portrait(who,a,y+390,66);
                if(!ready&&who!=detective)Box(a,y+390,66,66,Dark,165);
                if(who==detective||Hot(cmd))Frame(a-2,y+388,70,70,Gold,2);
                if(who==lead.Expert)Diamond(a+59,y+397,5,Terracotta);
                T(game.Agent(who).Name,a-3,y+462,14,who==detective?Gold:Muted,72,1);
                if(ready)Add(cmd,a,y+390,66,90,game.Agent(who).FullName+(who==lead.Expert?" · Знаток":""));
                else Hint(a,y+390,66,90,game.OnInquiry(who)?"Ведёт сыск.":!game.Free(who)?"Опричник занят.":
                    S.Inquiry!=null?"Сыскное поручение уже выдано.":"Нужен для двух основных поручений.");
            }
            if(detective>=0)T(detective==lead.Expert?"Знаток найдёт подробность"+(lead.Price>0?" и сбережёт серебро.":"."):
                "Опричник будет занят до печати.",x,y+489,16,Paper,w);
        }
        void Evidence(Dossier f,double x,double y,double w)
        {
            if(f.Evidence.Count==0){
                Cap("Листы ещё пусты",x,y+5,w);
                Para(f.Open?"Пошли опричника по следу. После доклада царю здесь появится его запись. Выбери две записи, чтобы сопоставить их.":"По этому делу никто не дал показаний.",x,y+46,w,20,Paper,140);
                return;
            }
            for(int i=0;i<f.Evidence.Count;i++){
                var a=f.Evidence[i];var l=f.File.FindLead(a.Step);
                string id="iclue:"+i;bool pick=i==firstClue||i==secondClue;double b=y+35*i;
                Box(x,b,w,32,pick?0x543a24:Hot(id)?0x403326:0x2c241d);
                Diamond(x+14,b+16,4,pick?Gold:Edge);
                T(l.Name,x+29,b+5,16,pick?Light:Paper,w-187);
                T(game.Agent(a.Person).Name+" · ход "+f.Dates[i],x+w-155,b+6,14,pick?Gold:Muted,143,2);
                Add(id,x,b,w,32,"Выбери две записи для сверки.");
            }
            double yy=y+f.Evidence.Count*35+11;
            foreach(int i in new[]{firstClue,secondClue}){
                if(i<0)continue;
                var l=f.File.FindLead(f.Evidence[i].Step);
                Cap(l.Kind+" · "+l.Name,x,yy,w);
                Para(f.Record(i),x,yy+22,w,17,Paper,91);
                yy+=121;
            }
            if(f.Solved){
                PrinterRule(x,y+421,w,Edge);
                Para(f.File.Deduction,x,y+432,w,16,Gold,80);
            }else if(f.Open){
                string note=pairMessage!=""?pairMessage:secondClue>=0?"Сверка не тратит ход.":"Выбери ещё одну улику. Две записи могут открыть новый приговор.";
                Para(note,x,y+432,w,17,Gold,66);
            }
        }
        void Verdicts(Dossier f,double x,double y,double w)
        {
            if(!f.Open){
                Cap(f.Verdict==null?"Без приговора":"Приговор · ход "+f.Closed,x,y,w);
                if(f.Verdict==null){Para(f.Dispatch,x,y+42,w,21,Light,177);return;}
                T(f.Verdict.Title,x,y+38,23,Light,w);
                Para(f.Verdict.Result,x,y+89,w,19,Paper,122);
                Values(f.Verdict.Change,x,y+220,w-120);
                if(f.Verdict.Silver!=0)T(SilverLabel(f.Verdict.Silver),x+w-119,y+219,17,Gold,119,2);
                if(f.EchoArrived||f.Ended){
                    PrinterRule(x,y+270,w,Edge);
                    Cap(f.EchoArrived?"Поздняя весть · ход "+(f.Closed+f.Verdict.Delay):"Приписка архивного дьяка",x,y+302,w);
                    Para(f.Verdict.Echo,x,y+339,w,20,Light,120);
                    if(f.EchoArrived)Values(f.Verdict.Fallout,x,y+476,w);
                }
                return;
            }
            if(game.YardConflict(f.Index,null)){
                Para("Глава сыскной избы ещё собирает улики. Дождись его возвращения или отмени распоряжение во дворе.",x,y+20,w,19,Gold,150);
                return;
            }
            int row=0;
            bool masked=false;
            for(int i=0;i<f.File.Rulings.Length;i++){
                var r=f.File.Rulings[i];string id="irule:"+i;
                bool can=f.CanRule(r),pick=i==sentence;
                if(!can&&r.Proof&&masked)continue;
                double b=y+59*row++;
                Box(x,b,w,54,pick?0x543a24:can&&Hot(id)?0x403326:0x2a231c);
                if(pick)Box(x,b,3,54,Gold);
                if(!can){
                    Icon("seal",x+13,b+15,23,Edge);
                    if(r.Proof)masked=true;
                    T(r.Proof?"Сопоставь улики, чтобы открыть другие приговоры":"Нужна улика «"+f.File.FindLead(r.Need).Name+"»",x+46,b+16,16,Muted,w-59);
                    continue;
                }
                T(r.Title,x+13,b+5,18,Light,w-26);
                Values(r.Change,x+14,b+30,w-166,false,15);
                if(r.Silver!=0)T(SilverLabel(r.Silver),x+w-156,b+29,16,r.Silver>0?Good:Gold,142,2);
                Add(id,x,b,w,54);
            }
            if(f.Solved)Para(f.File.Deduction,x,y+365,w,17,Gold,92);
            else Para("Можешь судить и без улик. Когда придут вести о судьбе обвинённых, изменить приговор будет поздно.",x,y+59*row+15,w,18,Paper,85);
            if(f.Turn==f.File.Last&&f.Evidence.Count>0)Para("Сегодня последний срок. Без приговора доверие царя упадёт.",x,y+461,w,16,Bad,48);
        }
        void InquiryFooter(Dossier f,double x,double y,double w)
        {
            Line(x,y,x+w,y,Edge);
            if(S.Morning){Para("За работу можно взяться утром. Вернись к докладу и начни следующий ход.",x,y+20,w,18,Paper,60);return;}
            if(inquiryTab==1&&f.Open&&!f.Solved&&secondClue>=0){
                Button("icompare","Сопоставить улики",x,y+25,w,49,1,"scale");return;
            }
            if(S.Inquiry!=null){
                T(game.Book.Inquests[S.Inquiry.File].Title+" · "+game.InquiryTitle(S.Inquiry),x,y+9,16,Gold,w);
                Button("irecall","Отозвать до печати",x,y+37,w,45,0,"back");return;
            }
            if(!f.Open){T("Дело передано в архив",x,y+27,18,Muted,w,1);return;}
            if(game.YardConflict(f.Index,null)&&(inquiryTab!=0||trail<0)){
                T("Сыскная изба пришлёт улику после печати.",x,y+27,17,Gold,w,1);return;
            }
            if(inquiryTab==1||inquiryTab==0&&trail<0){
                Button("itabs:2","Перейти к приговору",x,y+25,w,49,1,"seal");return;
            }
            if(inquiryTab==0&&detective<0){
                Para("Нужен свободный опричник. Оставь достаточно людей для двух основных поручений.",x,y+18,w,17,Bad,63);return;
            }
            bool seek=inquiryTab==0;
            int price=seek?Game.InquiryPrice(f.File.Leads[trail],detective):Math.Max(0,-f.File.Rulings[sentence].Silver);
            if(price>game.Spendable){T("Не хватает серебра. Проверь казну.",x,y+31,18,Red,w);return;}
            string label=seek?"Послать "+game.Agent(detective).To:"Вынести приговор";
            if(price>0)label+="   ·   "+SilverLabel(-price);
            Button(seek?"iseek":"iverdict",label,x,y+23,w,53,seek?1:2,seek?"eye":"seal");
        }
    }
}

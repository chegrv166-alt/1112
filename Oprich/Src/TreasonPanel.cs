using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        string huntFrom="";
        int cluePos, huntGroup, accused;
        bool arrestMode;

        sealed class Rumour
        {
            public readonly string Question, A, B, FoundA, FoundB;
            public Rumour(string question,string a,string b,string foundA,string foundB)
            { Question=question;A=a;B=b;FoundA=foundA;FoundB=foundB; }
        }
        static readonly Rumour[] Lures={
            new Rumour("Пустим слух, будто в Москву везут свидетеля. Где его встретит охрана?",
                "У мельницы","На переправе",
                "Мельник на заре пустил колесо. Из-под настила выскочили трое с пищалями. У переправы всю ночь было тихо.",
                "Перевозчик нашёл на том берегу лодку. В ней под рогожей ждали двое с пищалями. К мельнику никто не пришёл."),
            new Rumour("Скажем, гонец везёт имена заговорщиков. Какой масти его конь?",
                "Белый конь","Рыжий конь",
                "Обоих гонцов пустили одной дорогой. Всадника на белом коне стащили с седла и обыскали. Рыжего пропустили.",
                "За околицей перехватили всадника на рыжем коне. Распороли даже седло. Второй проехал мимо как ни в чём не бывало."),
            new Rumour("Писец якобы спрятал грамоту у себя во дворе. Куда он её положил?",
                "В улей","В колодец",
                "Утром нашли развороченный улей. На бревне осталась рукавица, вся в мёртвых пчёлах. Печать на вороте колодца цела.",
                "Писец встал воды напиться. Ведра нет. Внизу плеснули и шёпотом выругались. К улью никто не подходил."),
            new Rumour("Будто бы нашёлся второй список. В какой лавке его купит приказной?",
                "У свечника","У кожевника",
                "Свечник принёс обломок ножа. Лезвие застряло в засове его лавки. У кожевника замок цел.",
                "Кожевник нашёл все кожи на полу, каждую развернули до края. У свечника у порога спал сторож."),
            new Rumour("Объявим, что гонца тайно отпустят. Через какие ворота он уйдёт?",
                "Чертольские","Никитские",
                "За Чертольскими воротами человека в шапке гонца окликнули по имени. Он обернулся и увидел натянутый лук.",
                "У Никитских ворот поджидали с двумя лошадьми. На второй было седло гонца. Конюх сам его и признал.")
        };
        static readonly string[] Confessions={
            "«Царь спросил, откуда я знаю, что ты ему всю правду сказываешь. Я не знал. С тех пор он читает твой доклад дважды».",
            "«В первом списке стояло моё имя. Мне дали его выскоблить. За каждый чистый лист я с тех пор плачу твоим».",
            "«Я посылал имена в монастырь. Хотел, чтоб хоть кто-нибудь успел исповедать тех, за кем ты пошлёшь наутро».",
            "«Прежде чем ты назовёшь изменника, я успевал вывести его сотню из-под удара. Кто бы у меня на рубеже остался?»",
            "«У тебя в приказе человек ещё жив, а в расходной книге уже заплачено за гроб. Я стал хранить по второму списку каждого дела».",
            "«Отец просил об одном. В тот день, когда в твоей бумаге появится наша фамилия, он должен узнать об этом раньше царя»."
        };

        void OpenHunt()
        {
            if(!game.HuntKnown||(screen!=""&&screen!="summary"&&screen!="night"&&screen!="end"))return;
            huntFrom=screen;
            var h=game.HuntLog();
            cluePos=h.Records.Count;
            huntGroup=S.Hunt==null?0:S.Hunt.Group;
            arrestMode=S.Hunt!=null?S.Hunt.Action!=HuntAction.Lure:h.Count==1||S.D+1==Game.HuntLast;
            accused=!arrestMode?-1:S.Hunt!=null?S.Hunt.Person:h.Count==1?Enumerable.Range(0,6).First(h.Suspect):-1;
            Show("treason");
        }
        void HuntCommand(string key,int n)
        {
            var h=game.HuntLog();
            if(key=="hprev"){cluePos=Math.Max(0,cluePos-1);return;}
            if(key=="hnext"){cluePos=Math.Min(h.Records.Count,cluePos+1);return;}
            if(S.Morning||!game.HuntOpen)return;
            if(key=="hcancel"){if(game.SetHunt(null))Save();return;}
            if(S.Hunt!=null)return;
            switch(key){
                case "hmode":arrestMode=!arrestMode;accused=-1;return;
                case "hperson":
                    if(!h.Suspect(n))return;
                    if(arrestMode)accused=n;else huntGroup^=1<<n;
                    return;
                case "hset":if(!game.SetHunt(new HuntOrder{Group=huntGroup}))return;break;
                case "harrest":case "hrecruit":
                    if(!game.SetHunt(new HuntOrder{Person=accused,Action=key=="harrest"?HuntAction.Arrest:HuntAction.Recruit}))return;
                    break;
                default:return;
            }
            Save();Show(huntFrom);
            if(huntFrom=="")Tell("Приказ по делу об измене готов. До печати его можно отозвать.");
        }
        string HuntNotice()
        {
            var h=game.HuntLog();
            if(h.Closed)return game.BetrayalName()+(h.Verdict.Order.Action==HuntAction.Arrest?" под стражей":" служит на две стороны");
            if(!game.HuntOpen)return "Письма передавал "+game.BetrayalName();
            if(S.Hunt!=null)return "Приказ к печати";
            if(S.Morning&&S.History.Last().Hunt!=null){
                var r=h.Records.Last();
                if(r.Order.Action==HuntAction.Arrest)return game.Agent(r.Order.Person).Name+" невиновен";
                return "Улика получена   ·   Под подозрением "+h.Count+" из 6";
            }
            if(S.D+1==S.HuntStart)return "У ворот задержали гонца";
            if(S.D+1==Game.HuntLast)return "Последний срок для ареста";
            if(h.Count==1)return "Виновный установлен";
            return game.HuntLeak(S.D)?"Письмо попало к царю":"Под подозрением "+h.Count+" из 6";
        }
        string GroupNames(int mask)
        {
            return String.Join(", ",Enumerable.Range(0,6).Where(i=>(mask&(1<<i))!=0).Select(i=>game.Agent(i).Name));
        }
        void HuntLeaf(HuntStatus h,double x,double y,double w)
        {
            var r=cluePos==0?null:h.Records[cluePos-1];
            int scene=r==null?0:r.Order.Action==HuntAction.Lure?1:2;
            if(!images.ContainsKey("spy0")){
                var sheet=ReadPrint("Treason.png");
                int[] rows={0,516,1021,sheet.PixelHeight};
                for(int i=0;i<3;i++){
                    var pic=new CroppedBitmap(sheet,new Int32Rect(5,rows[i]+5,sheet.PixelWidth-10,rows[i+1]-rows[i]-10));
                    pic.Freeze();images["spy"+i]=pic;
                }
            }
            Box(x,y,w,574,0xf6e4c4);
            g.DrawImage(images["spy"+scene],new Rect(x+6,y+6,w-12,222));
            double l=x+21,span=w-42;
            string title,body,foot;
            if(r==null){
                var e=S.History[S.HuntStart-2];
                title="Бумага в подкладке";
                body="На рассвете ты послал шестерым опричникам по копии своего доклада. К полудню у ворот задержали гонца. В подкладку его шапки был зашит седьмой список.";
                foot="«"+e.Title+"». Даже кляксу под последней строкой срисовали. Один из шести передаёт твои бумаги за стены двора.";
            }else if(scene==1){
                var q=Lures[r.Round];
                title=r.Hit?q.A:q.B;
                body=r.Hit?q.FoundA:q.FoundB;
                foot=q.A+" — "+GroupNames(r.Order.Group)+".\n"+q.B+" — "+GroupNames(r.Before&~r.Order.Group)+".";
            }else{
                title=game.Agent(r.Order.Person).FullName;
                body=r.Hit?Confessions[r.Order.Person]:"Пока опричника допрашивали, у ворот перехватили свежую копию твоего приказа о его же аресте. Стражник молча полез за ключами.";
                foot=!r.Hit?"Ложный арест. Опричник пропустит один ход. Царь усомнится в тебе, а в войске пойдёт ропот.":
                    r.Order.Action==HuntAction.Arrest?"Сдали под стражу. Государь велел принести ему все семь списков.":"Оставили на службе. Впредь ты сам решаешь, какие вести уйдут за ворота.";
            }
            T("ХОД "+(r==null?S.HuntStart:r.Day+1)+"    /    "+(r==null?"НАХОДКА":scene==1?"ДОНЕСЕНИЕ":"ДОЗНАНИЕ"),l,y+246,15,Rubric,span,0,true,true);
            T(title,l,y+273,28,Soot,span);
            Para(body,l,y+320,span,20,Soot,126);
            PrinterRule(l,y+460,span,Sepia);
            Para(foot,l,y+478,span,17,Sepia,85);
            if(cluePos>0)Button("hprev","‹   Раньше",x,y+593,135,46);
            if(cluePos<h.Records.Count)Button("hnext","Далее   ›",x+w-135,y+593,135,46);
            T("Лист "+(cluePos+1)+" из "+(h.Records.Count+1),x+138,y+604,18,Muted,w-276,1);
        }
        void TreasonPanel()
        {
            const double w=1230,height=778;
            double x=(W-w)/2,y=(H-height)/2,l=x+34,r=x+532,col=w-566;
            var h=game.HuntLog();
            bool resolved=!game.HuntOpen,pending=S.Hunt!=null,single=h.Count==1;
            bool judge=arrestMode||resolved,editable=!pending&&!resolved&&!S.Morning;
            int turn=S.D+1;
            var q=judge?null:Lures[h.Tests];
            Cover(x,y,w,height);
            T("Седьмой список",l,y+24,36,Light,438);
            Cap("Измена   ·   Ход "+turn+"   /   "+(resolved?"Дело закрыто":"Приговор до конца 13-го хода"),r,y+40,col-65);
            PrinterRule(l,y+86,w-68,Edge);
            HuntLeaf(h,l,y+105,464);
            string culprit=game.BetrayalName();
            string title=resolved?"Письма передавал "+culprit:single?"Уличён "+game.Agent(accused).FullName:
                "Под подозрением "+h.Count+" из 6";
            T(title,r,y+109,29,Light,col);
            string prompt=resolved?h.Closed?
                (h.Verdict.Order.Action==HuntAction.Arrest?"Стража отвела его в острог.":"Теперь он пишет под твою диктовку.") :"Приговор ты вынести не успел. Имя нашлось в последнем письме.":
                S.Morning?single?"По всем уликам выходит одно имя. Осталось решить его судьбу.":
                h.Tests==0?"Шестеро получили один и тот же доклад. В следующий раз пошли им разные вести.":
                "Взгляни, кому досталась каждая из вестей. Тех, кто не мог её передать, писец уже вычеркнул.":
                !judge?q.Question:single?"Сомнений больше нет. Что прикажешь с ним делать?":
                h.Tests==0?"До первой проверки арест невозможен. Времени на неё уже не осталось.":
                "Выбери, за кем послать стражу. Доказательств пока не хватает.";
            Para(prompt,r,y+155,col,20,Paper,59);
            for(int i=0;i<6;i++){
                double a=r+i%3*225,b=y+230+i/3*146;
                var man=game.Agent(i);
                bool suspect=h.Suspect(i),chosen=resolved?man.FullName==culprit:judge?i==accused:(huntGroup&(1<<i))!=0;
                bool can=editable&&suspect&&!single&&(!judge||h.Tests>0);
                string id="hperson:"+i;
                int color=chosen?judge?Red:Gold:suspect?Paper:Muted;
                Box(a,b,214,133,chosen?judge?0x53271e:0x503820:can&&Hot(id)?0x453526:0x2d251c);
                Frame(a,b,214,133,can&&Hot(id)?Light:chosen?color:Edge,chosen?2:1);
                Portrait(i,a+10,b+10,77);
                T(man.Given,a+97,b+23,17,Paper,108);
                T(man.Name,a+97,b+49,18,Light,108,0,true);
                string status=resolved?chosen?"Предатель":"Невиновен":!suspect?"Оправдан":single?"Уличён":S.Morning?"Под подозрением":
                    !judge?chosen?q.A:q.B:chosen?"Выбран":"Под подозрением";
                if(!suspect||resolved&&!chosen)Box(a+1,b+1,212,90,Dark,133);
                T(status,a+6,b+97,18,!suspect&&!resolved?Good:color,202,1);
                if(can)Add(id,a,b,214,133,judge?"Обвинить "+man.To:"Изменить весть   ·   "+man.FullName);
            }
            PrinterRule(r,y+525,col,Edge);
            string note,tip;
            if(resolved){
                bool prison=h.Closed&&h.Verdict.Order.Action==HuntAction.Arrest;
                note=!h.Closed?Confessions[Enumerable.Range(0,6).First(i=>game.Agent(i).FullName==culprit)]:
                    prison?"Предатель останется под стражей до конца игры. Царь больше доверяет тебе. Следы обряда теперь легче скрыть.":
                    "Поручай ему обычные дела, чтобы отводить подозрения. Доверишь ему обряд — и о нём узнают за стенами двора.";
                tip=h.Closed?"Утечка прекращена. Все донесения остались в деле.":"Дело осталось без приговора.";
            }else if(S.Morning){
                note=single?"На карте открой дело об измене. Можно отдать предателя под стражу или заставить служить тебе.":
                    turn==Game.HuntLast?"На новую проверку времени нет. "+(h.Tests>0?"Если решишься на арест, отдай приказ до ближайшей печати.":"Гонец уйдёт без помех."):
                    "На карте открой «Измена». Раздели подозреваемых на две группы и пошли каждой свою весть. Чем ровнее разделишь, тем скорее найдёшь предателя.";
                tip="Одна тайная проверка за ход. Обе печати остаются у тебя.";
            }else if(pending){
                note=!judge?"Гонцы готовы. После доклада узнаешь, какая весть ушла со двора.":game.Agent(accused).FullName+
                    (S.Hunt.Action==HuntAction.Arrest?" будет взят под стражу после доклада.":" останется на службе и будет передавать ложные вести.");
                tip="Приказ составлен. До печати его можно отменить.";
            }else if(judge){
                note=h.Tests==0?"Письма беспрепятственно уходят со двора. После следующей печати гонец назовёт имя предателя.":
                    "Под стражей виновный останется до конца игры. Доверие царя и скрытность вырастут. "+
                    (single?"Оставишь на службе — обычные поручения скроют следы, а обряды вызовут лишние подозрения.":
                    "Невиновный пропустит один ход. Упадут доверие царя и дух войска.");
                tip=accused<0?"Без приказа письма продолжат уходить со двора.":"Приказ вступит в силу после доклада.";
            }else{
                note="Нажимай на портреты, чтобы сменить весть. Одним пошли «"+q.A+"», другим — «"+q.B+"». После доклада узнаешь, какую из двух вестей выдал предатель.";
                tip=(game.LurePrice==0?"Сыскная изба оплатит проверку":"На гонцов уйдёт 1 серебряная монета")+"   ·   Обе печати останутся";
            }
            if(!resolved&&!S.Morning&&judge&&accused>=0&&accused==game.Favourite&&!single)
                note="За него просит сам Иван. Если возьмёшь невиновного любимца, доверие царя упадёт сильнее. Можно продолжить проверку, пока не выйдет срок.";
            Para(note,r,y+543,col,19,Light,91);
            T(tip,r,y+641,17,Gold,col,0,false,true);
            if(!resolved&&!pending&&game.HuntLeak(S.D))
                T("Письмо уже у царя. Скрытность снизится.",r,y+669,16,Red,col);
            else if(!resolved&&!pending&&!judge&&turn<S.HuntStart+4)
                T("На "+(S.HuntStart+4)+"-м ходу письмо попадёт к царю, если не остановить гонца.",r,y+669,16,Muted,col);
            double by=y+700;
            if(resolved||S.Morning){
                Button("close",S.Morning?"Назад к докладу":"Вернуться",r,by,col,48,1);
            }else if(pending)Button("hcancel","Отозвать приказ",r,by,col,48);
            else if(single){
                Button("harrest","Взять под стражу",r,by,324,48,2);
                Button("hrecruit","Сделать двойным агентом",r+338,by,col-338,48,1);
            }else{
                if(h.Tests>0&&turn<Game.HuntLast)Button("hmode",judge?"К проверке":"Обвинить",r,by,171,48);
                if(judge){
                    if(accused>=0)Button("harrest","Взять под стражу   ·   "+game.Agent(accused).Name,r+185,by,col-185,48,2);
                    else if(h.Tests==0)Button("close","Вернуться",r,by,col,48);
                }else{
                    Button("treasury","Казна   ·   "+game.Spendable,r+184,by,153,48);
                    if(game.Spendable<game.LurePrice)T("Не хватает серебра",r+350,by+11,19,Red,col-350,1);
                    else if(huntGroup==0||huntGroup==h.Possible)T("Раздели на две группы",r+350,by+11,19,Muted,col-350,1);
                    else Button("hset","Разослать две вести",r+350,by,col-350,48,1);
                }
            }
        }
    }
}

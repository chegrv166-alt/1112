using System;
using System.Linq;

namespace Oprich
{
    // One leave per turn, paid by keeping this officer off both the road and the land board.
    public class Leave { public int Person, Track; }
    public sealed class ServicePath
    {
        public readonly int Primary, Secondary, Kind;
        public readonly string Name, Voice, Reply, Request;
        public readonly int[] Trade;
        public ServicePath(int primary,int secondary,int kind,string name,string voice,string reply,string request,int[] trade)
        {
            Primary=primary;Secondary=secondary;Kind=kind;Name=name;Voice=voice;Reply=reply;Request=request;Trade=trade;
        }
    }
    public partial class Game
    {
        public const int Experienced=4, Distinction=8, Veteran=12, PatronageBonus=3;
        const int PersonalStart=100;
        public const int AuthoredOrderLimit=10;
        static readonly ServicePath[] Paths={
            new ServicePath(0,3,1,"Взять ответ на себя","На приказе будет моя подпись. Так быстрее, но свидетелей среди родни не ищи.",
                "«Твоя, значит, не нужна?» Иван ищет на грамоте вторую подпись. Малюта не поднимает глаз.",
                "Малюта просит срок на дела своего двора. «Пока служил тебе, у меня дома другие распоряжались».",new[]{6,-5,0,0,0}),
            new ServicePath(3,0,0,"Уладить без огласки","Разойдутся по домам. Только на полную ведомость не рассчитывай.",
                "«На улице тихо, в бумаге пусто». Иван ставит ноготь на печать. «Не твоя ли это тишина?»",
                "Грязной просит срок, чтобы выручить человека, который однажды промолчал о нём.",new[]{-5,0,0,-7,0}),
            new ServicePath(1,3,0,"Позвать монастырских свидетелей","При братии слово держат крепче. Но скажут они не только то, что нам удобно.",
                "Иван уже потянулся подписать, но замечает крест под показаниями. «А это кто за тебя поручился?»",
                "Вяземский просит отпустить его в монастырь, где игумен хранит письма его семьи.",new[]{0,6,0,5,0}),
            new ServicePath(2,1,0,"Отдать остаток полку","Людям оставим положенное. Всё, что сверх того, пойдёт ратным. За столом у попа меня теперь не жди.",
                "«Для полка хватило?» Иван слушает ответ и только потом замечает письмо с монастырской печатью.",
                "Хворостинин просит объехать старые полковые дворы. «Давно там обещал быть не от имени приказа».",new[]{0,-5,7,0,0}),
            new ServicePath(3,2,1,"Провести дознание раздельно","Пусть каждый говорит без соседа. Чтобы не сговорились, возьму людей с полковой дороги.",
                "Иван раскладывает показания по одному. «Вот теперь не хором». Гонец у двери ждёт, когда вернут его коня.",
                "Безнин просит срок для розыска семьи своего писца: тот не вернулся с дороги.",new[]{0,0,-5,-7,0}),
            new ServicePath(0,1,1,"Доложить от имени двора","Дело пойдёт прямо к Ивану. Земский писец узнает о нём последним, зато узнает непременно.",
                "Иван узнаёт почерк прежде, чем дьяк читает имя. «Велел же я тебе не писать при чужих».",
                "Басманов просит забрать родовую грамоту из чужих рук. «Не хочу посылать за ней людей с твоей печатью».",new[]{5,4,0,6,0})
        };
        public static bool HasServicePath(int who) { return who>=0&&who<Paths.Length; }
        public ServicePath Path(int who) { return Paths[who]; }
        public bool TrainingAt(int day) { return S.TrainingStart>0 && day>=S.TrainingStart-1; }
        public int Assignments(int who,int before=-1)
        {
            return S.History.Take(before<0?S.History.Count:before).Sum(e=>e.Plans.Count(p=>p.Person==who));
        }
        public static string GradeName(int done)
        {
            return done>=Veteran?"Старший":done>=Distinction?"Отличившийся":done>=Experienced?"Бывалый":"На службе";
        }
        public Leave Patronage(int who,int before=-1)
        {
            return S.History.Take(before<0?S.History.Count:before).Select(e=>e.Leave)
                .FirstOrDefault(l=>l!=null&&l.Person==who);
        }
        public int[] OfficerBonus(int who,int day=-1)
        {
            int d=day<0?S.D:day;
            int[] bonus=(int[])Agent(who).Bonus.Clone();
            if(!TrainingAt(d))return bonus;
            var path=Path(who);
            int done=Assignments(who,d);
            bonus[path.Primary]+=(path.Primary==3?-1:1)*(done>=Distinction?4:done>=Experienced?2:0);
            var paid=Patronage(who,d);
            if(paid!=null){
                int stat=paid.Track==0?path.Primary:path.Secondary;
                bonus[stat]+=(stat==3?-1:1)*PatronageBonus;
            }
            return bonus;
        }
        public bool OnLeave(int who) { return S.Leave!=null&&S.Leave.Person==who; }
        public bool CanLeave(int who)
        {
            if(!TrainingAt(S.D)||S.Intro!=0||S.Morning||S.End!=""||FinalTurn||!Roster().Contains(who)||
               OnRoyalDuty(who)||Away(who)!=null||Job(who)!=null||OnLandDuty(who)||Assignments(who,S.D)<Veteran||Patronage(who,S.D)!=null)return false;
            return Roster().Count(id=>id!=who&&Away(id)==null&&Job(id)==null&&!OnLandDuty(id))>=2-S.Plans.Count;
        }
        public bool SetLeave(Leave choice)
        {
            if(S.Intro!=0||S.Morning||S.End!="")return false;
            if(choice!=null&&(choice.Track<0||choice.Track>1||!CanLeave(choice.Person)))return false;
            S.Leave=choice==null?null:new Leave{Person=choice.Person,Track=choice.Track};
            return true;
        }
        public Order ServiceOrder(int index,int who,int day=-1,Case task=null)
        {
            int d=day<0?S.D:day;
            if(who<0||who>=Paths.Length||!TrainingAt(d)||Assignments(who,d)<Distinction)return null;
            var path=Path(who);
            var basis=(task??See(index,d)).Orders.FirstOrDefault(o=>!o.Agent.HasValue&&o.Kind==path.Kind);
            if(basis==null)return null;
            return new Order{
                // Encode the authored order, so its original callbacks still follow this result.
                Id=PersonalStart+who*AuthoredOrderLimit+basis.Id,Agent=who,Kind=basis.Kind,Name=path.Name,
                Mark=basis.Mark,Title=path.Name,Voice=path.Voice,Report=basis.Report,Reply=path.Reply,
                Silver=basis.Silver,Cost=Sum(basis.Cost,path.Trade)
            };
        }
        public Order FindOrder(int index,int action,int day=-1,bool replay=false)
        {
            var task=See(index,day);
            if(action<PersonalStart)return replay?task.Recorded(action):task.Find(action);
            var order=ServiceOrder(index,(action-PersonalStart)/AuthoredOrderLimit,day,task);
            return order!=null&&order.Id==action?order:null;
        }
        static int StoryOrder(int action) { return action<PersonalStart?action:(action-PersonalStart)%AuthoredOrderLimit; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Oprich
{
    // Site numbers are also the positions on the engraving. Keep their order in saves.
    public enum Site { Stable, Scribes, Search, Store, Chapel, Guard }
    public enum YardAction { Build, Replace, Serve }
    public sealed class YardOrder
    {
        public Site Site;
        public YardAction Action;
        public int Person;
        public InquiryOrder Lead;
        public bool Runs(Site site) { return Action==YardAction.Serve&&Site==site; }
    }

    public sealed class YardService
    {
        public readonly string Name, Task, Effect, Account;
        public readonly int Price, Expert;
        public YardService(string name,int price,int expert,string task,string effect,string account)
        {
            Name=name;Price=price;Expert=expert;Task=task;Effect=effect;Account=account;
        }
    }

    public partial class Game
    {
        public const int Plots=3;
        public static readonly YardService[] Services={
            new YardService("Конюшня",3,3,"Выставить сменных коней",
                "Свежих коней получит и полк, и гонцы. Войско окрепнет. Дальняя дорога не задержит посланников на следующий ход. Царский указ останется в силе.",
                "К полку подвели свежих коней. На ямах оставили смену для гонцов."),
            new YardService("Писчая изба",3,4,"Послать отписку",
                "В город, оставшийся без приказа, уйдёт грамота с обещанием суда. Потери от бездействия уменьшатся вдвое. Само дело останется нерешённым.",
                "Писцы испросили отсрочку. В городе ещё ждут твоего суда."),
            new YardService("Сыскная изба",4,1,"Проверить след",
                "Глава избы сам добудет улику. По другому следу можно послать ещё одного человека через «Сыск». Для двух следов и двух приказов нужны четверо. Суд по этому делу придётся отложить.",
                "Вместе с донесениями принесли ещё один свёрток. На нём нет печати."),
            new YardService("Казённый амбар",4,5,"Продать излишки",
                "После выдачи жалованья в казну поступит 3 серебра. Тратить выручку можно со следующего хода.",
                "Последний воз выехал за ворота. Приказчик принёс в казну три серебряных."),
            new YardService("Домовая церковь",3,2,"Заказать поминовение",
                "Священник помянет пропавших по именам. Церковь станет благосклоннее, а по Москве пойдёт меньше слухов о твоих людях.",
                "К заутрене у дверей собрались вдовы. Впервые им дали прочесть помянник."),
            new YardService("Караульная башня",4,0,"Перехватить грамоты",
                "С седьмого хода караул может задержать земских гонцов и укрепить твою власть в спорном округе. Первый перехват начнёт борьбу за земли. Поручителя можно послать отдельно.",
                "Караульные сняли с гонцов сумы. Земские грамоты до волостей не дошли.")
        };

        // Only a sealed appointment changes the roll. Cancelling never has to undo a building.
        public int[] YardHeads()
        {
            var heads=Enumerable.Repeat(-1,Services.Length).ToArray();
            foreach(var e in S.History)
                if(e.Yard!=null&&e.Yard.Action!=YardAction.Serve)heads[(int)e.Yard.Site]=e.Yard.Person;
            return heads;
        }
        public bool OnYard(int who) { return S.Yard!=null&&S.Yard.Person==who; }
        public bool Running(Site site) { return S.Yard!=null&&S.Yard.Runs(site); }
        public static int YardPrice(YardOrder a)
        {
            if(a==null||a.Action==YardAction.Replace)return 0;
            var service=Services[(int)a.Site];
            if(a.Action==YardAction.Build)return service.Price;
            return a.Person==service.Expert?0:1;
        }
        public int YardIncome { get {return Running(Site.Store)?3:0;} }
        public int[] YardChange()
        {
            if(Running(Site.Stable))return new[]{0,0,4,0,0};
            if(Running(Site.Chapel))return new[]{0,8,0,-3,0};
            return new int[5];
        }
        public static int[] Omission(Case task,YardOrder a)
        {
            return a!=null&&a.Runs(Site.Scribes)?task.Omit.Select(v=>v/2).ToArray():task.Omit;
        }
        public string YardTitle(YardOrder a)
        {
            var service=Services[(int)a.Site];
            string text=a.Action==YardAction.Build?"Стройка":a.Action==YardAction.Replace?"Новый глава":
                a.Lead!=null?Book.Inquests[a.Lead.File].FindLead(a.Lead.Step).Title:service.Task;
            return service.Name+" · "+Agent(a.Person).Name+" · "+text;
        }
        public IEnumerable<InquiryOrder> YardTrails(int who)
        {
            foreach(var f in Dossiers())
                foreach(var lead in f.File.Leads)
                    if(f.CanSeek(lead)&&(S.Inquiry==null||S.Inquiry.File!=f.Index||
                        S.Inquiry.Person>=0&&S.Inquiry.Step!=lead.Id))
                        yield return new InquiryOrder{File=f.Index,Person=who,Step=lead.Id};
        }
        public bool YardConflict(int file,string step)
        {
            var lead=S.Yard==null?null:S.Yard.Lead;
            return lead!=null&&lead.File==file&&(step==null||lead.Step==step);
        }
        // The panel and the journal replay use the same validation, including seal capacity.
        public string YardBlock(YardOrder a)
        {
            if(!TreasuryOpen||S.Intro!=0||S.Morning||S.End!="")return "Двор откроется после доклада.";
            if(S.Yard!=null)return "На этот ход распоряжение уже дано.";
            if(a==null||(int)a.Site<0||(int)a.Site>=Services.Length||
                !Enum.IsDefined(typeof(YardAction),a.Action))return "Неизвестная служба.";
            if(OnRoyalDuty(a.Person))return "Он назначен в Тулу. Сперва сними указ в государевой палате.";
            if(S.D==8&&S.Crown==3&&(a.Runs(Site.Scribes)||a.Person==4))return "Безнин готовит для царя копию росписи.";
            var heads=YardHeads();int head=heads[(int)a.Site];
            if((a.Action==YardAction.Build)!=(head<0))return "Проверь назначение.";
            if(head<0&&heads.Count(h=>h>=0)>=Plots)return "Все три места заняты до конца похода.";
            if(FinalTurn&&a.Action!=YardAction.Serve)return "До последнего доклада не успеем.";
            if(a.Runs(Site.Guard)&&!LandsUnlocked)return "Земские грамоты пойдут на седьмом ходу.";
            if(a.Runs(Site.Store)&&FinalTurn)return "К концу похода выручку уже не потратить.";
            if(!Roster().Contains(a.Person))return "Выбери главу из числа свободных опричников.";
            if(a.Action==YardAction.Serve){
                if(head!=a.Person)return "Этим ведает другой опричник.";
            }else if(heads.Contains(a.Person))return "Он уже возглавляет службу. Сперва назначь ему смену.";
            if(!Free(a.Person))return Agent(a.Person).Name+" занят. Дай поручение другой службе или смени главу.";
            if(Roster().Count(Free)<=2-S.Plans.Count)return "Свободные опричники нужны для двух главных поручений.";
            if(a.Runs(Site.Search)){
                if(a.Lead==null||!YardTrails(a.Person).Any(l=>l.File==a.Lead.File&&l.Person==a.Lead.Person&&l.Step==a.Lead.Step))
                    return "Сейчас нет доступного следа. Проверь дела в Тайном сыске.";
            }else if(a.Lead!=null)return "Проверять след может только сыскная изба.";
            return YardPrice(a)>Spendable?"Не хватает свободного серебра. Загляни в казну.":null;
        }
        public bool SetYard(YardOrder a)
        {
            if(a==null){
                if(S.Yard==null||S.Intro!=0||S.Morning||S.End!="")return false;
                S.Yard=null;return true;
            }
            if(YardBlock(a)!=null)return false;
            var lead=a.Lead;
            S.Yard=new YardOrder{Site=a.Site,Person=a.Person,Action=a.Action,
                Lead=lead==null?null:new InquiryOrder{File=lead.File,Person=lead.Person,Step=lead.Step}};
            return true;
        }
    }
}

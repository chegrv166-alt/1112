using System;
using System.Collections.Generic;
using System.Linq;

namespace Oprich
{
    // Choice IDs are stable within a turn. Save only decisions, recompute outcomes on replay.
    public sealed class Audience
    {
        public string Title, Scene, Speech;
        public readonly List<Answer> Answers=new List<Answer>();
        public Audience(string title,string scene,string speech)
        { Title=title;Scene=scene;Speech=speech; }
        public Audience Add(int id,string words,string price)
        { Answers.Add(new Answer{Id=id,Words=words,Price=price});return this; }
        public sealed class Answer { public int Id; public string Words,Price; }
    }

    public partial class Game
    {
        public enum Petition { Other, Registers, Exile, Conflict }
        public enum Testimony { None, Private, Protection, Clerk }
        public enum Duty { None, Read, KeepAlive, Arrest }
        public const int ExtraOrder=8;
        public bool CrownOn { get {return CrownAt(S.D);} }
        bool CrownAt(int day) {return S.CrownStart>0&&day+1>=S.CrownStart;}
        Entry Past(int turn)
        {
            return turn>0&&turn<=S.History.Count?S.History[turn-1]:null;
        }
        int AnswerAt(int turn)
        {
            var e=Past(turn);return e!=null?e.Crown:turn==S.D+1?S.Crown:0;
        }
        Plan Posted(int turn,int slot)
        {
            var e=Past(turn);
            return e==null?(turn==S.D+1?At(slot):null):e.Plans.FirstOrDefault(p=>p.Case==slot);
        }
        int Result(int turn,int slot=0)
        {
            var p=Posted(turn,slot);return p==null?-1:StoryOrder(p.Action);
        }
        bool Told(int turn,int slot)
        {
            var e=Past(turn);return e!=null&&e.Key=="case"+slot;
        }
        public Petition MarfaPapers
        {
            get {
                bool north=Told(1,0)&&Result(1)==2;
                bool paper=HorseshoeRoute==2&&S.Horseshoe==1;
                return north?(paper?Petition.Conflict:Petition.Exile):(paper?Petition.Registers:Petition.Other);
            }
        }
        public Duty Pledge
        {
            get {
                if(AnswerAt(3)!=1)return Duty.None;
                return MarfaPapers==Petition.Other?Duty.Arrest:MarfaPapers==Petition.Registers?Duty.KeepAlive:Duty.Read;
            }
        }
        public bool Binding { get {return Pledge==Duty.Read&&MarfaPapers==Petition.Conflict;} }
        public bool Confessed { get {return AnswerAt(3)==2&&MarfaPapers==Petition.Conflict;} }
        public bool Kept
        {
            get {
                switch(Pledge){
                    case Duty.Read:return Result(7)==0;
                    case Duty.KeepAlive:return Result(7)==0||Result(7)==-1||Result(7)==3;
                    case Duty.Arrest:return Result(7,1)==1;
                    default:return false;
                }
            }
        }
        public bool Inspector { get {return Pledge!=Duty.None&&!Kept;} }
        public bool Grace { get {return Kept&&!Binding;} }
        public bool VyazemskyOath { get {return Result(7,1)==3;} }
        public Testimony FirstHearing
        {
            get {
                if(!CrownAt(7)||Past(8)==null)return Testimony.None;
                if(Result(8)==-1&&AnswerAt(8)==1)return Testimony.Protection;
                if(Result(8)!=0&&Result(8)!=1)return Testimony.None;
                return Inspector?Testimony.Clerk:Testimony.Private;
            }
        }
        public string PledgeText()
        {
            switch(Pledge){
                case Duty.Read:return (Binding?"Указ":"Обещание")+" к 7-му ходу. Прочти список родным в Москве."+
                    (Result(3)==2?" Марфы уже нет. У ворот ждут остальные семьи.":"");
                case Duty.KeepAlive:return "К 7-му ходу сбереги шестерых писцов. Допустимы чтение, допрос Малюты или пропуск Москвы.";
                case Duty.Arrest:return "На 7-м ходу в Смоленске возьми семерых вместе с роднёй. Иван дал им слово, а ты дал слово Ивану.";
                default:return "";
            }
        }
        public string Terms()
        {
            if(Pledge==Duty.None)return "";
            if(S.D<6||S.D==6&&S.Plans.Count<2)return PledgeText();
            return Kept?(Binding?"Список оглашён. Иван снимает требование.":"Слово сдержано. Можно испросить защиту для Луки на 8-м ходу."):
                "Слово нарушено. На 8-м ходу показания Луки запишет царский дьяк.";
        }
        // Only a named, signed report earns the officer a place at the tsar's table.
        public int Favourite
        {
            get {
                if(S.D<8||!CrownAt(8))return -1;
                var e=Past(9);if(e!=null)return e.Favourite;
                var credited=new List<int>();
                foreach(var record in S.History.Take(8)){
                    var p=record.Plans.FirstOrDefault(x=>record.Key=="case"+x.Case);
                    if(p!=null)credited.Add(p.Person);
                }
                // Independent of hand order, today's unsealed assignments and the secret seed.
                for(int i=credited.Count-1;i>=0;i--){
                    int id=credited[i];
                    if(credited.Count(v=>v==id)>=2&&Roster().Contains(id)&&RoadAwayBase(id)==null)return id;
                }
                return -1;
            }
        }
        bool CanCopy
        {
            get {return YardHeads()[(int)Site.Scribes]==4&&RoadAwayBase(4)==null;}
        }
        public bool FavourTrip { get {return AnswerAt(9)==1&&Favourite>=0;} }
        int CalledOfficer(int day)
        {
            if(day==7&&AnswerAt(7)==1&&!Inspector)return 2;
            if(day==9&&FavourTrip)return Favourite;
            return -1;
        }
        bool CanRecall(int who)
        {
            return who>=0&&RoadAwayBase(who)==null&&Roster().Count(id=>RoadAwayBase(id)==null)>2;
        }
        string RoyalAbsence(int id)
        {
            if(id<0||S.D<7||id!=CalledOfficer(S.D)||!CanRecall(id))return null;
            return S.D==7?"Везёт присягу":"У государя";
        }
        public bool OnRoyalDuty(int id)
        {
            return PersonalTula&&!S.Released&&id==Favourite;
        }
        public bool PersonalTula
        {
            get { return S.D==9&&AnswerAt(9)==2&&Favourite>=0&&RoadAway(Favourite)==null&&CollectingOfficer()!=Favourite; }
        }
        public bool ReservedSeal
        {
            get {return CrownOn&&!S.Released&&(S.D==6&&Binding||PersonalTula);}
        }
        public int ReservedSlot { get {return S.D==6?0:2;} }
        public bool RoyalBlock(int i,int action,int who)
        {
            if(!CrownOn)return false;
            if(S.D==7&&AnswerAt(7)==10+who){
                var order=FindOrder(i,action);
                if(order!=null&&order.Kind==2)return true;
            }
            if(!ReservedSeal)return false;
            if(i==ReservedSlot)return S.D==6?StoryOrder(action)!=0:who!=Favourite;
            return S.Plans.Count==1&&At(ReservedSlot)==null||S.D==9&&who==Favourite;
        }
        bool HonoursReservation()
        {
            if(!ReservedSeal)return true;
            if(S.D==9&&(OnLandDuty(Favourite)||OnInquiry(Favourite)||OnLeave(Favourite)||OnYard(Favourite)))return false;
            var p=At(ReservedSlot);
            if(p==null)return S.Plans.Count<2&&(S.D!=9||Job(Favourite)==null);
            return S.D==6?StoryOrder(p.Action)==0:p.Person==Favourite;
        }
        public bool ChangeSeal(bool release)
        {
            if(!CrownOn||S.Intro!=0||S.End!=""||S.Morning||!(S.D==6&&Binding||PersonalTula))return false;
            bool old=S.Released;S.Released=release;
            if(!HonoursReservation()){S.Released=old;return false;}
            return true;
        }
        public bool CanAnswer(int choice)
        {
            if(choice==0)return true;
            if(!CrownOn||S.Morning||S.Intro!=0||S.End!="")return false;
            switch(S.D+1){
                case 3:return choice==1||choice==2;
                case 7:return VyazemskyOath&&(choice==1||choice==2||
                    choice>=10&&choice<16&&Roster().Contains(choice-10)&&Detention(choice-10)==null);
                case 8:return Grace&&(choice==2||choice==1&&At(0)==null);
                case 9:return Favourite>=0&&(choice==1||choice==2||choice==3&&CanCopy&&!Running(Site.Scribes)&&!OnYard(4));
                case 11:return choice>=1&&choice<=3;
                default:return false;
            }
        }
        public bool AnswerCrown(int choice)
        {
            if(!CrownOn||S.Morning||S.Intro!=0||S.End!=""||!CanAnswer(choice))return false;
            S.Crown=choice;return true;
        }
        public void RecallPlan(Plan p)
        {
            if(!S.Plans.Remove(p))return;
            if(S.D==6&&p.Case==1)S.Crown=0;
        }
        public bool NeedsAnswer
        {
            get {return CrownOn&&S.Crown==0&&(S.D==2||S.D==6&&VyazemskyOath||S.D==7&&Grace&&At(0)==null||
                S.D==8&&Favourite>=0||S.D==10);}
        }
        public bool HasReceipt {get {return Told(4,0)&&Result(4)==1&&Past(4).Bill!=null&&Past(4).Bill.Collection>=6;}}
        public bool PaidEnvoys {get {return Result(4)==0;}}
        // The levy is announced before orders and depends only on the morning army.
        public bool Levy(int d)
        {
            if(d!=9||!CrownAt(d)||S.History.Count<9)return false;
            return S.History[8].Values!=null&&Grade(2,S.History[8].Values[2])==0&&AnswerAt(9)!=2;
        }
        public bool Debt {get {return Levy(9)&&Result(10,2)<0;}}
        public bool HasCopy { get {return AnswerAt(9)==3;} }
        public bool ForgeryProof {get {return S.InquiryStart<=5&&Book.Inquests.Length>1&&FileAt(1).CanLink;} }
        public bool Matched {get {return Result(13)==ExtraOrder&&FirstHearing!=Testimony.None;}}
        public bool Steward(int d,int i)
        {
            return CrownAt(d)&&(d==7&&i==0&&AnswerAt(8)==1||d==9&&i==2&&Levy(d));
        }
        public string NoOrder(int i,int d=-1)
        {
            if(d<0)d=S.D;
            return Steward(d,i)?d==7?"Царская защита":"Стрельцы царя":"Без приказа";
        }
        public int[] Unsent(int i,int d=-1)
        {
            if(d<0)d=S.D;
            if(Steward(d,i))return d==7?new[]{0,0,0,3,0}:new[]{0,0,10,0,0};
            var e=Past(d+1);
            return Omission(See(i,d),e==null?S.Yard:e.Yard);
        }
        public int[] CrownChange()
        {
            if(!CrownOn)return new int[5];
            if(S.D==6&&VyazemskyOath){
                if(S.Crown==1)return new[]{-4,6,0,0,0};
                if(S.Crown==2)return new[]{-4,0,0,0,0};
            }
            if(S.D==7&&Inspector&&At(0)!=null)return new[]{0,0,0,4,0};
            if(S.D==8&&HasCopy)return new[]{0,0,0,3,0};
            if(S.D==9&&AnswerAt(9)==2&&Favourite>=0&&Away(Favourite)==null&&Job(Favourite)!=null&&Job(Favourite).Case==2)
                return new[]{4,0,0,0,0};
            return new int[5];
        }
        public int CourtGrant { get {return FinalTurn?0:PalaceGrant-(S.D==2&&Confessed?2:0);} }
        // All extra orders have a permanent ID; a promoted officer keeps the original story ID.
        static Order Special(string name,string title,string words,string reply,int silver,int trust,int church,int army,int suspicion)
        {
            return new Order{Id=ExtraOrder,Name=name,Mark=title,Title=title,Report=words,Reply=reply,Silver=silver,
                Kind=0,Cost=new[]{trust,church,army,suspicion,0}};
        }
        static Case Plus(Case task,Order order)
        {
            var c=task.WithText(task.Text);
            c.Orders=c.Orders.Concat(new[]{order}).ToArray();
            return c;
        }
        Case RoyalCase(Case c,int d,int slot)
        {
            if(!CrownAt(d))return c;
            if(d==7&&slot==0&&Inspector){
                c=c.WithText("Дьяк Ивана раскрыл чернильницу. На полоске с именем живого писца Луки два оттиска, твой и земский. Каждое слово уйдёт царю.");
            }
            if(d==9&&slot==2&&FavourTrip){
                return Plus(c,Special("Предъявить царскую платёжную грамоту","Царское серебро",
                    "Три серебряных выдали мы, ещё два дал ты. Скобы переданы полку при свидетелях.",
                    "«Я за два заплатил, а клеймо моё на всех пяти. Умеют твои служить».",-3,0,0,14,-2));
            }
            if(d==11&&slot==0&&Debt){
                c=c.WithText("В связке ключи от дома и полкового амбара. Кладовщик предъявил долг за тульское железо. Семья просит вернуть ей ещё и запасы.");
                return Plus(c,Special("Погасить долг и вернуть семье запасы","Расписка мастеров",
                    "Кузнецам уплачено. Семье вернули припасы, амбар оставили полку.",
                    "Иван возвращает тебе связку. «Этот маленький оставь себе. Он от моего ларца».",-2,-2,8,4,-5));
            }
            if(d==12&&slot==1&&HasReceipt)
                return Plus(c,Special("Предъявить расписку о выкупе","Серебро со сбора",
                    "Из казны взято три серебряных. Два вернул твой дьяк. Перевозчик отпустил пленного при нём.",
                    "«Моё серебро кончилось. Свидетель мой пока жив».",-3,4,4,0,3));
            if(d==12&&slot==1&&PaidEnvoys)
                return Plus(c,Special("Позвать поручителя послов","Поручитель у переправы",
                    "Послы подтвердили первый платёж. Перевозчик отпустил третьего под мою поруку.",
                    "«Третий дома. А кто за поручителя ручается?»",-2,-3,6,0,-3));
            if(d==12&&slot==0){
                switch(FirstHearing){
                    case Testimony.Protection:
                        return Plus(c,Special("Просить Ивана прочесть свою копию","Государева копия",
                            "Лука говорит о двух печатях. Вели прочесть, сколько их было, когда ты взял его под защиту.",
                            "«Печать на листе была одна, земская». Дьяк тянется выскоблить слово «одна». Иван берёт его за руку. «Моя печать под этим словом. Скобли уж вместе с ней».",0,3,4,0,-5));
                    case Testimony.Clerk:
                        return Plus(c,
                            Special("Потребовать очной ставки с дьяком","Свидетель с чернильницей",
                            "Лука назвал одну печать. А дьяк сразу спросил, чья вторая. Откуда он про неё знал?",
                            "Иван подвигает дьяку скамью. «Садись рядом с писцом. Я пока сам за тобой запишу».",0,-3,0,0,-7));
                    case Testimony.Private:
                        return Plus(c,
                            Special("Сверить два рисунка наедине","Первая запись Луки",
                            "Я развёл их по палатам. Мальчик нарисовал один оттиск. Вот что в первый раз нарисовал Лука.",
                            "Иван совмещает листы на свету. «Эту бумагу ты от меня прятал. Хорошо, что хоть от него сберёг».",0,-4,4,0,-8));
                    default:
                        return Plus(c,Special("Сначала спросить мальчика","Нитка на пальце",
                            "Лука уверяет, что мальчик держал нитку. Мальчик порезался и ушёл за тряпкой, пока лист вшивали.",
                            "На стол ложится нитка с каплей воска. «А я-то думал, у меня два свидетеля».",0,-2,6,0,-2));
                }
            }
            return c;
        }
    }
}

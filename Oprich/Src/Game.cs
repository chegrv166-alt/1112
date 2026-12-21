using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;

namespace Oprich
{
    // Only story data is embedded. The executable never evaluates scripts.
    public class Town { public string Name, From, Note, Detail, Heading, Print; public int Land; public double X, Y; public bool Far; }
    public class Agent
    {
        public int Id, Day, Frame, Frames, Rows;
        public string Given, Name, Title, To, Bio, Service, Portrait, Arrival, AltArrival, AltFlag, Requires;
        public string[] Voice;
        public string Line(int kind, string personal=null)
        {
            string s=personal??Voice[kind];
            return "«"+s.TrimEnd('.')+"»"+(s.EndsWith(".")?".":"");
        }
        public string FullName { get {return Given+" "+Name;} }
        public string Address { get {return String.IsNullOrEmpty(Title)?FullName:Title+" "+FullName;} }
        public int[] Bonus;
    }
    public class Order
    {
        // Id is permanent within a case. Kind selects the art, voice and court response.
        public int Id, Kind, Silver;
        public DeathRoll Roll;
        public int? Agent;
        public string Name, Report, Reply, Mark, Title, Voice;
        public int[] Cost;
        public bool Allows(int person) { return !Agent.HasValue || Agent.Value==person; }
    }
    public class Case
    {
        public int Town, Art, Basis;
        public string Name, Text;
        public int[] Omit;
        public Order[] Orders;
        public string OmitMark;
        public Order Legacy; // Withdrawn order, only for replay and the ledger of an existing save.
        public Order Find(int id)
        {
            return Orders.FirstOrDefault(o=>o.Id==id);
        }
        public Order Recorded(int id)
        {
            return Legacy!=null && Legacy.Id==id ? Legacy : Find(id);
        }
        public Case WithText(string text)
        {
            var c = (Case)MemberwiseClone();
            c.Text = text;
            return c;
        }
        public Case Variant(Variant v)
        {
            if (v == null) return this;
            var c = (Case)MemberwiseClone();
            c.Text = v.Text ?? Text;
            c.Omit = v.Omit ?? Omit;
            c.Orders = (Order[])Orders.Clone();
            if (v.Rite != null) c.Orders[Array.FindIndex(Orders,o=>o.Id==v.Rite.Id)] = v.Rite;
            return c;
        }
    }
    public class Variant { public int Day, Index; public int[] After; public string Flag, Text; public int[] Omit; public Order Rite; }
    public class Response
    {
        public string Key, Title, Text, Reply, Job;
        public int[] Change;
        public int Agent;
    }
    public class Day
    {
        public int Want, Drain;
        public string Scene, Speech, Front;
        public Case[] Tasks;
        public string Truth, Answer;
        public Response Decree;
    }
    public class Ending { public string Key, Title, Text; public int Art; }
    public class Chapter
    {
        public int Art;
        public string Caption, Title, Text, Last;
    }
    public class HorseshoeEpisode
    {
        public string Yard, Whistle, Savva, Marfa, SavvaAside, MarfaAside, Token, Gate, Patrol, Offering, Court;
        public HorseshoeOption[] Options;
        public bool Valid()
        {
            return !new[]{Yard,Whistle,Savva,Marfa,SavvaAside,MarfaAside,Token,Gate,Patrol,Offering,Court}.Any(String.IsNullOrWhiteSpace)
                && Options!=null && Options.Length==3 && Options.All(o=>o!=null &&
                    !new[]{o.Title,o.Promise,o.Patrol,o.Offering,o.PatrolReply,o.OfferingReply,
                        o.Heading(true),o.Hint(true)}.Any(String.IsNullOrWhiteSpace));
        }
    }
    public class HorseshoeOption
    {
        public string Title, Promise, OfferingTitle, OfferingPromise, PatrolReply, OfferingReply, Patrol, Offering;
        public string Heading(bool offering) { return offering ? OfferingTitle??Title : Title; }
        public string Hint(bool offering) { return offering ? OfferingPromise??Promise : Promise; }
        public string Reply(bool offering) { return offering ? OfferingReply : PatrolReply; }
    }
    public class Campaign
    {
        public const int Turns = 14, DaysPerTurn = 14;
        public int Goal;
        public Chapter[] Prologue;
        public int[] Opening;
        public HorseshoeEpisode Horseshoe;
        public Town[] Towns;
        public Agent[] Agents;
        public Day[] Days;
        public Variant[] Alternatives;
        public Ending[] Endings;
        public string[] Whispers, Origins;
        public Gazette Gazette;
        public InquiryFile[] Inquests;
        bool Valid(Order o,int day)
        {
            return o.Id>=0 && o.Id<Game.AuthoredOrderLimit && Math.Abs((long)o.Silver)<=8 && o.Kind>=0 && o.Kind<=2 && !String.IsNullOrWhiteSpace(o.Mark)
                && (!o.Agent.HasValue || Agents.Any(a=>a.Id==o.Agent.Value && a.Day<=day))
                && o.Cost!=null && o.Cost.Length==5 && (o.Kind==2)==(o.Cost[4]>0)&&!String.IsNullOrWhiteSpace(o.Name)&&!String.IsNullOrWhiteSpace(o.Report)&&!String.IsNullOrWhiteSpace(o.Reply);
        }
        public static Campaign Read()
        {
            var c=Files.Resource<Campaign>("Campaign.json");
            if(c.Goal<1 || c.Days==null || c.Days.Length!=Turns ||
               c.Whispers==null || c.Whispers.Length!=Turns-1 || c.Whispers.Any(String.IsNullOrWhiteSpace) || c.Prologue==null || c.Prologue.Length==0 ||
               c.Prologue.Any(p=>p.Art<0 || p.Art>5 || String.IsNullOrWhiteSpace(p.Caption) ||
                   String.IsNullOrWhiteSpace(p.Title) || String.IsNullOrWhiteSpace(p.Text) || String.IsNullOrWhiteSpace(p.Last)))
                throw new InvalidDataException("Проверьте главы пролога и цель обряда.");
            foreach(var a in c.Agents){
                if(!Game.HasServicePath(a.Id)||String.IsNullOrWhiteSpace(a.Service)||String.IsNullOrWhiteSpace(a.Given)||String.IsNullOrWhiteSpace(a.Name)||String.IsNullOrWhiteSpace(a.To)||
                    a.Bonus==null||a.Bonus.Length!=5||a.Voice==null||a.Voice.Length!=3||a.Voice.Any(String.IsNullOrWhiteSpace))
                    throw new InvalidDataException("Проверьте запись опричника № "+a.Id);
                if(!String.IsNullOrEmpty(a.Portrait)&&(a.Rows<1||a.Frames<1||a.Frame<0||a.Frame>=a.Frames*a.Rows))
                    throw new InvalidDataException("Нет портрета для "+a.FullName);
            }
            if(c.Horseshoe == null || !c.Horseshoe.Valid())
                throw new InvalidDataException("Проверьте ночное дело «Подкова у двери».");
            c.Gazette=Files.Resource<Gazette>("Parishes.json");
            c.Gazette.Check(c);
            c.Inquests=InquiryFile.Read(c);
            for(int d=0;d<c.Days.Length;d++){
                var day=c.Days[d];
                if(day.Tasks.Length!=3||String.IsNullOrWhiteSpace(day.Truth)||String.IsNullOrWhiteSpace(day.Answer))
                    throw new InvalidDataException("Нет доклада за ход "+(d+1));
                foreach(var t in day.Tasks){
                    if(t.Basis<1||t.Basis>=c.Origins.Length||t.Orders.Length<2||t.Orders.Length>5||
                       t.Orders.Any(o=>!c.Valid(o,d+1)) || t.Orders.All(o=>o.Agent.HasValue) ||
                       t.Orders.Select(o=>o.Id).Distinct().Count()!=t.Orders.Length || String.IsNullOrWhiteSpace(t.OmitMark) ||
                       (t.Legacy!=null && (t.Find(t.Legacy.Id)!=null || !c.Valid(t.Legacy,d+1))))
                        throw new InvalidDataException("Неполное дело "+t.Name);
                }
            }
            foreach(var v in c.Alternatives){
                var a=v.After;
                if(v.Day<1||v.Day>c.Days.Length||v.Index<0||v.Index>2||(v.Rite!=null&&
                   (!c.Valid(v.Rite,v.Day)||v.Rite.Kind!=2||!c.Days[v.Day-1].Tasks[v.Index].Orders.Any(o=>o.Id==v.Rite.Id&&o.Kind==2)))||
                   (a==null?String.IsNullOrEmpty(v.Flag):a.Length!=3||a[0]<1||a[0]>=v.Day||a[1]<0||a[1]>2||a[2]<-1||(a[2]>=0&&c.Days[a[0]-1].Tasks[a[1]].Recorded(a[2])==null)))
                    throw new InvalidDataException("Неверная связь дел на ходу "+v.Day);
            }
            foreach(var t in c.Days.SelectMany(d=>d.Tasks)){
                foreach(var o in t.Orders)DeathRoll.Check(o.Roll,o.Cost[4],t.Name);
                if(t.Legacy!=null)DeathRoll.Check(t.Legacy.Roll,t.Legacy.Cost[4],t.Name);
            }
            foreach(var v in c.Alternatives.Where(v=>v.Rite!=null))
                DeathRoll.Check(v.Rite.Roll,v.Rite.Cost[4],v.Rite.Name);
            return c;
        }
    }
    public class Plan { public int Case, Action, Person; }
    public class Entry
    {
        public HuntOrder Hunt;
        public bool Hit;
        public InquiryOrder Inquiry;
        public YardOrder Yard;
        public int Memorial;
        public bool BreakReserve;
        public TreasuryBill Bill;
        public Plan[] Plans;
        public LandPosting Posting;
        public Leave Leave;
        public Writ Writ;
        public string Key, Title, Text, Statement, Account;
        public int Crown, Favourite;
        public bool Released;
        public int[] Delta, Values;
    }
    public class State
    {
        public HuntOrder Hunt;
        public int LetterSeed, HuntStart;
        public int CrownStart=1, Crown;
        public bool Released;
        public int Version = 8, D, TrainingStart, TreasuryStart, InquiryStart=1;
        public InquiryOrder Inquiry;
        public YardOrder Yard;
        public int Memorial;
        public List<int> Connections=new List<int>();
        public bool BreakReserve;
        public int Intro; // One-based page. Zero in existing saves and after the prologue.
        public bool MetGrooms; // Only suppresses the introduction on repeat visits to the stable.
        public int Horseshoe; // Zero in existing saves and before the visitor is answered.
        public int[] Values;
        public List<Plan> Plans = new List<Plan>();
        public List<Entry> History = new List<Entry>();
        public List<int> Hand = new List<int>();
        public string End = "";
        public bool Muted, Morning;
        public LandPosting Posting;
        public Leave Leave;
        public Writ Writ;
    }
    public class Forecast
    {
        public int[] Before, Values, Delta;
        public string End;
        public Response Report;
    }
    public partial class Game
    {
        public readonly Campaign Book;
        public State S;
        readonly Dictionary<int, Agent> agents;
        public static DateTime TurnStart(int turn) { return new DateTime(1569,1,1).AddDays(turn*Campaign.DaysPerTurn); }
        public bool FinalTurn { get { return S.D == Book.Days.Length-1; } }
        public Day Day { get { return Book.Days[S.D]; } }
        public Game(Campaign book,bool withPrologue=false)
        {
            Book = book;
            agents = Book.Agents.ToDictionary(a => a.Id);
            Restart(withPrologue);
        }
        public void Restart(bool withPrologue=false)
        {
            S = new State { LetterSeed=NewSeed(), HuntStart=HuntFirst, TrainingStart = 1, TreasuryStart = 1, Intro = withPrologue ? 1 : 0, Values = (int[])Book.Opening.Clone(), Muted = S != null && S.Muted };
        }
        public Agent Agent(int id) { return agents[id]; }
        public static int[] Sum(params int[][] rows)
        {
            int[] r = new int[5];
            foreach (var row in rows) for (int i = 0; i < r.Length; i++) r[i] += row[i];
            return r;
        }
        public static int[] Difference(int[] x, int[] y) { return x.Zip(y, (a, b) => a - b).ToArray(); }
        public Town Town(int index, int day = -1) { return Book.Towns[Book.Days[day < 0 ? S.D : day].Tasks[index].Town]; }
        public bool Flag(string flag, int day)
        {
            if (String.IsNullOrEmpty(flag)) return true;
            if (day < 1) return false;
            if (S.History.Count == 0) return flag == "ignored";
            var p = S.History[0].Plans.FirstOrDefault(x => x.Case == 0);
            string first = p == null ? "ignored" : new [] { "remount", "accuse", "offering" }[Book.Days[0].Tasks[0].Recorded(p.Action).Kind];
            return flag == first || S.History.Take(day).Any(h => h.Key == flag);
        }
        public string Welcome(Agent a)
        {
            return a.AltArrival != null && Flag(a.AltFlag, S.D) ? a.AltArrival : a.Arrival ?? a.Bio;
        }
        // After encodes [day from 1, case from 0, permanent order id or -1 for no order].
        // Read only sealed days, including when rebuilding old entries in the chronicle.
        bool Matches(Variant v,int day)
        {
            var a=v.After;
            if(a==null)return Flag(v.Flag,day);
            if(a[0]>day||a[0]>S.History.Count)return false;
            var p=S.History[a[0]-1].Plans.FirstOrDefault(x=>x.Case==a[1]);
            return a[2]==(p==null?-1:StoryOrder(p.Action));
        }
        // The visitor follows the actual sealed Moscow order, not the account given to Ivan.
        public int HorseshoeRoute
        {
            get
            {
                if (S.History.Count == 0) return 0;
                var p = S.History[0].Plans.FirstOrDefault(x => x.Case == 0);
                if (p == null) return 0;
                return p.Action == 3 ? 1 : p.Action == 2 ? 2 : 0;
            }
        }
        public bool PendingHorseshoe
        {
            get { return S.D == 1 && S.Morning && S.End == "" && S.Horseshoe == 0 && HorseshoeRoute != 0; }
        }
        public bool ChooseHorseshoe(int choice)
        {
            if (!PendingHorseshoe || choice < 1 || choice > Book.Horseshoe.Options.Length) return false;
            S.Horseshoe = choice;
            return true;
        }
        public string CourtScene()
        {
            return S.D == 1 && S.Horseshoe == 2 ? Book.Horseshoe.Court : Day.Scene;
        }
        public Case See(int index, int day = -1)
        {
            int d = day < 0 ? S.D : day;
            var v = Book.Alternatives.FirstOrDefault(a => a.Day == d + 1 && a.Index == index && Matches(a,d));
            var result = Book.Days[d].Tasks[index].Variant(v);
            if (d == 2 && index == 0 && S.Horseshoe > 0 && HorseshoeRoute != 0)
            {
                var response = Book.Horseshoe.Options[S.Horseshoe-1];
                return result.WithText(HorseshoeRoute == 1 ? response.Patrol : response.Offering);
            }
            return RoyalCase(result,d,index);
        }
        public List<int> Roster(int day = -1)
        {
            int d = day < 0 ? S.D : day;
            var ids = Book.Agents.Where(a => a.Day <= d + 1 && Flag(a.Requires, d)).Select(a => a.Id).ToList();
            return S.Hand.Where(ids.Contains).Concat(ids).Distinct().ToList();
        }
        public List<int> Newcomers()
        {
            return S.D == 0 ? new List<int>() : Roster().Except(Roster(S.D - 1)).ToList();
        }
        public bool Move(int who, int target)
        {
            var ids = Roster();
            int to = ids.IndexOf(target);
            if (who == target || to < 0 || !ids.Remove(who)) return false;
            ids.Insert(to, who);
            S.Hand = ids;
            return true;
        }
        public Plan At(int i) { return S.Plans.Find(p => p.Case == i); }
        public Plan Job(int id) { return S.Plans.Find(p => p.Person == id); }
        public string Away(int id) { return OnYard(id)?"При дворе":OnInquiry(id)?"На сыске":RoadAway(id)??(id>=0&&CollectingOfficer()==id?"За жалованьем":null); }
        string RoadAway(int id){return RoadAwayBase(id)??RoyalAbsence(id);}
        string RoadAwayBase(int id)
        {
            if (S.D == 0 || S.History.Count < S.D) return null;
            var detained=Detention(id);if(detained!=null)return detained;
            Entry e = S.History[S.D - 1];
            var special = Book.Days[S.D - 1].Decree;
            if (special != null && e.Key == special.Key && special.Agent == id) return special.Job;
            if(e.Yard!=null&&e.Yard.Runs(Site.Stable))return null;
            foreach (var p in e.Plans)
                if (p.Person == id && Town(p.Case, S.D - 1).Far) return "Из " + Town(p.Case, S.D - 1).From;
            return null;
        }
        public bool Free(int id) { return Roster().Contains(id) && Away(id) == null && Job(id) == null && !OnLandDuty(id) && !OnLeave(id); }
        public bool Send(int i, int action, int id) { return Dispatch(i,action,id,false); }
        internal bool Replay(Plan p) { return Dispatch(p.Case,p.Action,p.Person,true); }
        bool Dispatch(int i,int action,int id,bool replay)
        {
            if (S.Intro!=0 || S.End != "" || S.Morning || S.Plans.Count >= 2 || i < 0 || i >= Day.Tasks.Length || At(i) != null || !Free(id))
                return false;
            var order=FindOrder(i,action,-1,replay);
            if(order==null || !order.Allows(id) || !CanPayOrder(order)||RoyalBlock(i,action,id))return false;
            if(!replay&&S.D==7&&i==0&&S.Crown==1)S.Crown=2;
            S.Plans.Add(new Plan { Case = i, Action = action, Person = id });
            return true;
        }
        public Order Chosen(Plan p,int day=-1) { return FindOrder(p.Case,p.Action,day,true); }
        public int[] OrderImpact(int index,Order order,int person,int day=-1)
        {
            var cover=new[]{0,0,0,LandCover(index,order,day),0};
            return person<0?Sum(order.Cost,cover):Sum(order.Cost,OfficerBonus(person,day),cover);
        }
        public int[] Impact(Plan p,int day=-1) { return OrderImpact(p.Case,Chosen(p,day),p.Person,day); }

        public int PendingVictims { get { return S.Plans.Sum(p=>Impact(p)[4])+LocalChange()[4]+InquiryChange()[4]; } }
        public int VictimsLeft { get { return Math.Max(0,Book.Goal-S.Values[4]); } }

        // All displayed states run from danger to safety, including secrecy.
        public static int Direction(int stat,int change) { return Math.Sign(stat==3 ? -change : change); }
        public int Grade(int stat,int value)
        {
            int score=stat==3 ? 100-value : value;
            return score<25 ? 0 : score<50 ? 1 : score<75 ? 2 : 3;
        }
        public int[] War() { return new [] { 0, 0, -Day.Drain, 0, 0 }; }
        public int[] Shift()
        {
            int ignored = Enumerable.Range(0, 3).Single(i => At(i) == null);
            return Sum(Impact(S.Plans[0]), Impact(S.Plans[1]), Unsent(ignored), CrownChange(), YardChange(), MemorialChange(), HuntChange(), War(), LocalChange(), WageEffect(), InquiryChange());
        }
        public List<Response> Reports()
        {
            var list = new List<Response>();
            foreach (var p in S.Plans)
            {
                var order=Chosen(p);
                list.Add(new Response {
                    Key = "case" + p.Case,
                    Title = Town(p.Case).Name + " · " + (order.Title ?? new [] { "ложный донос", "показательная кара", "прикрытие обряда" }[order.Kind]),
                    Text = order.Report, Reply = order.Reply,
                    Change = new [] { (Day.Want == p.Case ? 12 : 5) + (order.Kind == 1 ? 2 : 0), 0, 0, new [] { 13, -6, 9 }[order.Kind], 0 }
                });
            }
            list.Add(new Response { Key = "truth", Title = "Не называть виновных",
                Text = Day.Truth,
                Reply = Day.Answer, Change = new [] { -12, 0, 0, -12, 0 } });
            if (Day.Decree != null) list.Add(Day.Decree);
            CrownReports(list);
            return list;
        }
        public string Reason(int[] v)
        {
            if (v[3] >= 100) return "cult";
            if (v[0] <= 0) return "crown";
            if (v[1] <= 0) return "church";
            if (v[2] <= 0) return Day.Front == "Крым" ? "south" : "west";
            if(!FinalTurn)return "";
            if(v[4] >= Book.Goal)return "rite";
            return (LandActive(S.D) || S.Posting!=null || Running(Site.Guard)) && LandTonight().Count(x=>x>=LandHold)>=LandGoal ? LandEnding : "late";
        }
        public Forecast Preview(int index)
        {
            if (S.Plans.Count != 2 || S.End != "") throw new InvalidOperationException("Сначала выдайте два поручения.");
            var reply = Reports()[index];
            int[] before = Sum(S.Values, Shift()), next = Sum(before, reply.Change);
            // Clamp only once, after the report. The intermediate sum can be negative.
            for (int i = 0; i < 4; i++) next[i] = Math.Max(0, Math.Min(next[i], 100));
            return new Forecast { Before = before, Values = next, Delta = Difference(next, S.Values), Report = reply, End = Reason(next) };
        }
        public bool Seal(int index)
        {
            if (S.Plans.Count != 2 || S.End != "" || index < 0 || index >= Reports().Count) return false;
            if(!CanAnswer(S.Crown)||!HonoursReservation())return false;
            var f = Preview(index);
            S.History.Add(new Entry { Hunt=S.Hunt, Hit=ResolveHunt(), Plans = S.Plans.ToArray(), Writ = S.Writ, Posting = S.Posting, Leave = S.Leave, BreakReserve=S.BreakReserve, Bill=TreasuryTonight(), Key = f.Report.Key, Title = f.Report.Title,
                Statement=f.Report.Text, Account=CrownAccount(f.Report.Key), Crown=S.Crown, Favourite=S.D==8?Favourite:-1, Released=S.Released,
                Inquiry=S.Inquiry, Yard=S.Yard, Memorial=S.Memorial, Text = f.Report.Reply, Delta = f.Delta, Values = f.Values });
            S.Values = f.Values;
            S.End = f.End;
            S.Crown=0;S.Released=false;
            S.Plans.Clear(); S.Writ = null; S.Posting = null; S.Leave=null; S.Inquiry=null; S.Yard=null; S.Memorial=0; S.Hunt=null; S.BreakReserve=false;
            if (S.End == "") { S.D++; S.Morning = true; }
            return true;
        }
        public bool Summon()
        {
            if (S.End != "rite") return false;
            S.End = "win";
            return true;
        }
        // Recreate a save by replaying the player's choices. Reject incomplete or contradictory files.
        public bool Restore(State saved)
        {
            if (saved==null || (saved.Version<1||saved.Version>8) || saved.D<0 || saved.D>=Book.Days.Length ||
                saved.History==null || saved.History.Count>Book.Days.Length || saved.Plans==null) return false;
            // Old journals replay under the old rules, then inherit service credit at the next open turn.
            int start=saved.Version==1?saved.History.Count+1:saved.TrainingStart;
            bool pending=saved.Plans.Count>0||saved.Writ!=null;
            int window=saved.History.Count+1+(pending&&saved.End==""?1:0);
            int treasury=saved.Version<3?window:saved.TreasuryStart;
            int inquiry=saved.Version<4?Math.Max(treasury,saved.History.Count+1):saved.InquiryStart;
            if(inquiry<treasury||inquiry>saved.History.Count+2||saved.History.Any(e=>e==null)||
               (saved.Version<4&&(saved.Inquiry!=null||saved.History.Any(e=>e.Inquiry!=null)||
                   (saved.Connections!=null&&saved.Connections.Count>0))))return false;
            if(saved.Version>=4&&(saved.Connections==null||saved.Connections.Any(i=>i<0||i>=Book.Inquests.Length)||
                saved.Connections.Distinct().Count()!=saved.Connections.Count))return false;
            if(saved.Version<5&&(saved.Yard!=null||saved.History.Any(e=>e.Yard!=null)))return false;
            if(saved.Version<6&&(saved.Memorial!=0||saved.History.Any(e=>e.Memorial!=0)))return false;
            if(saved.Version<7&&(saved.Hunt!=null||saved.History.Any(e=>e.Hunt!=null||e.Hit)))return false;
            if((saved.Inquiry!=null||saved.Yard!=null||saved.Memorial!=0||saved.Hunt!=null)&&(saved.Intro!=0||saved.Morning||saved.End!=""))return false;
            if(treasury<1||treasury>saved.History.Count+2||
                (saved.Version<3&&(saved.BreakReserve||saved.History.Any(e=>e==null||e.BreakReserve||e.Bill!=null))))return false;
            if(start<1 || start>saved.History.Count+1 ||
               (saved.Version==1&&(saved.Leave!=null||saved.History.Any(e=>e==null||e.Leave!=null))))return false;
            if(saved.Intro<0 || saved.Intro>Book.Prologue.Length) return false;
            if(saved.Intro!=0 && (saved.D!=0 || saved.End!="" || saved.Morning ||
               saved.History.Count!=0 || saved.Plans.Count!=0 || saved.Writ!=null || saved.Posting!=null || saved.Leave!=null || saved.BreakReserve))return false;
            if(saved.Version<8&&(saved.Crown!=0||saved.Released||saved.History.Any(e=>e.Crown!=0||e.Released)))return false;
            bool busy=pending||saved.Posting!=null||saved.Leave!=null||saved.Yard!=null||saved.Inquiry!=null||
                saved.Memorial!=0||saved.Hunt!=null||saved.BreakReserve;
            int crown=saved.Version<8?saved.History.Count+1+(busy&&saved.End==""?1:0):saved.CrownStart;
            if(crown<1||crown>saved.History.Count+2||
                ((saved.Intro!=0||saved.Morning||saved.End!="")&&(saved.Crown!=0||saved.Released)))return false;
            var probe = new Game(Book);
            probe.S.CrownStart=crown;
            probe.S.TrainingStart=start;probe.S.TreasuryStart=treasury;
            probe.S.InquiryStart=inquiry;
            // Keep old ledgers unchanged. Four open turns are needed for three tests and a verdict.
            if(saved.Version<7){
                int first=Math.Max(HuntFirst,Math.Max(treasury,saved.History.Count+1));
                probe.S.HuntStart=first>HuntLast-3||saved.End!=""?Campaign.Turns+1:first;
            }else{
                if(saved.LetterSeed<1||saved.HuntStart<HuntFirst||
                    (saved.HuntStart>HuntLast-3&&saved.HuntStart!=Campaign.Turns+1)||
                    (saved.HuntStart==Campaign.Turns+1&&saved.End==""&&saved.History.Count<9)||
                    (saved.HuntStart!=Campaign.Turns+1&&saved.HuntStart>Math.Max(HuntFirst,saved.History.Count+2)))return false;
                probe.S.LetterSeed=saved.LetterSeed;probe.S.HuntStart=saved.HuntStart;
            }
            // Comparing is free. A verdict still requires both reports on its own turn.
            if(saved.Version>=4)probe.S.Connections.AddRange(saved.Connections);
            foreach (var e in saved.History)
            {
                if (e==null || e.Plans==null || e.Plans.Length != 2 || (e.BreakReserve&&!probe.SetReserve(true)) || !probe.Accept(e.Writ)) return false;
                if(e.Released&&!probe.ChangeSeal(true))return false;
                foreach (var p in e.Plans) if (p==null||!probe.Replay(p)) return false;
                if(e.Posting!=null && !probe.Post(e.Posting))return false;
                if(e.Leave!=null && !probe.SetLeave(e.Leave))return false;
                if(e.Inquiry!=null && !probe.SetInquiry(e.Inquiry))return false;
                if(e.Yard!=null&&!probe.SetYard(e.Yard))return false;
                if(e.Memorial!=0&&!probe.SetMemorial(e.Memorial))return false;
                if(e.Hunt!=null&&!probe.SetHunt(e.Hunt))return false;
                if(e.Crown!=0&&!probe.AnswerCrown(e.Crown))return false;
                int index = probe.Reports().FindIndex(x => x.Key == e.Key);
                if (!probe.Seal(index) || probe.S.History.Last().Hit!=e.Hit || !probe.S.Values.SequenceEqual(e.Values)) return false;
                var bill=probe.S.History.Last().Bill;
                if(bill==null?e.Bill!=null:!bill.Same(e.Bill))return false;
                // The visitor arrives after the first seal, before the next audience.
                if(probe.S.History.Count==1&&saved.Horseshoe!=0&&!probe.ChooseHorseshoe(saved.Horseshoe))return false;
                probe.S.Morning = false;
            }
            if (saved.Horseshoe != 0 && (saved.Horseshoe < 1 ||
                saved.Horseshoe > Book.Horseshoe.Options.Length || probe.HorseshoeRoute == 0 ||
                saved.D < 1)) return false;
            probe.S.Horseshoe = saved.Horseshoe;
            if (saved.End == "win") probe.Summon();
            if (probe.S.End != saved.End || saved.D != probe.S.D || !probe.S.Values.SequenceEqual(saved.Values)) return false;
            if(saved.BreakReserve&&!probe.SetReserve(true))return false;
            if(saved.Released&&!probe.ChangeSeal(true))return false;
            foreach (var p in saved.Plans) if (p==null||!probe.Replay(p)) return false;
            if (saved.Morning && (saved.D == 0 || saved.End != "" || saved.Plans.Count > 0 || saved.Writ != null || saved.Posting != null || saved.Leave != null || saved.BreakReserve)) return false;
            if (!probe.Accept(saved.Writ) || (saved.Posting!=null && !probe.Post(saved.Posting)) || (saved.Leave!=null&&!probe.SetLeave(saved.Leave))) return false;
            if(probe.S.Connections.Any(i=>!probe.FileAt(i).CanLink))return false;
            if(saved.Inquiry!=null&&!probe.SetInquiry(saved.Inquiry))return false;
            if(saved.Yard!=null&&!probe.SetYard(saved.Yard))return false;
            if(saved.Memorial!=0&&!probe.SetMemorial(saved.Memorial))return false;
            if(saved.Hunt!=null&&!probe.SetHunt(saved.Hunt))return false;
            if(saved.Crown!=0&&!probe.AnswerCrown(saved.Crown))return false;
            probe.S.MetGrooms = saved.MetGrooms || probe.S.D==0 && probe.At(0)!=null;
            probe.S.Intro = saved.Intro;
            probe.S.Morning = saved.Morning;
            probe.S.Muted = saved.Muted;
            probe.S.Hand = (saved.Hand ?? new List<int>()).Where(agents.ContainsKey).Distinct().ToList();
            S = probe.S;
            return true;
        }
    }

    public static class Files
    {
        public static Stream Open(string name)
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) throw new FileNotFoundException(name);
            return s;
        }
        public static T Resource<T>(string name)
        {
            using (var stream = Open(name)) return Read<T>(stream);
        }
        public static T Read<T>(Stream stream) { return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream); }
        public static bool Load(Game game, string path)
        {
            try { using (var f = File.OpenRead(path)) return game.Restore(Read<State>(f)); }
            catch (Exception) { return false; }
        }
        public static void Save(State state, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            using (var file = File.Create(temp))
            {
                new DataContractJsonSerializer(typeof(State)).WriteObject(file, state);
                file.Flush(true);
            }
            if (!File.Exists(path)) File.Move(temp, path);
            else File.Replace(temp, path, path + ".bak", true);
        }
    }
}

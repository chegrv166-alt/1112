using System;
using System.Linq;

namespace Oprich
{
    // All silver is in abstract game units. The signed journal is the source of truth.
    public sealed class TreasuryBill
    {
        public int Opening, Spent, Wages, Collection, Grant, Lands, Closing;
        public bool Same(TreasuryBill b)
        {
            return b!=null&&Opening==b.Opening&&Spent==b.Spent&&Wages==b.Wages&&
                Collection==b.Collection&&Grant==b.Grant&&Lands==b.Lands&&Closing==b.Closing;
        }
    }
    public partial class Game
    {
        public const int OpeningSilver=10, WagesDue=3, PalaceGrant=4, MaxLandSilver=2;
        public bool TreasuryAt(int day) { return S.TreasuryStart>0&&day+1>=S.TreasuryStart; }
        public bool TreasuryOpen { get { return TreasuryAt(S.D); } }
        public int SilverNow
        {
            get {
                if(!TreasuryOpen)return 0;
                if(S.End!=""&&S.History.Count>S.D&&S.History[S.D].Bill!=null)return S.History[S.D].Bill.Closing;
                if(S.D+1==S.TreasuryStart)return OpeningSilver;
                var previous=S.History.Take(S.D).Select(e=>e.Bill).LastOrDefault(b=>b!=null);
                return previous==null?OpeningSilver:previous.Closing;
            }
        }
        static int Outlay(int silver) { return Math.Max(0,-silver); }
        int LocalSilver() { var pick=LocalPick();return pick==null?0:pick.Silver; }
        public int ReservedExpenses
        {
            get { return !TreasuryOpen?0:S.Plans.Sum(p=>Outlay(Chosen(p).Silver))+Outlay(LocalSilver())+Outlay(InquirySilver)+YardPrice(S.Yard)+(S.Memorial==0?0:1)+HuntCost; }
        }
        public int Spendable
        {
            get { return TreasuryOpen?Math.Max(0,SilverNow-ReservedExpenses-(S.BreakReserve?0:WagesDue)):0; }
        }
        public bool CanPayOrder(Order o) { return !TreasuryOpen||Outlay(o.Silver)<=Spendable; }
        public bool CanPayLocal(Measure m)
        {
            if(!TreasuryOpen)return true;
            return Outlay(m.Silver)<=Math.Max(0,SilverNow-ReservedExpenses+Outlay(LocalSilver())-(S.BreakReserve?0:WagesDue));
        }
        public bool SetReserve(bool open)
        {
            if(!TreasuryOpen||S.Intro!=0||S.Morning||S.End!="")return false;
            if(!open&&ReservedExpenses>Math.Max(0,SilverNow-WagesDue))return false;
            S.BreakReserve=open;return true;
        }
        public int WagePayment { get { return TreasuryOpen?Math.Min(WagesDue,Math.Max(0,SilverNow-ReservedExpenses)):0; } }
        public TreasuryBill TreasuryTonight()
        {
            if(!TreasuryOpen)return null;
            int balance=SilverNow, spent=ReservedExpenses, wages=WagePayment;
            int collection=S.Plans.Sum(p=>Math.Max(0,Chosen(p).Silver))+Math.Max(0,LocalSilver())+Math.Max(0,InquirySilver)+YardIncome;
            int grant=FinalTurn?0:PalaceGrant, lands=FinalTurn?0:Math.Min(MaxLandSilver,LandTonight().Count(x=>x>=LandHold));
            // Wages go out before the next allocation and the proceeds from today's orders come in.
            return new TreasuryBill{Opening=balance,Spent=spent,Wages=wages,Collection=collection,Grant=grant,Lands=lands,
                Closing=balance-spent-wages+collection+grant+lands};
        }
        public int CollectingOfficer()
        {
            if(S.D==0||S.History.Count<S.D)return -1;
            var bill=S.History[S.D-1].Bill;
            if(bill==null||bill.Wages>=WagesDue)return -1;
            var available=Roster().Where(id=>RoadAway(id)==null).OrderByDescending(id=>Assignments(id))
                .ThenBy(id=>id).ToArray();
            // The player always keeps both seals actionable.
            return available.Length>=3?available[0]:-1;
        }
        int[] WageEffect()
        {
            return new[]{0,0,TreasuryOpen&&WagePayment<WagesDue?-2:0,0,0};
        }
    }
}

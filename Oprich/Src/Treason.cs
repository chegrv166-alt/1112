using System;
using System.Collections.Generic;
using System.Linq;

namespace Oprich
{
    public enum HuntAction { Lure, Arrest, Recruit }
    public sealed class HuntOrder
    {
        public HuntAction Action;
        // A lure is a partition of the remaining households. Only a verdict names a person.
        public int Group, Person;
    }

    public sealed class HuntRecord
    {
        public int Day, Before, Round;
        public HuntOrder Order;
        public bool Hit;
    }

    public sealed class HuntStatus
    {
        public int Possible=63;
        public int Tests;
        public readonly List<HuntRecord> Records=new List<HuntRecord>();
        public HuntRecord Verdict;
        public bool Suspect(int id) { return id>=0&&id<6&&(Possible&(1<<id))!=0; }
        public int Count { get {return Enumerable.Range(0,6).Count(Suspect);} }
        public bool Closed { get {return Verdict!=null;} }
    }

    public partial class Game
    {
        public const int HuntFirst=5, HuntLast=13;
        // The seed is chosen once per campaign. No UI, cost or forecast reads it.
        static int NewSeed() { return new Random(Guid.NewGuid().GetHashCode()).Next(1,Int32.MaxValue); }
        int Informer { get {return S.LetterSeed%6;} }
        public bool HuntKnown { get {return S.D+1>=S.HuntStart&&S.HuntStart>=HuntFirst;} }
        public bool HuntOpen { get {return HuntKnown&&S.D+1<=HuntLast&&S.End==""&&!HuntLog().Closed;} }
        public bool HuntLeak(int day)
        {
            int age=day+1-S.HuntStart;
            return S.HuntStart>=HuntFirst&&age>=4&&(age==4||age==7||day+1==Campaign.Turns)&&!HuntLog(day).Closed;
        }
        public int LurePrice { get {return YardHeads()[(int)Site.Search]>=0?0:1;} }
        public int HuntCost { get {return S.Hunt!=null&&S.Hunt.Action==HuntAction.Lure?LurePrice:0;} }
        // Only called while sealing. Forecasting an unsigned accusation must never reveal a name.
        bool ResolveHunt()
        {
            var a=S.Hunt;
            return a!=null&&(a.Action==HuntAction.Lure?(a.Group&(1<<Informer))!=0:a.Person==Informer);
        }
        public HuntStatus HuntLog(int before=-1)
        {
            var h=new HuntStatus();
            int n=before<0?S.History.Count:Math.Min(before,S.History.Count);
            for(int d=0;d<n;d++){
                var e=S.History[d];var a=e.Hunt;
                if(a==null)continue;
                var r=new HuntRecord{Day=d,Order=a,Hit=e.Hit,Before=h.Possible,Round=h.Tests};
                h.Records.Add(r);
                if(a.Action==HuntAction.Lure){
                    h.Possible&=e.Hit?a.Group:~a.Group;
                    h.Tests++;
                }else if(!e.Hit)h.Possible&=~(1<<a.Person);
                else {h.Verdict=r;h.Possible=1<<a.Person;}
            }
            return h;
        }
        public bool SetHunt(HuntOrder a)
        {
            if(S.Intro!=0||S.Morning||!HuntOpen)return false;
            if(a==null){S.Hunt=null;return true;}
            if(S.Hunt!=null)return false;
            var h=HuntLog();
            if(a.Action==HuntAction.Lure){
                if(a.Person!=0||a.Group<=0||(a.Group&~h.Possible)!=0||a.Group==h.Possible||
                    S.D+1==HuntLast||!TreasuryOpen||Spendable<LurePrice)return false;
            }else{
                if(a.Group!=0||!h.Suspect(a.Person)||h.Tests==0||
                    (a.Action!=HuntAction.Arrest&&(a.Action!=HuntAction.Recruit||h.Count!=1)))return false;
            }
            S.Hunt=new HuntOrder{Action=a.Action,Group=a.Group,Person=a.Person};
            return true;
        }
        public string Detention(int id)
        {
            // A warrant is served after the current assignments. Innocent men return in one turn.
            if(!HuntKnown)return null;
            for(int d=S.D-1;d>=0&&d<S.History.Count;d--){
                var e=S.History[d];var a=e.Hunt;
                if(a!=null&&a.Action==HuntAction.Arrest&&a.Person==id){
                    if(e.Hit)return "Под стражей";
                    if(d==S.D-1)return "Под дознанием";
                }
            }
            return null;
        }
        public bool DoubleAgent(int who)
        {
            return HuntKnown&&S.History.Take(S.D).Any(e=>e.Hunt!=null&&e.Hunt.Action==HuntAction.Recruit&&e.Hunt.Person==who);
        }
        // Costs are reserved at once. All other effects follow the sealed evidence one turn later.
        public int[] HuntChange()
        {
            var v=new int[5];
            if(!HuntKnown)return v;
            if(HuntLeak(S.D))v[3]+=FinalTurn?8:5;
            if(S.D>0&&S.D<=S.History.Count){
                var last=S.History[S.D-1];
                if(last.Hunt!=null&&last.Hunt.Action==HuntAction.Arrest){
                    if(last.Hit){v[0]+=7;v[3]-=6;}
                    else {v[0]-=last.Hunt.Person==Favourite?10:6;v[2]-=4;}
                }
            }
            foreach(var p in S.Plans)if(DoubleAgent(p.Person)){
                if(Chosen(p).Kind==2)v[3]+=7;
                else v[3]-=4;
            }
            return v;
        }
        public string BetrayalName()
        {
            return HuntKnown&&(S.End!=""||S.D+1>HuntLast||HuntLog().Closed)?Agent(Informer).FullName:"";
        }
    }
}

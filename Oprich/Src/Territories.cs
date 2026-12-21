using System;
using System.Linq;

namespace Oprich
{
    public class LandPosting
    {
        public int Region, Person;
    }

    public partial class Game
    {
        public const int LandGoal = 4, LandHold = 2, LandUnlock = 7;
        public const string LandEnding = "closed-book";
        static readonly string[] Regions={"Московская земля","Северные земли","Западный рубеж","Восточные земли","Южный рубеж"};
        static readonly string[] Hubs={"Москва · Тверь · слобода","Новгород · Вологда · Устюг","Смоленск · Псков · Вязьма","Суздаль · Владимир · Нижний","Рязань · Тула · Коломна"};
        static readonly int[] Contested={1,2,4,0,3,2,4,0};
        static readonly int[] TownRegions={
            0,1,3,3,2,4,4,1,0,2,3,1,2,3,3,3,1,4,0,0,3,1,
            2,0,0,0,1,1,1,1,1,3,1,3,0,3,2,1,4,4,2,4,3,1
        };
        public int RegionCount { get { return Regions.Length; } }
        public string RegionName(int z) { return Regions[z]; }
        public string RegionHubs(int z) { return Hubs[z]; }
        public int RegionOf(int town) { return TownRegions[town]; }
        public bool LandsUnlocked { get { return S.D + 1 >= LandUnlock; } }
        public int LandPressure(int day) { return day+1<LandUnlock ? -1 : Contested[day+1-LandUnlock]; }
        public bool LandActive(int day)
        {
            return S.History.Take(day).Skip(LandUnlock-1).Any(e=>e.Posting!=null||e.Yard!=null&&e.Yard.Runs(Site.Guard));
        }
        public bool OnLandDuty(int person) { return S.Posting!=null && S.Posting.Person==person; }
        public bool CanPost(int person)
        {
            if(OnRoyalDuty(person)||!LandsUnlocked || S.Intro!=0 || S.Morning || S.End!="" || OnLeave(person) || Away(person)!=null || Job(person)!=null)return false;
            var ready=Roster().Where(id=>Away(id)==null&&Job(id)==null&&!OnLeave(id)).ToArray();
            return ready.Contains(person) && ready.Length-1>=2-S.Plans.Count;
        }
        public bool Post(LandPosting pick)
        {
            if(pick!=null && (pick.Region<0 || pick.Region>=RegionCount || !CanPost(pick.Person)))return false;
            if(pick==null && (S.Intro!=0 || S.Morning || S.End!=""))return false;
            S.Posting=pick==null?null:new LandPosting{Region=pick.Region,Person=pick.Person};
            return true;
        }

        // Influence is derived from the signed journal so previews cannot mutate the map.
        public int[] LandAt(int day)
        {
            var control=new int[RegionCount];
            bool active=false;
            for(int d=LandUnlock-1;d<Math.Min(day,S.History.Count);d++){
                var e=S.History[d];
                bool guard=e.Yard!=null&&e.Yard.Runs(Site.Guard);
                if(e.Posting!=null||guard)active=true;
                if(active) ApplyLands(control,d,e.Plans,e.Posting,e.Writ,guard);
            }
            return control;
        }
        void ApplyLands(int[] control,int day,Plan[] plans,LandPosting station,Writ writ,bool guard)
        {
            foreach(var p in plans){
                var order=Chosen(p,day);
                int zone=RegionOf(Book.Days[day].Tasks[p.Case].Town);
                control[zone]+=LandChange(order.Kind);
            }
            if(writ!=null){
                var local=Local(writ.Zone,day);
                control[RegionOf(local.Town)]+=LandChange(local.Choices[writ.Choice].Kind);
            }
            int target=LandPressure(day);
            // Reinforcing the challenged district both builds support and stops the rival writ.
            if(station!=null)control[station.Region]+=2;
            if(guard)control[target]++;
            else if(station==null || station.Region!=target)control[target]--;
            for(int i=0;i<control.Length;i++)control[i]=Math.Max(-3,Math.Min(3,control[i]));
        }
        static int LandChange(int kind) { return kind==0?1:kind==1?-1:kind==2?-2:0; }
        public int[] LandTonight()
        {
            var result=LandAt(S.D);
            if(LandsUnlocked && (LandActive(S.D) || S.Posting!=null || Running(Site.Guard)))
                ApplyLands(result,S.D,S.Plans.ToArray(),S.Posting,S.Writ,Running(Site.Guard));
            return result;
        }
        public int LandCover(int index,Order order,int day=-1)
        {
            int d=day<0?S.D:day;
            if(order.Kind!=2 || !LandActive(d))return 0;
            int region=RegionOf(Book.Days[d].Tasks[index].Town);
            int level=LandAt(d)[region];
            return level>=LandHold?-5:level<=-LandHold?4:0;
        }
        public static bool IsDefeat(string ending)
        {
            return !String.IsNullOrEmpty(ending) && ending!="rite" && ending!="win" && ending!=LandEnding;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Oprich
{
    public sealed class Life
    {
        public string Name, Story;
    }

    // Lives belong to an actual choice, including the alternate and retired versions.
    public sealed class DeathRoll
    {
        public Life[] Names;
        public string Echo, Peace;
        public static void Check(DeathRoll roll,int count,string title)
        {
            if(count==0&&roll==null)return;
            if(count<1||count>7||roll==null||roll.Names==null||roll.Names.Length!=count||
                roll.Names.Any(n=>n==null||String.IsNullOrWhiteSpace(n.Name)||String.IsNullOrWhiteSpace(n.Story))||
                String.IsNullOrWhiteSpace(roll.Echo)||String.IsNullOrWhiteSpace(roll.Peace))
                throw new InvalidDataException("Проверьте имена в книге мёртвых. Дело «"+title+"».");
        }
    }

    public sealed class Leaf
    {
        public int Day, First, Town, Slot, Memorial;
        public bool Draft, Arrived, Fresh;
        public string Title, Order, Hand;
        public DeathRoll Roll;
        public int Last { get {return First+Roll.Names.Length-1;} }
        public bool Contains(int number) { return number>=First&&number<=Last; }
        public Life At(int number) { return Roll.Names[number-First]; }
    }

    public partial class Game
    {
        // Number in the book is the stable identity. Even two identical names can be different people.
        IEnumerable<Leaf> Leaves(int d,IEnumerable<Plan> plans,Writ writ,InquiryOrder inquiry)
        {
            foreach(var p in plans){
                var order=Chosen(p,d);
                if(order.Roll==null)continue;
                var task=See(p.Case,d);
                yield return new Leaf{Day=d,Town=task.Town,Slot=p.Case,Title=task.Name,Hand=Agent(p.Person).FullName,
                    Order=order.Name,Roll=order.Roll};
            }
            if(writ!=null){
                var h=Local(writ.Zone,d);var m=h.Choices[writ.Choice];
                if(m.Roll!=null)yield return new Leaf{Day=d,Town=h.Town,Slot=3+writ.Zone,Title=h.Title,
                    Hand="Местное прошение",Order=m.Text,Roll=m.Roll};
            }
            if(inquiry!=null&&inquiry.Person==-1){
                var f=Book.Inquests[inquiry.File];var r=f.FindRuling(inquiry.Step);
                if(r.Roll!=null)yield return new Leaf{Day=d,Town=f.Town,Slot=5+inquiry.File,Title=f.Title,
                    Hand="Приговор по сыску",Order=r.Title,Roll=r.Roll};
            }
        }
        public List<Leaf> DeadPages(bool drafts=true)
        {
            var result=new List<Leaf>();
            int next=1;
            for(int d=0;d<S.History.Count;d++){
                var e=S.History[d];
                foreach(var leaf in Leaves(d,e.Plans,e.Writ,e.Inquiry)){
                    leaf.First=next;next=leaf.Last+1;
                    // A complete turn must pass. An ending reveals outstanding news as an epilogue.
                    leaf.Fresh=S.History.Count==d+2;
                    leaf.Arrived=S.History.Count>=d+2||S.End!="";
                    result.Add(leaf);
                }
                if(e.Memorial!=0)result.First(l=>l.Contains(e.Memorial)).Memorial=e.Memorial;
            }
            if(drafts&&S.End==""){
                foreach(var leaf in Leaves(S.D,S.Plans,S.Writ,S.Inquiry)){
                    leaf.First=next;next=leaf.Last+1;leaf.Draft=true;
                    result.Add(leaf);
                }
            }
            return result;
        }
        public bool QuietPrayer { get {return YardHeads()[(int)Site.Chapel]>=0;} }
        public int[] MemorialChange()
        {
            return S.Memorial==0?new int[5]:new[]{0,5,0,QuietPrayer?0:3,0};
        }
        public bool SetMemorial(int number)
        {
            if(!TreasuryOpen||S.Intro!=0||S.Morning||S.End!="")return false;
            if(number==0){S.Memorial=0;return true;}
            if(number<1||S.Memorial!=0||Spendable<1)return false;
            var leaf=DeadPages(false).FirstOrDefault(l=>l.Contains(number));
            if(leaf==null||!leaf.Arrived||leaf.Memorial!=0)return false;
            S.Memorial=number;return true;
        }
        public string NameAt(int number)
        {
            var leaf=DeadPages(false).FirstOrDefault(l=>l.Contains(number));
            return leaf==null?"":leaf.At(number).Name;
        }
    }
}

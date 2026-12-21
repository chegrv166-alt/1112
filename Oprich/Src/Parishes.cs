using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Oprich
{
    // District interests are separate from the two dispatched agents. Writ absent in version 0.4 = no local order.
    public class Writ { public int Zone, Choice; }
    public class Hearing
    {
        public int Town, Basis;
        public string Title, Story;
        public string[] Echo;
        public Measure[] Choices, Replies;
    }
    public class Measure
    {
        public string Text, Mark;
        public int Kind, Silver;
        public DeathRoll Roll;
        public int[] Cost;
    }
    public class Gazette
    {
        public Hearing[][] Duties;
        public void Check(Campaign book)
        {
            if(Duties.Length!=2)
                throw new InvalidDataException("Проверьте число местных дел и исходов.");
            for(int z=0;z<2;z++){
                if(Duties[z].Length!=book.Days.Length)throw new InvalidDataException("Не хватает местных дел.");
                for(int d=0;d<book.Days.Length;d++){
                    var h=Duties[z][d];
                    if(h.Basis<1||h.Basis>=book.Origins.Length||book.Towns[h.Town].Land!=1-z || book.Days[d].Tasks.Any(t=>t.Town==h.Town)||
                       h.Choices.Length!=2 || (h.Echo==null)!=(h.Replies==null) ||
                       (h.Echo!=null&&(h.Echo.Length!=2||h.Replies.Length!=2))||
                       h.Choices.Concat(h.Replies??new Measure[0]).Any(c=>c.Cost.Length!=5 || c.Kind<0 || c.Kind>3 || Math.Abs((long)c.Silver)>8))
                        throw new InvalidDataException(h.Title);
                    foreach(var choice in h.Choices.Concat(h.Replies??new Measure[0]))
                        DeathRoll.Check(choice.Roll,choice.Cost[4],h.Title);
                }
            }
        }
    }
    public class Trace
    {
        public int Day, Town, Kind;
        public string Caption, Action, Case;
        public int[] Delta;
    }
    public partial class Game
    {
        public Hearing Local(int zone,int day=-1)
        {
            if(day<0)day=S.D;
            var list=Book.Gazette.Duties[zone];var h=list[day];
            // Reconstruct from earlier days only, including when reading last week's ledger.
            if(h.Echo!=null)
                for(int d=Math.Min(day,S.History.Count)-1;d>=0;d--){
                    var w=S.History[d].Writ;
                    if(w==null||w.Zone!=zone||list[d].Town!=h.Town)continue;
                    var choices=(Measure[])h.Choices.Clone();
                    choices[w.Choice]=h.Replies[w.Choice];
                    return new Hearing{Town=h.Town,Basis=h.Basis,Title=h.Title,Story=h.Echo[w.Choice],Choices=choices};
                }
            return h;
        }
        public bool Accept(Writ w)
        {
            if(w==null){S.Writ=null;return true;}
            if(S.Intro!=0||S.End!=""||S.Morning||w.Zone<0||w.Zone>1||w.Choice<0||w.Choice>1||!CanPayLocal(Local(w.Zone).Choices[w.Choice]))return false;
            S.Writ=new Writ{Zone=w.Zone,Choice=w.Choice}; return true;
        }
        public Measure LocalPick(){return S.Writ==null?null:Local(S.Writ.Zone).Choices[S.Writ.Choice];}
        public int[] LocalChange(){return S.Writ==null?new int[5]:LocalPick().Cost;}
        public string LandName(int town)
        {
            switch(Book.Towns[town].Land){
                case 0:return "Земщина";case 1:return "Опричнина";default:return "Две управы";
            }
        }
        public string PlaceName(int town,int day)
        {
            if(town!=0)return LandName(town);
            if(day==0)return "Арбат · Опричнина";
            if(day==2)return "Земский посад";
            return day==4?"Опричный двор":"Обе управы";
        }
        public IEnumerable<Trace> Marks()
        {
            for(int d=0;d<S.History.Count;d++){
                var past=S.History[d];
                for(int i=0;i<3;i++){
                    var c=See(i,d);var p=past.Plans.FirstOrDefault(x=>x.Case==i);
                    var order=p==null?null:Chosen(p,d);
                    yield return new Trace{Day=d+1,Town=c.Town,Kind=p==null?3:order.Kind,Case=c.Name,
                        Caption=p==null?(Steward(d,i)?NoOrder(i,d):c.OmitMark):order.Mark,Action=p==null?NoOrder(i,d):Agent(p.Person).Name+" · "+order.Name,
                        Delta=p==null?Unsent(i,d):Impact(p,d)};
                }
                if(past.Writ!=null){
                    var local=Local(past.Writ.Zone,d);
                    var answer=local.Choices[past.Writ.Choice];
                    yield return new Trace{Day=d+1,Town=local.Town,Kind=answer.Kind,Case=local.Title,
                        Caption=answer.Mark,Action=answer.Text,Delta=answer.Cost};
                }
            }
        }
    }
}

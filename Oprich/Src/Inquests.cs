using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Oprich
{
    // One signed action per turn. Step is a permanent key, never a button index.
    public sealed class InquiryOrder
    {
        public int File, Person;
        public string Step;
    }
    public sealed class Lead
    {
        public string Id, Title, Kind, Name, Text, Extra, Need;
        public int Price, Expert, Until;
    }
    public sealed class Ruling
    {
        public string Id, Title, Need, Result, Echo;
        public bool Proof;
        public DeathRoll Roll;
        public int Silver, Delay;
        public int[] Change, Fallout;
    }
    public sealed class InquiryFile
    {
        public int Town, First, Last;
        public string Title, Story, People, Warning, Expiry, Illustration, Deduction;
        public string[] Pair;
        public Lead[] Leads;
        public Ruling[] Rulings;

        public Lead FindLead(string id) { return Leads.FirstOrDefault(l=>l.Id==id); }
        public Ruling FindRuling(string id) { return Rulings.FirstOrDefault(r=>r.Id==id); }

        public static InquiryFile[] Read(Campaign c)
        {
            var files=Files.Resource<InquiryFile[]>("Inquests.json");
            if(files.Length!=5 || Enumerable.Range(1,Campaign.Turns).Any(d=>files.Count(f=>f.First<=d&&f.Last>=d)>3))
                throw new InvalidDataException("Проверьте сроки сыска.");
            foreach(var f in files){
                var ids=new HashSet<string>();
                if(f.Town<0||f.Town>=c.Towns.Length||f.First<1||f.Last>Campaign.Turns||f.Last<=f.First||
                   new[]{f.Title,f.Story,f.People,f.Warning,f.Expiry,f.Deduction}.Any(String.IsNullOrWhiteSpace)||
                   f.Leads.Length<2||f.Leads.Length>5||f.Rulings.Length<2||f.Rulings.Length>6)
                    throw new InvalidDataException("Неполное сыскное дело.");
                foreach(var l in f.Leads){
                    if(new[]{l.Id,l.Title,l.Kind,l.Name,l.Text,l.Extra}.Any(String.IsNullOrWhiteSpace)||
                       l.Price<0||l.Price>3||!c.Agents.Any(a=>a.Id==l.Expert)||
                       (l.Until!=0&&(l.Until<f.First||l.Until>=f.Last))||
                       (l.Need!=null&&!ids.Contains(l.Need))||!ids.Add(l.Id))
                        throw new InvalidDataException("Проверьте улики: "+f.Title);
                }
                if(!ids.Contains(f.Illustration)||f.Pair.Length!=2||f.Pair[0]==f.Pair[1]||f.Pair.Any(k=>!ids.Contains(k))||
                   !f.Rulings.Any(r=>r.Proof)||!f.Rulings.Any(r=>!r.Proof&&r.Need==null&&r.Silver>=0))
                    throw new InvalidDataException("Нет связи между уликами: "+f.Title);
                foreach(var r in f.Rulings){
                    if(new[]{r.Id,r.Title,r.Result,r.Echo}.Any(String.IsNullOrWhiteSpace)||!ids.Add(r.Id)||
                       (r.Need!=null&&f.FindLead(r.Need)==null)||Math.Abs((long)r.Silver)>8||
                       r.Delay<1||r.Change.Length!=5||r.Fallout.Length!=5||r.Fallout[4]!=0||r.Change[4]<0)
                        throw new InvalidDataException("Проверьте приговор: "+f.Title);
                    DeathRoll.Check(r.Roll,r.Change[4],f.Title);
                }
            }
            return files;
        }
    }

    // Reconstruct reports, deadlines and delayed consequences from the sealed ledger.
    public sealed class Dossier
    {
        public readonly int Index, Turn;
        public readonly InquiryFile File;
        public readonly List<InquiryOrder> Evidence=new List<InquiryOrder>();
        public readonly List<int> Dates=new List<int>();
        public readonly Ruling Verdict;
        public readonly int Closed;
        public readonly bool Known, Solved, Expired, Ended, EchoArrived;
        public Dossier(Game game,int index)
        {
            var s=game.S;
            Index=index;Turn=s.D+1;File=game.Book.Inquests[index];
            Ended=s.End!="";
            Known=Turn>=File.First&&Turn>=s.InquiryStart&&File.Last>=s.InquiryStart;
            if(!Known)return;
            for(int d=0;d<s.History.Count;d++){
                var yard=s.History[d].Yard;
                if(yard!=null&&yard.Lead!=null&&yard.Lead.File==index){
                    Evidence.Add(yard.Lead);Dates.Add(d+1);
                }
                var a=s.History[d].Inquiry;
                if(a==null||a.File!=index)continue;
                var r=File.FindRuling(a.Step);
                if(r!=null){Verdict=r;Closed=d+1;break;}
                Evidence.Add(a);Dates.Add(d+1);
            }
            Solved=s.Connections.Contains(index);
            Expired=Verdict==null&&s.History.Count>=File.Last;
            EchoArrived=Verdict!=null&&s.History.Count>=Closed+Verdict.Delay;
        }
        public bool Open { get {return Known&&!Ended&&!Expired&&Verdict==null;} }
        public bool Has(string key) { return Evidence.Any(a=>a.Step==key); }
        public bool CanLink { get { return File.Pair.All(Has); } }
        public bool CanRule(Ruling r)
        {
            return Open&&r!=null&&(!r.Proof||Solved&&CanLink)&&(r.Need==null||Has(r.Need));
        }
        public bool CanSeek(Lead lead)
        {
            return Open&&lead!=null&&Turn<File.Last&&!Has(lead.Id)&&
                (lead.Need==null||Has(lead.Need))&&(lead.Until==0||Turn<=lead.Until);
        }
        public string Record(int i)
        {
            var order=Evidence[i];var l=File.FindLead(order.Step);
            return l.Text+(order.Person==l.Expert?" "+l.Extra:"");
        }
        public string Dispatch
        {
            get {
                if(Verdict!=null)return EchoArrived?Verdict.Echo:Verdict.Result;
                if(Expired)return File.Expiry;
                if(Ended)return "После последней аудиенции бумаги так и остались на столе.";
                if(Turn>File.First)return File.Warning;
                return "Пошли свободного опричника по следу или вынеси приговор. Сыск занимает один ход. Государевы печати останутся у тебя.";
            }
        }
    }

    public partial class Game
    {
        public Dossier FileAt(int i) { return new Dossier(this,i); }
        public IEnumerable<Dossier> Dossiers()
        {
            for(int i=0;i<Book.Inquests.Length;i++){
                var f=FileAt(i);
                if(f.Known)yield return f;
            }
        }
        public bool OnInquiry(int who) {return who>=0&&S.Inquiry!=null&&S.Inquiry.Person==who;}
        public bool CanInvestigate(int who)
        {
            return S.Intro==0&&!S.Morning&&S.End==""&&S.Inquiry==null&&!OnRoyalDuty(who)&&Free(who)&&Roster().Count(Free)>2-S.Plans.Count;
        }
        public static int InquiryPrice(Lead l,int who) {return Math.Max(0,l.Price-(l.Expert==who?1:0));}
        public int InquirySilver
        {
            get {
                var a=S.Inquiry;if(a==null)return 0;
                var f=Book.Inquests[a.File];
                return a.Person<0?f.FindRuling(a.Step).Silver:-InquiryPrice(f.FindLead(a.Step),a.Person);
            }
        }
        public string InquiryTitle(InquiryOrder a)
        {
            var f=Book.Inquests[a.File];
            return a.Person<0?f.FindRuling(a.Step).Title:Agent(a.Person).Name+" · "+f.FindLead(a.Step).Title;
        }
        public bool Connect(int index,string left,string right)
        {
            if(S.Intro!=0||S.Morning||index<0||index>=Book.Inquests.Length)return false;
            var f=FileAt(index);
            if(!f.Open||f.Solved||!f.CanLink||left==right||!f.File.Pair.Contains(left)||!f.File.Pair.Contains(right))return false;
            S.Connections.Add(index);return true;
        }
        public bool SetInquiry(InquiryOrder a)
        {
            if(S.Intro!=0||S.Morning||S.End!=""||!TreasuryOpen)return false;
            if(a==null){S.Inquiry=null;return true;}
            if(S.Inquiry!=null||a.File<0||a.File>=Book.Inquests.Length)return false;
            var f=FileAt(a.File);
            if(a.Person==-1){
                var r=f.File.FindRuling(a.Step);
                if(YardConflict(a.File,null)||!f.CanRule(r)||Outlay(r.Silver)>Spendable)return false;
            }else{
                var l=f.File.FindLead(a.Step);
                if(YardConflict(a.File,a.Step)||!f.CanSeek(l)||!CanInvestigate(a.Person)||InquiryPrice(l,a.Person)>Spendable)return false;
            }
            S.Inquiry=new InquiryOrder{File=a.File,Step=a.Step,Person=a.Person};
            return true;
        }
        public int[] InquiryChange()
        {
            var delta=new int[5];
            foreach(var f in Dossiers()){
                if(f.Verdict!=null){
                    if(f.Closed+f.Verdict.Delay==S.D+1)delta=Sum(delta,f.Verdict.Fallout);
                }else if(S.Inquiry!=null&&S.Inquiry.File==f.Index&&S.Inquiry.Person==-1){
                    delta=Sum(delta,f.File.FindRuling(S.Inquiry.Step).Change);
                }else if(f.File.Last==S.D+1&&f.Evidence.Count>0){
                    // The Crown only holds the player to account for inquiries actually opened.
                    delta[0]-=3;
                }
            }
            return delta;
        }
        public string InquiryEpilogue()
        {
            var all=Dossiers().ToArray();
            int judged=all.Count(f=>f.Verdict!=null);
            return "Приговоров: "+judged+"   ·   Без ответа: "+(all.Length-judged);
        }
    }
}

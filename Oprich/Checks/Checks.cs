using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Oprich
{
    static class Checks
    {
        public static void Must(bool value,string label){if(!value)throw new InvalidOperationException(label);}
        public static readonly int[][] Victory={
            new[]{0,0,3,1,2,1,2},new[]{0,2,2,1,0,0,3},new[]{0,1,2,1,2,3,0},
            new[]{0,0,1,1,2,0,2},new[]{1,2,2,2,0,3,3},new[]{0,2,1,2,0,3,2},
new[]{0,1,2,2,0,5,0},
new[]{0,1,2,1,1,5,0},
new[]{0,1,3,1,0,4,0},
new[]{0,1,2,1,0,4,0},
new[]{0,0,2,1,1,3,1},
new[]{0,0,1,2,0,2,0},
new[]{0,0,2,1,0,5,0},
new[]{1,1,1,2,0,2,0}
        };
        static void Reference(Campaign c)
        {
            // Frozen digest of the 0.3 reference game, including intermediate totals and defeat priority.
            var stream=new StringBuilder();int count=0;
            var game=new Game(c);
            for(int d=0;d<7;d++)for(int a=0;a<3;a++)for(int b=0;b<3;b++)if(a!=b)
            for(int p=0;p<3;p++)for(int q=0;q<3;q++)
            {
                game.Restart();game.S.D=d;
                Must(game.Replay(new Plan{Case=a,Action=p,Person=(d+p)%4}) &&
                     game.Replay(new Plan{Case=b,Action=q,Person=(d+p+1)%4}),"original orders");
                foreach(var start in new[]{new[]{1,1,1,0,0},new[]{100,99,100,99,29},new[]{46,38,77,83,32}}){
                    game.S.Values=start;
                    for(int i=0;i<game.Reports().Count;i++){
                        var f=game.Preview(i);count++;
                        string oldEnd=Game.IsDefeat(f.End)?f.End:f.Values[4]>=c.Goal?"rite":d==6?"late":"";
                        stream.Append(String.Join(",",f.Before)+"|"+String.Join(",",f.Report.Change)+"|"+String.Join(",",f.Values)+"|"+oldEnd+"\n");
                    }
                }
            }
            using(var sha=SHA256.Create()){
                var result=BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(stream.ToString()))).Replace("-","").ToLowerInvariant();
                Must(count==3726 && result=="0c53aeea816ad675e5d54a5b4cea093feca2e7dc744c4735e425a024fcb1bda5","Report mismatch "+result);
            }
            Console.WriteLine("OK: {0} report forecasts match the previous campaign.",count);
        }
        static void Cases(Campaign c)
        {
            var game=new Game(c);
            var tasks=c.Days.SelectMany(d=>d.Tasks).ToArray();
            var orders=tasks.SelectMany(t=>t.Orders).ToArray();
            Must(tasks.Select(t=>t.Orders.Length).Distinct().OrderBy(x=>x).SequenceEqual(new[]{2,3,4,5}) &&
                 tasks.Length==42 && c.Gazette.Duties.Sum(row=>row.Length)==28 &&
                 tasks.Select(t=>t.Name).Distinct().Count()==42 &&
                 c.Gazette.Duties.SelectMany(row=>row).Select(h=>h.Title).Distinct().Count()==28,"varied cases");
            Must(c.Agents.All(a=>orders.Any(o=>o.Agent==a.Id)),"each agent has a personal order");
            Must(orders.Select(o=>o.Report).Distinct().Count()==orders.Length &&
                 orders.Select(o=>o.Reply).Distinct().Count()==orders.Length,"unique testimony");
            for(int d=0;d<c.Days.Length;d++)for(int i=0;i<3;i++){
                var task=c.Days[d].Tasks[i];
                game.Restart();game.S.D=d;
                Must(!game.Send(i,-1,0)&&!game.Send(i,999,0),"unknown action");
                if(task.Legacy!=null)Must(!game.Send(i,task.Legacy.Id,0),"withdrawn action");
                foreach(var order in task.Orders){
                    game.Restart();game.S.D=d;
                    int who=order.Agent??0;
                    if(order.Agent.HasValue){
                        int other=game.Roster().First(x=>x!=who);
                        Must(!game.Send(i,order.Id,other)&&!game.Replay(new Plan{Case=i,Action=order.Id,Person=other})
                             &&game.S.Plans.Count==0,"only the named agent");
                    }
                    Must(game.Send(i,order.Id,who),"dispatch "+order.Name);
                    var report=game.Reports()[0];
                    Must(report.Text==order.Report&&report.Reply==order.Reply,"order at audience");
                    Must(game.Impact(game.At(i)).SequenceEqual(Game.Sum(order.Cost,game.Agent(who).Bonus)),"agent counted once");
                }
            }
            Console.WriteLine("OK: {0} active orders, {1} personal.",orders.Length,orders.Count(o=>o.Agent.HasValue));
            foreach(var v in c.Alternatives.Where(x=>x.After!=null)){
                game.Restart();game.S.D=v.Day-1;
                for(int d=0;d<game.S.D;d++)game.S.History.Add(new Entry{Plans=new Plan[0]});
                var a=v.After;var cause=game.S.History[a[0]-1];
                foreach(int choice in c.Days[a[0]-1].Tasks[a[1]].Orders.Select(o=>o.Id).Concat(new[]{-1})){
                    cause.Plans=choice<0?new Plan[0]:new[]{new Plan{Case=a[1],Action=choice}};
                    Must((game.See(v.Index).Text==v.Text)==(a[2]==choice),"prior order changes petition");
                }
            }
            game.Restart();
            Must(game.Send(0,3,3)&&game.Send(1,2,1)&&game.Seal(0),"personal order signed");
            var resumed=new Game(c);
            Must(resumed.Restore(game.S)&&resumed.Flag("remount",1),"personal rescue persists");
            var mark=resumed.Marks().First();
            Must(mark.Kind==0&&mark.Caption==tasks[0].Find(3).Mark&&mark.Caption!=tasks[0].OmitMark,"personal city trace");
            game.Restart();
            Must(game.Replay(new Plan{Case=2,Action=2,Person=0})&&resumed.Restore(game.S),"old pending order");
            Must(resumed.Send(0,0,3)&&resumed.Seal(0)&&game.Restore(resumed.S),"old order through court");
            Must(game.Marks().ElementAt(2).Caption==tasks[2].Legacy.Mark,"old trace");
            for(int i=0;i<3;i++){
                Must(game.Grade(i,24)==0&&game.Grade(i,25)==1&&game.Grade(i,50)==2&&game.Grade(i,75)==3,"standing");
            }
            Must(game.Grade(3,100)==0&&game.Grade(3,0)==3&&Game.Direction(3,5)<0&&Game.Direction(3,-1)>0,"secrecy");
            var intro=new Game(c,true);
            Must(intro.S.Intro==1 && !intro.Send(0,0,0) && !intro.Accept(new Writ()),"orders wait for the prologue");
            intro.S.Intro=2;
            string introPath=Path.GetFullPath("obj/check-intro.json");
            Files.Save(intro.S,introPath);
            Must(Files.Load(resumed,introPath)&&resumed.S.Intro==2,"resume prologue");
            intro.S.Intro=c.Prologue.Length+1;
            Must(!resumed.Restore(intro.S),"unknown prologue page");
            game.Restart();
            Must(resumed.Restore(game.S)&&resumed.S.Intro==0&&resumed.VictimsLeft==c.Goal,"resume on map");
            Must(game.Send(0,2,0)&&game.PendingVictims==5&&game.VictimsLeft==c.Goal,"pending victims");
            game.S.Intro=1;
            Must(!resumed.Restore(game.S),"intro cannot cover a pending order");
            game.S.Intro=0;
            game.S.Plans.Clear();
            Must(game.PendingVictims==0,"cancel pending victims");
            game.S.D=2;
            Must(game.Accept(new Writ{Zone=0,Choice=1})&&game.PendingVictims==1,"local victim");
            Must(game.Send(0,2,0)&&game.PendingVictims==6,"combined victims");
            Must(game.Accept(null)&&game.PendingVictims==5,"cancel local victim");
            game.S.Values[4]=c.Goal+1;
            Must(game.VictimsLeft==0,"no negative remainder");
            Console.WriteLine("OK: prologue saves, pending and confirmed sacrifices.");
        }
        static void Play(Campaign c)
        {
            var game=new Game(c);
            Must(game.Roster().Count==4&&!game.Send(0,0,4),"initial roster");
            Must(game.Move(2,0)&&game.Roster().First()==2,"reorder");
            string save=Path.GetFullPath("obj/check-save.json");
            foreach(var r in Victory){
                Must(game.Send(r[0],r[1],r[2]),"send A");Must(!game.Send(r[3],r[4],r[2]),"reuse forbidden");
                Must(game.Send(r[3],r[4],r[5]),"send B");var f=game.Preview(r[6]);
                Must(game.Seal(r[6])&&!game.Seal(r[6]),"seal exactly once");
                if(game.S.History.Count<Victory.Length)Must(game.S.End==""&&!game.Summon()
                    &&game.S.D==game.S.History.Count,"no successful early ending");
                if(game.S.History.Count==6)Must(game.S.Values[4]==33,"book ready before the final turn");
                Must(f.Values.SequenceEqual(game.S.Values),"signed limits");
                Files.Save(game.S,save);
                var resumed=new Game(c);Must(Files.Load(resumed,save)&&resumed.S.Hand.First()==2,"replay");
                game=resumed;game.S.Morning=false;
                if(game.S.D==2)Must(game.Away(1)!=null&&game.Newcomers().SequenceEqual(new[]{4})&&game.See(0).Text.Contains("конюх служит"),"groom in service");
                if(game.S.D==4)Must(game.Newcomers().SequenceEqual(new[]{5})&&game.See(0).Text.Contains("присягали Грязному"),"forced testimony");
            }
            Must(game.S.History.Count==Campaign.Turns&&game.S.End=="rite"&&game.S.Values[4]>=33
                &&game.Summon()&&!game.Summon(),"winning route on the final turn");
            Must(Game.TurnStart(0)==new DateTime(1569,1,1)&&Game.TurnStart(6)==new DateTime(1569,3,26)&&
                Game.TurnStart(13).AddDays(13)==new DateTime(1569,7,15),"calendar is fourteen fortnights");
            Must(Files.Load(new Game(c),save+".bak"),"backup");
            string legacy=File.ReadAllText(save).Replace(",\"Writ\":null","");
            Must(!legacy.Contains("\"Writ\""),"old save fixture");
            using(var old=new MemoryStream(Encoding.UTF8.GetBytes(legacy)))
                Must(new Game(c).Restore(Files.Read<State>(old)),"0.4 save compatibility");
            game.Restart();Must(game.Reason(new[]{1,1,1,100,33})=="cult","suspicion");
            Must(game.Reason(new[]{0,1,1,0,33})=="crown","dismissal");
            Must(game.Reason(new[]{1,0,1,0,33})=="church","church");
            Must(game.Reason(new[]{1,1,0,0,33})=="west","war");game.S.D=1;
            Must(game.Reason(new[]{1,1,0,0,33})=="south","south");game.S.D=Campaign.Turns-1;
            Must(game.Reason(new[]{1,1,1,0,32})=="late","time");
            Console.WriteLine("OK: travel, newcomers, saves, branching, victory and all defeats.");
        }
        static void Districts(Campaign c)
        {
            Must(c.Towns.Select(t=>t.Name).Distinct().Count()==c.Towns.Length,"unique settlements");
            var survey=Files.Resource<Survey>("Survey.json");
            var districts=survey.Oprich.Select(Board.Cut).ToArray();
            foreach(var t in c.Towns){
                if(t.Land==2)continue;
                Must(districts.Any(p=>p.FillContains(new Point(t.X,t.Y)))==(t.Land==1),"Border and town mismatch: "+t.Name);
            }
            var game=new Game(c);
            Must(!game.Accept(new Writ{Zone=2})&&!game.Accept(new Writ{Choice=-1}),"invalid district");
            string save=Path.GetFullPath("obj/local-check.json");
            for(int z=0;z<2;z++)for(int pick=0;pick<2;pick++){
                game.Restart();
                for(int d=0;d<5;d++){
                    var r=Victory[d];
                    Must(game.Send(r[0],r[1],r[2])&&game.Send(r[3],r[4],r[5]),"local dispatch");
                    var before=game.Preview(r[6]);
                    if(d==0){
                        Must(game.Accept(new Writ{Zone=1-z,Choice=1})&&game.Accept(new Writ{Zone=z,Choice=pick}),"one local choice");
                        var cost=game.Local(z).Choices[pick].Cost;
                        Must(game.Preview(r[6]).Before.SequenceEqual(Game.Sum(before.Before,cost)),"local result counted once");
                        Files.Save(game.S,save);var reload=new Game(c);
                        Must(Files.Load(reload,save)&&reload.S.Writ.Choice==pick&&reload.S.Writ.Zone==z,"restore writ");game=reload;
                    }
                    var f=game.Preview(r[6]);
                    Must(game.Seal(r[6])&&game.S.Values.SequenceEqual(f.Values)&&game.S.Writ==null,"local settlement");
                    Must(game.Marks().Count()==(d+1)*3+1,"city records");
                    Must(game.Marks().ElementAt(3).Caption==game.Local(z,0).Choices[pick].Mark,"correct trace");
                    Files.Save(game.S,save);var resumed=new Game(c);
                    Must(Files.Load(resumed,save),"restore district stay");game=resumed;
                    game.S.Morning=false;
                    if(d+1==(z==0?4:3)){
                        var seed=c.Gazette.Duties[z][d+1];
                        Must(game.Local(z).Story==seed.Echo[pick]&&game.Local(z).Choices[pick]==seed.Replies[pick],"earlier decision unlock");
                    }
                }
            }
            // Exercise the two day-seven returns without ending the story early.
            foreach(int z in new[]{0,1})foreach(int pick in new[]{0,1}){
                game.Restart();
                for(int d=0;d<6;d++){
                    if(d==1)Must(game.Accept(new Writ{Zone=z,Choice=pick}),"second day choice");
                    var r=Victory[d];
                    Must(game.Send(r[0],d==5?0:r[1],r[2])&&game.Send(r[3],d==5?1:r[4],r[5]),"late dispatch");
                    Must(game.Seal(r[6])&&game.S.End=="","visit day seven "+game.S.End);
                    game.S.Morning=false;
                }
                var seed=c.Gazette.Duties[z][6];
                Must(game.Local(z).Choices[pick]==seed.Replies[pick],"last day unlock");
            }
            Console.WriteLine("OK: {0} settlements, district boundaries, choices, echoes, history and replay.",c.Towns.Length);
        }
        internal static Game FirstNight(Campaign c,int action,int report)
        {
            var game=new Game(c);
            Must(game.Send(0,action,3)&&game.Send(1,0,2)&&game.Seal(report),"first night path");
            return game;
        }
        static void Horseshoe(Campaign c)
        {
            var ordinary=FirstNight(c,0,0);
            Must(!ordinary.PendingHorseshoe&&!FirstNight(c,1,0).PendingHorseshoe,"no visit after enlistment or execution");
            var skipped=new Game(c);
            Must(skipped.Send(1,0,2)&&skipped.Send(2,0,3)&&skipped.Seal(0)&&!skipped.PendingHorseshoe,"no visit without Moscow order");
            Must(skipped.See(0,2).Text.Contains("Савва")&&skipped.See(0,2).Text.Contains("Марф"),"late introduction after skipped yard");
            var texts=new HashSet<string>();
            var replies=new HashSet<string>();
            foreach(int action in new[]{3,2})foreach(int choice in new[]{1,2,3})
            {
                var game=FirstNight(c,action,choice%2);
                var resumed=new Game(c);
                var standings=(int[])game.S.Values.Clone();
                Must(game.PendingHorseshoe&&game.HorseshoeRoute==(action==3?1:2),"visitor follows sealed order");
                Must(!game.ChooseHorseshoe(0)&&!game.ChooseHorseshoe(4),"reject invalid visitor choice");
                Must(resumed.Restore(game.S)&&resumed.PendingHorseshoe,"restore pending visit");
                Must(resumed.ChooseHorseshoe(choice)&&!resumed.ChooseHorseshoe(choice)&&!resumed.PendingHorseshoe,"one reply only");
                using(var data=new MemoryStream()){
                    new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(State)).WriteObject(data,resumed.S);
                    data.Position=0;
                    Must(game.Restore(Files.Read<State>(data))&&game.S.Horseshoe==choice,"choice survives real serialization");
                }
                Must(game.S.Values.SequenceEqual(standings)&&game.S.Plans.Count==0,"visitor spends no seal and changes no standings");
                Must((game.CourtScene()==c.Horseshoe.Court)==(choice==2),"shoe reaches next audience only if taken");
                game.S.Morning=false;
                Must(game.Send(0,0,0)&&game.Send(1,0,3)&&game.Seal(1)&&game.S.D==2&&game.S.End=="","visit leads to day three");
                var original=game.Book.Days[2].Tasks[0];
                var caseNow=game.See(0);
                Must(caseNow.Orders.SequenceEqual(original.Orders)&&texts.Add(caseNow.Text),"each path has distinct testimony, same orders");
                Must(caseNow.Text.Contains("Марф")&&caseNow.Text.Contains("псар")&&caseNow.Text.Contains("сосед"),
                    "the kennel dispute and four witnesses survive the night branch");
                Must(replies.Add(c.Horseshoe.Options[choice-1].Reply(action==2)),"one answer for each route and choice");
                Must(resumed.Restore(game.S)&&resumed.See(0).Text==caseNow.Text,"testimony survives replay");
            }
            var invalid=FirstNight(c,0,0);
            invalid.S.Horseshoe=1;
            Must(!new Game(c).Restore(invalid.S),"no visitor choice without eligible order");
            Console.WriteLine("OK: six Horseshoe paths, day three, night saves, no extra seal or balancing change.");
        }
        static void Lands(Campaign c)
        {
            var g=new Game(c);
            var replay=new Game(c);
            var path=new[]{
                new[]{0,1,0,2,0,3,0},
                new[]{0,0,0,1,0,3,3},
                new[]{0,0,2,1,0,4,1},
                new[]{0,0,2,1,1,3,1},
                new[]{0,0,0,2,0,5,3},
                new[]{1,1,2,2,0,5,0},
                new[]{0,0,2,1,0,5,0,1,0},
                new[]{0,0,3,2,0,4,0,2,0},
                new[]{1,0,3,2,0,4,0,4,0},
                new[]{1,0,1,2,0,4,1,3,0},
                new[]{0,0,3,1,1,4,1,3,0},
                new[]{0,0,0,2,0,1,0,2,2},
                new[]{0,0,1,1,0,2,0,4,3},
                new[]{0,0,0,1,0,1,0,0,3}
            };
            for(int d=0;d<path.Length;d++){
                var a=path[d];
                Must(g.S.D==d&&g.LandsUnlocked==(d>=6),"lands unlock exactly on turn seven");
                if(d<6){
                    Must(g.LandAt(d).All(x=>x==0)&&!g.LandActive(d)&&g.LandPressure(d)==-1&&
                        !g.CanPost(a[2])&&!g.Post(new LandPosting{Person=a[2],Region=0}),"no early postings");
                    g.S.Posting=new LandPosting{Person=a[2],Region=0};
                    Must(!replay.Restore(g.S),"cannot inject a posting before turn seven");
                    g.S.Posting=null;
                }
                Must(g.Send(a[0],a[1],a[2])&&g.Send(a[3],a[4],a[5]),"campaign land dispatch "+d);
                if(d>=6){
                    Must(!g.Post(new LandPosting{Person=a[2],Region=a[7]})&&
                        !g.Post(new LandPosting{Person=a[8],Region=5}),"invalid district or busy messenger");
                    Must(g.Post(new LandPosting{Region=a[7],Person=a[8]})&&!g.Free(a[8]),"campaign district "+d);
                }
                if(d==6){
                    var preview=g.LandTonight();
                    Must(g.LandAt(d).All(x=>x==0)&&preview[g.LandPressure(d)]==2,"posting blocks the rival writ");
                    Must(g.Post(null)&&g.Free(a[8]),"recall frees messenger");
                    Must(g.Post(new LandPosting{Region=a[7],Person=a[8]}),"dispatch again");
                    var brief=g.Local(0);
                    var writ=new Writ{Zone=0,Choice=0};
                    int zone=g.RegionOf(brief.Town);
                    Must(g.Accept(writ)&&g.LandTonight()[zone]==Math.Min(3,preview[zone]+1),"local writ enters the forecast");
                    Must(g.Accept(null)&&replay.Restore(g.S)&&replay.S.Posting.Person==a[8]&&
                        replay.LandTonight().SequenceEqual(preview),"unsealed posting restores");
                }
                if(d==7){
                    var rite=new Order{ Kind=2 };
                    Must(g.LandCover(2,rite)==-5&&g.LandCover(2,new Order())==0,"support covers a rite only");
                }
                var beforeSeal=g.LandTonight();
                Must(g.Seal(a[6])&&g.S.Posting==null,"campaign seal "+d);
                Must(g.LandAt(d+1).SequenceEqual(beforeSeal),"sealed control matches prediction");
                Must(replay.Restore(g.S)&&g.LandAt(d+1).SequenceEqual(replay.LandAt(d+1)),"land records replay "+d);
                g.S.Morning=false;
            }
            Must(g.S.End==Game.LandEnding&&g.S.History.Count==Campaign.Turns&&g.S.Values[4]==0&&
                g.LandAt(Campaign.Turns).Count(x=>x>=Game.LandHold)>=Game.LandGoal,
                "territory victory on turn fourteen without adding names");
            Must(!Game.IsDefeat(g.S.End)&&Game.IsDefeat("late"),"ending is not a defeat");
            Must(g.Reason(new[]{0,50,50,0,0})=="crown","political defeat takes precedence");
            Must(g.Reason(new[]{50,50,50,0,33})=="rite","original rite takes precedence");
            Console.WriteLine("OK: territories unlock at seven, forecasts, local influence, ritual cover, replay and turn-fourteen ending.");
        }
        internal static readonly int[][] ServiceRun={
            new[]{0,1,3,1,0,0,0},
            new[]{0,0,3,1,0,2,3},
            new[]{1,1,4,2,0,3,0},
            new[]{1,0,2,2,0,3,1},
            new[]{0,0,4,2,0,3,3},
            new[]{1,1,2,2,0,3,0},
            new[]{0,1,3,1,3,2,0},
            new[]{1,1,3,2,0,5,0},
            new[]{0,1,2,1,130,3,0},
            new[]{0,1,0,1,130,3,0},
            new[]{0,1,2,1,130,3,0},
            new[]{0,0,1,2,130,3,0},
            new[]{0,0,0,1,0,4,0},
            new[]{0,0,1,1,130,3,0},
        };
        internal static void SendServiceTurn(Game game,int day)
        {
            var a=ServiceRun[day];
            Must(game.Send(a[0],a[1],a[2])&&game.Send(a[3],a[4],a[5]),"service dispatch "+day);
        }
        static void Service(Campaign c)
        {
            var game=new Game(c);
            var replay=new Game(c);
            var old=new Game(c);
            old.S.Version=1;old.S.TrainingStart=Campaign.Turns+1;old.S.TreasuryStart=Campaign.Turns+1;
            const int who=3;
            for(int d=0;d<Campaign.Turns;d++){
                var a=ServiceRun[d];
                Must(game.Assignments(who)==Math.Min(d,12),"only sealed assignments");
                int[] before=game.OfficerBonus(who);
                Must(before[2]==(d<4?6:d<8?8:10)&&before[1]==(d==13?3:0),"bonuses apply after their seal");
                if(d<8){
                    Must(game.ServiceOrder(0,who)==null,"no early personal orders");
                    SendServiceTurn(old,d);
                    Must(old.Seal(a[6]),"write old save");old.S.Morning=false;
                }
                if(d==8){
                    Must(replay.Restore(old.S)&&replay.S.TrainingStart==9&&replay.OfficerBonus(who)[2]==10&&
                        replay.OfficerBonus(who,7)[2]==6,"old save retains results and inherits rank");
                    Must(replay.Restore(replay.S),"migrated saves stay replayable");
                    var personal=game.ServiceOrder(a[3],who);
                    Must(personal.Id==a[4]&&personal.Agent==who&&!game.Send(a[3],a[4],0),"personal order is exclusive");
                    Must(game.Send(a[3],a[4],who)&&game.Assignments(who)==8,"dispatch does not award rank");
                    game.S.Plans.Clear();
                    Must(game.Assignments(who)==8,"recall never gives credit");
                }
                if(d==12){
                    var grant=new Leave{Person=who,Track=1};
                    Must(!game.SetLeave(new Leave{Person=0,Track=1})&&!game.SetLeave(new Leave{Person=who,Track=2}),"invalid leave");
                    Must(game.SetLeave(grant)&&game.OnLeave(who)&&!game.Free(who)&&!game.CanPost(who)
                        &&!game.Send(0,0,who)&&game.OfficerBonus(who)[1]==0,"leave reserves the officer without a seal");
                    Must(game.SetLeave(null)&&game.Free(who),"leave can be cancelled");
                    Must(game.SetLeave(grant),"reassign leave");
                }
                SendServiceTurn(game,d);
                Must(replay.Restore(game.S)&&replay.Assignments(who)==game.Assignments(who),"rank and pending actions restore");
                Must(game.Preview(a[6]).Values.SequenceEqual(replay.Preview(a[6]).Values),"restored forecast");
                Must(game.Seal(a[6]),"sign promotion run");
                game.S.Morning=false;
                Must(replay.Restore(game.S)&&game.Marks().Select(m=>m.Action).SequenceEqual(replay.Marks().Select(m=>m.Action)),
                    "replay historical personal orders");
            }
            Must(game.S.History.Count==14&&game.Assignments(who)==13&&game.Patronage(who).Track==1&&
                 game.OfficerBonus(who,12)[1]==0&&game.OfficerBonus(who,13)[1]==3,"historical service bonuses");
            using(var data=new MemoryStream()){
                new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(State)).WriteObject(data,game.S);
                data.Position=0;
                Must(replay.Restore(Files.Read<State>(data))&&replay.Patronage(who).Track==1,"JSON round trip");
            }
            // Every officer has a distinct personal order, and strengthened secrecy has the correct sign.
            for(int id=0;id<c.Agents.Length;id++){
                game.Restart();
                game.S.D=10;
                for(int d=0;d<8;d++)game.S.History.Add(new Entry{Plans=new[]{new Plan{Person=id}}});
                var special=Enumerable.Range(0,3).Select(i=>game.ServiceOrder(i,id)).FirstOrDefault(o=>o!=null);
                Must(special!=null&&special.Agent==id&&special.Name==game.Path(id).Name,"signature order for "+id);
                int stat=game.Path(id).Primary;
                Must(game.OfficerBonus(id)[stat]-c.Agents[id].Bonus[stat]==(stat==3?-4:4),"profile rank effect");
            }
            Console.WriteLine("OK: 4/8/12 jobs, exclusive orders, leave, historical bonuses, old/new saves.");
        }
        static void Treasury(Campaign c)
        {
            var g=new Game(c);
            var replay=new Game(c);
            Must(g.SilverNow==Game.OpeningSilver&&g.Spendable==Game.OpeningSilver-Game.WagesDue,"opening reserve");
            Must(g.Send(2,0,3)&&g.ReservedExpenses==4&&g.SilverNow==10,"order reserves, not debits");
            g.S.Plans.Clear();Must(g.ReservedExpenses==0&&g.Spendable==7,"recall releases reservations");
            Must(g.Send(2,0,3)&&g.Send(0,0,2),"costed and free orders");
            Must(g.TreasuryTonight().Closing==7&&g.Seal(0)&&g.SilverNow==7,"ledger settles exactly once");
            Must(replay.Restore(g.S),"economy replays after seal");
            g.S.History[0].Bill.Closing++;
            Must(!replay.Restore(g.S),"reject impossible balance");
            g.S.History[0].Bill.Closing--;
            using(var data=new MemoryStream()){
                new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(State)).WriteObject(data,g.S);
                data.Position=0;
                Must(replay.Restore(Files.Read<State>(data))&&replay.SilverNow==7,"real JSON round trip");
            }

            var old=new Game(c);
            old.S.Version=2;old.S.TreasuryStart=Campaign.Turns+1;
            Must(old.Send(2,0,3)&&replay.Restore(old.S)&&!replay.TreasuryOpen,"legacy pending orders are not repriced");
            Must(replay.Restore(replay.S),"pending migration survives reopening the game");
            Must(replay.Send(0,0,2)&&replay.Seal(0)&&replay.TreasuryOpen&&replay.SilverNow==10,"economy starts on a clean turn");

            g.Restart();
            g.S.D=9;g.S.TreasuryStart=10;
            for(int d=0;d<9;d++)g.S.History.Add(new Entry{Plans=new Plan[0]});
            Must(g.Accept(new Writ{Zone=1,Choice=0})&&g.Spendable==4,"local and main orders share money");
            Must(!g.Send(2,0,3),"do not spend over available funds");
            Must(g.Accept(new Writ{Zone=1,Choice=1})&&g.Spendable==7,"replacing a writ releases the old reservation");
            Must(g.Send(2,0,3)&&!g.Send(0,0,2)&&g.Spendable==2,"projected collections cannot be spent this turn");
            Must(g.SetReserve(true)&&g.Send(0,0,2)&&!g.SetReserve(false),"reserve cannot close over committed spending");
            var bill=g.TreasuryTonight();
            Must(bill.Spent==9&&bill.Wages==1&&bill.Collection==3&&bill.Closing==7,"payroll precedes income");
            Must(Game.Difference(g.Shift(),Game.Sum(g.Impact(g.S.Plans[0]),g.Impact(g.S.Plans[1]),g.See(1).Omit,g.War(),g.LocalChange())).SequenceEqual(new[]{0,0,-2,0,0}),
                "missed wages show in the same forecast as other costs");
            Must(g.Seal(0)&&g.SilverNow==7&&g.CollectingOfficer()>=0&&g.Roster().Count(g.Free)>=2,"arrears occupy one officer without a softlock");

            g.Restart();
            g.S.D=Game.LandUnlock-1;g.S.TreasuryStart=Game.LandUnlock;
            for(int d=0;d<g.S.D;d++)g.S.History.Add(new Entry{Plans=new Plan[0]});
            Must(g.Post(new LandPosting{Region=g.LandPressure(g.S.D),Person=0})&&g.TreasuryTonight().Lands==1,"district support pays after sealing");
            Must(g.SilverNow==10&&g.Post(null)&&g.TreasuryTonight().Lands==0,"forecast handles an unsigned and recalled posting");
            for(int d=0;d<c.Days.Length;d++)
                Must(c.Days[d].Tasks.Count(t=>t.Orders.Any(o=>!o.Agent.HasValue&&o.Silver>=0))>=2,"two non-paying dispatches always exist");
            Console.WriteLine("OK: shared purse, reservations, reserve, wage default, region receipts, save migration.");
        }
        static InquiryOrder Investigate(int file,string key,int who=-1)
        {
            return new InquiryOrder{File=file,Step=key,Person=who};
        }
        // Only use legal sealed campaign turns, including for the last case in July.
        static void TakeInquiryTurn(Game g,int index,string step=null)
        {
            int d=g.S.D;
            SendServiceTurn(g,d);
            if(step!=null){
                int who=g.Book.Inquests[index].FindLead(step)==null?-1:g.Roster().First(g.Free);
                Must(g.SetInquiry(Investigate(index,step,who)),"schedule "+step);
                Must(!g.SetInquiry(Investigate(0,"close")),"one inquiry per turn");
                Must(new Game(g.Book).Restore(g.S),"restore unsigned step "+step);
            }
            int report=ServiceRun[d][6];
            var preview=g.Preview(report);
            var bill=g.TreasuryTonight();
            Must(g.Seal(report)&&g.S.Inquiry==null&&g.S.Values.SequenceEqual(preview.Values)&&
                bill.Same(g.S.History.Last().Bill),"seal, preview and bill agree "+step);
            Must(g.S.End==""||d==Campaign.Turns-1,"unplanned early loss "+step);
            if(g.S.Morning)Must(!g.SetInquiry(Investigate(index,"close")),"read only at night");
            g.S.Morning=false;
        }
        static void Gather(Game g,int i,string id)
        {
            if(g.FileAt(i).Has(id))return;
            var l=g.Book.Inquests[i].FindLead(id);
            if(l.Need!=null)Gather(g,i,l.Need);
            TakeInquiryTurn(g,i,id);
        }
        static void Inquests(Campaign c)
        {
            var g=new Game(c);var loaded=new Game(c);
            var trail=Investigate(0,"yards",2);
            Must(g.Dossiers().Count()==1&&g.FileAt(0).Open&&!g.SetInquiry(Investigate(1,"blame"))&&
                !g.SetInquiry(Investigate(0,"judge"))&&!g.SetInquiry(Investigate(-1,"close"))&&
                !g.SetInquiry(Investigate(0,"yards"))&&!g.SetInquiry(Investigate(0,"close",0)),"no invented orders");
            Must(g.SetInquiry(trail)&&g.ReservedExpenses==1&&!g.Free(2)&&!g.Send(0,0,2)&&
                !g.SetInquiry(trail)&&!g.FileAt(0).Has("yards"),"reserve person, coin and action, not the result");
            string save=Path.GetFullPath("obj/inquest.json");
            Files.Save(g.S,save);
            Must(Files.Load(loaded,save)&&loaded.OnInquiry(2)&&loaded.Spendable==6,"real pending save");
            Must(loaded.SetInquiry(null)&&loaded.Spendable==7&&loaded.Free(2),"recall before sealing");
            Must(loaded.SetInquiry(Investigate(0,"yards",1))&&loaded.ReservedExpenses==0,"specialist");
            g.Restart();
            TakeInquiryTurn(g,0,"ledger");
            Must(!g.SetInquiry(Investigate(0,"ledger",1))&&!g.Connect(0,"ledger","yards"),"no duplicate or future evidence");
            TakeInquiryTurn(g,0,"yards");
            Must(g.FileAt(0).Record(1).Contains("Грязной")&&!g.OnInquiry(1)&&g.Away(1)==c.Days[1].Decree.Job,"specialist returns before the next royal commission");
            Must(!g.Connect(0,"yards","yards")&&!g.Connect(0,"ledger","scribe")&&
                !g.SetInquiry(Investigate(0,"judge"))&&g.Connect(0,"yards","ledger")&&!g.Connect(0,"ledger","yards"),"only real comparison");
            Must(g.SetInquiry(Investigate(0,"sleeper"))&&g.PendingVictims==2&&g.S.Values[4]==0,"two pending names");
            Files.Save(g.S,save);
            Must(Files.Load(loaded,save)&&loaded.FileAt(0).Solved&&loaded.PendingVictims==2,"proof survives disk save");
            loaded.S.Connections.Clear();
            Must(!new Game(c).Restore(loaded.S),"ruling without proof");
            g.SetInquiry(null);
            TakeInquiryTurn(g,0,"sleeper");
            Must(g.S.Values[4]==2&&!g.FileAt(0).EchoArrived&&!g.SetInquiry(Investigate(0,"close")),"verdict seals once");
            Must(g.InquiryChange()[1]==-2,"the next turn carries news");
            Must(g.DeadPages().Single().Slot==5&&g.NameAt(1).Contains("Горбатый"),"two names from inquest");
            TakeInquiryTurn(g,0);
            Must(g.FileAt(0).EchoArrived&&g.InquiryChange().All(x=>x==0),"delayed effects apply once");
            g.S.History[0].Inquiry.Person=3;
            Must(!loaded.Restore(g.S),"investigator already sent on a mission");
            g.Restart();
            TakeInquiryTurn(g,0,"scribe");TakeInquiryTurn(g,0);TakeInquiryTurn(g,0);
            Must(!g.SetInquiry(Investigate(0,"yards",0))&&g.InquiryChange()[0]==-3,"last turn is for sentencing");
            TakeInquiryTurn(g,0);
            Must(g.FileAt(0).Expired&&!g.SetInquiry(Investigate(0,"close"))&&loaded.Restore(g.S),"deadline and archive");
            g.Restart();
            for(int d=0;d<8;d++)TakeInquiryTurn(g,0);
            Must(g.Dossiers().Count(f=>f.Open)==3,"overlap");
            Must(g.SetInquiry(Investigate(4,"pit",2))&&!g.CanPost(2)&&!g.CanLeave(2),"exclusive duty");
            Must(g.SetInquiry(null)&&g.Post(new LandPosting{Person=2,Region=1})&&
                !g.SetInquiry(Investigate(4,"pit",2)),"officer unavailable on land duty");
            g.Post(null);
            g.S.Version=3;g.S.InquiryStart=0;g.S.Connections=null;
            Must(g.Send(0,1,2)&&loaded.Restore(g.S)&&loaded.S.InquiryStart==9&&loaded.S.Plans.Count==1&&
                loaded.Dossiers().All(f=>f.Open)&&loaded.SilverNow==g.SilverNow,"0.10 migration, no retroactive loss");

            int verdicts=0;
            for(int i=0;i<c.Inquests.Length;i++){
                var file=c.Inquests[i];
                foreach(var r in file.Rulings){
                    g.Restart();
                    while(g.S.D+1<file.First)TakeInquiryTurn(g,i);
                    if(r.Proof){
                        foreach(string key in file.Pair)Gather(g,i,key);
                        Must(g.Connect(i,file.Pair[0],file.Pair[1]),"linked "+file.Title);
                    }
                    if(r.Need!=null)Gather(g,i,r.Need);
                    TakeInquiryTurn(g,i,r.Id);
                    int when=g.S.History.Count;
                    Must(g.FileAt(i).Verdict==r,"verdict "+r.Title);
                    while(g.S.End=="")TakeInquiryTurn(g,i);
                    Must(g.FileAt(i).EchoArrived==(when+r.Delay<=Campaign.Turns),"news timing "+r.Title);
                    Must(loaded.Restore(g.S)&&loaded.FileAt(i).Verdict==r&&!loaded.FileAt(i).Open,"sealed archive replay");
                    verdicts++;
                }
                foreach(var lead in file.Leads){
                    g.Restart();
                    while(g.S.D+1<file.First)TakeInquiryTurn(g,i);
                    Gather(g,i,lead.Id);
                    Must(g.FileAt(i).Has(lead.Id),"reachable clue "+lead.Id);
                }
            }
            Console.WriteLine("OK: {0} files, {1} leads, {2} verdicts, reservations, comparisons, deadlines, echoes and migration.",
                c.Inquests.Length,c.Inquests.Sum(f=>f.Leads.Length),verdicts);
        }
        internal static YardOrder Yard(Site site,int person,YardAction action=YardAction.Build)
        {
            return new YardOrder{Person=person,Action=action,Site=site};
        }
        static void SettleYard(Game g)
        {
            int d=g.S.D,report=ServiceRun[d][6];
            var preview=g.Preview(report);var money=g.TreasuryTonight();var land=g.LandTonight();
            var replay=new Game(g.Book);
            Must(replay.Restore(g.S)&&replay.TreasuryTonight().Same(money),"restore pending yard "+d);
            Must(g.Seal(report)&&g.S.Yard==null&&g.S.Values.SequenceEqual(preview.Values)&&
                 money.Same(g.S.History.Last().Bill)&&land.SequenceEqual(g.LandAt(d+1)),"seal yard "+d);
            Must(replay.Restore(g.S)&&g.YardHeads().SequenceEqual(replay.YardHeads())&&
                 !g.SetYard(Yard(Site.Chapel,1)),"restore after sealing "+d);
            g.S.Morning=false;
        }
        static void Yards(Campaign c)
        {
            var g=new Game(c);var replay=new Game(c);
            Must(!new Game(c,true).SetYard(Yard(Site.Stable,1))&&!g.SetYard(Yard((Site)99,1))&&
                !g.SetYard(Yard(Site.Store,4))&&!g.SetYard(Yard(Site.Search,1,YardAction.Serve)),"reject false sites and heads");
            g.S.Version=4;
            Must(replay.Restore(g.S)&&replay.S.Version==8&&replay.YardHeads().All(h=>h<0),"migrate prior journal");
            g=replay;
            Must(g.SetYard(Yard(Site.Stable,1))&&g.Spendable==4&&!g.Free(1)&&!g.Send(0,0,1)&&
                !g.SetYard(Yard(Site.Chapel,2))&&!g.CanInvestigate(1),"reserve officer and silver");
            Must(g.SetYard(null)&&g.Free(1)&&g.Spendable==7&&g.YardHeads().All(h=>h<0),"recall construction");
            foreach(Site site in Enum.GetValues(typeof(Site))){
                g=new Game(c);
                SendServiceTurn(g,0);
                Must(!g.SetYard(Yard(site,3))&&g.SetYard(Yard(site,1)),"build "+site);
                Must(g.Spendable==7-Game.Services[(int)site].Price,"site cost");
                SettleYard(g);
                Must(g.YardHeads()[(int)site]==1&&g.Free(1)&&!g.SetYard(Yard(site,2))&&
                    !g.SetYard(Yard(site==Site.Store?Site.Search:Site.Store,1)),"head remains available but cannot hold two offices");
                SendServiceTurn(g,1);
                int open=g.Spendable;var result=g.Shift();var bill=g.TreasuryTonight();
                var a=Yard(site,1,YardAction.Serve);
                if(site==Site.Guard){
                    Must(!g.SetYard(a),"no early pressure");
                    SettleYard(g);
                    for(int d=2;d<6;d++){SendServiceTurn(g,d);SettleYard(g);}
                    SendServiceTurn(g,6);
                    Must(g.SetYard(a)&&!g.CanPost(1)&&g.LandTonight()[g.LandPressure(6)]>0,"guard intercepts writs");
                    SettleYard(g);
                    Must(g.LandActive(7),"guard opens struggle");
                    continue;
                }
                if(site==Site.Search){
                    Must(!g.SetYard(a),"a real trail required");
                    a.Lead=g.YardTrails(1).First();
                }
                Must(g.SetYard(a)&&g.Spendable==open-(site==Site.Search?0:1),"working cost "+site);
                if(site==Site.Store)Must(g.TreasuryTonight().Closing==bill.Closing+2&&g.Spendable<open,"store receipts delayed");
                if(site==Site.Chapel)Must(g.Shift()[1]>result[1]&&g.Shift()[3]<result[3],"memorial");
                if(site==Site.Scribes)Must(!g.Shift().SequenceEqual(result)&&Game.Omission(g.See(2),a).SequenceEqual(g.See(2).Omit.Select(v=>v/2)),"scribe loss");
                SettleYard(g);
                if(site==Site.Stable)Must(g.Free(2)&&!g.Free(1),"remounts cover road but not the tsar's decree");
                if(site==Site.Search)Must(g.FileAt(a.Lead.File).Has(a.Lead.Step),"service clue arrives");
                Must(g.SetYard(Yard(site,0,YardAction.Replace)),"new head");
                SendServiceTurn(g,2);SettleYard(g);
                Must(g.YardHeads()[(int)site]==0&&!g.SetYard(a),"old head cannot issue a command");
                g.S.History[0].Yard.Person=3;
                Must(!new Game(c).Restore(g.S),"reject forged staffing");
            }
            // The January walkthrough in the guide needs all four officers on turn two.
            g=new Game(c);
            Must(g.SetYard(Yard(Site.Search,1))&&g.Send(0,0,3)&&!g.Send(2,0,0)&&
                g.Send(2,1,0)&&g.Seal(0),"guide: no spending reserved construction money");
            g.S.Morning=false;
            var search=Yard(Site.Search,1,YardAction.Serve);
            search.Lead=g.YardTrails(1).First();
            var tail=g.YardTrails(2).Skip(1).First();
            Must(g.SetInquiry(tail)&&g.SetYard(search)&&g.Roster().Count(g.Free)==2&&
                g.Send(0,0,0)&&g.Send(1,0,3)&&g.Seal(0)&&g.FileAt(0).Evidence.Count==2,"January double inquiry");
            g=new Game(c);
            for(int d=0;d<Campaign.Turns;d++){
                SendServiceTurn(g,d);
                if(d==0)Must(g.SetYard(Yard(Site.Search,1)),"raise search office");
                if(d==2)Must(g.SetYard(Yard(Site.Chapel,0)),"second site");
                if(d==4){
                    var a=Yard(Site.Search,1,YardAction.Serve);
                    a.Lead=g.YardTrails(1).First();
                    var f=g.FileAt(a.Lead.File);
                    var other=g.YardTrails(0).First(t=>t.File==f.Index&&t.Step!=a.Lead.Step);
                    var same=Investigate(f.Index,a.Lead.Step,0);
                    var verdict=Investigate(f.Index,f.File.Rulings.First(f.CanRule).Id);
                    Must(g.SetInquiry(same)&&!g.SetYard(a)&&g.SetInquiry(null),"no duplicate lead from yard");
                    Must(g.SetInquiry(verdict)&&!g.SetYard(a)&&g.SetInquiry(null),"no second search after ruling");
                    Must(g.SetYard(a)&&!g.SetInquiry(same)&&!g.SetInquiry(verdict)&&g.SetInquiry(other),"two distinct leads only");
                    var path=Path.GetFullPath("obj/yard.json");Files.Save(g.S,path);
                    g=new Game(c);
                    Must(Files.Load(g,path)&&g.S.Yard.Lead.Step==a.Lead.Step&&g.S.Inquiry.Step==other.Step,"round trip pending double inquiry");
                    SettleYard(g);
                    Must(g.FileAt(f.Index).Dates.Count(t=>t==5)==2,"both clues appear on one date");
                    continue;
                }
                if(d==6)Must(g.SetYard(Yard(Site.Store,5)),"third site");
                if(d==7)Must(!g.SetYard(Yard(Site.Scribes,4)),"three plots only");
                if(d>=8&&d<=10)Must(g.SetYard(Yard(Site.Store,5,YardAction.Serve)),"finance long campaign");
                if(d==13)Must(!g.SetYard(Yard(Site.Chapel,2,YardAction.Replace))&&
                    !g.SetYard(Yard(Site.Store,5,YardAction.Serve))&&g.SetYard(Yard(Site.Chapel,0,YardAction.Serve)),"final turn");
                SettleYard(g);
            }
            Must(g.S.End!=""&&g.S.History.Count==14,"whole campaign with three services");
            g.Restart();
            Must(g.YardHeads().All(h=>h<0)&&g.S.Yard==null,"new yard on restart");
            Console.WriteLine("OK: six services, appointments, dual investigations, prices, land, travel, recall, migration and 14 turns.");
        }
        internal static void SavvaTurn(Game g)
        {
            Must(g.ChooseHorseshoe(1),"horseshoe letter");
            g.S.Morning=false;
            Must(!g.SetMemorial(1)&&g.Send(0,0,3)&&g.Send(1,0,0)&&g.Seal(0),"no news on same turn");
        }
        static void DeadBook(Campaign c)
        {
            var g=new Game(c);
            Must(g.DeadPages().Count==0&&!g.SetMemorial(-1)&&!g.SetMemorial(1),"empty book");
            Must(g.Send(0,2,3)&&g.DeadPages().Single().Draft&&!g.SetMemorial(1)&&g.NameAt(1)=="","draft cannot be mourned");
            g.S.Plans.Clear();Must(g.DeadPages().Count==0,"recall removes names");
            Must(g.Send(0,1,3)&&g.DeadPages().Count==0,"execution is not a sacrifice");
            g=FirstNight(c,2,1);
            Must(g.NameAt(1).Contains("Савва")&&g.NameAt(6)==""&&!g.DeadPages()[0].Arrived,"no future news");
            SavvaTurn(g);
            Must(g.DeadPages()[0].Fresh&&g.DeadPages()[0].Roll.Echo.Contains("свист")&&!g.SetMemorial(1),"news at night");
            g.S.Morning=false;
            Must(g.Accept(new Writ{Zone=0,Choice=1})&&g.Send(0,2,3)&&g.Send(1,0,2),"two pending groups");
            var list=g.DeadPages();
            Must(list.Count==3&&list[1].At(6).Name.StartsWith("Марфа")&&list[2].Last==11&&
                list[2].At(11).Name.Contains("Остап")&&!g.SetMemorial(6),"plans then petition");
            Must(g.Accept(null)&&g.DeadPages().Last().Last==10&&g.Accept(new Writ{Zone=0,Choice=1}),"replace petition");
            int balance=g.Spendable;var before=g.Shift();
            Must(g.SetMemorial(1)&&g.Spendable==balance-1&&!g.SetMemorial(2)&&g.SetMemorial(0)&&
                g.Spendable==balance&&g.SetMemorial(2)&&g.Shift()[1]>before[1]&&g.Shift()[3]>before[3]&&
                g.Shift()[4]==before[4],"prayer reserve, recall and real risk");
            string path=Path.GetFullPath("obj/prayer.json");
            Files.Save(g.S,path);g=new Game(c);
            Must(Files.Load(g,path)&&g.S.Memorial==2&&g.Spendable==balance-1,"pending memorial save");
            var expected=g.Preview(0);
            Must(g.Seal(0)&&g.S.Values.SequenceEqual(expected.Values)&&g.S.Values[4]==11&&
                g.DeadPages()[0].Memorial==2&&g.S.Memorial==0&&new Game(c).Restore(g.S),"one prayer per leaf");
            g.S.Morning=false;
            Must(!g.SetMemorial(1)&&!g.SetMemorial(11),"neither paid nor immature");
            g.S.History.Last().Memorial=11;
            Must(!new Game(c).Restore(g.S),"no forged memorial");
            g=new Game(c);
            Must(g.SetYard(Yard(Site.Chapel,1))&&g.Send(0,2,3)&&g.Send(1,0,2)&&g.Seal(1),"chapel route");
            SavvaTurn(g);g.S.Morning=false;
            Must(g.SetMemorial(1)&&g.MemorialChange()[3]==0&&g.MemorialChange()[1]>0&&new Game(c).Restore(g.S),"quiet chapel");
            g=new Game(c);
            g.S.HuntStart=Campaign.Turns+1; // Pre-0.14 victory fixture below.
            foreach(var r in Victory){
                if(g.S.D==4){
                    Must(g.Send(0,2,r[2])&&g.DeadPages().Last().Title=="Дарственная"&&
                         g.DeadPages().Last().Roll.Names.Length==6,"sixth witness only on variant");
                    g.S.Plans.Clear();
                }
                Must(g.Send(r[0],r[1],r[2])&&g.Send(r[3],r[4],r[5]),"book dispatch");
                int predicted=g.DeadPages().Sum(a=>a.Roll.Names.Length);
                Must(predicted==g.S.Values[4]+g.PendingVictims&&g.Seal(r[6])&&g.S.Values[4]==predicted,"book count equals ritual");
                g.S.Morning=false;
            }
            Must(g.NameAt(33)!=""&&g.DeadPages().All(a=>a.Arrived),"variant, threshold and epilogue");
            g.S.Version=5;var old=new Game(c);
            Must(old.Restore(g.S)&&old.NameAt(33)==g.NameAt(33),"rebuild old rites");
            old.Restart();Must(old.DeadPages().Count==0,"restart clears book");
            Console.WriteLine("OK: Book of the Dead, drafts, echoes, memorials, chapel, replay and the 33rd name.");
        }
        internal static void AdvanceHunt(Game g)
        {
            int d=g.S.D;
            SendServiceTurn(g,d);
            Must(g.Seal(ServiceRun[d][6]),"seal hunt turn "+d);
            g.S.Morning=false;
        }
        internal static Game Fifth(Campaign c,int culprit,bool search=false)
        {
            var g=new Game(c);
            g.S.LetterSeed=6+culprit;
            if(search)Must(g.SetYard(Yard(Site.Search,1)),"found search office");
            for(int d=0;d<4;d++)AdvanceHunt(g);
            return g;
        }
        static HuntOrder Warrant(int id,bool recruit=false)
        {
            return new HuntOrder{Person=id,Action=recruit?HuntAction.Recruit:HuntAction.Arrest};
        }
        static void Treason(Campaign c)
        {
            var g=new Game(c);
            Must(!g.HuntKnown&&!g.SetHunt(new HuntOrder{Group=1})&&g.S.LetterSeed>0,"no hunt before six arrive");
            for(int spy=0;spy<6;spy++){
                g=Fifth(c,spy);
                Must(g.HuntOpen&&g.Roster().Count==6&&!g.SetHunt(Warrant(spy))&&!g.SetHunt(new HuntOrder{Group=63})&&
                    !g.SetHunt(new HuntOrder{Group=64})&&!g.SetHunt(new HuntOrder()),"no blind accusation, empty or illegal list");
                while(g.HuntLog().Count>1){
                    var h=g.HuntLog();int silver=g.Spendable;
                    int group=Enumerable.Range(0,6).Where(h.Suspect).Take(h.Count/2).Sum(i=>1<<i);
                    var bait=new HuntOrder{Group=group};
                    Must(!g.SetHunt(Warrant(spy,true))&&g.SetHunt(bait)&&g.Spendable==silver-1&&!g.SetHunt(bait),"one paid test only");
                    var restored=new Game(c);
                    Must(restored.Restore(g.S)&&restored.S.LetterSeed==g.S.LetterSeed&&restored.S.Hunt.Group==group&&
                        restored.BetrayalName()==""&&restored.SetHunt(null)&&restored.Spendable==silver,"reload unsent rumour and return silver");
                    AdvanceHunt(g);
                    Must(g.HuntLog().Count<h.Count&&g.HuntLog().Suspect(spy)&&g.HuntLog().Tests<=3&&g.BetrayalName()=="","deduction "+spy);
                    var entry=g.S.History.Last();
                    entry.Hit=!entry.Hit;Must(!restored.Restore(g.S),"reject forged clue");entry.Hit=!entry.Hit;
                    Must(restored.Restore(g.S)&&restored.HuntLog().Possible==g.HuntLog().Possible,"replay clues");
                    g=restored;
                }
                Must(g.SetHunt(Warrant(spy))&&g.BetrayalName()=="","warrant is secret until signed");
                AdvanceHunt(g);
                Must(!g.HuntOpen&&!g.Free(spy)&&g.Detention(spy)=="Под стражей"&&g.HuntChange()[0]>0&&
                    g.BetrayalName()==g.Agent(spy).FullName&&new Game(c).Restore(g.S),"arrest and replay "+spy);
            }
            g=Fifth(c,5,true);
            Must(g.LurePrice==0&&g.SetHunt(new HuntOrder{Group=7})&&g.HuntCost==0,"search office pays couriers");
            AdvanceHunt(g);
            Must(!g.SetHunt(new HuntOrder{Group=9})&&!g.SetHunt(Warrant(0)),"cleared men stay cleared");
            SendServiceTurn(g,g.S.D);
            var prior=g.Preview(0);
            foreach(int id in new[]{3,4,5}){
                Must(g.SetHunt(Warrant(id))&&g.Preview(0).Values.SequenceEqual(prior.Values)&&g.BetrayalName()==""&&g.SetHunt(null),
                    "no oracle in the forecast");
            }
            Must(g.SetHunt(Warrant(4))&&g.Seal(0)&&g.S.Morning&&g.Detention(4)=="Под дознанием"&&
                g.HuntLog().Possible==40&&g.HuntChange()[0]<0&&g.HuntChange()[2]<0&&!g.SetHunt(Warrant(3)),"false arrest");
            g.S.Morning=false;AdvanceHunt(g);
            Must(g.Free(4)&&g.SetHunt(Warrant(5)),"release after one turn and try again");
            AdvanceHunt(g);Must(g.Detention(5)!=null&&!g.HuntLeak(g.S.D)&&new Game(c).Restore(g.S),"early arrest");
            g=Fifth(c,1);
            Must(g.SetHunt(new HuntOrder{Group=2}),"single guess");
            AdvanceHunt(g);Must(g.SetHunt(Warrant(1,true)),"turn informant");AdvanceHunt(g);
            Must(g.DoubleAgent(1)&&g.Send(0,0,1)&&g.HuntChange()[3]<0&&new Game(c).Restore(g.S),"misdirection");
            g.S.Plans.Clear();
            Must(g.Send(0,2,1)&&g.HuntChange()[3]>0,"ritual is risky");
            g=Fifth(c,2);
            for(int day=5;day<=13;day++){
                Must(g.BetrayalName()==""&&g.HuntLeak(day-1)==(day==9||day==12),"leak schedule");
                if(day==13)Must(!g.SetHunt(new HuntOrder{Group=1}),"last turn for verdict only");
                AdvanceHunt(g);
            }
            Must(!g.HuntOpen&&g.HuntChange()[3]==8&&g.BetrayalName()==g.Agent(2).FullName,"deadline reveal");
            AdvanceHunt(g);
            Must(new Game(c).Restore(g.S),"replay missed case");
            Console.WriteLine("OK: treason - all six culprits, partitions, sealed clues, costs, warrants, leak, recruit, deadline, replay.");
        }
        // Reach a real audience with identical signed plans, varying only report and visitor.
        internal static Game CouncilRun(Campaign c,int branch,int before)
        {
            var g=new Game(c);g.S.LetterSeed=9;
            for(int i=0;i<before;i++){
                if(i==1)Must(g.ChooseHorseshoe(branch%2+1),"answer petition");
                g.S.Morning=false;
                int report=ServiceRun[i][6];
                if(i==0){Must(g.Send(0,2,3)&&g.Send(1,0,0),"first papers");report=branch/2;}
                else if(i==6){
                    Must(g.Send(0,branch==1?1:0,3)&&g.Send(1,3,2),"royal word");
                    Must(g.AnswerCrown(1),"read pardon");
                }
                else if(i==7&&g.Inspector)Must(g.Send(0,0,5)&&g.Send(2,0,3),"clerk hears Luka");
                else if(i==9)Must(g.Send(0,1,1)&&g.Send(2,8,4),"trip and subsidy");
                else if(i==12)Must(g.Send(0,8,0)&&g.Send(1,0,4),"confront witness");
                else if(i==13){
                    Must(g.Send(0,0,1)&&g.Send(2,0,3),"last page");
                    report=g.Reports().FindIndex(r=>r.Key==(g.Matched?"imprints":"mother"));
                }
                else if(i>9)Must(g.Send(0,0,1)&&g.Send(1,0,3),"after Tula");
                else SendServiceTurn(g,i);
                if(i==2||i==7&&g.Grace||i==8||i==10)Must(g.AnswerCrown(i==10?2:1),"reply "+i);
                var f=g.Preview(report);
                Must(g.Seal(report)&&g.S.Values.SequenceEqual(f.Values)&&g.S.History.Last().Statement==f.Report.Text,"statement "+i);
                if(i==6)Must(g.S.History.Last().Crown==1&&g.Kept==(branch==0||branch==2),"fulfilment");
                if(i==7)Must(g.FirstHearing==new[]{Game.Testimony.None,Game.Testimony.Clerk,Game.Testimony.Protection,Game.Testimony.Clerk}[branch],"who heard Luka");
                if(i==8)Must(g.Favourite>=0&&g.Away(g.Favourite)=="У государя","favourite");
                Must(i==13||g.S.End=="","royal campaign survived "+i);
            }
            return g;
        }
        static void RoyalChecks(Campaign c)
        {
            var seen=new HashSet<string>();
            for(int b=0;b<4;b++){
                var a=CouncilRun(c,b,2);a.S.Morning=false;
                Must(seen.Add(a.Council().Title)&&a.NeedsAnswer,"distinct audiences");
                Must(!a.AnswerCrown(10)&&a.AnswerCrown(2)&&a.TreasuryTonight().Grant==(b==0?2:4),"confession");
                Must(a.AnswerCrown(1)&&a.TreasuryTonight().Grant==4,"change answer");
                for(int n=3;n<=14;n++){
                    var g=CouncilRun(c,b,n);var copy=new Game(c);
                    Must(copy.Restore(g.S)&&copy.S.History.Last().Account==g.S.History.Last().Account&&
                        copy.SilverNow==g.SilverNow&&copy.S.Values.SequenceEqual(g.S.Values),"replay crown "+n);
                }
            }
            var h=CouncilRun(c,0,6);h.S.Morning=false;
            Must(h.ReservedSeal&&!h.Send(0,1,0)&&h.Send(1,3,2)&&!h.Send(2,0,1),"binding seal");
            Must(h.AnswerCrown(11)&&h.ChangeSeal(true)&&h.Send(2,0,1)&&!h.ChangeSeal(false),"defy");
            Must(new Game(c).Restore(h.S),"defiance draft");
            h.RecallPlan(h.At(2));
            Must(h.ChangeSeal(false)&&h.Send(0,0,3)&&h.Seal(0),"change mind");
            h.S.Morning=false;
            Must(!h.Send(0,2,1)&&h.Send(0,0,1)&&h.Send(2,0,3)&&h.Seal(0)&&h.FirstHearing==Game.Testimony.Private,"surety and private record");
            Must(new Game(c).Restore(h.S),"save private record");
            var g8=CouncilRun(c,2,7);g8.S.Morning=false;
            Must(g8.AnswerCrown(1)&&g8.Steward(7,0)&&g8.Unsent(0)[0]==0&&g8.Send(0,0,1)&&g8.S.Crown==2&&!g8.AnswerCrown(1),"no double help");
            var g9=CouncilRun(c,0,8);g9.S.Morning=false;
            Must(g9.AnswerCrown(2),"save favourite");
            SendServiceTurn(g9,8);
            Must(g9.Seal(0),"Tula service");
            g9.S.Morning=false;
            Must(g9.ReservedSeal&&g9.Send(2,1,g9.Favourite)&&g9.Send(0,1,1)&&g9.CrownChange()[0]>0,"favourite duty");
            Must(new Game(c).Restore(g9.S),"Tula service replay");
            g9.S.History[8].Crown=42;
            Must(!new Game(c).Restore(g9.S),"reject spurious decision");
            var old=CouncilRun(c,0,2);old.S.Morning=false;old.S.Version=7;
            Must(old.Send(1,1,4),"legacy pending");
            var next=new Game(c);
            Must(next.Restore(old.S)&&next.S.CrownStart==4&&!next.CrownOn&&next.Pledge==Game.Duty.None,"legacy turn has no oath");
            Must(next.Send(2,0,3)&&next.Seal(0)&&next.CrownOn&&new Game(c).Restore(next.S),"enable on next complete turn");
            Console.WriteLine("OK: Crown, four audiences, orders, favour, alternate testimony, final replies, migration and 48 replays.");
        }
        static void WriteIcon(BitmapSource icon)
        {
            using(var outFile=new BinaryWriter(File.Create("obj/seal.ico")))
            using(var ms=new MemoryStream()){
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(icon));png.Save(ms);
                outFile.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});
                outFile.Write((int)ms.Length);outFile.Write(22);outFile.Write(ms.ToArray());
            }
        }
        public static int Run(string[] args)
        {
            var c=Campaign.Read();Reference(c);Cases(c);Play(c);Districts(c);Horseshoe(c);Lands(c);Service(c);Treasury(c);Inquests(c);Yards(c);DeadBook(c);Treason(c);RoyalChecks(c);
            foreach(int turn in new[]{3,7,8,9,13,14})
                new Board(CouncilRun(c,turn>=8?2:0,turn-1),null).DemoCouncil(args.Contains("--screens"),turn);
            var view=new Board(new Game(c,true),null);WriteIcon(view.Mark(256));
            new Board(new Game(c),null).DemoTowns(args.Contains("--screens"));
            view.Demo(args.Contains("--screens"));
            new Board(new Game(c),null).DemoLands(args.Contains("--screens"));
            foreach(int action in new[]{2,3})
                new Board(FirstNight(c,action,1),null).DemoHorseshoe(args.Contains("--screens"));
            var veterans=new Game(c);
            for(int d=0;d<12;d++){
                if(d==10){
                    var path=Path.GetFullPath("obj/turn11.json");
                    Files.Save(veterans.S,path);
                    var resumed=new Game(c,true);
                    Must(Files.Load(resumed,path)&&resumed.S.D==10&&resumed.S.Intro==0,"load turn 11");
                    new Board(resumed,null).CheckRestoredMap(args.Contains("--screens"));
                }
                SendServiceTurn(veterans,d);Must(veterans.Seal(ServiceRun[d][6]),"veteran UI fixture");veterans.S.Morning=false;
            }
            new Board(veterans,null).DemoTraining(args.Contains("--screens"));
            new Board(new Game(c),null).DemoTreasury(args.Contains("--screens"));
            new Board(Checks.Fifth(c,5),null).DemoTreason(args.Contains("--screens"));
            new Board(new Game(c),null).DemoBook(args.Contains("--screens"));
            new Board(new Game(c),null).DemoYard(args.Contains("--screens"));
            new Board(new Game(c),null).DemoInquests(args.Contains("--screens"));
            return 0;
        }
    }

    sealed partial class Board
    {
        void Snapshot(string name,int width=1440,int height=900)
        {
            var visual=new DrawingVisual();
            using(var d=visual.RenderOpen())Render(d,width,height);
            if(name==null)return;
            var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bmp.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create("obj/"+name+".png"))png.Save(f);
        }
        // With four portraits the centre of the hand is a gap through to the map.
        void CheckDeck()
        {
            var overlay=new DrawingVisual();
            using(var dc=overlay.RenderOpen()){
                g=dc;
                dc.PushTransform(new TranslateTransform(1-W/2,1-H+Tray/2));
                Deck();
                dc.Pop();
            }
            var sample=new RenderTargetBitmap(2,2,96,96,PixelFormats.Pbgra32);
            sample.Render(overlay);
            var pixels=new int[4];
            sample.CopyPixels(pixels,8,0);
            Checks.Must(pixels.All(p=>p==0),"transparent gap between portraits");
            foreach(double factor in new[]{.48,1,3.4}){
                zoom=factor;mapY=South;LimitView();
                Checks.Must(MidY+(PaperSouth-mapY)*YUnit>=H-.01,"parchment covers the hand");
            }
            Home();
        }
        void Tap(string id)
        {
            Snapshot(null);
            var area=zones.LastOrDefault(t=>t.Id==id);
            Checks.Must(area!=null,"Missing control "+id+" in "+screen+" turn "+(S.D+1));
            var r=area.Area;var point=new Point(r.X+r.Width/2,r.Y+r.Height/2);
            Checks.Must(Find(point).Id==id,"Covered control "+id);
            Do(id);
        }
        public void CheckRestoredMap(bool capture)
        {
            Checks.Must(screen==""&&game.See(0).Art==4&&game.See(0).Town!=0,"royal mission outside Moscow");
            Snapshot(capture?"Turn11":null,1366,768);
            Tap("case:0");
            Checks.Must(caseId==0,"open royal mission after restart");
        }
        public void DemoTowns(bool capture)
        {
            var towns=game.Book.Towns;
            var files=typeof(Board).Assembly.GetManifestResourceNames().Where(n=>n.StartsWith("town-"));
            var keys=new HashSet<string>(files);
            Checks.Must(towns.Length==44&&keys.Count==towns.Length&&
                towns.Select(t=>t.Note).Distinct().Count()==towns.Length&&towns.Select(t=>t.Detail).Distinct().Count()==towns.Length,
                "unique descriptions and plates");
            Tap("survey");Tap("town:"+TownIndex[0]);
            for(int i=0;i<towns.Length;i++){
                var town=towns[activeTown];
                Checks.Must(activeTown==TownIndex[i]&&keys.Remove("town-"+town.Print+".png")&&
                    !String.IsNullOrWhiteSpace(town.Heading)&&town.Note.Length>=100&&town.Detail.Length>=100,"missing town "+town.Name);
                var art=TownPrint();
                Checks.Must(art.PixelWidth>=600&&Math.Abs(art.PixelWidth/(double)art.PixelHeight-2)<.08,"town aspect "+town.Name);
                if(capture&&town.Print=="murom")Snapshot("Murom",1366,768);
                if(capture&&town.Print=="sloboda")Snapshot("Sloboda",900,740);
                if(capture&&town.Print=="kama")Snapshot("Kama");
                Tap("nextTown");
            }
            Checks.Must(activeTown==TownIndex[0]&&keys.Count==0,"full circle of towns");
            Tap("prevTown");Tap("townPrint");Tap("nextTown");Tap("prevTown");Tap("close");
            Checks.Must(activeTown==TownIndex.Last()&&screen=="town","print navigation");
            Tap("close");Checks.Must(screen=="survey","back to atlas");
            Tap("locate:35");Tap("townPrint");if(capture)Snapshot("MuromPrint",1366,768);
            Tap("close");Tap("close");Checks.Must(screen=="","map return");
            Home();Tap("local:0");Tap("town:"+game.Local(0).Town);Tap("close");
            Checks.Must(screen=="local"&&S.Writ==null,"back to petition with no action");Tap("close");
            Tap("case:0");Tap("close");Tap("order:3");Tap("town:0");Tap("nextTown");Tap("close");
            Checks.Must(screen==""&&caseId==0&&action==3&&selected==3&&S.Plans.Count==0,"reading leaves case alone");
            ClearCase();Home();
            while(S.End=="")Checks.AdvanceHunt(game);
            Show("end");Tap("survey");
            int most=game.Marks().GroupBy(t=>t.Town).OrderByDescending(a=>a.Count()).First().Key;
            Tap("locate:"+most);Tap("page:1");Tap("townPrint");Tap("close");
            Checks.Must(page==1,"preserve history page");Tap("page:0");
            if(capture)Snapshot("TownLedger",1366,768);
            Tap("close");Tap("close");Checks.Must(screen=="end","survey from ending");
            Console.WriteLine("OK: 44 town prints and descriptions, reading, enlargement, active orders and history.");
        }
        public void DemoTreason(bool capture)
        {
            S.Morning=true;Show("night");Tap("treason");
            Snapshot(capture?"TreasonIntro":null);
            Checks.Must(!zones.Any(z=>z.Id.StartsWith("hperson:")),"only read evidence after signing");
            Tap("close");Tap("close");
            Snapshot(capture?"TreasonMap":null,1366,768);
            var button=zones.Single(z=>z.Id=="treason").Area;
            Checks.Must(!zones.Any(z=>(z.Id.StartsWith("local:")||z.Id.StartsWith("case:"))&&z.Area.IntersectsWith(button)),"hunt button clear of map orders");
            Tap("treason");Tap("hperson:0");Tap("hperson:1");Tap("hperson:2");
            Snapshot(capture?"Treason":null,1366,768);
            Tap("hset");Tap("summary");Tap("treason");Tap("hcancel");Tap("hset");
            Checks.Must(screen=="summary"&&S.Hunt.Group==7,"rumour from summary");
            Tap("close");
            Checks.AdvanceHunt(game);S.Morning=true;Show("night");
            Snapshot(capture?"TreasonNight":null);
            Tap("treason");Tap("hprev");Tap("hnext");Snapshot(capture?"TreasonClue":null);
            Tap("close");Checks.Must(screen=="night","return from clue");
            Tap("close");Tap("treason");Tap("hmode");Tap("hperson:3");Tap("harrest");
            Tap("treason");Tap("hcancel");Tap("hmode");Tap("hperson:5");Tap("hset");
            Checks.AdvanceHunt(game);
            Tap("treason");Snapshot(capture?"TreasonProof":null);
            Tap("hrecruit");Checks.AdvanceHunt(game);
            Tap("treason");Snapshot(capture?"TreasonEnd":null,1280,720);
            Checks.Must(game.DoubleAgent(5)&&game.HuntLog().Closed,"recruit through controls");Tap("close");
        }
        public void DemoBook(bool capture)
        {
            Tap("vow");Snapshot(capture?"BookEmpty":null);Tap("close");
            Checks.Must(game.Send(0,2,3)&&game.Send(1,0,2),"book case");
            Tap("summary");Tap("vow");Tap("life:2");Snapshot(capture?"BookDraft":null);Tap("close");
            Checks.Must(screen=="summary"&&game.Seal(1),"book back to report");
            Show("night");Snapshot(capture?"BookSigned":null);Tap("vow");Tap("close");Checks.Must(screen=="night","return to night");
            Checks.SavvaTurn(game);Show("night");
            Snapshot(capture?"BookNews":null);Tap("arrival");Checks.Must(number==1,"echo opens its leaf");
            Tap("close");Tap("echoes");Tap("close");Tap("close");
            Tap("answer:2");Tap("cback");
            Tap("vow");Snapshot(capture?"Book":null,1366,768);
            Tap("rememberName:1");Tap("rememberName:0");Tap("rememberName:1");Tap("close");
            Checks.Must(game.Send(0,2,3)&&game.Send(1,0,2)&&game.Accept(new Writ{Zone=0,Choice=1}),"pending new pages");
            Tap("summary");Snapshot(capture?"BookSummary":null);
            Tap("vow");Tap("bturn:1");Tap("bindex");Snapshot(capture?"BookIndex":null);Tap("leaf:2");
            Tap("close");Tap("close");
            Checks.Must(game.Seal(0),"seal prayer");
            Show("night");Tap("echoes");Snapshot(capture?"BookPeace":null);
            Tap("close");Checks.Must(screen=="night","back from memorial");
        }
        public void DemoYard(bool capture)
        {
            Tap("yard");Tap("ysite:0");Tap("ychief:1");
            Snapshot(capture?"Yard":null,1366,768);
            Tap("treasury");Tap("close");Tap("yconfirm");
            Checks.Must(screen==""&&game.OnYard(1)&&S.Plans.Count==0,"build directly from map");
            Tap("person:1");Tap("ycancel");Tap("close");
            Checks.Must(game.Free(1),"cancel from the portrait");
            Checks.SendServiceTurn(game,0);
            Tap("summary");Tap("yard");Tap("ysite:2");Tap("ychief:1");Tap("yconfirm");
            Checks.Must(screen=="summary"&&game.OnYard(1),"yard from summary");
            Snapshot(capture?"YardSummary":null);
            Tap("close");
            Checks.Must(game.Seal(Checks.ServiceRun[0][6]),"build via summary");
            Show("night");Snapshot(capture?"YardNight":null);
            S.Morning=false;Show("");
            Tap("yard");Tap("ytrail:1");Snapshot(capture?"YardSearch":null);
            Tap("yconfirm");
            Checks.Must(!game.Roster().Any(game.CanInvestigate),"reserve two seals despite one officer away");
            Tap("inquests");Tap("itabs:2");Snapshot(null);Tap("close");
            Tap("company");Snapshot(null);Tap("close");
            Checks.Must(S.Yard.Lead!=null&&screen=="","yard and desk agree");
            Tap("yard");Tap("ycancel");Tap("ychief:2");Tap("yconfirm");
            Checks.Must(S.Yard.Action==YardAction.Replace&&S.Yard.Person==2,"replace chief");
        }
        public void DemoInquests(bool capture)
        {
            for(int i=0;i<game.Book.Inquests.Length;i++){
                var main=InquiryPrint(i,false);var detail=InquiryPrint(i,true);
                Checks.Must(main.PixelWidth>=500&&detail.PixelWidth>=500&&main.PixelHeight>=250&&detail.PixelHeight>=250,
                    "both investigation prints decode");
            }
            Tap("inquests");Tap("iprint");Tap("close");
            Checks.Must(screen=="inquests"&&!secondPrint&&fileNo==0,"open first petition");
            Tap("itrail:1");Tap("iwho:2");Tap("iseek");
            Checks.Must(game.OnInquiry(2)&&game.Spendable==6&&S.Plans.Count==0,"separate investigation action");
            Tap("treasury");Tap("close");Tap("irecall");
            Checks.Must(screen=="inquests"&&game.Spendable==7&&game.Free(2),"return from treasury and recall");
            if(capture)Snapshot("Inquests",1366,768);
            for(int day=0;day<2;day++){
                if(day>0)Tap("inquests");
                Tap("itrail:"+day);Tap("iwho:"+(2-day));Tap("iseek");Tap("close");
                Checks.SendServiceTurn(game,day);
                Show("summary");Tap("inquests");Tap("close");
                Checks.Must(screen=="summary"&&game.Seal(Checks.ServiceRun[day][6]),"investigation under the two seals");
                Show("night");Tap("inquests");
                Checks.Must(fileNo==0&&inquiryTab==1&&S.Morning&&game.FileAt(0).Evidence.Count==day+1,
                    "show new report even when another petition arrives");
                Tap("close");Tap("close");
                if(day==1){Tap("answer:2");Tap("cback");}
                Checks.Must(screen==""&&!S.Morning,"return to map from night");
            }
            Tap("inquests");Tap("iclue:0");Tap("icompare");
            Checks.Must(game.FileAt(0).Solved&&S.Inquiry==null&&secondPrint,"pair unlocks verdict");
            if(capture)Snapshot("Evidence");
            Tap("iside");Tap("iprint");Tap("iside");Tap("close");
            Checks.Must(screen=="inquests"&&secondPrint,"inspect both engravings");
            Tap("itabs:2");Tap("irule:3");Tap("iverdict");
            Checks.Must(S.Inquiry.Person==-1&&S.Inquiry.Step=="judge","choose the governor's trial");
            if(capture)Snapshot("Verdict");
            Tap("close");
            for(int day=2;day<Campaign.Turns;day++){
                Checks.SendServiceTurn(game,day);
                if(day==Campaign.Turns-1)
                    Checks.Must(game.SetInquiry(new InquiryOrder{File=4,Person=-1,Step="close"}),"last audience");
                Checks.Must(game.Seal(Checks.ServiceRun[day][6]),"archive fixture");
                S.Morning=false;
            }
            Show("end");Tap("inquests");
            Checks.Must(fileNo==4&&inquiryTab==2&&!game.FileAt(4).EchoArrived,"later postscript without an extra turn");
            Tap("dossier:0");
            Checks.Must(inquiryTab==2&&game.FileAt(0).EchoArrived,"read delayed notice in archive");
            Tap("close");Checks.Must(screen=="end","return to ending");
        }
        public void DemoTreasury(bool capture)
        {
            Tap("treasury");Checks.Must(screen=="treasury"&&game.Spendable==7,"open treasury from map");
            Tap("reserve");Checks.Must(S.BreakReserve&&game.Spendable==10,"reserve switch");
            if(capture)Snapshot("Treasury",1366,768);
            Tap("reserve");Tap("close");
            Checks.Must(screen==""&&!S.BreakReserve,"treasury back to map");
            Tap("local:0");Tap("treasury");Tap("close");
            Checks.Must(screen=="local","treasury preserves a local case");
        }
        public void DemoTraining(bool capture)
        {
            Tap("company");Tap("training");Tap("inspect:3");
            Checks.Must(screen=="training"&&game.Assignments(3)==12,"veteran visible");
            Tap("grant:1");
            Checks.Must(game.OnLeave(3)&&!game.Free(3),"patronage can be scheduled in the window");
            if(capture)Snapshot("Training",1366,768);
            Tap("grantcancel");Tap("close");
            Checks.Must(screen=="company"&&game.Free(3),"cancel and return to the same officer");
            Tap("service");Tap("servicepage:1");
            Checks.Must(servicePage==1,"ledger pagination");
        }
        public void DemoLands(bool capture)
        {
            Snapshot(null);
            Checks.Must(!zones.Any(z=>z.Id=="lands"),"locked board on first turn");
            Do("lands");Checks.Must(screen=="","blocked land command");
            S.D=Game.LandUnlock-1;
            Tap("lands");Tap("landzone:3");Tap("landpost:3");
            Checks.Must(screen=="lands"&&game.OnLandDuty(3)&&!game.Free(3)&&S.Plans.Count==0,"board sends a spare officer");
            if(capture)Snapshot("Lands",1366,768);
            Tap("landcancel");
            Checks.Must(game.Free(3),"board can recall");
            Tap("close");
            Checks.Must(screen=="","back to campaign map");
        }
        public void DemoCouncil(bool capture,int turn)
        {
            Tap("close");Checks.Must(screen=="council","council on "+turn);
            if(turn==3){
                Tap("answer:2");Checks.Must(game.CourtGrant==2,"confession grant");
                Tap("answer:1");Checks.Must(game.CourtGrant==4,"no stale deduction");
                Snapshot(capture?"Tsar":null,1366,768);
                Tap("log");Tap("page:1");Tap("record");Snapshot(capture?"RoyalRecord":null);
                Tap("close");Tap("close");Checks.Must(screen=="council","return to papers");
                Tap("cback");Tap("council");Tap("cback");
            }
            if(turn==7){
                Tap("obey");Checks.Must(S.Released,"defy");Tap("obey");Tap("cback");
                Tap("case:1");Tap("order:3");Tap("send");Tap("council");
                Tap("obey");Tap("obey");Tap("answers:1");Tap("answer:11");Tap("answers:0");Tap("answer:1");
                Snapshot(capture?"TwoLetters":null,1366,768);
            }
            if(turn==8){
                Tap("answer:1");Tap("cback");Checks.Must(S.Crown==1,"royal protection");
                Checks.SendServiceTurn(game,7);
                Show("summary");Tap("court");Snapshot(capture?"Protection":null);
            }
            if(turn==9){Tap("answer:1");Snapshot(capture?"Favourite":null,1366,768);}
            if(turn==13){Snapshot(capture?"Luka":null,1366,768);Tap("cback");Tap("case:0");Tap("order:8");}
            if(turn==14){
                Tap("cback");Checks.Must(game.Send(0,0,1)&&game.Send(2,0,3),"final dispatch");
                Show("summary");Tap("court");Tap("say:3");Snapshot(capture?"LastWord":null,1366,768);
            }
        }
        public void DemoHorseshoe(bool capture)
        {
            bool offering=game.HorseshoeRoute==2;
            int choice=offering?3:2;
            Tap("close");
            Checks.Must(screen=="horseshoe"&&game.PendingHorseshoe,"night reaches visitor");
            if(capture)Snapshot(offering?"Horseshoe":"Patrol",1366,768);
            Tap("close");
            Checks.Must(screen=="night"&&game.PendingHorseshoe,"back does not resolve visitor");
            Tap("close");Tap("horseshoe:"+choice);Snapshot(capture&&offering?"MarfaReply":null);
            Checks.Must(screen=="horseshoe"&&S.Morning&&S.Horseshoe==choice&&!zones.Any(z=>z.Id.StartsWith("horseshoe:")),
                "read the answer once without double spending");
            var saved=new Game(game.Book);
            Checks.Must(saved.Restore(S),"restore at Marfa's answer");
            var resumed=new Board(saved,null);
            Checks.Must(resumed.screen=="horseshoe","reopen the chosen reply");
            resumed.Tap("close");Tap("close");
            Checks.Must(screen==""&&!S.Morning&&S.Horseshoe==choice&&S.Plans.Count==0&&!saved.S.Morning,"visitor returns to map");
            Checks.Must(game.Send(0,0,0)&&game.Send(1,0,3)&&game.Seal(1),"reach the house");
            S.Morning=false;
            Tap("log");Tap("page:1");Tap("remember");Tap("ask:1");Tap("rememberNight");
            Snapshot(null);
            Checks.Must(screen=="memoryNight"&&!zones.Any(z=>z.Id.StartsWith("horseshoe:")),"cannot rewrite history");
            Tap("close");Checks.Must(screen=="log"&&page==1&&S.Horseshoe==choice&&S.D==2,"return to the same page");
            Tap("close");Tap("case:0");
            Checks.Must(screen==""&&game.See(0).Name=="Дом Марфы","no second introduction");
            if(capture&&offering)Snapshot("MarfaHouse",1366,768);
        }
        public void Demo(bool capture)
        {
            Checks.Must(MissionCrest(4)=="crown"&&MissionCrest(-1)=="pin"&&MissionCrest(Crests.Length)=="pin",
                "royal mission and unknown map symbols");
            Checks.Must(game.Book.Days.SelectMany(d=>d.Tasks).All(t=>t.Art>=0&&t.Art<Crests.Length&&symbols.ContainsKey(MissionCrest(t.Art))),
                "all missions have an authored map symbol");
            Checks.Must(CalendarDate.Range(0)=="1–14 янв."&&CalendarDate.Range(13)=="2–15 июля","fortnight dates");
            var cast=game.Book.Agents;
            Checks.Must(cast.Select(a=>a.FullName).Distinct().Count()==cast.Length&&
                cast.Where(a=>!String.IsNullOrEmpty(a.Portrait)).GroupBy(a=>a.Portrait+":"+a.Frame).All(g=>g.Count()==1)&&
                cast.All(a=>String.IsNullOrEmpty(a.Portrait)||images.ContainsKey("face"+a.Id)),"independent portrait prints");
            Checks.Must(cast.SelectMany(a=>a.Voice).Distinct().Count()==cast.Length*3,"unique voices");
            Checks.Must(screen=="prologue"&&S.Intro==1,"first start");
            if(capture)Snapshot("Prologue",1366,768);
            Tap("next");Tap("back");
            for(int j=0;j<game.Book.Prologue.Length;j++){
                Checks.Must(S.Intro==j+1&&page==j,"prologue navigation");
                Tap("next");
            }
            Checks.Must(screen==""&&S.Intro==0&&S.D==0&&S.Plans.Count==0,"prologue to map");
            Checks.Must(Standing(4,0)=="0 / "+game.Book.Goal&&Arrow(4,5)=="+5"&&Arrow(2,5)=="↑","only sacrifices numeric");
            Snapshot(capture?"Map":null);
            CheckDeck();
            if(capture)Snapshot("Small",1366,768);
            for(int d=0;d<game.Book.Days.Length;d++){
                S.D=d;
                for(int slot=0;slot<5;slot++){
                    var cut=PrintFor(slot);
                    Checks.Must(cut.PixelWidth>=500&&Math.Abs(cut.PixelWidth-2*cut.PixelHeight)<=4,
                        "woodcut dimensions on turn "+(d+1)+" slot "+(slot+1));
                }
                foreach(var size in new[]{new[]{900,740},new[]{1366,768},new[]{1440,900},new[]{2500,1000}}){
                    Snapshot(null,size[0],size[1]);
                    for(int i=0;i<5;i++){
                        var town=i<3?game.Town(i):game.Book.Towns[game.Local(i-3).Town];
                        var pin=Pin(town);
                        string id=i<3?"case:"+i:"local:"+(i-3);
                        var target=Find(new Point(pin.X,pin.Y-24));
                        Checks.Must(target!=null&&target.Id==id,"map pin "+id+" at "+size[0]+" day "+d);
                    }
                }
            }
            S.D=0;
            Tap("survey");if(capture)Snapshot("Atlas");
            foreach(var size in new[]{new[]{900,740},new[]{1440,900},new[]{1366,768},new[]{2500,1000}}){
                Snapshot(null,size[0],size[1]);
                for(int j=0;j<game.Book.Towns.Length;j++){
                    var pin=zones.Last(z=>z.Id=="locate:"+j).Area;
                    var pt=new Point(pin.X+pin.Width*.5,pin.Y+pin.Height*.5);
                    Checks.Must(pt.X>0&&pt.Y>0&&pt.X<W&&pt.Y<H&&Find(pt).Id=="locate:"+j,"survey at "+size[0]+" "+game.Book.Towns[j].Name);
                }
            }
            Tap("locate:29");Checks.Must(screen=="town"&&activeTown==29,"northern town");Tap("close");
            Tap("zoom:2");Snapshot(null);
            var fixedPoint=Pin(game.Book.Towns[1]);
            Magnify(1.7,fixedPoint);
            Checks.Must((Pin(game.Book.Towns[1])-fixedPoint).Length<.1,"zoom anchor");
            if(capture)Snapshot("Zoom");
            Tap("zoom:2");Tap("zoom:1");Tap("zoom:1");Tap("zoom:1");
            mapX=665;mapY=728;LimitView();
            if(capture)Snapshot("North");
            Tap("zoom:2");
            Tap("local:0");if(capture)Snapshot("Local");
            Tap("woodcut");Checks.Must(screen=="woodcut"&&from=="local","enlarge local print");
            if(capture)Snapshot("LocalPrint");
            Tap("close");Checks.Must(screen=="local"&&activeZone==0&&S.Writ==null,"return to petition");
            Tap("writ:0");Tap("local:1");Tap("writ:1");
            Checks.Must(S.Writ.Zone==1&&S.Writ.Choice==1&&S.Plans.Count==0,"replace local choice");
            Tap("local:1");Tap("unwrite");Checks.Must(S.Writ==null,"cancel local choice");
            Tap("local:0");Tap("writ:0");Tap("case:0");
            Checks.Must(screen=="stable"&&caseId==0&&!S.MetGrooms,"meet before giving orders");
            if(capture)Snapshot("Arbat",1366,768);
            int messenger=selected;
            Tap("ask:0");Tap("ask:1");
            Checks.Must(page==3&&S.Plans.Count==0&&S.Writ!=null,"ask both without taking a seal");
            if(capture)Snapshot("ArbatTalk");
            Tap("close");
            var restoreMeeting=new Game(game.Book);
            Checks.Must(screen==""&&S.MetGrooms&&selected==messenger&&restoreMeeting.Restore(S)&&restoreMeeting.S.MetGrooms,
                "remember meeting on load and keep selected messenger");
            Tap("order:2");Tap("stable");Tap("close");
            Checks.Must(action==2&&selected==messenger,"review does not reset order");
            Tap("order:0");Tap("person:3");Tap("send");
            Tap("menu");Tap("prologue");Tap("next");Tap("close");
            Checks.Must(screen=="menu"&&S.Intro==0&&S.Plans.Count==1&&S.Writ!=null,"replay leaves orders alone");
            Tap("close");
            Tap("case:1");Tap("order:2");Tap("person:1");Tap("send");
            if(capture)Snapshot("LocalSummary");
            Tap("court");Tap("say:2");Tap("stamp");CommitPending();Tap("close");
            if(capture)Snapshot("After");
            Tap("traces");if(capture)Snapshot("Traces");
            Tap("town:1");if(capture)Snapshot("Record");
            Tap("close");Tap("traces");Tap("log");if(capture)Snapshot("LocalLog");Tap("close");
            game.Restart();Home();ClearCase();Show("");
            Tap("case:0");Checks.Must(screen=="stable","new campaign restores meeting");Tap("close");Tap("order:3");
            Checks.Must(selected==3&&action==3&&S.Plans.Count==0,"personal order needs confirmation");
            if(capture)Snapshot("Personal");
            Tap("person:0");Checks.Must(action==0,"switch agent clears personal choice");
            Tap("order:3");Tap("send");Tap("case:0");Tap("undo:0");
            Checks.Must(selected==3&&action==3,"recall personal order");
            Tap("close");Tap("case:2");Snapshot(null);
            Checks.Must(zones.Count(z=>z.Id.StartsWith("order:"))==2,"two choices");
            Tap("person:3");Tap("send");Tap("case:0");Snapshot(null);
            Checks.Must(!zones.Any(z=>z.Id=="order:3"),"busy agent unavailable");
            Tap("close");Tap("case:2");Tap("undo:2");Tap("close");
            Tap("case:0");if(capture)Snapshot("Order");
            int orderBefore=action,personBefore=selected;
            Tap("woodcut");Checks.Must(screen=="woodcut"&&from=="","enlarge case print");
            if(capture)Snapshot("CasePrint");
            Tap("close");Checks.Must(screen==""&&caseId==0&&action==orderBefore&&selected==personBefore,"return to order");
            Tap("look:0");Checks.Must(ledger&&inspected==0,"open portrait");
            if(capture)Snapshot("Skuratov");
            Tap("service");Tap("inspect:1");Tap("appoint");
            Checks.Must(caseId==0&&selected==1&&S.Plans.Count==0,"choosing does not dispatch");
            Tap("order:2");Tap("person:2");Tap("send");Tap("person:2");Tap("undo:0");
            Checks.Must(S.Plans.Count==0&&caseId==0&&action==2,"Recall");
            Tap("close");Tap("company");Tap("inspect:0");if(capture)Snapshot("People");Tap("close");
            Tap("menu");Tap("rules");if(capture)Snapshot("Rules");Tap("close");Tap("close");
            Tap("vow");if(capture)Snapshot("Vow");Tap("close");
            for(int i=0;i<Checks.Victory.Length;i++){
                if(i==2){
                    Tap("case:0");Tap("order:4");
                    Checks.Must(selected==4&&action==4,"fifth order");
                    if(capture)Snapshot("FiveOrders",1366,768);
                    Tap("close");
                }
                var r=Checks.Victory[i];
                for(int j=0;j<6;j+=3){
                    Tap("case:"+r[j]);Tap("order:"+r[j+1]);Tap("person:"+r[j+2]);Tap("send");
                }
                if(capture&&i==0)Snapshot("Summary");
                Tap("court");Tap("say:"+r[6]);
                if(capture&&i==1)Snapshot("Court",1366,768);
                if(capture&&i==0)Snapshot("Audience");
                Tap("stamp");Checks.Must(S.History.Count==i,"stamp guard");
                if(capture&&i==1){sealStart=Now-410;Snapshot("Seal");}
                CommitPending();Checks.Must(S.History.Count==i+1,"next day");
                if(S.End==""){
                    if(capture&&S.D==2)Snapshot("Arrival");
                    Tap("close");
                    if(screen=="council"){
                        if(game.NeedsAnswer)Tap("answer:"+(S.D==10?3:2));
                        if(game.ReservedSeal)Tap("obey");
                        Tap("cback");
                    }
                    Tap("log");if(capture&&S.D==4)Snapshot("Journal");Tap("close");
                    if(capture&&S.D==4){Snapshot("Later");Tap("traces");Snapshot("TownHistory");Tap("traces");}
                    if(S.D==4){
                        Tap("company");
                        for(int man=0;man<6;man++){
                            Tap("inspect:"+man);Checks.Must(inspected==man,"inspect officer");
                            if(capture&&man==2)Snapshot("Retinue");
                            Tap("service");if(capture&&man==3)Snapshot("Service");Tap("service");
                        }
                        Tap("appoint");Checks.Must(selected==5,"Basmanov joins");
                        Tap("case:2");Checks.Must(selected==5,"Basmanov selected");
                        if(capture)Snapshot("Recruits",1280,800);Tap("close");
                    }
                }
            }
            Console.WriteLine("OK: six officers, 18 lines, portraits, personal records and assignment.");
            Tap("vow");Tap("threshold");Checks.Must(number==33,"open the thirty-third name");Snapshot(capture?"BookEnd":null);Tap("close");
            Tap("summon");if(capture)Snapshot("Final");
            Tap("survey");Tap("locate:0");Tap("close");Tap("close");
            Tap("reset");Checks.Must(S.D==0&&game.Roster().Count==4&&screen=="prologue","Restart");
            Tap("close");Checks.Must(screen==""&&S.Intro==0,"skip prologue");
            Console.WriteLine("OK: native game controls, recall, court, fourteen turns, summoning, restart.");
        }
    }
}

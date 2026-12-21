using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Media;
using System.Reflection;
using System.Threading;

[assembly: AssemblyTitle("Опричь")]
[assembly: AssemblyDescription(Oprich.CalendarDate.Full)]
[assembly: AssemblyProduct("Опричь")]
[assembly: AssemblyVersion("0.16.0.0")]

namespace Oprich
{
    // January precedes the September new year of the Byzantine era.
    internal static class CalendarDate
    {
        public const string Year="Лето 7077";
        public const string Era="от сотворения мира";
        public const string Month="Январь";
        public const string Date=Month+" · "+Year;
        public const string Full=Date+" "+Era;
        static readonly string[] Months={"янв.","фев.","мар.","апр.","мая","июня","июля","авг.","сент.","окт.","нояб.","дек."};
        public static string Range(int turn)
        {
            var a=Game.TurnStart(turn);
            var b=a.AddDays(Campaign.DaysPerTurn-1);
            return a.Day+(a.Month==b.Month?"":" "+Months[a.Month-1])+"–"+b.Day+" "+Months[b.Month-1];
        }
    }

    internal static class App
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                var app = new Application();
#if VERIFY
                return Checks.Run(args);
#else
                using(var guard=new Mutex(true,@"Local\OprichDesktop_1569_Fortnights",out acquired))
                {
                    if(!acquired){MessageBox.Show("Игра уже запущена.","Опричь");return 0;}
                    string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Oprich","save-14-turns-crown.json");
                    var game=new Game(Campaign.Read(),true);
                    bool recovered=false,broken=false;
                    if(!File.Exists(path)){
                        string previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-traitor.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-book.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-yard.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-inquests.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-treasury.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns-service.json");
                        if(!File.Exists(previous))previous=Path.Combine(Path.GetDirectoryName(path),"save-14-turns.json");
                        if(File.Exists(previous)&&!Files.Load(game,previous)){
                            recovered=Files.Load(game,previous+".bak");broken=!recovered;
                        }
                    }else if(!Files.Load(game,path))
                    {
                        recovered=Files.Load(game,path+".bak");broken=!recovered;
                        try { File.Move(path,path+".bad-"+DateTime.Now.Ticks); }
                        catch(IOException) { path=Path.Combine(Path.GetDirectoryName(path),"recovery-14-turns-crown.json"); }
                    }
                    var board=new Board(game,path);
                    if(!broken&&!File.Exists(path))board.Save();
                    var work=SystemParameters.WorkArea;
                    var window=new Window{
                        Title="Опричь   ·   "+CalendarDate.Full,Icon=board.Mark(64),Content=board,Background=Brushes.Black,
                        MinWidth=Math.Min(900,work.Width),MinHeight=Math.Min(590,work.Height),
                        Width=Math.Min(1480,work.Width*.96),Height=Math.Min(960,work.Height*.95),
                        WindowStartupLocation=WindowStartupLocation.CenterScreen
                    };
                    if(work.Width<=1450||work.Height<910)window.WindowState=WindowState.Maximized;
                    window.Loaded+=delegate {
                        board.Focus();
                        if(recovered)board.Tell("Восстановлена резервная копия партии.");
                        if(broken)board.Tell("Сохранение повреждено. Начата новая партия.");
                    };
                    window.Deactivated+=delegate{board.CancelDrag();};
                    window.Closing+=delegate{board.CommitPending();};
                    return app.Run(window);
                }
#endif
            }
            catch(Exception e)
            {
#if VERIFY
                Console.Error.WriteLine(e);return 1;
#else
                MessageBox.Show("Не удалось открыть игру.\n"+e.Message,"Опричь",MessageBoxButton.OK,MessageBoxImage.Warning);return 1;
#endif
            }
        }
#if !VERIFY
        static bool acquired;
#endif
    }

    sealed class Audio
    {
        readonly SoundPlayer tap = Tone(false), thump = Tone(true);
        static SoundPlayer Tone(bool wax)
        {
            var stream=new MemoryStream();var writer=new BinaryWriter(stream);
            int hz=22050,count=(int)(hz*(wax?.42:.065));
            Action<string> write=s=>writer.Write(System.Text.Encoding.ASCII.GetBytes(s));
            write("RIFF");writer.Write(36+count*2);write("WAVEfmt ");writer.Write(16);writer.Write((short)1);
            writer.Write((short)1);writer.Write(hz);writer.Write(hz*2);writer.Write((short)2);writer.Write((short)16);
            write("data");writer.Write(count*2);
            var noise=new Random(1569);double low=0;
            for(int i=0;i<count;i++)
            {
                double t=(double)i/hz, k=Math.PI*2*t;
                low=low*.62+(noise.NextDouble()-.5)*.76;
                double n=wax
                    ? Math.Sin(k*72+4*(1-Math.Exp(-44*t)))*Math.Exp(-14*t)*.65+low*Math.Exp(-58*t)*.78+Math.Sin(k*286)*Math.Exp(-34*t)*.23
                    : Math.Sin(k*347)*Math.Exp(-74*t)*.15;
                writer.Write((short)(Math.Min(1,Math.Max(-1,n))*29500));
            }
            writer.Flush();stream.Position=0;return new SoundPlayer(stream);
        }
        public void Play(bool seal)
        {
            try { (seal?thump:tap).Play(); } catch(InvalidOperationException){} catch(IOException){}
        }
    }

    sealed partial class Board : FrameworkElement
    {
        sealed class Hit
        {
            public Rect Area;
            public string Id, Help;
            public Hit(Rect rect,string id,string help){ Area=rect;Id=id;Help=help; }
        }
        readonly List<Hit> zones=new List<Hit>(), tips=new List<Hit>();
        readonly Game game;
        State S {get {return game.S;}}
        readonly string savePath;
        readonly Audio sound=new Audio();
        readonly DispatcherTimer timer=new DispatcherTimer();
        readonly Stopwatch time=Stopwatch.StartNew();
        long Now {get{return time.ElapsedMilliseconds;}}
        long sealStart=-1,noticeEnd,hoverAt;
        bool pressedSeal,warning,full,drag,tipOn;
        WindowState formerState;
        Rect formerWindow;
        string screen="",from="",notice="",over="",help="",keyFocus="",down="";
        int selected=-1,caseId=-1,action,report,first,slots=4,page,dragWho=-1;
        Point pointer=new Point(-500,-500),origin;
        public Board(Game model,string path)
        {
            game=model;savePath=path;Focusable=true;FocusVisualStyle=null;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            LoadArt();
            screen=S.Intro>0?"prologue":S.End!=""?"end":S.Morning?"night":"";
            if(S.Morning&&S.D==1&&S.Horseshoe!=0)screen="horseshoe";
            if(S.Intro>0)page=S.Intro-1;
            timer.Interval=TimeSpan.FromMilliseconds(20);
            timer.Tick+=delegate{Tick();};
        }
        void Tick()
        {
            if(sealStart>=0)
            {
                if(!pressedSeal && Now-sealStart>=195){pressedSeal=true;if(!S.Muted&&savePath!=null)sound.Play(true);}
                if(Now-sealStart>=815) CommitPending();
                InvalidateVisual();return;
            }
            if(notice!="" && Now>=noticeEnd){notice="";InvalidateVisual();}
            if(!tipOn && help!="" && Now-hoverAt>=480){tipOn=true;InvalidateVisual();}
            if(notice==""&&(tipOn||help==""))timer.Stop();
        }
        public void Tell(string s){notice=s;noticeEnd=Now+2550;timer.Start();InvalidateVisual();}
        internal void Save()
        {
            if(savePath==null)return;
            try { Files.Save(S,savePath); }
            catch(Exception) {Tell("Не удалось записать сохранение. Проверь место на диске.");}
        }
        void ClearCase()
        {
            if(caseId>=0){mapX=returnX;mapY=returnY;LimitView();}
            caseId=-1;selected=-1;action=0;
        }
        void Show(string name){screen=name;page=0;warning=false;keyFocus="";help="";tipOn=false;over="";InvalidateVisual();}
        void TurnPrologue(int step)
        {
            if(screen!="prologue" || page+step<0)return;
            if(page+step>=game.Book.Prologue.Length){Dismiss();return;}
            page+=step;
            if(S.Intro>0){S.Intro=page+1;Save();}
            keyFocus=help=over="";tipOn=false;
            InvalidateVisual();
        }
        string treasuryFrom="";
        void Dismiss()
        {
            if(screen=="end")return;
            if(screen=="council"){LeaveCouncil();return;}
            if(screen=="royalRecord"){Show("log");page=councilPage;return;}
            if(screen=="vow"){Show(bookFrom);page=backPage;leaves=null;return;}
            if(screen=="evidencePrint"){Show("inquests");return;}
            if(screen=="inquests"){Show(inquiryFrom);return;}
            if(screen=="prologue"){
                if(S.Intro>0){S.Intro=0;Save();Show("");}
                else Show("menu");
                return;
            }
            if(screen=="survey"&&S.End!=""){Show("end");return;}
            if(screen=="townPrint"){Show("town");page=townHistoryPage;return;}
            if(screen=="town"){Show(townFrom);return;}
            if(screen=="memory"||screen=="memoryNight"){
                Show("log");page=chroniclePage;return;
            }
            if(screen=="stable"){
                if(!S.MetGrooms){S.MetGrooms=true;Save();}
                Show("");return;
            }
            if(screen=="horseshoe"){
                Show("night");
                if(game.PendingHorseshoe)return;
            }
            if(screen=="treason"){Show(huntFrom);return;}
            if(screen=="yard"){Show(yardFrom);return;}
            if(screen=="treasury"){Show(treasuryFrom);return;}
            if(screen=="training"){Show("company");page=game.Roster().IndexOf(inspected)/RollSize;return;}
            if(screen=="night")
            {
                if(game.PendingHorseshoe){Show("horseshoe");return;}
                S.Morning=false;Save();
                foreach(int id in game.Newcomers())Reveal(id);
                if(game.CrownOn&&(game.NeedsAnswer||S.D==6||S.D==7||S.D==9&&(game.Favourite>=0||game.Levy(9))||
                    S.D==11&&game.Debt||S.D>=12)){
                    Show("");OpenCouncil();return;
                }
            }
            if(screen=="log"||screen=="rules"||screen=="woodcut"){Show(from);return;}
            if(screen=="restart"){Show("menu");return;}
            if(screen!="")Show("");
            else if(caseId>=0||selected>=0)ClearCase();
            else Show("menu");
            InvalidateVisual();
        }
        void Reveal(int id)
        {
            int n=game.Roster().IndexOf(id);
            if(n>=0)first=Math.Max(0,Math.Min(n,Math.Max(first,n-slots+1)));
        }
        void OpenCase(int i,int who=-1)
        {
            var p=game.At(i);
            if(p!=null){selected=p.Person;action=p.Action;}
            else {
                action=game.See(i).Orders.First(o=>!o.Agent.HasValue).Id;
                if(S.Plans.Count==2)selected=-1;
                else if(game.Free(who))selected=who;
                else if(!game.Free(selected))selected=game.Roster().Where(game.Free).DefaultIfEmpty(-1).First();
            }
            if(caseId<0){returnX=mapX;returnY=mapY;}
            caseId=i;FocusOrder(i);Show("");Reveal(selected);
            if(S.D==0&&i==0&&p==null&&!S.MetGrooms)Show("stable");
        }
        void Choose(int id)
        {
            traces=false;Show("");
            var p=game.Job(id);
            if(p!=null){ OpenCase(p.Case); return; }
            if(game.OnYard(id)){OpenYard();return;}
            if(game.OnInquiry(id)){OpenDesk();return;}
            if(!game.Free(id)){Tell(game.Detention(id)!=null?game.Agent(id).Name+" — "+Lower(game.Detention(id))+".":game.OnLeave(id)?"Опричник отпущен со двора.":game.OnLandDuty(id)?"Опричник назначен поручителем.":"Опричник в отъезде.");return;}
            if(S.Plans.Count>=2){Show("summary");return;}
            if(game.At(caseId)!=null)ClearCase();
            selected=(caseId<0&&selected==id)?-1:id;
            if(caseId>=0){
                var chosen=game.FindOrder(caseId,action);
                if(chosen==null||!chosen.Allows(id)){
                    action=game.See(caseId).Orders.First(o=>!o.Agent.HasValue).Id;
                    Tell("Личный приказ снят. Выбери поручение для нового посланника.");
                }
            }
            Reveal(id);
            if(caseId<0&&selected>=0)Tell(game.Agent(id).Name+"   ·   Выбери дело на карте");
        }
        public void CommitPending()
        {
            if(sealStart<0)return;
            sealStart=-1;
            if(game.Seal(report)){ClearCase();traces=false;Home();Save();Show(S.End==""?"night":"end");}
        }
        void Fullscreen()
        {
            var w=Window.GetWindow(this);if(w==null)return;
            if(!full)
            {
                formerState=w.WindowState;formerWindow=w.RestoreBounds;
                w.WindowState=WindowState.Normal;w.WindowStyle=WindowStyle.None;
                w.ResizeMode=ResizeMode.NoResize;w.WindowState=WindowState.Maximized;
            }
            else
            {
                w.WindowState=WindowState.Normal;w.WindowStyle=WindowStyle.SingleBorderWindow;w.ResizeMode=ResizeMode.CanResize;
                if(!formerWindow.IsEmpty){w.Left=formerWindow.X;w.Top=formerWindow.Y;w.Width=formerWindow.Width;w.Height=formerWindow.Height;}
                w.WindowState=formerState;
            }
            full=!full;
        }
        void Do(string id)
        {
            if(sealStart>=0||String.IsNullOrEmpty(id))return;
            var parts=id.Split(':');int n=parts.Length==2?Int32.Parse(parts[1]):0;
            if(!S.Muted && savePath!=null && id!="stamp" && id!="sound")sound.Play(false);
            tipOn=false;help="";notice="";keyFocus="";
            switch(parts[0])
            {
                case "close":Dismiss();break;
                case "council":case "obey":case "answers":case "answer":case "record":case "cback":
                    CrownCommand(parts[0],n);break;
                case "inquests":OpenDesk();break;
                case "iside":if(screen=="evidencePrint")secondPrint=!secondPrint;
                    else InquiryCommand(parts[0],n);break;
                case "dossier":case "itabs":case "iprint":case "itrail":case "iwho":case "irule":
                case "iclue":case "icompare":case "irecall":case "iseek":case "iverdict":
                    InquiryCommand(parts[0],n);break;
                case "treason":OpenHunt();break;
                case "hperson":case "hprev":case "hnext":case "hmode":case "hset":case "harrest":case "hrecruit":case "hcancel":
                    if(screen=="treason")HuntCommand(parts[0],n);
                    break;
                case "yard":OpenYard();break;
                case "ysite":case "ychief":case "ytrail":case "yconfirm":case "ycancel":
                    if(screen=="yard")YardCommand(parts[0],n);
                    break;
                case "treasury":
                    if(game.TreasuryOpen&&(screen==""||screen=="summary"||screen=="court"||screen=="local"||screen=="yard"||screen=="treason"||screen=="inquests")){
                        treasuryFrom=screen;Show("treasury");
                    }
                    break;
                case "reserve":
                    if(screen=="treasury"&&game.SetReserve(!S.BreakReserve))Save();
                    break;
                case "remember":
                    if(screen=="log"&&S.History.Count>0){chroniclePage=page;Show("memory");}
                    break;
                case "rememberNight":
                    if(screen=="memory"&&S.Horseshoe!=0)Show("memoryNight");
                    break;
                case "stable":if(screen==""&&S.D==0&&caseId==0)Show("stable");break;
                case "ask":if(screen=="stable"||screen=="memory")page^=1<<n;break;
                case "horseshoe":
                    if(screen=="horseshoe"&&game.ChooseHorseshoe(n)){Save();Show("horseshoe");}
                    break;
                case "prologue":Show("prologue");break;
                case "next":TurnPrologue(1);break;
                case "back":TurnPrologue(-1);break;
                case "case":OpenCase(n);break;
                case "zoom":
                    if(n==2)Home();else Magnify(n==0?1.24:1/1.24,new Point(W*.5,MidY));
                    break;
                case "traces":traces=!traces;if(traces){selected=-1;Home();}break;
                case "survey":Show("survey");break;
                case "lands":
                    if(screen=="" && caseId<0 && game.LandsUnlocked){landZone=game.LandPressure(S.D);Show("lands");}
                    break;
                case "landzone":
                    if(screen=="lands"&&n>=0&&n<game.RegionCount)landZone=n;
                    break;
                case "landpost":
                    if(screen=="lands"&&game.Post(new LandPosting{Region=landZone,Person=n})){
                        if(selected==n)selected=-1;
                        Save();
                    }
                    break;
                case "landcancel":
                    if(screen=="lands"&&game.Post(null))Save();
                    break;
                case "locate":Locate(n);break;
                case "town":OpenTown(n,screen);break;
                case "townPrint":townHistoryPage=page;Show("townPrint");break;
                case "prevTown":TurnTown(-1);break;
                case "nextTown":TurnTown(1);break;
                case "local":activeZone=n;Show("local");break;
                case "writ":
                    if(game.Accept(new Writ{Zone=activeZone,Choice=n})){
                        Save();traces=false;Show("");Tell(game.LocalPick().Text+"   ·   До печати можно изменить.");
                    }
                    break;
                case "unwrite":game.Accept(null);Save();Show("");break;
                case "person":Choose(n);break;
                case "order":
                    if(caseId<0 || game.At(caseId)!=null || S.Plans.Count==2)break;
                    var order=game.FindOrder(caseId,n);
                    if(order==null||!game.CanPayOrder(order))break;
                    if(order.Agent.HasValue){
                        if(!game.Free(order.Agent.Value))break;
                        selected=order.Agent.Value;
                        Reveal(selected);
                    }
                    action=n;break;
                case "send":
                    if(caseId>=0){
                        var proposal=game.FindOrder(caseId,action);
                        if(proposal!=null&&!game.CanPayOrder(proposal)){Tell("Не хватает серебра. Проверь казну.");break;}
                    }
                    if(caseId>=0&&selected>=0&&game.RoyalBlock(caseId,action,selected)){
                        if(game.ReservedSeal)OpenCouncil();
                        else Tell("Этот опричник поручился за беглецов. Обряд сегодня ему не доверить.");
                        break;
                    }
                    if(game.Send(caseId,action,selected)){
                        string t=game.Agent(selected).Name+"   ·   "+game.Town(caseId).Name+"   ·   Поручение принято";
                        Save();ClearCase();
                        if(S.Plans.Count==2)Show("summary");else Tell(t);
                    } break;
                case "undo":
                    var p=game.At(n);
                    if(p!=null){
                        game.RecallPlan(p);OpenCase(n,p.Person);
                        if(game.FindOrder(n,p.Action)!=null)action=p.Action;
                        Save();
                    }
                    break;
                case "vow":case "echoes":case "arrival":OpenBook(parts[0]);break;
                case "leaf":case "life":case "bturn":case "bindex":case "threshold":case "rememberName":
                    if(screen=="vow")BookCommand(parts[0],n);
                    break;
                case "summary":case "menu":case "restart":Show(parts[0]);break;
                case "company":OpenRoll();break;
                case "look":OpenRoll(n);break;
                case "service":ledger=!ledger;servicePage=0;break;
                case "training":if(screen=="company")Show("training");break;
                case "grant":
                    if(screen=="training"&&game.SetLeave(new Leave{Person=inspected,Track=n})){
                        if(selected==inspected){
                            selected=game.Roster().Where(game.Free).DefaultIfEmpty(-1).First();
                            if(caseId>=0&&game.At(caseId)==null)action=game.See(caseId).Orders.First(o=>!o.Agent.HasValue).Id;
                        }
                        Save();
                    }
                    break;
                case "grantcancel":if(screen=="training"&&game.SetLeave(null))Save();break;
                case "servicepage":if(screen=="company"&&ledger)servicePage=n;break;
                case "inspect":if(game.Roster().Contains(n)){inspected=n;servicePage=0;}break;
                case "appoint":
                    if(caseId<0&&selected==inspected)selected=-1;
                    Choose(inspected);break;
                case "rules":case "log":case "woodcut":from=screen;Show(parts[0]);break;
                case "court":if(S.Plans.Count==2){
                    if(game.NeedsAnswer)OpenCouncil(true);
                    else{report=0;Show("court");}
                }break;
                case "say":report=n;warning=false;break;
                case "stamp":
                    if(game.NeedsAnswer){OpenCouncil(true);break;}
                    var f=game.Preview(report);
                    if(!warning&&Game.IsDefeat(f.End)){warning=true;break;}
                    sealStart=Now;pressedSeal=false;timer.Start();break;
                case "summon":if(game.Summon()){Save();Show("end");}break;
                case "reset":game.Restart(true);ClearCase();traces=false;Home();first=0;Save();Show("prologue");break;
                case "page":page=n;if(screen=="company")inspected=game.Roster()[page*RollSize];break;
                case "scroll":Scroll(n);break;
                case "sound":S.Muted=!S.Muted;Save();break;
                case "full":Fullscreen();break;
                case "quit":Application.Current.Shutdown();break;
            }
            InvalidateVisual();
        }
        void Scroll(int offset)
        {
            first=Math.Max(0,Math.Min(first+offset,game.Roster().Count-slots));InvalidateVisual();
        }
        void Add(string id,double x,double y,double w,double h,string hint="")
        {
            var area=new Rect(x,y,w,h);zones.Add(new Hit(area,id,hint));
            if(keyFocus==id) Frame(x-2,y-2,w+4,h+4,0xffe6a1,2.4,3);
        }
        void Hint(double x,double y,double w,double h,string hint){tips.Add(new Hit(new Rect(x,y,w,h),"",hint));}
        bool Hot(string id){return (over==id||keyFocus==id)&&sealStart<0;}
        Point Local(Point p){return new Point((p.X-left)/scale,(p.Y-top)/scale);}
        Hit Find(Point p){return zones.LastOrDefault(z=>z.Area.Contains(p));}
        void Hover(Point p)
        {
            pointer=p;
            var target=Find(p);string name=target==null?"":target.Id;
            var t=tips.LastOrDefault(z=>z.Area.Contains(p))??target;
            string msg=(t==null||drag)?"":t.Help;
            Cursor=name==""||name=="close"&&target.Area.Width==W?Cursors.Arrow:Cursors.Hand;
            if(help!=msg){hoverAt=Now;tipOn=false;help=msg;if(msg!="")timer.Start();InvalidateVisual();}
            if(name!=over||drag){over=name;InvalidateVisual();}
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            var pt=Local(e.GetPosition(this));
            if(canPan&&(panning||(pt-origin).Length>5)){
                panning=true;tipOn=false;over=help="";Cursor=Cursors.ScrollAll;
                mapX=panX-(pt.X-origin.X)/XUnit;mapY=panY-(pt.Y-origin.Y)/YUnit;
                LimitView();InvalidateVisual();return;
            }
            if(dragWho>=0&&(pt-origin).Length>7)drag=true;
            Hover(pt);
        }
        protected override void OnMouseLeave(MouseEventArgs e){if(!IsMouseCaptured)Hover(new Point(-500,-500));}
        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            if(sealStart>=0)return;
            if(e.ChangedButton==MouseButton.Right){
                var hit=Find(Local(e.GetPosition(this)));
                if(dragWho>=0||canPan)CancelDrag();
                else if(screen==""&&hit!=null&&hit.Id.StartsWith("person:"))Do("look:"+hit.Id.Substring(7));
                else Dismiss();
                return;
            }
            if(e.ChangedButton!=MouseButton.Left)return;
            Focus();keyFocus="";tipOn=false;help="";
            origin=Local(e.GetPosition(this));var zone=Find(origin);down=zone==null?"":zone.Id;
            if(down.StartsWith("person:")&&screen=="")dragWho=Int32.Parse(down.Split(':')[1]);
            canPan=OverField(origin)&&caseId<0&&screen==""&&!down.StartsWith("zoom")&&down!="traces"&&down!="lands";
            panX=mapX;panY=mapY;
            CaptureMouse();InvalidateVisual();
        }
        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if(e.ChangedButton!=MouseButton.Left||!IsMouseCaptured)return;
            var p=Local(e.GetPosition(this));var hit=Find(p);string id=hit==null?"":hit.Id;
            int who=dragWho;bool moving=drag,wasPan=panning;string source=down;CancelDrag();
            if(wasPan){Cursor=Cursors.Arrow;return;}
            if(moving)
            {
                if(id.StartsWith("case:")&&game.Free(who)&&S.Plans.Count<2&&game.At(Int32.Parse(id.Split(':')[1]))==null)
                    OpenCase(Int32.Parse(id.Split(':')[1]),who);
                else if(id.StartsWith("person:")){
                    if(game.Move(who,Int32.Parse(id.Split(':')[1]))){Reveal(who);Save();}
                }else if(id.StartsWith("case:"))Tell("Посланник или дело уже заняты.");
            }
            else if(id==source)Do(id);
            InvalidateVisual();
        }
        public void CancelDrag(){canPan=panning=false;dragWho=-1;drag=false;down="";if(IsMouseCaptured)ReleaseMouseCapture();InvalidateVisual();}
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            int n=e.Delta>0?-1:1;
            if(screen==""&&!IsMouseCaptured){
                var p=Local(e.GetPosition(this));
                if(caseId<0&&OverField(p))Magnify(n<0?1.19:1/1.19,p);
                else if(p.Y>=H-Tray)Scroll(n);
            }
            if(screen=="vow"){TurnBook(n);return;}
            if(screen=="company"||screen=="log"||screen=="night"||screen=="town"){
                string target="page:"+(page+n);if(zones.Any(x=>x.Id==target))Do(target);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.Handled=true;
            if(sealStart>=0)return;
            var k=e.Key==Key.System?e.SystemKey:e.Key;
            if(k==Key.Escape){if(dragWho>=0||canPan)CancelDrag();else if(traces&&screen==""){traces=false;InvalidateVisual();}else Dismiss();return;}
            if(k==Key.F11){Fullscreen();return;}
            if(screen==""&&caseId<0&&k==Key.Home){Home();InvalidateVisual();return;}
            if(k==Key.F1&&screen==""){Do("rules");return;}
            if((screen=="town"||screen=="townPrint")&&(k==Key.Left||k==Key.Right)){
                if(!e.IsRepeat)TurnTown(k==Key.Right?1:-1);
                return;
            }
            if(screen=="prologue"&&(k==Key.Left||k==Key.Right)){
                if(!e.IsRepeat)TurnPrologue(k==Key.Right?1:-1);
                return;
            }
            if(k==Key.Enter||k==Key.Space){
                if(!e.IsRepeat){
                    if(keyFocus==""&&(screen=="stable"||screen=="horseshoe"&&S.Horseshoe!=0))Dismiss();
                    else Do(screen=="prologue"&&keyFocus==""?"next":keyFocus);
                }
                return;
            }
            if(k==Key.Left||k==Key.Right)
            {
                int step=k==Key.Right?1:-1;
                if(screen=="vow"){TurnBook(step);return;}
                if(screen==""){
                    int id=keyFocus.StartsWith("person:")?Int32.Parse(keyFocus.Split(':')[1]):selected;
                    var list=game.Roster();if(!list.Contains(id)){Scroll(step);return;}
                    int n=list.IndexOf(id)+step;if(n<0||n>=list.Count)return;
                    if((Keyboard.Modifiers&ModifierKeys.Alt)!=0){game.Move(id,list[n]);Save();}
                    else id=list[n];
                    Reveal(id);keyFocus="person:"+id;InvalidateVisual();return;
                }
            }
            if(k==Key.Tab||k==Key.Down||k==Key.Up||k==Key.Left||k==Key.Right)
            {
                var ids=zones.Where(x=>x.Id!=""&&(x.Id!="close"||x.Area.Width<160)).Select(x=>x.Id).Distinct().ToList();
                if(ids.Count==0)return;
                int dir=(Keyboard.Modifiers&ModifierKeys.Shift)!=0||k==Key.Up||k==Key.Left?-1:1;
                int i=ids.IndexOf(keyFocus);keyFocus=ids[i<0?(dir<0?ids.Count-1:0):(i+ids.Count+dir)%ids.Count];
                InvalidateVisual();return;
            }
            e.Handled=false;
        }
    }
}

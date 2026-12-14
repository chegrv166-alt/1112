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
            new[]{0,0,1,1,2,0,2},new[]{1,2,2,2,0,3,3},new[]{0,2,1,2,0,3,2}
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
                Must(game.Send(a,p,(d+p)%4)&&game.Send(b,q,(d+p+1)%4),"first orders");
                foreach(var start in new[]{new[]{1,1,1,0,0},new[]{100,99,100,99,29},new[]{46,38,77,83,32}}){
                    game.S.Values=start;
                    for(int i=0;i<game.Reports().Count;i++){
                        var f=game.Preview(i);count++;
                        stream.Append(String.Join(",",f.Before)+"|"+String.Join(",",f.Report.Change)+"|"+String.Join(",",f.Values)+"|"+f.End+"\n");
                    }
                }
            }
            using(var sha=SHA256.Create()){
                var result=BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes(stream.ToString()))).Replace("-","").ToLowerInvariant();
                Must(count==3726 && result=="0c53aeea816ad675e5d54a5b4cea093feca2e7dc744c4735e425a024fcb1bda5","Report mismatch "+result);
            }
            Console.WriteLine("OK: {0} report forecasts match the previous campaign.",count);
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
                Must(f.Values.SequenceEqual(game.S.Values),"signed limits");
                Files.Save(game.S,save);
                var resumed=new Game(c);Must(Files.Load(resumed,save)&&resumed.S.Hand.First()==2,"replay");
                game=resumed;game.S.Morning=false;
                if(game.S.D==2)Must(game.Away(1)!=null&&game.Newcomers().SequenceEqual(new[]{4})&&game.See(0).Text.Contains("хлебник"),"flour and bell");
                if(game.S.D==4)Must(game.Newcomers().SequenceEqual(new[]{5})&&game.See(0).Text.Contains("колокол"),"bell keeper");
            }
            Must(game.S.End=="rite"&&game.S.Values[4]==33&&game.Summon()&&!game.Summon(),"winning route");
            Must(Files.Load(new Game(c),save+".bak"),"backup");
            game.Restart();Must(game.Reason(new[]{1,1,1,100,33})=="cult","suspicion");
            Must(game.Reason(new[]{0,1,1,0,33})=="crown","dismissal");
            Must(game.Reason(new[]{1,0,1,0,33})=="church","church");
            Must(game.Reason(new[]{1,1,0,0,33})=="west","war");game.S.D=1;
            Must(game.Reason(new[]{1,1,0,0,33})=="south","south");game.S.D=6;
            Must(game.Reason(new[]{1,1,1,0,32})=="late","time");
            Console.WriteLine("OK: travel, newcomers, saves, branching, victory and all defeats.");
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
            var c=Campaign.Read();Reference(c);Play(c);
            var view=new Board(new Game(c),null);WriteIcon(view.Mark(256));
            view.Demo(args.Contains("--screens"));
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
        void Tap(string id)
        {
            Snapshot(null);
            var area=zones.LastOrDefault(t=>t.Id==id);
            Checks.Must(area!=null,"Missing control "+id+" in "+screen);
            var r=area.Area;var point=new Point(r.X+r.Width/2,r.Y+r.Height/2);
            Checks.Must(Find(point).Id==id,"Covered control "+id);
            Do(id);
        }
        public void Demo(bool capture)
        {
            Snapshot(capture?"Map":null);
            Tap("case:0");if(capture)Snapshot("Order");
            Tap("order:2");Tap("person:2");Tap("send");Tap("person:2");Tap("undo:0");
            Checks.Must(S.Plans.Count==0&&caseId==0&&action==2,"Recall");
            Tap("close");Tap("company");if(capture)Snapshot("People");Tap("close");
            Tap("menu");Tap("rules");if(capture)Snapshot("Rules");Tap("close");Tap("close");
            Tap("vow");Tap("close");
            for(int i=0;i<Checks.Victory.Length;i++){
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
                    Tap("close");Tap("log");if(capture&&S.D==4)Snapshot("Journal");Tap("close");
                    if(S.D==4){
                        Tap("person:5");Tap("case:2");Checks.Must(selected==5,"Luka");
                        if(capture)Snapshot("Recruits",1280,800);Tap("close");
                    }
                }
            }
            Tap("summon");if(capture)Snapshot("Final");
            Tap("reset");Checks.Must(S.D==0&&game.Roster().Count==4,"Restart");
            Console.WriteLine("OK: native game controls, recall, court, six days, summoning, restart.");
        }
    }
}

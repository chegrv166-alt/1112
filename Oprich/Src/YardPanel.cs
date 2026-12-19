using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        string yardFrom="";
        int yardSite,chief,trailIndex;

        void OpenYard()
        {
            if(!game.TreasuryOpen||(screen!=""&&screen!="summary"))return;
            yardFrom=screen;
            int firstBuilt=Array.FindIndex(game.YardHeads(),h=>h>=0);
            PickSite(S.Yard!=null?(int)S.Yard.Site:Math.Max(0,firstBuilt));
            Show("yard");
        }
        void PickSite(int site)
        {
            yardSite=site;trailIndex=0;
            var heads=game.YardHeads();
            int expert=Game.Services[site].Expert;
            chief=heads[site];
            if(S.Yard!=null&&(int)S.Yard.Site==site)chief=S.Yard.Person;
            else if(chief<0&&game.Free(expert)&&!heads.Contains(expert))chief=expert;
        }
        YardOrder Proposed(int head,InquiryOrder[] trails)
        {
            var a=new YardOrder{Site=(Site)yardSite,Person=chief,
                Action=head<0?YardAction.Build:chief==head?YardAction.Serve:YardAction.Replace};
            if(a.Runs(Site.Search)&&trails.Length>0)a.Lead=trails[trailIndex%trails.Length];
            return a;
        }
        void YardCommand(string key,int n)
        {
            switch(key){
                case "ysite":PickSite(n);break;
                case "ychief":chief=n;trailIndex=0;break;
                case "ytrail":trailIndex=n;break;
                case "ycancel":
                    if(game.SetYard(null)){PickSite(yardSite);Save();}
                    break;
                case "yconfirm":
                    var a=Proposed(game.YardHeads()[yardSite],game.YardTrails(chief).ToArray());
                    if(!game.SetYard(a))return;
                    if(selected==chief){
                        selected=game.Roster().Where(game.Free).DefaultIfEmpty(-1).First();
                        if(caseId>=0&&game.At(caseId)==null)action=game.See(caseId).Orders.First(o=>!o.Agent.HasValue).Id;
                    }
                    Save();Show(yardFrom);
                    if(yardFrom=="")Tell(game.YardTitle(a)+"   ·   До печати можно отменить.");
                    break;
            }
        }
        void YardPrint(int site,double x,double y,double w)
        {
            if(!images.ContainsKey("yard0")){
                var sheet=ReadPrint("Yard.png");
                int[] rows={0,421,831,sheet.PixelHeight};
                int width=sheet.PixelWidth/2;
                for(int s=0;s<Game.Services.Length;s++){
                    int row=s/2;
                    var pic=new CroppedBitmap(sheet,new Int32Rect(s%2*width+10,rows[row]+10,width-20,rows[row+1]-rows[row]-20));
                    pic.Freeze();images["yard"+s]=pic;
                }
            }
            g.DrawImage(images["yard"+site],new Rect(x,y,w,w*.65));
        }
        void YardPanel()
        {
            const double w=1240,h=774;
            double x=(W-w)/2,y=(H-h)/2,l=x+34,r=x+711,col=w-745;
            int[] heads=game.YardHeads();
            int built=heads.Count(v=>v>=0);
            Cover(x,y,w,h);
            T("Опричный двор",l,y+27,36,Light,341);
            Cap("Ход "+(S.D+1)+"   ·   Занято мест "+built+" из "+Game.Plots,l+348,y+42,292,2);
            Button("treasury","Казна   ·   "+game.Spendable,x+w-267,y+26,185,44,0,"book");
            PrinterRule(l,y+91,w-68,Edge);
            Line(x+677,y+117,x+677,y+655,Edge);
            for(int i=0;i<Game.Services.Length;i++){
                double a=l+(i%3)*218,b=y+120+(i/3)*228;
                var service=Game.Services[i];
                string id="ysite:"+i;
                bool pick=i==yardSite,pending=S.Yard!=null&&(int)S.Yard.Site==i;
                int head=heads[i];
                Box(a,b,203,211,pick?0x533523:Hot(id)?0x453526:0x2d251c);
                YardPrint(i,a+5,b+5,193);
                if(head<0&&!pick&&!Hot(id))Box(a+5,b+5,193,126,Dark,58);
                Frame(a,b,203,211,pick?Gold:Hot(id)?Paper:Edge,pick?2:1);
                if(pick)Frame(a-4,b-4,211,219,Edge);
                T(service.Name,a+5,b+140,20,pick?Light:Paper,193,1);
                string status=pending?"К печати":head>=0?game.Agent(head).Name:
                    built==Game.Plots?"Нет места":"Постройка · "+service.Price+" серебра";
                T(status,a+6,b+174,15,pending?Gold:head>=0?Good:Muted,191,1,false,true);
                Add(id,a,b,203,211,service.Task);
            }
            Para("Во дворе хватит места для трёх служб. Выбирай с расчётом до июля — сносить постройки некогда.",l,y+588,638,19,Paper,66);
            var serviceHere=Game.Services[yardSite];
            int owner=heads[yardSite];
            T(serviceHere.Name,r,y+115,32,Light,col);
            Cap(serviceHere.Task,r,y+165,col);
            Para(serviceHere.Effect,r,y+198,col,19,Paper,108);
            Line(r,y+311,r+col,y+311,Edge);
            Cap(owner<0?"Кому доверить стройку":"Глава · "+game.Agent(owner).Name,r,y+332,267);
            T("Знаток · "+game.Agent(serviceHere.Expert).Name,r+272,y+330,17,Gold,col-272,2);
            var roster=game.Roster();
            for(int j=0;j<roster.Count;j++){
                int who=roster[j];
                double a=r+j*84,b=y+372;
                string id="ychief:"+who;
                bool pick=chief==who,busy=!game.Free(who),employed=heads.Contains(who)&&who!=owner;
                Portrait(who,a,b,70);
                if(busy||employed)Box(a,b,70,70,Dark,157);
                Frame(a-2,b-2,74,74,pick||Hot(id)?Gold:Edge,pick?2:1);
                if(who==serviceHere.Expert)Diamond(a+62,b+8,5,Terracotta);
                T(game.Agent(who).Name,a-3,b+77,14,pick?Gold:Muted,76,1);
                string note=game.Agent(who).FullName;
                if(employed)note+=" · "+Game.Services[Array.IndexOf(heads,who)].Name;
                if(busy)note+=" · "+(game.Away(who)??"Занят");
                if(S.Yard==null&&(!busy&&!employed||who==owner))Add(id,a,b,70,99,note);
                else Hint(a,b,70,99,note);
            }
            var trails=game.YardTrails(chief).ToArray();
            var proposal=Proposed(owner,trails);
            if(S.Yard!=null){
                Cap("Распоряжение к печати",r,y+489,col);
                T(game.YardTitle(S.Yard),r,y+525,19,Light,col);
                T("Расход из казны · "+Game.YardPrice(S.Yard),r,y+559,17,Paper,col);
                Button("ycancel","Отменить распоряжение",r,y+603,col,54,0,"back");
            }else{
                var block=game.YardBlock(proposal);
                if(proposal.Lead!=null){
                    var f=game.Book.Inquests[proposal.Lead.File];
                    T(f.Title+"   ·   "+(trailIndex+1)+" / "+trails.Length,r,y+486,17,Gold,col);
                    T(f.FindLead(proposal.Lead.Step).Title,r,y+517,18,Light,col-112);
                    if(trails.Length>1){
                        Button("ytrail:"+((trailIndex+trails.Length-1)%trails.Length),"‹",r+col-98,y+505,45,43);
                        Button("ytrail:"+((trailIndex+1)%trails.Length),"›",r+col-45,y+505,45,43);
                    }
                }else {
                    string note=owner<0?"Строитель станет главой со следующего хода.":proposal.Action==YardAction.Replace?
                        "Новый глава вступит в должность со следующего хода.":"Чтобы сменить главу, выбери другого опричника.";
                    Para(note+" Знаток исполняет поручения даром, прочим нужно одно серебро.",r,y+486,col,17,Paper,70);
                }
                if(block!=null)Para(block,r,y+579,col,18,Gold,73);
                else{
                    string label=owner<0?"Строить и назначить":proposal.Action==YardAction.Replace?"Сменить главу":serviceHere.Task;
                    int cost=Game.YardPrice(proposal);
                    T(game.Agent(chief).FullName+"   ·   "+(cost==0?"Без расхода":cost+" серебра"),r,y+568,17,Gold,col);
                    Button("yconfirm",label,r,y+603,col,54,1);
                }
            }
            Line(l,y+682,x+w-34,y+682,Edge);
            Para("На ход — одно распоряжение по двору. Глава занят до печати. В остальные ходы его можно посылать по делам. Обе печати остаются у тебя.",l,y+702,855,17,Paper,55);
            Button("close",yardFrom=="summary"?"К поручениям":"К карте",x+w-278,y+701,244,48,0,"back");
        }
    }
}

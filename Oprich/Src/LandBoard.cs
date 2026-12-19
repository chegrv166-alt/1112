using System;
using System.Linq;

namespace Oprich
{
    sealed partial class Board
    {
        int landZone;
        static int LandColor(int v)
        {
            return v>=Game.LandHold?0xa9bf83:v<=-Game.LandHold?0xed866f:0xc9a66c;
        }
        static string LandStanding(int v)
        {
            return v>=Game.LandHold?"Твоя опора":v<=-Game.LandHold?"Управа закрепилась":
                v>0?"Склоняются к тебе":v<0?"Склоняются к управе":"Никто не держит";
        }
        void LandPanel()
        {
            var today=game.LandAt(S.D);var next=game.LandTonight();
            int target=game.LandPressure(S.D);
            bool active=game.LandActive(S.D)||S.Posting!=null||game.Running(Site.Guard);
            double w=1090,h=735,x=(W-w)*.5,y=(H-h)*.5,l=x+36,r=x+566;
            Cover(x,y,w,h);
            Cap("Грамоты и поручители  ·  Ход "+(S.D+1),l,y+27,460);
            T("Борьба за земли",l,y+54,37,Light,500);
            T("Опора после печати: "+next.Count(v=>v>=Game.LandHold)+" из "+Game.LandGoal,
                r,y+62,20,Gold,w-625,2);
            Para(game.Running(Site.Guard)?"Караул перехватит грамоты. Власть укрепится в округе «"+game.RegionName(target)+"».":"Земская управа разошлёт грамоты в этот округ: "+game.RegionName(target)+". Посланник там сорвёт рассылку.",l,y+114,w-100,18,Paper,48);
            Line(l,y+170,x+w-36,y+170,Edge);
            for(int i=0;i<game.RegionCount;i++){
                double yy=y+192+i*82;
                string id="landzone:"+i;
                Box(l,yy,491,72,i==landZone?0x483622:Hot(id)?0x392c22:0x2a231b);
                Frame(l,yy,491,72,i==landZone?Gold:Edge,1);
                if(i==landZone)Box(l,yy,4,72,Gold);
                T(game.RegionName(i),l+14,yy+7,20,Light,292);
                T(game.RegionHubs(i),l+14,yy+35,15,Paper,285);
                T(LandStanding(today[i]),l+295,yy+9,15,LandColor(today[i]),183,2);
                T(!active?(i==target?"Готовят грамоты":""):"Итог: "+LandStanding(next[i]),l+262,yy+39,15,LandColor(next[i]),216,2);
                Add(id,l,yy,491,72,"Открыть округ: "+game.RegionName(i));
            }
            Cap("Послать поручителя",r,y+192,465);
            T(game.RegionName(landZone),r,y+224,24,Light,470);
            Para("Одно назначение за ход. Печать не тратится, но опричник будет занят до конца срока.",r,y+264,470,17,Paper,55);
            if(S.Posting!=null){
                T(game.Agent(S.Posting.Person).Name+" уже назначен: "+game.RegionName(S.Posting.Region),r,y+330,16,Gold,470);
                Button("landcancel","Отозвать поручителя",r,y+550,470,45);
            }else T("Посланник не назначен",r,y+330,16,Muted,470);
            var ids=game.Roster();
            for(int i=0;i<ids.Count;i++){
                int who=ids[i];double xx=r+(i%2)*237,yy=y+363+(i/2)*58;
                if(game.CanPost(who)){
                    bool owns=game.OnLandDuty(who)&&S.Posting.Region==landZone;
                    Button("landpost:"+who,game.Agent(who).Name+(owns?"  ·  здесь":""),xx,yy,223,46,owns?1:0);
                }else{
                    Box(xx,yy,223,46,0x211c16);
                    T(game.Agent(who).Name+"  ·  недоступен",xx+6,yy+12,16,Muted,210,1);
                }
            }
            Line(l,y+617,x+w-36,y+617,Edge);
            Para("Милость укрепляет округ, кара и обряд отдают его управе. В округе-опоре обряд привлекает меньше внимания. Удержи четыре округа к концу четырнадцатого хода, чтобы оставить книгу закрытой.",l,y+631,782,17,Paper,64);
            Button("close","К карте",x+w-193,y+650,157,48,1);
        }
    }
}

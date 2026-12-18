using System;
using System.Linq;

namespace Oprich
{
    sealed partial class Board
    {
        void TrainingPanel()
        {
            var ids=game.Roster();
            if(!ids.Contains(inspected))inspected=ids[0];
            int who=inspected,done=game.Assignments(who);
            var a=game.Agent(who);var path=game.Path(who);
            double w=1080,h=724,x=(W-w)*.5,y=(H-h)*.5,l=x+34,r=x+430,span=w-464;
            Cover(x,y,w,h);
            Cap("Опричный двор   ·   Служба",l,y+24,350);
            T("Чины опричников",l,y+49,36,Light,385);
            Para("Считаются только поручения, скреплённые печатью. Поручительство за землю в чин не идёт.",l,y+103,360,16,Paper,53);
            for(int i=0;i<ids.Count;i++){
                int id=ids[i],n=game.Assignments(id);
                bool pick=id==who;
                double ry=y+169+i*69;
                string cmd="inspect:"+id;
                Box(l,ry,360,63,pick?0x493622:Hot(cmd)?0x392c22:0x282118);
                Frame(l,ry,360,63,pick?Gold:Edge);
                Portrait(id,l+8,ry+7,49);
                T(game.Agent(id).FullName,l+68,ry+6,18,Light,238);
                T((game.OnLeave(id)?"Отпущен":Game.GradeName(n))+"  ·  "+n+" дел",l+68,ry+33,15,pick?Gold:Muted,270);
                Add(cmd,l,ry,360,63,"Чин: "+Game.GradeName(n));
            }
            Button("close","К опричникам",l,y+h-74,360,46,1);
            Line(x+408,y+23,x+408,y+h-25,Edge);
            Cap(a.Address,r,y+26,span);
            T(Game.GradeName(done),r,y+52,30,Light,span-130);
            T(done+" / 12 дел",r+span-134,y+63,19,Gold,134,2);
            double size=(span-33)/12;
            for(int i=0;i<12;i++){
                double px=r+i*(size+3);
                Box(px,y+102,size,14,i<done?i>=8?0xc88953:Gold:0x362b21);
                if(i==3||i==7||i==11)Frame(px,y+102,size,14,Gold);
            }
            int next=done<4?4:done<8?8:done<12?12:0;
            T(next>0?"До следующего чина: "+(next-done):"Старший чин получен",r,y+128,17,Paper,span);
            RankRow(r,y+176,span,"4 дела   ·   Бывалый","+2: "+TrainingStat(path.Primary)+".",done>=Game.Experienced);
            RankRow(r,y+262,span,"8 дел   ·   Отличившийся",
                "Ещё +2 к профилю. Личный приказ: «"+path.Name+"». Выбери этого опричника в подходящем деле.",done>=Game.Distinction);
            RankRow(r,y+358,span,"12 дел   ·   Старший",
                "Отпусти его на один ход, чтобы со следующего получить +3 к одному из двух навыков.",done>=Game.Veteran);
            var paid=game.Patronage(who);
            if(paid!=null){
                T("Пожалование получено: +3 · "+TrainingStat(paid.Track==0?path.Primary:path.Secondary),r,y+469,20,Gold,span);
            }else if(done>=Game.Veteran){
                Para(path.Request,r,y+455,span,17,Paper,57);
                if(game.CanLeave(who)){
                    double bw=(span-12)*.5;
                    for(int i=0;i<2;i++){
                        string cmd="grant:"+i;
                        var stat=i==0?path.Primary:path.Secondary;
                        Button(cmd,"+3 · "+TrainingStat(stat),r+i*(bw+12),y+516,bw,49,
                            game.OnLeave(who)&&S.Leave.Track==i?1:0);
                    }
                    T("Не займёт печать. В этот ход не сможет принять приказ или стать поручителем.",
                        r,y+579,15,Paper,span);
                    if(game.OnLeave(who))Button("grantcancel","Отменить отпуск до печати",r,y+621,span,48);
                    else if(S.Leave!=null)T("Новое решение отменит отпуск, назначенный другому.",r,y+625,16,Gold,span);
                }else T(game.FinalTurn?"На последнем ходу уже не получить пожалование.":"Нужен свободный опричник и люди на оставшиеся поручения.",r,y+525,17,Muted,span);
            }else{
                Cap("На службе сейчас",r,y+487,span);
                T(Benefit(a),r,y+522,20,Gold,span);
            }
        }
        static string TrainingStat(int stat) { return stat==3?"Скрытность":Stats[stat]; }
        void RankRow(double x,double y,double w,string title,string description,bool unlocked)
        {
            Line(x,y,x+w,y,Edge);
            Icon(unlocked?"done":"seal",x+3,y+15,24,unlocked?Gold:Muted);
            T(title,x+37,y+12,21,unlocked?Light:Muted,w-40);
            Para(description,x+37,y+42,w-45,17,unlocked?Paper:Muted,51);
        }
    }
}

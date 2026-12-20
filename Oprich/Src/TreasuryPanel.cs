using System;
using System.Linq;

namespace Oprich
{
    sealed partial class Board
    {
        static string SilverLabel(int n) { return (n>=0?"+":"−")+Math.Abs(n)+" серебра"; }
        void TreasuryPanel()
        {
            double w=874,h=665,x=(W-w)*.5,y=(H-h)*.5,l=x+36,r=x+438,span=w-474;
            Cover(x,y,w,h);
            Cap("Опричный двор   ·   Ход "+(S.D+1),l,y+24,390);
            T("Казна опричнины",l,y+51,35,Light,390);
            var bill=game.TreasuryTonight();
            if(bill==null){Button("close","Назад",l,y+h-76,150,46);return;}
            MoneyRow(l,y+112,330,"Серебро в сундуке",bill.Opening,Gold);
            MoneyRow(l,y+158,330,"Все расходы до жалованья",-bill.Spent,Paper,true);
            MoneyRow(l,y+204,330,"Можно потратить ещё",game.Spendable,Good);
            MoneyRow(l,y+250,330,"К выдаче на жалованье",bill.Wages,bill.Wages<Game.WagesDue?Red:Gold);
            Line(l,y+305,l+330,y+305,Edge);
            Cap("Сначала выплачивается жалованье",l,y+331,330);
            Para("Затем в сундук кладут поступления. Выручкой за этот ход нельзя расплатиться по уже выданному приказу.",l,y+355,330,17,Paper,81);
            var incoming=S.Plans.Select(gamePlan=>new { Name=game.Town(gamePlan.Case).Name, Amount=game.Chosen(gamePlan).Silver })
                .Where(e=>e.Amount>0).Select(e=>e.Name+" +"+e.Amount).ToList();
            var local=game.LocalPick();
            if(local!=null&&local.Silver>0)incoming.Add(game.Book.Towns[game.Local(S.Writ.Zone).Town].Name+" +"+local.Silver);
            if(game.YardIncome>0)incoming.Add("Амбар +"+game.YardIncome);
            if(game.InquirySilver>0)incoming.Add("Сыск +"+game.InquirySilver);
            var spending=new System.Collections.Generic.List<string>();
            if(game.HuntCost!=0)spending.Add("Приманка −1");
            if(S.Memorial!=0)spending.Add("Помин −1");
            if(game.InquirySilver<0)spending.Add("Сыск −"+(-game.InquirySilver));
            if(Game.YardPrice(S.Yard)>0)spending.Add("Двор −"+Game.YardPrice(S.Yard));
            T(String.Join("   ·   ",spending),l,y+308,15,Gold,330);
            if(incoming.Count>0){
                Cap("Назначенные поступления",l,y+421,330);
                T(String.Join("  ·  ",incoming),l,y+450,16,Gold,330);
            }
            Line(x+408,y+108,x+408,y+487,Edge);
            Cap(game.FinalTurn?"После последней печати":"К началу следующего хода",r,y+110,span);
            MoneyRow(r,y+157,span,"Сборы и изъятия",bill.Collection,Good,true);
            MoneyRow(r,y+203,span,"Государево пожалование",bill.Grant,Good,true);
            MoneyRow(r,y+249,span,"Помощь округов",bill.Lands,Good,true);
            MoneyRow(r,y+311,span,"Остаток",bill.Closing,Gold);
            Para("Каждый округ-опора даёт единицу серебра, всего не больше двух. В последнем ходу новых поступлений от двора и округов нет.",r,y+376,span,16,Paper,90);
            Line(l,y+489,r+span,y+489,Edge);
            string warning=bill.Wages<Game.WagesDue?
                "Жалованья не хватит. Войско ослабнет. Если есть свободный опричник, один из них займётся жалованьем в следующем ходу.":
                "На жалованье нужно "+Game.WagesDue+". Резерв можно открыть, но поступления сегодняшнего хода не пойдут на эту выплату.";
            Para(warning,l,y+512,w-72,18,bill.Wages<Game.WagesDue?Red:Paper,58);
            Button("close","Назад",l,y+h-76,143,46,1);
            if(!S.Morning&&S.End==""){
                if(!S.BreakReserve)Button("reserve","Открыть резерв жалованья",r,y+h-76,span,46);
                else if(bill.Wages==Game.WagesDue)Button("reserve","Восстановить резерв",r,y+h-76,span,46);
                else T("Резерв уже обещан. Сначала отмени один из расходов.",r,y+h-63,16,Gold,span);
            }
        }
        void MoneyRow(double x,double y,double w,string label,int n,int color,bool signed=false)
        {
            T(label,x,y,18,Paper,w-80);
            T(signed?(n==0?"—":(n>0?"+":"−")+Math.Abs(n)):n.ToString(),x+w-75,y-3,23,color,75,2,true);
            Line(x,y+30,x+w,y+30,Edge);
        }
    }
}

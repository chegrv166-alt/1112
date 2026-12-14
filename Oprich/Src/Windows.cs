using System;
using System.Linq;
using System.Windows;

namespace Oprich
{
    sealed partial class Board
    {
        void Pager(double x,double y,double w,int count)
        {
            if(count<=1)return;
            if(page>0)Button("page:"+(page-1),"Назад",x,y,104,39);
            T((page+1)+"  /  "+count,x+112,y+8,17,Muted,w-224,1);
            if(page+1<count)Button("page:"+(page+1),"Далее",x+w-104,y,104,39);
        }
        void Night()
        {
            var night=S.History.Last();var people=game.Newcomers();
            bool addition=people.Count>0;
            double w=716,h=addition?778:624,x=(W-w)/2,y=(H-h)/2,l=x+33,span=w-66;
            Cover(x,y,w,h,false);
            Pic("scene4",x+5,y+5,w-10,134,.43);
            Wash(x+5,y+65,w-10,75,Dark,Dark,0,255);
            Cap("Ночь "+S.D+"   ·   "+night.Title,l,y+146,span);
            T("После доклада",l,y+177,33);
            Para(night.Text,l,y+228,span,20,Light,81);
            int n=night.Delta[4];
            if(n>0){
                Box(l,y+310,span,70,0x52251c,143);Box(l,y+310,3,70,0xcc583a);
                Icon("blood",l+15,y+330,25,Red);
                Para("В чёрной книге ещё "+n+" "+Word(n,"имя","имени","имён")+". "+game.Book.Whispers[S.D-1],l+54,y+320,span-68,17,Paper,52);
            }
            Totals(l,y+395,span,S.Values);
            if(addition)
            {
                var a=game.Agent(people[page]);
                Line(l,y+483,l+span,y+483,Edge);
                Pic("face"+a.Id,l,y+499,100,116,.36);
                Frame(l,y+499,100,116,Gold);Cap("Пополнение",l+120,y+493);
                T(a.Name+"  ·  "+a.Role,l+120,y+519,22,Light,310);
                Values(a.Bonus,l+435,y+522,span-435,true);
                Para(game.Welcome(a),l+120,y+555,span-127,17,Paper,71);
                if(people.Count>1)Pager(l+275,y+486,span-275,people.Count);
            }
            double yy=y+h-132;
            Line(l,yy,l+span,yy,Edge);
            T("Царь ждёт вестей из "+game.Town(game.Day.Want).From,l,yy+15,18,Gold,385);
            T("Война   ·   "+game.Day.Front,l+385,yy+16,16,Muted,170,2);
            Values(game.War(),l+558,yy+15,span-558,true,16);
            Button("close","День "+(S.D+1),l,yy+57,span,51,1,"sun");
        }
        void End()
        {
            bool rite=S.End=="rite",win=S.End=="win";
            Ending story=game.Book.Endings.FirstOrDefault(e=>e.Key==S.End);
            double w=710,h=652,x=(W-w)/2,y=(H-h)/2,l=x+35,span=w-70;
            Cover(x,y,w,h,false);
            Pic("scene"+(rite?5:story.Art),x+5,y+5,w-10,243);
            Wash(x+5,y+153,w-10,96,Dark,Dark,0,255);
            Cap(rite?"Чёрная книга заполнена":(win?"Обет исполнен":"Поражение")+"   ·   день "+(S.D+1),l,y+253);
            T(rite?"Тридцать третье имя":story.Title,l,y+287,36,Light,span);
            string body=rite?"В опричной книге стоит царская печать. В тайной — "+S.Values[4]+" "+Word(S.Values[4],"имя","имени","имён")+
                ". Вода в чернильнице идёт кругами. Из-подо льда кто-то ждёт твоего последнего слова.":story.Text;
            Para(body,l,y+350,span,20,Paper,97);
            Totals(l,y+469,span,S.Values);
            if(rite)Button("summon","Призвать Спящего",l,y+570,span,55,2,"rite");
            else{
                Button("log","Летопись",l,y+570,177,55,0,"book");
                Button("survey","Все земли",l+188,y+570,179,55,0,"pin");
                Button("reset","Новая партия",l+378,y+570,span-378,55,1);
            }
        }
        void Company()
        {
            const int per=4;
            var ids=game.Roster();int pages=(ids.Count+per-1)/per;
            double w=765,h=pages>1?753:705,x=(W-w)/2,y=(H-h)/2,l=x+34,span=w-68;
            Cover(x,y,w,h);Cap("На службе   ·   День "+(S.D+1),l,y+25);
            T("Опричники",l,y+55,33);T("Нажми на имя, чтобы выбрать исполнителя",l+257,y+68,16,Muted,span-257,2,false,true);
            int row=0;
            foreach(int id in ids.Skip(page*per).Take(per)){
                double yy=y+112+row++*142;
                var a=game.Agent(id);var p=game.Job(id);
                string key="person:"+id,away=game.Away(id);
                if(Hot(key))Box(l,yy,span,138,Edge,83);
                Pic("face"+id,l+4,yy+10,100,116,.32);
                Frame(l+4,yy+10,100,116,Edge);Line(l,yy-2,l+span,yy-2,Edge);
                T(a.Name+"   ·   "+a.Role,l+128,yy+11,23,Gold,352);
                Values(a.Bonus,l+487,yy+15,span-499,true);
                Para(a.Bio,l+128,yy+49,span-146,17.5,Paper,53);
                string status=away!=null?away+"   ·   Вернётся к утру":p==null?"Можно отправить":"Поручение   ·   "+game.Town(p.Case).Name;
                T(status,l+128,yy+104,16,p==null&&away==null?Good:Muted,span-135,0,false,true);
                if(away==null)Add(key,l,yy,span,136);
            }
            Pager(l,y+h-65,span,pages);
        }
        void Journal()
        {
            int count=S.History.Count;
            double w=735,h=count==0?322:766,x=(W-w)/2,y=(H-h)/2,l=x+34,span=w-68;
            Cover(x,y,w,h);Cap("Зима 1569 года",l,y+26);T("Летопись",l,y+56,34);
            if(count==0)
            {
                Para("Писец оставил первую страницу пустой. Вечером сюда попадут твои приказы, слова царю и его ответ.",l,y+124,span,20);
                Button("close","Закрыть",l,y+h-86,span,54,1);
                return;
            }
            int d=count-1-page;var e=S.History[d];var day=game.Book.Days[d];
            T("День "+(d+1),l+306,y+66,22,Gold,span-306,2);
            double yy=y+117;
            for(int i=0;i<3;i++)
            {
                var p=e.Plans.FirstOrDefault(t=>t.Case==i);
                var c=game.See(i,d);
                Line(l,yy,l+span,yy,Edge);
                T(game.Town(i,d).Name+"   ·   "+(p==null?"Без приказа":game.Agent(p.Person).Name),l,yy+10,19,Gold,315);
                T(p==null?c.Name:c.Orders[p.Action].Name,l,yy+39,17,Paper,327);
                Values(p==null?c.Omit:Game.Sum(c.Orders[p.Action].Cost,game.Agent(p.Person).Bonus),l+335,yy+26,span-335,true,16);
                yy+=73;
            }
            Line(l,yy,l+span,yy,Edge);
            T("Война   ·   "+day.Front,l,yy+12,17,Muted);Values(new[]{0,0,-day.Drain,0,0},l+466,yy+11,span-466,true);
            if(e.Writ!=null){
                var local=game.Local(e.Writ.Zone,d);var pick=local.Choices[e.Writ.Choice];
                yy+=41;
                T(game.Book.Towns[local.Town].Name+"  ·  "+pick.Text,l,yy+11,17,Gold,417);
                Values(pick.Cost,l+429,yy+11,span-429,true,16);
            }
            Cap(e.Title,l,yy+55);Para(e.Text,l,yy+88,span,19,Paper,86);
            Totals(l,yy+186,span,e.Values,e.Delta);
            if(count>1)Pager(l,y+h-67,span,count);else Button("close","Закрыть",l,y+h-71,span,46);
        }
        void Vow()
        {
            double w=664,h=640,x=(W-w)/2,y=(H-h)/2,l=x+33,span=w-66;
            Cover(x,y,w,h,false);
            Pic("scene5",x+5,y+5,w-10,189);Wash(x+5,y+100,w-10,96,Dark,Dark,0,255);
            Box(x+w-56,y+10,42,42,Dark,210);IconButton("close","close",x+w-56,y+10,"Закрыть");
            Cap("Чёрная книга",l,y+203);T("Обет Спящему",l,y+236,34);
            Para("«В опричной книге пиши, что царству возвращён покой. В моей пиши имена. На тридцать третьем имени сведи нас под лёд».",l,y+293,span,21,Light,107);
            T(S.Values[4]+" из "+game.Book.Goal,l,y+405,22,Red);
            double step=(span-132)/game.Book.Goal;
            for(int i=0;i<game.Book.Goal;i++)Diamond(l+128+step*i,y+418,Math.Min(5,step*.41),i<S.Values[4]?Red:Edge);
            int extra=S.Plans.Sum(p=>game.Impact(p)[4])+game.LocalChange()[4];
            Para("Собери 33 жертвы до конца седьмого дня. Для обряда выбирай третий приказ в деле. "+(extra>0?"Сегодня в книгу добавится ещё "+extra+" "+Word(extra,"имя","имени","имён")+".":"Не дай подозрению достичь 100."),l,y+464,span,18,Paper,75);
            Button("close","Скрыть книгу",l,y+556,span,55,1,"book");
        }
        void Rules()
        {
            double w=814,h=742,x=(W-w)/2,y=(H-h)/2,l=x+36,span=w-72;
            Cover(x,y,w,h);Cap("Тайный приказ   ·   Январь 1569",l,y+29);T("Две книги",l,y+62,33);
            Para("Ты глава опричнины. Убеди Ивана, что жестокость принесла порядок. Втайне собери 33 жертвы для Спящего за семь дней.",l,y+120,span,21,Light,75);
            Cap("Днём",l,y+212);
            Para("Латунные знаки отмечают три дела. Выбери приказ и карту помощника, нажми «Отправить». Третий приказ даёт жертвы. Флажки отмечают местные дела опричнины и земщины. Для одного из них можно дать отдельное распоряжение без посланника.",l,y+244,span,18,Paper,104);
            Cap("Вечером",l,y+356);
            Para("До печати приказы можно отозвать. «До» учитывает войну, оба поручения, брошенное дело и местный выбор. «Ответ» добавляет цену слов. Утром открой «Следы решений» и нажми на город, чтобы прочесть его летопись.",l,y+385,span,18,Paper,102);
            Para("Если доверие царя, поддержка церкви или сила войска упадут до нуля, ты проиграешь. При 100 пунктах подозрения культ раскроют даже в ночь обряда.",l,y+494,span,18,Bad,80);
            Line(l,y+583,l+span,y+583,Edge);
            Para("Тяни карту мышью, меняй масштаб колёсиком. Home вернёт к Москве. Esc или правая кнопка закрывают окно. F11 включает полный экран. Ход сохраняется автоматически.",l,y+601,span,16,Muted,60,true);
            Button("close","Понятно",l,y+h-75,span,48,1);
        }
        void Menu()
        {
            bool reset=screen=="restart";
            double w=548,h=reset?307:614,x=(W-w)/2,y=(H-h)/2,l=x+34,span=w-68;
            Cover(x,y,w,h);
            if(reset){
                T("Начать заново?",l,y+39,31);
                Para("Текущая партия и летопись будут заменены новой игрой.",l,y+108,span,20);
                Button("close","Назад",l,y+214,160,52);
                Button("reset","Начать заново",l+173,y+214,span-173,52,2);return;
            }
            Icon("logo",x+w/2-127,y+37,254);Cap("Зима 1569 года",l,y+124,span,1);
            var ids=new[]{"close","rules","sound","full","restart","quit"};
            var titles=new[]{"К игре","Как играть",S.Muted?"Звук выключен":"Звук включён",full?"Играть в окне":"На весь экран   ·   F11","Начать заново","Выйти из игры"};
            for(int r=0;r<ids.Length;r++)Button(ids[r],titles[r],l,y+177+61*r,span,51,r==0?1:0);
            T("Автосохранение   ·   Версия 0.5",l,y+h-48,16,Muted,span,1,false,true);
        }
    }
}

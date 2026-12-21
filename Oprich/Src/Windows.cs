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
        void Prologue()
        {
            var chapters=game.Book.Prologue;
            var part=chapters[page];
            bool last=page==chapters.Length-1, replay=S.Intro==0;
            double w=1020,h=782,x=(W-w)/2,y=(H-h)/2,l=x+58,span=w-116;
            Haze(W/2,H/2,w*.82,h*.83,0x542713,140);
            Panel(x,y,w,h);
            Pic("scene"+part.Art,x+6,y+6,w-12,337,.46);
            Wash(x+6,y+234,w-12,110,0x211c16,0x211c16,0,255);

            Cap("Пролог   ·   "+part.Caption,l,y+352,span-128);
            for(int i=0;i<chapters.Length;i++)
                Diamond(l+span-8-(chapters.Length-i-1)*23,y+361,i==page?6:4,i==page?Gold:Edge);
            T(part.Title,l,y+381,38,Light,span);
            Line(l,y+441,l+span,y+441,Edge);
            Para(part.Text,l,y+462,span,22,Paper,127);
            Box(l,y+606,3,65,0xac3622);
            Para(part.Last.Replace("{goal}",game.Book.Goal.ToString()),l+22,y+605,span-22,22,Light,67);

            double by=y+695;
            if(!last)Button("close",replay?"В меню":"Пропустить",l,by,151,53);
            if(page>0)Button("back","Назад",l+span-439,by,154,53);
            Button("next",last?(replay?"В меню":"Начать первый ход"):"Далее",l+span-270,by,270,53,2,last&&!replay?"sun":"book");
        }

        void Night()
        {
            var night=S.History.Last();var people=game.Newcomers();
            bool addition=people.Count>0;
            double w=716,h=(addition?778:624)+(night.Yard==null?0:34),x=(W-w)/2,y=(H-h)/2,l=x+33,span=w-66;
            Cover(x,y,w,h,false);
            Pic("scene4",x+5,y+5,w-10,134,.43);
            Wash(x+5,y+65,w-10,75,Dark,Dark,0,255);
            if(game.HuntKnown&&(game.HuntOpen||night.Hunt!=null||!game.HuntLog().Closed))
                Button("treason",HuntNotice()+"   ·   Седьмой список   ›",l,y+78,span,48,0,"eye");
            Cap("После печати   ·   "+night.Title,l,y+146,span);
            T("После доклада",l,y+177,33);
            if(!String.IsNullOrEmpty(night.Account))Button("log","Приписка дьяка  ›",l+span-244,y+174,244,42,0,"book");
            Para(night.Text,l,y+228,span,20,Light,81);
            var records=game.DeadPages(false);
            var arrival=records.FirstOrDefault(a=>a.Fresh);
            var prayer=records.FirstOrDefault(a=>a.Contains(night.Memorial));
            int added=night.Delta[4];
            if(arrival!=null||prayer!=null||added>0){
                string heading=arrival!=null?game.Book.Towns[arrival.Town].Name+"  ·  "+arrival.Title:
                    prayer!=null?"Помянули  ·  "+prayer.At(night.Memorial).Name:
                    "В книгу внесли  ·  "+game.NameAt(night.Values[4]-added+1);
                string story=arrival!=null?arrival.Roll.Echo:prayer!=null?prayer.Roll.Peace:game.Book.Whispers[S.D-1];
                Box(l,y+310,span,79,0x52251c,143);Box(l,y+310,3,79,0xcc583a);
                T(heading,l+15,y+314,17,Gold,span-164,0,true);
                if(added>0){
                    T("В книге   +"+added+"   ›",l+span-152,y+313,17,Hot("vow")?Light:Gold,137,2);
                    Add("vow",l+span-153,y+310,153,25,"Прочесть новые имена");
                }
                Para(story,l+15,y+337,span-29,16,Paper,49);
                Add(arrival!=null?"arrival":prayer!=null?"echoes":"vow",l,y+336,span,53,"Открыть запись в Книге мёртвых");
            }
            Totals(l,y+395,span,S.Values);
            var promoted=night.Plans.Select(p=>p.Person)
                .Where(id=>new[]{Game.Experienced,Game.Distinction,Game.Veteran}.Contains(game.Assignments(id)))
                .Select(id=>game.Agent(id).Name+" · "+Game.GradeName(game.Assignments(id))).ToArray();
            if(S.D+1==Game.LandUnlock){
                T("Открылась «Борьба за земли»",l,y+458,17,Gold,span);
            }else if(night.Bill!=null&&night.Bill.Wages<Game.WagesDue){
                int who=game.CollectingOfficer();
                T(who<0?"Жалованье выдано не полностью":game.Agent(who).Name+" займётся жалованьем",l,y+458,17,Red,span);
            }else if(promoted.Length>0){
                T(String.Join("   /   ",promoted),l,y+458,17,Gold,span);
            }else if(night.Leave!=null){
                T(game.Agent(night.Leave.Person).Name+" вернулся с пожалованием",l,y+458,17,Gold,span);
            }else if(game.LandActive(S.D)){
                int count=game.LandAt(S.D).Count(v=>v>=Game.LandHold);
                T("Поручители  ·  Округов в опоре: "+count+" из "+Game.LandGoal,l,y+458,17,Gold,span);
            }
            if(addition)
            {
                var a=game.Agent(people[page]);
                Line(l,y+483,l+span,y+483,Edge);
                Portrait(a.Id,l,y+499,116);
                Cap("В опричном дворе",l+134,y+492);
                T(a.Address,l+134,y+519,22,Light,299);
                Values(game.OfficerBonus(a.Id),l+435,y+522,span-435,true);
                Para(game.Welcome(a),l+134,y+555,span-140,17,Paper,73);
                if(people.Count>1)Pager(l+275,y+486,span-275,people.Count);
            }
            double yy=y+h-132;
            if(night.Yard!=null){
                var a=night.Yard;var service=Game.Services[(int)a.Site];
                string newsText=a.Action==YardAction.Serve?service.Account:
                    service.Name+"   ·   "+game.Agent(a.Person).FullName+" принял службу.";
                T(newsText,l,yy-28,16,Good,span);
            }
            Line(l,yy,l+span,yy,Edge);
            T("Царь ждёт вестей из "+game.Town(game.Day.Want).From,l,yy+15,18,Gold,385);
            T("Война   ·   "+game.Day.Front,l+385,yy+16,16,Muted,170,2);
            Values(game.War(),l+558,yy+15,span-558,true,16);
            var news=LatestDispatch();
            bool follow=arrival!=null||prayer!=null;
            double offset=0;
            if(news!=null){
                string note=news.Dates.Contains(S.History.Count)?"Новая улика":news.EchoArrived?"Поздняя весть":news.Expired?"Срок истёк":news.Verdict!=null?"Приговор":"Новое дело";
                offset=follow?226:286;
                Button("inquests","Сыск · "+note,l,yy+57,offset-12,51,0,"eye");
            }
            if(follow){
                int quantity=records.Count(a=>a.Fresh);
                string note=prayer!=null?"Помин по имени":quantity==1?"Весть в книге":"Вестей в книге · "+quantity;
                double space=news==null?322:242;
                Button("echoes",note,l+offset,yy+57,space-12,51,0,"book");
                offset+=space;
            }
            Button("close",game.PendingHorseshoe?"Впустить Марфу с Арбата":"Ход "+(S.D+1),l+offset,yy+57,span-offset,51,1,"sun");
        }
        void End()
        {
            bool rite=S.End=="rite",win=S.End=="win"||S.End==Game.LandEnding;
            Ending story=game.Book.Endings.FirstOrDefault(e=>e.Key==S.End);
            double w=710,h=714,x=(W-w)/2,y=(H-h)/2,l=x+35,span=w-70;
            Cover(x,y,w,h,false);
            Pic("scene"+(rite?5:story.Art),x+5,y+5,w-10,243);
            Wash(x+5,y+153,w-10,96,Dark,Dark,0,255);
            if(game.HuntKnown)Button("treason","Дело об измене   ·   "+game.BetrayalName(),l,y+188,span,47,0,"eye");
            Cap(rite?"Чёрная книга заполнена":(win?(S.End==Game.LandEnding?"Книга закрыта":"Обет исполнен"):"Поражение")+"   ·   ход "+(S.D+1),l,y+253);
            T(rite?"Тридцать третье имя":story.Title,l,y+287,36,Light,span);
            string body=rite?"Иван скрепил доклад печатью. Чёрная книга полна. На тридцать третьей строке — "+game.NameAt(game.Book.Goal)+". Подо льдом стихли все голоса. Теперь твоя очередь говорить.":story.Text;
            Para(body,l,y+350,span,20,Paper,97);
            Totals(l,y+469,span,S.Values);
            var files=game.Dossiers().ToArray();
            if(files.Length>0)Button("inquests","Архив сыска   ·   "+game.InquiryEpilogue(),l,y+557,span-248,49,0,"eye");
            Button("vow","Книга мёртвых",l+span-236,y+557,236,49,0,"book");
            if(rite)Button("summon","Призвать Спящего",l,y+626,span,55,2,"rite");
            else{
                Button("log","Летопись",l,y+626,177,55,0,"book");
                Button("survey","Все земли",l+188,y+626,179,55,0,"pin");
                Button("reset","Новая партия",l+378,y+626,span-378,55,1);
            }
        }
        void Journal()
        {
            int count=S.History.Count;
            double w=735,h=count==0?322:766,x=(W-w)/2,y=(H-h)/2,l=x+34,span=w-68;
            Cover(x,y,w,h);Cap(CalendarDate.Full,l,y+26);T("Летопись",l,y+56,34);
            if(count==0)
            {
                Para("Писец оставил первую страницу пустой. После печати сюда попадут твои приказы, слова царю и его ответ.",l,y+124,span,20);
                Button("close","Закрыть",l,y+h-86,span,54,1);
                return;
            }
            int d=count-1-page;var e=S.History[d];var day=game.Book.Days[d];
            Button("remember","Савва и Марфа",l+196,y+55,207,42,0,"book");
            if(e.Delta[4]>0||e.Memorial!=0)Button("vow",e.Memorial!=0?"Помин · "+game.NameAt(e.Memorial):"Книга мёртвых",l+329,y+11,286,37,0,"blood");
            T("Ход "+(d+1)+"  ·  "+CalendarDate.Range(d),l+415,y+66,20,Gold,span-415,2);
            double yy=y+117;
            for(int i=0;i<3;i++)
            {
                var p=e.Plans.FirstOrDefault(t=>t.Case==i);
                var c=game.See(i,d);
                Line(l,yy,l+span,yy,Edge);
                T(game.Town(i,d).Name+"   ·   "+(p==null?game.NoOrder(i,d):game.Agent(p.Person).Name),l,yy+10,19,Gold,315);
                T(p==null?c.Name:game.Chosen(p,d).Name,l,yy+39,17,Paper,327);
                Values(p==null?game.Unsent(i,d):game.Impact(p,d),l+335,yy+26,span-335,true,16);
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
            Cap(e.Title,l,yy+55,span-220);
            T("Слова под печатью  ›",l+span-214,yy+52,18,Hot("record")?Light:Gold,214,2);
            Add("record",l+span-218,yy+44,218,36,"Прочесть свой доклад и приписку дьяка");
            Para(e.Text,l,yy+85,span,19,Paper,e.Inquiry==null&&e.Yard==null?86:64);
            if(e.Inquiry!=null)T("Сыск · "+game.InquiryTitle(e.Inquiry),l,yy+153,16,Gold,e.Yard==null?span:320);
            if(e.Yard!=null)T(game.YardTitle(e.Yard),l+(e.Inquiry==null?0:330),yy+153,16,Gold,e.Inquiry==null?span:span-330);
            Totals(l,yy+186,span,e.Values,e.Delta);
            if(count>1)Pager(l,y+h-67,span,count);else Button("close","Закрыть",l,y+h-71,span,46);
        }
        void Rules()
        {
            double w=814,h=742,x=(W-w)/2,y=(H-h)/2,l=x+36,span=w-72;
            Cover(x,y,w,h);Cap("Тайный приказ   ·   "+CalendarDate.Full,l,y+29);T("Две книги",l,y+62,33);
            Para("Ты возглавляешь опричнину и ведёшь две книги. Одну раз в две недели читает Иван. В другую ты обещал к середине июля вписать "+game.Book.Goal+" имени для Спящего.",l,y+120,span,21,Light,75);
            Cap("В начале хода",l,y+212);
            Para("Латунный знак открывает дело. Две печати — два приказа. Нажми на счётчик жертв, чтобы прочесть Книгу мёртвых. Отдельно можно решить прошение, заняться сыском и дать распоряжение по двору. С пятого хода ищи кнопку «Измена» рядом с датой. Вычисли предателя до конца 13-го хода.",l,y+244,span,18,Paper,104);
            Cap("К концу хода",l,y+356);
            Para("До печати посланников можно отозвать. «До» учитывает войну, поручения и оставленное дело. «После» учитывает и твой ответ. Стрелка вверх означает улучшение, вниз — ухудшение. Сама оценка может не измениться.",l,y+385,span,18,Paper,102);
            Para("«Плохо» ещё можно исправить. Если потеряешь доверие царя, поддержку церкви, войско или выдашь тайну культа, обряд тебя уже не спасёт.",l,y+494,span,18,Bad,80);
            Line(l,y+583,l+span,y+583,Edge);
            Para("Правая кнопка на портрете открывает послужной список. Тяни карту мышью, меняй масштаб колёсиком. Home вернёт к Москве. Esc закроет окно. F11 включит полный экран. Ход сохраняется автоматически.",l,y+601,span,16,Muted,60,true);
            Button("close","Понятно",l,y+h-75,span,48,1);
        }
        void Menu()
        {
            bool reset=screen=="restart";
            double w=548,h=reset?307:675,x=(W-w)/2,y=(H-h)/2,l=x+34,span=w-68;
            Cover(x,y,w,h);
            if(reset){
                T("Начать заново?",l,y+39,31);
                Para("Текущая партия и летопись будут заменены новой игрой.",l,y+108,span,20);
                Button("close","Назад",l,y+214,160,52);
                Button("reset","Начать заново",l+173,y+214,span-173,52,2);return;
            }
            Icon("logo",x+w/2-127,y+37,254);Cap(CalendarDate.Full,l,y+124,span,1);
            var ids=new[]{"close","prologue","rules","sound","full","restart","quit"};
            var titles=new[]{"К игре","Пролог","Как играть",S.Muted?"Звук выключен":"Звук включён",full?"Играть в окне":"На весь экран   ·   F11","Начать заново","Выйти из игры"};
            for(int r=0;r<ids.Length;r++)Button(ids[r],titles[r],l,y+177+61*r,span,51,r==0?1:0);
            T("Автосохранение   ·   0.16 / Царь помнит",l,y+h-48,16,Muted,span,1,false,true);
        }
    }
}

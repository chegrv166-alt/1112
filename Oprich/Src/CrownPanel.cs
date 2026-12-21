using System;
using System.Linq;

namespace Oprich
{
    sealed partial class Board
    {
        string councilFrom="";
        int councilPage;
        bool councilToCourt;
        void OpenCouncil(bool proceed=false)
        {
            if(screen!=""&&screen!="summary"&&screen!="court")return;
            councilFrom=screen;councilToCourt=proceed;
            Show("council");
            int choice=game.Council().Answers.FindIndex(a=>a.Id==S.Crown);
            page=Math.Max(0,choice/3);
        }
        void LeaveCouncil()
        {
            Show(councilFrom);
            if(councilFrom=="court")report=Math.Min(report,game.Reports().Count-1);
        }
        void CrownCommand(string key,int n)
        {
            if(key=="record"&&screen=="log"){councilPage=page;Show("royalRecord");return;}
            if(key=="council"){OpenCouncil();return;}
            if(screen!="council")return;
            if(key=="obey"){
                if(!game.ChangeSeal(!S.Released)){Tell("Сначала отзови поручение, которое мешает указу.");return;}
                Save();return;
            }
            if(key=="answers"){page=n;return;}
            if(key=="answer"){
                if(!game.AnswerCrown(n)){Tell("Проверь, кто уже занят.");return;}
                Save();return;
            }
            if(key=="cback"){
                if(councilToCourt&&!game.NeedsAnswer&&S.Plans.Count==2){report=0;Show("court");}
                else LeaveCouncil();
            }
        }
        void CrownPanel()
        {
            var a=game.Council();
            double w=1134,h=760,x=(W-w)/2,y=(H-h)/2,l=x+29,r=x+479,span=w-512;
            Cover(x,y,w,h);
            Line(r-25,y+6,r-25,y+h-6,Edge);
            int plate=S.D==6&&game.VyazemskyOath?1:S.D==9?2:0;
            g.DrawImage(PrintFor(plate),new System.Windows.Rect(l,y+30,396,198));
            double top=y+250;
            Wash(l,top,396,385,0xf1dcb6,0xcfa975);
            Frame(l+5,top+5,386,375,0x966d41);
            T("У ИВАНА НА СТОЛЕ",l+20,top+22,16,0x7d2c20,356,0,true,true);
            T("Первый доклад",l+20,top+60,17,0x744426);
            Para(game.OpeningWord(),l+20,top+88,356,19,0x322216,97);
            Line(l+20,top+194,l+376,top+194,0x926844);
            string news=game.CrownNews();
            if(news=="")news=S.D==2&&game.HorseshoeRoute==2?
                (S.Horseshoe==1?"Выписка с застав. Ни один из пятерых конюхов из Москвы не выезжал.":S.Horseshoe==2?"Челобитная Марфы. Жену выслушали. Дорожных книг при ней не было.":"Выписки с застав нет."):
                "Иван ждёт вестей из "+game.Town(game.Day.Want).From+". В летописи можно перечитать свои доклады и его ответы.";
            Para(news,l+20,top+212,356,18,0x422718,151);
            if(S.D==6&&game.Binding&&a.Answers.Count>0){
                Button("log","Летопись",l,y+664,164,58,0,"book");
                Button("obey",S.Released?"Вернуть указ":"Снять указ",l+176,y+664,220,58,S.Released?0:2,"seal");
            }else Button("log","Открыть летопись",l,y+664,396,58,0,"book");
            Cap("Ход "+(S.D+1)+"    ·    Государева палата",r,y+35,span-60);
            T(a.Title,r,y+75,36,Light,span);
            Para(a.Scene,r,y+135,span,21,Paper,110);
            Line(r,y+259,r+span,y+259,Edge);
            Para("«"+a.Speech+"»",r,y+280,span,23,Gold,99);
            if(a.Answers.Count>0){
                int pages=(a.Answers.Count+2)/3;
                page=Math.Max(0,Math.Min(page,pages-1));
                for(int j=0;j<3&&page*3+j<a.Answers.Count;j++){
                    var row=a.Answers[page*3+j];
                    string cmd="answer:"+row.Id;
                    double yy=y+391+86*j;
                    bool active=row.Id==S.Crown;
                    Box(r,yy,span,80,active?0x503820:Hot(cmd)?0x453222:0x30251b);
                    Frame(r,yy,span,80,active||Hot(cmd)?Gold:Edge);
                    if(active)Box(r,yy,4,80,Gold);
                    T((active?"✓   ":"")+row.Words,r+16,yy+8,20,active?Light:Gold,span-32);
                    Para(row.Price,r+16,yy+36,span-30,16,Paper,41);
                    Add(cmd,r,yy,span,80,row.Price);
                }
                if(pages>1){
                    if(page>0)Button("answers:"+(page-1),"‹",r,y+674,51,46);
                    T((page+1)+" / "+pages,r+55,y+685,18,Gold,64,1);
                    if(page<pages-1)Button("answers:"+(page+1),"›",r+124,y+674,51,46);
                }else T(S.Crown==0?"Выбери ответ":"До печати ответ можно изменить",r,y+688,17,Muted,278);
            }else{
                string memo=game.PledgeText();
                if(S.D==6&&game.Binding||game.PersonalTula){
                    Para(game.ReservedSeal?(S.D==6?"Первая печать отведена Москве. Назначь опричника и выбери «Открыть список родным».":"Одну печать оставь на Тулу. Веди дело через царского любимца."):
                        "Обе печати свободны. Иван узнает, что ты сделал, только после доклада.",r,y+400,span,21,Paper,96);
                    Button("obey",game.ReservedSeal?"Снять указ и решать самому":"Вернуть царскую печать",r,y+513,span,56,game.ReservedSeal?2:0,"seal");
                    Para(S.D==6?"За ослушание на следующем допросе будет царский дьяк.":"С поручением любимца растёт доверие Ивана. Если откажешься, этой прибавки не будет.",r,y+584,span,18,Muted,68);
                }else{
                    if(S.D==12&&game.FirstHearing!=Game.Testimony.None)memo="В первый раз Лука назвал одну печать. Теперь клянётся, что вшивал лист с двумя. В московском деле можно сверить показания.";
                    else if(S.D==13)memo=game.RoyalSpeech();
                    else if(S.D==7)memo=game.Inspector?"Допрос при дьяке снизит скрытность. Оставить Москву без приказа по-прежнему можно.":"Вызови Луку в Москву, чтобы сохранить запись. Если оставишь дело, показаний не будет.";
                    else if(S.D<3||S.D>6)memo="Новые указы и свидетельства появятся здесь. Запечатанный доклад останется в летописи.";
                    Cap("К докладу",r,y+420);
                    Para(memo==""?"На этот ход царь оставил обе печати тебе.":memo,r,y+465,span,21,Paper,139);
                }
            }
            Button("cback",councilToCourt&&!game.NeedsAnswer?"К докладу":councilFrom=="summary"?"К поручениям":councilFrom=="court"?"К докладу":"К карте",r+span-290,y+665,290,58,1);
        }

        void RoyalRecord()
        {
            int d=S.History.Count-1-councilPage;
            var e=S.History[d];
            double w=820,h=690,x=(W-w)/2,y=(H-h)/2,l=x+40,span=w-80;
            Cover(x,y,w,h);
            Cap("Ход "+(d+1)+"   ·   "+CalendarDate.Range(d),l,y+34,span-60);
            T("Слова под печатью",l,y+72,35,Light,span);
            Cap("Доклад   ·   "+e.Title,l,y+146,span);
            Para("«"+e.Statement+"»",l,y+180,span,22,Paper,103);
            Line(l,y+295,l+span,y+295,Edge);
            Cap("Ответ государя",l,y+316);
            Para(e.Text,l,y+354,span,22,Light,106);
            Cap("Приписка дьяка",l,y+476);
            Para(String.IsNullOrEmpty(e.Account)?"Других распоряжений не записано.":e.Account,l,y+509,span,19,Paper,84);
            Button("close","К летописи",l,y+608,span,52,1);
        }
    }
}

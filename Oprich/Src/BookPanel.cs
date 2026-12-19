using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Oprich
{
    sealed partial class Board
    {
        const int Rubric=0x8b291d, Sepia=0x634429, IndexRows=8;
        string bookFrom="";
        int backPage,leafIndex,number,indexStart;
        bool contents;
        List<Leaf> leaves;

        void OpenBook(string command)
        {
            bookFrom=screen;backPage=page;
            leaves=game.DeadPages();
            contents=false;
            int focus=S.Memorial;
            if(screen=="night"){
                var signed=S.History.Last();
                focus=command=="echoes"?signed.Memorial:command=="vow"?signed.Values[4]-signed.Delta[4]+1:0;
            }
            if(screen=="end"&&S.Values[4]>=game.Book.Goal)focus=game.Book.Goal;
            if(screen=="log"&&leaves.Count>0){
                var old=leaves.FirstOrDefault(l=>l.Day==S.History.Count-page-1);
                focus=old==null?S.History[S.History.Count-page-1].Memorial:old.First;
            }
            if(focus==0&&(command!="vow"||screen==""&&!leaves.Any(l=>l.Draft))){
                var news=leaves.FirstOrDefault(l=>l.Fresh);
                if(news!=null)focus=news.First;
            }
            if(leaves.Count>0){
                int pos=leaves.FindIndex(l=>l.Contains(focus));
                PickLeaf(pos<0?leaves.Count-1:pos);
                if(pos>=0)number=focus;
            }
            Show("vow");
        }
        void PickLeaf(int pos)
        {
            if(pos<0||pos>=leaves.Count)return;
            leafIndex=pos;contents=false;
            var l=leaves[pos];
            number=l.Memorial>0?l.Memorial:l.Contains(S.Memorial)?S.Memorial:l.First;
        }
        void TurnBook(int step)
        {
            if(contents)indexStart=Math.Max(0,Math.Min((leaves.Count-1)/IndexRows,indexStart/IndexRows+step))*IndexRows;
            else PickLeaf(leafIndex+step);
            keyFocus="";help="";tipOn=false;InvalidateVisual();
        }
        void BookCommand(string cmd,int n)
        {
            switch(cmd){
                case "leaf":PickLeaf(n);break;
                case "life":number=n;break;
                case "bturn":TurnBook(n);break;
                case "bindex":contents=!contents;indexStart=leafIndex/IndexRows*IndexRows;break;
                case "threshold":
                    PickLeaf(leaves.FindIndex(l=>l.Contains(game.Book.Goal)));number=game.Book.Goal;break;
                case "rememberName":if(game.SetMemorial(n))Save();break;
            }
        }

        void BookLink(string cmd,string label,double x,double y,double w)
        {
            if(Hot(cmd))Box(x,y,w,42,Rubric,29);
            Frame(x,y,w,42,Hot(cmd)?Rubric:Sepia);
            T(label,x+7,y+8,19,Hot(cmd)?Rubric:Soot,w-14,1);
            Add(cmd,x,y,w,42);
        }
        void Vow()
        {
            const double w=1240,h=806,col=498;
            double x=(W-w)/2,y=(H-h)/2,l=x+75,r=x+w-col-75;
            Add("close",0,0,W,H);
            zones.Add(new Hit(new Rect(x,y,w,h),"",""));
            if(!images.ContainsKey("bookPaper"))images["bookPaper"]=ReadPrint("Book.png");
            g.DrawImage(images["bookPaper"],new Rect(x,y,w,h));
            T("Книга мёртвых",l+39,y+55,37,Soot,col-44,1,true);
            int pending=game.PendingVictims;
            T("Жертвы   "+Standing(4,S.Values[4]),l+14,y+122,22,Rubric,198,0,true);
            string forecast=pending>0?"После печати   "+Standing(4,S.Values[4]+pending):
                game.VictimsLeft==0?"Имена собраны":"До обряда   "+game.VictimsLeft+" "+Word(game.VictimsLeft,"имя","имени","имён");
            T(forecast,l+216,y+123,20,Sepia,col-220,2);
            PrinterRule(l,y+168,col,Rubric);
            if(leaves.Count==0){
                T("Обет Спящему",l,y+234,28,Rubric,col,1);
                Para("«Царю расскажешь, за что они умерли. А мне запиши, как их звали. Впиши тридцать три имени. Позови меня на последней печати. Я услышу и подо льдом».",l+25,y+305,col-50,24,Soot,211);
                Icon("blood",l+225,y+526,49,Rubric);
                Pic("scene5",r+20,y+132,col-40,230);
                Frame(r+20,y+132,col-40,230,Sepia,2);
                T("Первый лист пуст",r,y+395,28,Rubric,col,1);
                Para(S.End!=""?"Писец закрыл книгу. Ни одного имени он так и не услышал.":
                    "Знак капли отмечает жертв в приказах, прошениях и приговорах. До печати их имена видны в черновике. Подписанный лист останется навсегда.",r+18,y+453,col-36,20,Soot,116);
                if(S.End=="")Para("Через ход на полях проступит новая запись. Одно имя с этого листа можно будет передать священнику на помин. Завершить обряд можно на последнем, четырнадцатом ходу.",r+18,y+577,col-36,18,Sepia,117);
            }else{
                var leaf=leaves[leafIndex];
                if(contents)BookIndex(l,y,col);
                else BookNames(leaf,l,y,col);
                int pos=contents?indexStart/IndexRows:leafIndex;
                int count=contents?(leaves.Count-1)/IndexRows+1:leaves.Count;
                if(pos>0)BookLink("bturn:-1","‹   Назад",l,y+638,132);
                if(pos+1<count)BookLink("bturn:1","Далее   ›",l+col-132,y+638,132);
                BookLink("bindex",contents?"К именам":"Оглавление",l+148,y+638,col-296);
                T((contents?"Оглавление":"Лист")+"   "+(pos+1)+" из "+count,l+61,y+707,17,Sepia,190,1);
                if(S.Values[4]>=game.Book.Goal)BookLink("threshold","Имя № "+game.Book.Goal,l+270,y+698,185);
                else T(CalendarDate.Year,l+257,y+707,17,Sepia,190,1);
                BookStory(leaf,r,y,col);
            }
            BookLink("close","Скрыть книгу",r+91,y+704,col-182);
        }
        void BookIndex(double x,double y,double w)
        {
            T("Оглавление",x,y+187,25,Rubric,w);
            for(int i=indexStart;i<Math.Min(leaves.Count,indexStart+IndexRows);i++){
                var a=leaves[i];double b=y+229+(i-indexStart)*49;
                string id="leaf:"+i;
                if(Hot(id)||i==leafIndex)Box(x,b,w,46,Rubric,32);
                T((i+1).ToString("D2"),x+6,b+10,18,Rubric,35);
                T(a.Title,x+47,b+8,19,Soot,w-186);
                string note=a.Draft?"Черновик":a.Memorial>0?"Помянули":a.Fresh&&S.End==""?"Новая весть":"Ход "+(a.Day+1);
                T(note,x+w-135,b+11,15,a.Draft||a.Fresh?Rubric:Sepia,125,2,false,true);
                Line(x,b+46,x+w,b+46,Sepia,1,80);
                Add(id,x,b,w,46,game.Book.Towns[a.Town].Name+" · "+a.Order);
            }
        }
        void BookNames(Leaf a,double x,double y,double w)
        {
            string place=game.Book.Towns[a.Town].Name;
            T(place+"   ·   "+CalendarDate.Range(a.Day),x,y+186,17,Sepia,w-155);
            T(a.Draft?"Черновик":"Ход "+(a.Day+1),x+w-147,y+186,17,Rubric,143,2,true);
            T(a.Title,x,y+217,29,Soot,w);
            T(a.Order,x,y+260,18,Rubric,w);
            T(a.Hand,x,y+287,16,Sepia,w);
            for(int n=a.First;n<=a.Last;n++){
                string id="life:"+n;
                double b=y+324+(n-a.First)*43;
                bool pick=n==number;
                if(pick||Hot(id))Box(x,b,w,41,Rubric,pick?(byte)45:(byte)20);
                if(pick)Box(x,b,4,41,Rubric);
                T(n.ToString("D2"),x+13,b+10,16,Rubric,39,0,true);
                T(a.At(n).Name,x+57,b+7,20,pick?Rubric:Soot,w-108,0,pick);
                if(n==a.Memorial||n==S.Memorial)Icon("church",x+w-36,b+9,23,Rubric);
                else if(n==game.Book.Goal)Icon("blood",x+w-34,b+9,23,Rubric);
                Line(x,b+42,x+w,b+42,Sepia,1,82);
                Add(id,x,b,w,41,"Прочесть запись");
            }
        }
        void BookStory(Leaf a,double x,double y,double w)
        {
            var life=a.At(number);
            string key=a.Slot<5?"woodcut-"+(a.Day+1).ToString("D2")+"-"+(a.Slot+1)+".png":
                "inquest-"+(a.Slot-4)+"-1.png";
            // One decoded event print, independent of the current map's five slots.
            if(lastBookPrint!=key){images["bookPrint"]=ReadPrint(key);lastBookPrint=key;}
            Pic("bookPrint",x+40,y+83,w-96,194);
            Frame(x+40,y+83,w-96,194,Sepia,1.3);
            T(life.Name,x,y+295,27,Rubric,w,1,true);
            Para(life.Story,x+3,y+341,w-6,19,Soot,92);
            PrinterRule(x,y+441,w,Sepia);
            if(a.Draft){
                T("До печати",x,y+468,23,Rubric,w);
                Para("Это имя ещё можно спасти. Отзови приказ, измени прошение или пересмотри приговор, пока царь не приложил печать.",x,y+515,w,20,Soot,125);
                return;
            }
            if(!a.Arrived){
                T("Чернила ещё блестят",x,y+468,23,Rubric,w);
                Para("Внизу писец оставил место для вестей. Вернись к этому листу после следующего доклада.",x,y+516,w,20,Soot,128);
                return;
            }
            T("На полях   ·   "+game.Book.Towns[a.Town].Name,x,y+458,17,Rubric,w,0,true);
            Para(a.Roll.Echo,x,y+489,w,18,Soot,100);
            if(a.Memorial>0){
                T("Помянули   ·   "+a.At(a.Memorial).Name,x,y+602,18,Rubric,w);
                Para(a.Roll.Peace,x,y+633,w,17,Sepia,66);return;
            }
            if(S.End!=""){
                T(number==game.Book.Goal&&(S.End=="win"||S.End=="rite")?"На этом имени подо льдом стало тихо.":"Книга сдана. Печатей больше нет.",x,y+624,18,Rubric,w,1);
                return;
            }
            if(S.Morning){Para("Утром можно будет передать одно имя с этого листа священнику на помин.",x,y+609,w,18,Sepia,75);return;}
            if(S.Memorial!=0){
                T("На помин   ·   "+game.NameAt(S.Memorial),x,y+600,18,Rubric,w);
                BookLink("rememberName:0","Отозвать до печати",x+46,y+642,w-92);
                return;
            }
            Para("Один помин за ход и один на весь лист. "+(game.QuietPrayer?
                "Домовая церковь помянет тайно. Поддержка церкви вырастет.":
                "Церковь станет благосклоннее. Имя прочтут вслух, и скрытность снизится."),x,y+592,w,16,Sepia,60);
            if(game.Spendable>0)BookLink("rememberName:"+number,"Помянуть   ·   1 серебро",x+43,y+651,w-86);
            else T("На помин не хватает серебра.",x,y+655,18,Rubric,w,1);
        }
        string lastBookPrint;
    }
}

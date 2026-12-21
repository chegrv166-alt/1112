using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        // Two scenes from one plate. Keep the horse and both faces in frame at all sizes.
        void ArbatPrint(bool night,double x,double y,double width)
        {
            string key=night?"gate":"stable";
            if(!images.ContainsKey(key)){
                var sheet=ReadPrint("Arbat.png");
                int h=sheet.PixelHeight/2;
                for(int row=0;row<2;row++){
                    var pic=new CroppedBitmap(sheet,new Int32Rect(0,row*h,sheet.PixelWidth,h));
                    pic.Freeze();
                    images[row==0?"stable":"gate"]=pic;
                }
            }
            g.DrawImage(images[key],new Rect(x,y,width,width/2));
        }

        int chroniclePage;

        // The two questions only change the conversation. No order has been given yet.
        void Stable()
        {
            var story=game.Book.Horseshoe;
            double w=1100,h=756,x=(W-w)/2,y=(H-h)/2,l=x+34,r=x+572,col=w-606;
            Cover(x,y,w,h,false);
            ArbatPrint(false,l,y+32,504);
            Cap("Москва   ·   Арбат   ·   Двор Фёдорова",r,y+35,col);
            T("Пять конюхов",r,y+64,34,Light,col);
            Para(story.Yard,r,y+119,col,19,Paper,97);
            Para(story.Whistle,r,y+224,col,18,Gold,68);
            PrinterRule(l,y+310,w-68,Edge);
            Line(x+w/2,y+339,x+w/2,y+543,Edge);
            bool moreSavva=(page&1)!=0,moreMarfa=(page&2)!=0;
            T("Савва",l,y+332,28,Light);
            Cap("Старший конюх Фёдорова",l+100,y+343,col-100);
            T("Марфа",r,y+332,28,Light);
            Cap("Жена Саввы  ·  Хозяйка постоялого двора",r+113,y+343,col-113);
            Para(moreSavva?story.SavvaAside:story.Savva,l,y+386,col,20,Paper,110);
            Para(moreMarfa?story.MarfaAside:story.Marfa,r,y+386,col,20,Paper,110);
            Button("ask:0",moreSavva?"Вернуться к просьбе Саввы":"Откуда ты знаешь Хворостинина?",l,y+507,col,44);
            Button("ask:1",moreMarfa?"Вернуться к просьбе Марфы":"Давно вы с Саввой вместе?",r,y+507,col,44);
            Box(l,y+578,w-68,83,0x38291d);
            Box(l,y+578,3,83,Gold);
            Para(story.Token,l+19,y+592,w-106,20,Light,56);
            if(screen=="memory"){
                if(S.Horseshoe!=0)Button("rememberNight","Ночной разговор",l,y+681,277,50,1,"moon");
                Button("close","К летописи",r+col-268,y+681,268,50,0,"back");
            }else{
                Cap("Разговор на Арбате",l,y+699,355);
                Button("close","К приказам",r+col-268,y+681,268,50,1,"seal");
            }
        }

        void Horseshoe()
        {
            var episode=game.Book.Horseshoe;
            bool offering=game.HorseshoeRoute==2;
            double w=1032,h=722,x=(W-w)/2,y=(H-h)/2,l=x+34,r=x+543,span=w-68,col=w-577;
            Cover(x,y,w,h,false);
            ArbatPrint(true,l,y+33,476);
            Cap("Москва   ·   После первого доклада",r,y+31,col);
            T("Подкова у двери",r,y+60,33,Light,col);
            Para(episode.Gate,r,y+112,col,18,Gold,67);
            Para(offering?episode.Offering:episode.Patrol,r,y+188,col,19,Light,129);
            T("Марфа   ·   Жена Саввы",l,y+285,18,Gold,476,1);
            PrinterRule(l,y+339,span,Edge);
            if(S.Horseshoe!=0){
                var answer=episode.Options[S.Horseshoe-1];
                Cap("Твоё решение",l,y+370,span);
                T(answer.Heading(offering),l,y+401,27,Light,span);
                Para(answer.Reply(offering),l,y+463,span,23,Paper,141);
                bool replay=screen=="memoryNight";
                Button("close",replay?"К летописи":"Начать второй ход",l+span-290,y+643,290,50,1,replay?"back":"sun");
                return;
            }
            for(int i=0;i<episode.Options.Length;i++){
                var opt=episode.Options[i];
                double yy=y+365+i*91;
                Button("horseshoe:"+(i+1),opt.Heading(offering),l,yy,span,49);
                T(game.CrownOn&&offering&&i==0?"Марфа сможет принести Ивану выписку с застав под твоей печатью.":opt.Hint(offering),l+8,yy+55,17,Paper,span-16,1);
            }
            Button("close","Назад к докладу",l,y+652,225,43,0,"back");
            T("Ответ Марфе не требует печати",r,y+661,17,Muted,col,2);
        }
    }
}

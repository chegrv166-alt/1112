using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        // Slots 0–2 are the day's cases. Slots 3 and 4 follow the two local districts.
        // Keep only this turn's pictures decoded, including when a party restarts.
        readonly BitmapSource[] woodcuts=new BitmapSource[5];
        int printedTurn=-1;

        BitmapSource PrintFor(int slot)
        {
            if(printedTurn!=S.D){
                Array.Clear(woodcuts,0,woodcuts.Length);
                printedTurn=S.D;
            }
            if(woodcuts[slot]==null)
                woodcuts[slot]=ReadPrint("woodcut-"+(S.D+1).ToString("D2")+"-"+(slot+1)+".png");
            return woodcuts[slot];
        }

        void Woodcut(int slot,double x,double y,double width)
        {
            double height=width/2;
            g.DrawImage(PrintFor(slot),new Rect(x,y,width,height));
            if(Hot("woodcut"))Frame(x-1,y-1,width+2,height+2,Gold,2);
            Add("woodcut",x,y,width,height,"Рассмотреть гравюру и прочесть справку");
        }

        void WoodcutPanel()
        {
            bool local=from=="local";
            var hearing=local?game.Local(activeZone):null;
            var task=local?null:game.See(caseId);
            var town=game.Book.Towns[local?hearing.Town:task.Town];
            int basis=local?hearing.Basis:task.Basis;
            double w=812,h=620,x=(W-w)/2,y=(H-h)/2,l=x+26,span=w-52;
            Cover(x,y,w,h);
            Cap(town.Name+"   ·   "+CalendarDate.Range(S.D)+"   ·   "+CalendarDate.Year,l,y+22,span-55);
            T(local?hearing.Title:task.Name,l,y+49,32,Light,span);
            g.DrawImage(PrintFor(local?3+activeZone:caseId),new Rect(l,y+100,span,span/2));
            Add("close",l,y+100,span,span/2);
            Icon("book",l,y+501,20,Gold);
            Cap("Основа дела",l+30,y+501);
            Para(game.Book.Origins[basis],l,y+532,span,18,Paper,68);
        }
    }
}

using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Oprich
{
    sealed partial class Board
    {
        string townFrom="";
        int[] townIndex;
        int townLeaf, townHistoryPage;
        BitmapSource townPrint;
        int printedTown=-1;

        // Map and save IDs retain their original order. Only the reader is alphabetical.
        int[] TownIndex
        {
            get {
                if(townIndex==null)townIndex=Enumerable.Range(0,game.Book.Towns.Length)
                    .OrderBy(i=>game.Book.Towns[i].Name,StringComparer.Create(Ru,true)).ToArray();
                return townIndex;
            }
        }
        void OpenTown(int id,string origin)
        {
            townFrom=origin;
            townLeaf=Array.IndexOf(TownIndex,id);
            activeTown=id;
            Show("town");
        }
        int AdjacentTown(int step)
        {
            return TownIndex[(townLeaf+TownIndex.Length+step)%TownIndex.Length];
        }
        void TurnTown(int step)
        {
            if(screen!="town"&&screen!="townPrint")return;
            activeTown=AdjacentTown(step);
            townLeaf=Array.IndexOf(TownIndex,activeTown);
            townHistoryPage=0;
            Show(screen);
        }
        BitmapSource TownPrint()
        {
            if(printedTown!=activeTown){
                townPrint=ReadPrint("town-"+game.Book.Towns[activeTown].Print+".png");
                printedTown=activeTown;
            }
            return townPrint;
        }
        void TownNavigation(double x,double y,double w,bool enlarged)
        {
            string back=enlarged?"К описанию":townFrom=="survey"?"К землям":townFrom=="local"?"К прошению":caseId>=0?"К делу":"К карте";
            double side=(w-264)/2;
            Button("prevTown","‹    "+game.Book.Towns[AdjacentTown(-1)].Name,x,y,side,49);
            Button("close",back,x+side+14,y,236,49,1);
            Button("nextTown",game.Book.Towns[AdjacentTown(1)].Name+"    ›",x+w-side,y,side,49);
        }
        void TownPrintPanel()
        {
            const double w=1236,h=764;
            double x=(W-w)/2,y=(H-h)/2,l=x+29,span=w-58;
            var town=game.Book.Towns[activeTown];
            Cover(x,y,w,h);
            T(town.Name,l,y+20,32,Light,566);
            T(town.Heading,l+576,y+29,22,Gold,span-639,2);
            g.DrawImage(TownPrint(),new Rect(l,y+78,span,span/2));
            Add("close",l,y+78,span,span/2,"К описанию города");
            TownNavigation(l,y+h-76,span,true);
        }
        void TownPanel()
        {
            var town=game.Book.Towns[activeTown];
            var history=game.Marks().Where(t=>t.Town==activeTown).Reverse().ToArray();
            int pages=(history.Length+1)/2;
            double w=1240,h=606+Math.Min(2,history.Length)*68,x=(W-w)/2,y=(H-h)*.5;
            double l=x+35,span=w-70,r=l+670,col=span-670;
            Cover(x,y,w,h);
            Cap(game.LandName(activeTown)+"   ·   "+game.RegionName(game.RegionOf(activeTown)),l,y+24,620);
            T(town.Name,l,y+47,39,Light,772);
            Icon("book",x+w-372,y+54,29,Gold);
            Cap("Городская летопись    "+(townLeaf+1)+" / "+TownIndex.Length,x+w-329,y+60,273);
            PrinterRule(l,y+108,span,Edge);

            Frame(l,y+133,636,322,Hot("townPrint")?Light:Edge,1.5);
            g.DrawImage(TownPrint(),new Rect(l+4,y+137,628,314));
            T("Рассмотреть гравюру",l,y+464,17,Hot("townPrint")?Light:Gold,636,1);
            Add("townPrint",l,y+133,636,355,"Открыть гравюру   ·   Стрелки ← и → листают города");

            T(town.Heading,r,y+128,28,Gold,col);
#if VERIFY
            double used=
#endif
            Para(town.Note+"\n\n"+town.Detail,r,y+176,col,20,Paper,310);
#if VERIFY
            Checks.Must(used<=310,"town description overflow: "+town.Name);
#endif
            PrinterRule(l,y+503,span,Edge);
            double top=y+517;
            if(history.Length>0){
                foreach(var t in history.Skip(page*2).Take(2)){
                    T("Ход "+t.Day+"   ·   "+t.Caption,l,top+3,19,t.Kind==2?Red:Gold,span-610);
                    Values(t.Delta,l+span-602,top+6,234,true,16);
                    T(t.Case+"   ·   "+t.Action,l,top+31,17,Light,span-367);
                    top+=68;
                }
                if(pages>1)Pager(l+span-341,y+522,341,pages);
                else Cap("Следы решений",l+span-300,y+535,300,2);
                Line(l,y+h-92,l+span,y+h-92,Edge);
            }
            TownNavigation(l,y+h-77,span,false);
        }
    }
}

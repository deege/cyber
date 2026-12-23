using System.Linq;
using static Cyber.Phrase;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        void SearchKey(float x,int y,int w,int h,bool primary)
        {
            ui.Button(x,y,w,h,"Search remains",()=>Open("Loot"),primary,caption:"");
            ui.Plate("Chest",x+15,y+(h-38)/2,38,38,primary?Ink:Gold);
            ui.Text(x+61,y+3,w-72,h-6,"Search remains",22,primary?Ink:White,true,true);
        }

        /// <summary>Preview the whole reachable payout without changing the save until Collect is pressed.</summary>
        void LootScreen()
        {
            var loot=game.Receipt();
            float x=M-342;
            ui.Box(-W,-720,W*3,2160,"#01090699");
            ui.Window(x-36,35,756,650,true);
            ui.Barcode(x,93);
            ui.Text(x+87,76,595,55,"Vestige  /  Recovery",32,White,true);
            ui.Plate("GlowingLineThin",x,118,684,36,Mint);
            ui.Plate("Chest",x+8,154,53,53,Gold);
            ui.Text(x+83,144,600,44,Join("  /  ",loot.Sources.Select(b=>(Phrase)b.name)),24,Gold,true);
            ui.Text(x+83,184,600,32,F("{0} XP already issued per member",loot.Experience),21,Muted);
            void Row(int y,Phrase title,Phrase value,string color)
            {
                ui.Text(x+22,y,459,54,title,24,color,true);
                ui.Text(x+490,y,174,54,value,25,color,true,true);
            }
            ui.Panel(x,231,684,190,Card);
            Row(238,"Recovered credits",F("{0} cr",loot.Gross),White);
            Row(292,"Life™ deduction",F("-{0} cr",loot.Fees),Red);
            ui.Box(x+20,353,644,2,Mint);
            Row(358,"Net payment",F("+{0} cr",loot.Net),Mint);
            ui.Icon(x+16,436,42,"Map_Ammo",Blue);
            ui.Text(x+78,430,401,54,"Ammunition",24,White,true);
            ui.Text(x+490,430,174,54,F("{0} rounds",loot.Rounds),23,Blue,true,true);
            ui.Text(x,493,684,48,"Death ends service. Processing fees survive.",21,Muted,false,true);
            ui.Button(x+217,555,467,78,"Collect all",()=>Play("collect"),true,"Inventory_Currency");
            ui.Button(x,555,204,78,"Back",Back);
        }
    }
}

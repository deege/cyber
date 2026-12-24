using System;
using UnityEngine;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        bool coverVisible;
        string coverArea;
        Action pendingArrival;
        float coverTime;
        int lastStep;

        void TitlePanel(Phrase subtitle)
        {
            ui.Box(-W,-720,W*3,2160,"#020B092A");
            ui.Window(44,31,558,660,true);
            ui.Plate("BasicPanelGradient",62,57,510,214,"#00FF8816");
            ui.Box(87,73,10,10,Mint);
            ui.Text(108,59,340,38,"VESTIGE   /   GUEST SESSION",19,Mint,true);
            ui.Barcode(480,65);
            ui.Logo(124,101,396);
            ui.Text(89,253,465,46,subtitle,22,White,false,true);
            ui.Box(86,299,470,2,"#206849");
            ui.Box(86,299,60,2,ui.Accent);
        }

        Game Preview() => Game.Start(data,1,"Ash","Fighter",new[]{0,0,data.Points,0,0,0,0});

        /// <summary>Rebuild the market after leaving a run without writing a new checkpoint.</summary>
        void ReturnToTitle()
        {
            game=Preview();
            world.Sync(game,true);
            Open("Menu");
        }

        void Restore(Saves.Slot slot) => ShowCover(slot.state.area,()=>Load(slot.id));

        /// <summary>Paint the cover before synchronous map assembly. Only the next update can consume the command.</summary>
        void ShowCover(string area,Action arrive)
        {
            coverVisible=true;
            coverArea=area;
            pendingArrival=arrive;
            coverTime=0;
            lastStep=0;
            DrawCover(0);
        }

        void UpdateCover()
        {
            bool skip=controls.Dismissed;
            if (pendingArrival!=null)
            {
                var arrive=pendingArrival;
                pendingArrival=null;
                arrive();
            }
            float duration=coverArea==null?2.8f:2.35f;
            // Initial scene setup and resource uploads can stall the first frame.
            coverTime+=Mathf.Min(Time.unscaledDeltaTime,.065f);
            float progress=coverTime/duration;
            if (skip || progress>=1 || Preferences.ReducedMotion && coverArea==null)
            {
                coverVisible=false;
                Draw(true);
                world.Tick(screen=="Menu");
                return;
            }
            int step=Preferences.ReducedMotion?0:(int)(progress*48);
            if (step==lastStep && !ui.Resized) return;
            lastStep=step;
            DrawCover(progress);
        }

        void DrawCover(float progress)
        {
            ui.Begin(true);
            ui.Box(-W,-720,W*3,2160,"#020B09");
            float x=M-426;
            ui.Box(x,108,852,2,Mint);
            ui.Barcode(x,65);
            ui.Text(x+98,53,590,50,"VESTIGE    /    MUNICIPAL SERVICES",22,Mint,true);
            if (coverArea==null) ui.Text(x+688,53,164,50,"LOCAL",20,Muted,true,true);
            else ui.Logo(x+690,30,162);
            if (coverArea==null) Login(x,progress);
            else Sponsor(x);
            ui.Box(x,540,852,2,"#23664C");
            if (!Preferences.ReducedMotion)
            {
                ui.Box(x,540,852*Mathf.Clamp01(progress),3,Mint);
                ui.Box(x+852*progress-2,535,4,13,White);
            }
            ui.Text(x,569,622,75,coverArea==null?"Guest login":"Sponsored transfer",26,White,true);
            ui.Button(x+666,575,186,63,"Skip",()=>coverTime=3);
            ui.End();
        }

        void Login(float x,float progress)
        {
            ui.Logo(x+36,191,508,Mathf.SmoothStep(0,1,progress*2.9f));
            ui.Box(x+36,410,100,5,Red);
            ui.Text(x+36,429,515,51,"Your right to exist renews automatically.",22,Muted);
            float right=x+604;
            bool pulse=progress>=.32f, enrolled=progress>=.62f;
            ui.Box(right-27,172,2,299,"#21513F");
            ui.Text(right,185,224,50,"LIFE™",35,White,true);
            ui.Text(right,239,224,42,pulse?"Pulse detected":"Checking pulse…",23,Mint,true);
            ui.Text(right,281,224,51,enrolled?"Consent inferred":"Checking terms…",23,enrolled?Gold:Muted,true);
            if (!enrolled) return;
            ui.Text(right,364,224,40,"Balance due",21,Muted);
            ui.Text(right,407,224,58,Phrase.F("{0} cr",data.Sites["bill"].fee),43,Red,true);
        }

        void Sponsor(float x)
        {
            (string name,string line,string icon,string color) ad=coverArea switch
            {
                "1A" => ("ClotCo Plus™","Bleed now. Pay later.","Inventory_Healing",Red),
                "2A" => ("WhereAmI™","You are here. Details sold separately.","Map_Target",Blue),
                "3" => ("Recall™","Death is temporary. Payments are not.","Inventory_Helmet",Gold),
                "2B" => ("BurnRate v3","Now with 20% less fire. Same price.","Map_Fire",Red),
                "1B" => ("ClotCo","Our surgeons are paid by the incision.","Inventory_Healing",Red),
                "mile" => ("FareWell Premium","Your fare ends where the track used to be.","Map_Flag",Gold),
                "vault" => ("Vestige","Your birth certificate is a recurring expense.","Inventory_Notes",Blue),
                _ => ("Life™","Thank you for continuing to exist.","Inventory_Currency",Mint)
            };
            ui.Text(x,137,846,46,"DESTINATION",20,Muted,true);
            ui.Text(x,185,846,80,data.Areas[coverArea].name,48,White,true);
            ui.Box(x,302,852,184,"#09231B");
            ui.Box(x,302,6,184,ad.color);
            ui.Icon(x+33,337,108,ad.icon,ad.color);
            ui.Text(x+169,316,654,67,ad.name,36,ad.color,true);
            ui.Text(x+169,385,654,84,ad.line,28,White);
        }
    }
}

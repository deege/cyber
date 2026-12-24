using UnityEngine;
using static Cyber.Phrase;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        string infoParent;

        void OpenCredits()
        {
            infoParent=screen;
            Open("Credits");
        }

        void Credits()
        {
            float x=M-403;
            ui.Box(-W,-720,W*3,2160,"#01090699");
            ui.Window(x,29,806,662,true);
            ui.Barcode(x+42,82);
            ui.Text(x+133,65,442,58,F("PREVIEW   /   v{0}",Application.version),22,ui.Accent,true);
            ui.Button(x+608,58,157,68,"Back",Back);
            ui.Text(x+42,128,722,120,"TERMS OF SURVIVAL",54,ui.Accent,true,true);
            ui.Text(x+42,248,722,52,"Created by Deege Games",27,White,true,true);

            int i=0;
            foreach (var job in new[]{"Fighter","Medic","Tech","Caster"})
            {
                float left=x+78+i++*167;
                ui.Portrait(left,333,149,kit.Portraits[job]);
                ui.Box(left,486,149,4,ui.Accent);
            }
            ui.Text(x+42,514,722,62,"Thank you for playing.",28,White,true,true);
            ui.Text(x+68,577,670,78,"Your free trial of the credits ends when you leave this screen.",22,Muted,false,true);
        }
    }
}

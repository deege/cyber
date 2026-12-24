using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        void Guide()
        {
            Frame(F("Field guide   /   {0}",data.Areas[S.area].name));
            string route= S.area=="city" ? game.Has("second") ?
                "Walk south from the outfall to 5,5. Head west to 1,5 then north to 1,7 for the free crossing." :
                "Read your bill at 2,1. Walk north to the courier at 2,3 and the hatch at 2,6. Ivy waits at 1,3. Hex is at 5,4." :
                S.area=="mile" ? "Power the breaker at 5,4. The vault lift is at 2,6. Take the proof to Free Radio at 2,5." :
                S.area=="2A" ? "Take the pump gate at 4,3 or follow the amber pipe from the west primer to the manifold. Both lead to the north ladder." :
                S.area=="2B" ? "Head west for flood control. Release the shutter or take the crew walk south. Both routes rejoin below the relief bin." :
                S.area=="vault" ? "Open the west aisle at 1,3. Copy the registry at 3,6. Follow the east aisle to the radio lift at 5,1." :
                "Follow the amber ladders. Open the pump gate at 4,3 on 02 A. Free Sol at 4,4 on 03 and head east, then south.";
            int y=101;
            void Row(string name,string body)
            {
                ui.Box(26,y,W-52,92);
                ui.Text(43,y+3,175,86,name,23,Mint,true);
                ui.Text(228,y+3,W-277,86,body,22);
                y+=99;
            }
            Row("Current route",route);
            Row("Navigation","North increases the second coordinate. Use WASD or the left stick to step, Q/E or shoulders to turn. Stand on a contact square to interact.");
            Row("Hide HUD","H or left stick click toggles the panel. Space or X interacts or attacks. Swipe left or right to turn. Hold, then drag to look. With HUD hidden, swipe low to move. Tap the eye to restore.");
            Row("Targeting","Tap or click a foe or its card. T cycles, Shift+T reverses. Flick the right stick toward a foe or cycle with the left trigger. Selecting is free. Attack separately.");
            Row("Combat","Defend clears aim jams and restores 2 NE. Cover or foam stops pushes and jams. After Breach interrupts, the next charge resists Breach. Override works once per foe.");
            Row("Party","Sheet spends points on attributes and training. Rows opens Formation so you can talk and finish favors. Coverage sells maps and insurance for game credits.");
        }

        void Coverage()
        {
            Frame(F("Benefits   /   {0} cr",S.credits));
            ui.Text(34,101,W-68,77,F("Life™ · {0} cr due. Vestige takes 1 cr per kill. All plans use fictional credits for this run only.",data.Sites["bill"].fee),23,ui.Accent,true);
            ui.Box(30,639,W-60,51,Ink);
            ui.Plate("SignalFull",42,647,34,34,Gold);
            ui.Text(90,641,W-140,47,S.area=="mile" || S.area=="vault" ?
                "ROOK & ROOK   /   We found the value in your city. We took it with us." :
                "CLOTCO PLUS™   /   Pay us while you’re healthy. Pay less while you’re not.",21,Gold,true);
            int y=185;
            foreach (var p in data.Items.Values.Where(p=>p.kind=="Service"))
            {
                bool active=game.Has(p.id);
                ui.Box(30,y,W-60,103);
                ui.Text(45,y+4,W-312,38,p.name,24,Mint,true);
                ui.Text(45,y+40,W-312,58,p.note,21);
                ui.Button(W-248,y+16,194,70,active?"Active":F("Buy · {0} cr",p.cost),
                    active || S.credits<p.cost?null:()=>Play("subscribe "+p.id));
                y+=113;
            }
        }

        void Contact(Member member)
        {
            if (screen!="Contact")
            {
                screen="Contact";
                selected=S.party.IndexOf(member);
                note="";
                Draw(true);
                return;
            }
            var file=data.Sites[member.id];
            var site=data.Sites[file.destination];
            var perk=data.Effects[file.perk];
            Frame(F("{0}   /   {1}",member.name,member.job));
            bool reflecting=game.Reflecting(member);
            ui.Portrait(34,119,184,kit.Portraits[kit.Role(member)],reflecting);
            ui.Text(246,104,W-282,116,reflecting?file.reflection:file.text,26);
            string reaction=game.Has("subscribed") ? file.reaction : "No corporate coverage. We look after each other.";
            ui.Text(246,220,W-282,87,reaction,22,Mint);
            ui.Box(32,321,W-64,152);
            ui.Text(50,325,W-100,78,game.Pending(member) ? file.errand : file.thanks,24,White,true);
            var where=F("{0} / {1} · {2},{3}",data.Areas[site.area].name,site.name,site.cell%10,site.cell/10);
            ui.Text(50,407,W-100,58,F("{0}    /    {1} +{2} {3}",game.Pending(member)?where:(Phrase)"Completed",perk.id,perk.amount,perk.stat),22,ui.Accent,true);
            ui.Text(35,480,W-70,80,game.ExchangeFor(member),21,Blue);
            bool can=game.AtErrand(member) && !game.Fighting && member.hp>0;
            Phrase label=!game.Pending(member)?"Favor complete":!can?
                F("Visit the site with {0}   /   Filing fee {1} cr",member.name,file.fee):
                S.credits<file.fee?F("Filing fee {0} cr   /   You have {1} cr",file.fee,S.credits):
                F("Help {0}   /   Pay {1} cr   /   {2} cr left",member.name,file.fee,S.credits-file.fee);
            ui.Button(32,564,W-64,70,label,can && S.credits>=file.fee?()=>Play("favor "+member.id):null,true);
        }

        void Branches(Member member)
        {
            ui.Text(32,244,W-64,48,"Spend 1 SP per node. Choose one permanent specialization per foundation.",22,Mint);
            int i=0;
            float span=(W-46)/Stats.Training.Length;
            foreach (string root in Stats.Training)
            {
                float x=30+i++*span, width=span-14;
                var skill=data.Effects[root];
                bool known=member.learned.Contains(root);
                bool chosen=member.learned.Any(id=>data.Effects[id].parent==root);
                string color=known?Mint:Muted;
                ui.Button(x,299,width,77,F("{0}  +{1} {2}",root,skill.amount,skill.stat),
                    game.CanTrain(member,root)?()=>Play("train "+member.id+" "+root):null,size:21);
                if (known) ui.Plate("Panel1Stroke",x,299,width,77,Mint,2);
                ui.Box(x+15,375,3,199,color);
                int j=0;
                foreach (var branch in data.Effects.Values.Where(e=>e.parent==root))
                {
                    int y=408+119*j++;
                    bool learned=member.learned.Contains(branch.id);
                    string status=learned?"Learned":chosen?"Locked":known?"1 SP":"Requires foundation";
                    ui.Box(x+17,y+44,19,3,learned?Gold:color);
                    var label=F("{0}   +{1} {2}",branch.id,branch.amount,branch.stat);
                    ui.Button(x+36,y,width-36,93,label,game.CanTrain(member,branch.id)?
                        ()=>Play("train "+member.id+" "+branch.id):null,caption:"");
                    if (learned) ui.Plate("Panel1Stroke",x+36,y,width-36,93,Gold,2);
                    ui.Text(x+42,y+6,width-48,45,label,20,chosen && !learned?Muted:White,true,true);
                    ui.Text(x+42,y+51,width-48,32,status,18,learned?Gold:chosen || !known?Muted:Mint,true,true);
                }
            }
        }
    }
}

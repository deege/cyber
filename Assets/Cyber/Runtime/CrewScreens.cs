using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Keep directions available with or without the WhereAmI pass.</summary>
        Phrase Route()
        {
            if (S.area=="city") return game.Has("second") ?
                "Walk to 1,7 for the free crossing or take FareWell Rail at 5,5 with a pass." :
                "From billing at 2,1, walk north to the courier at 2,3 and the hatch at 2,6. Ivy waits at 1,3. Hex is at 5,4.";
            if (S.area=="mile")
            {
                if (game.Has("proof")) return "Broadcast the registry from Free Radio, one step south of the vault lift.";
                return game.Has("power") ? "Follow the north walk west to the Birth Vault lift at 2,6." :
                    "Power the ward at 5,4 to unlock the Birth Vault lift at 2,6.";
            }
            if (S.area=="vault")
            {
                if (game.Has("proof")) return "From the registry, go south to 3,5, east to 5,5 and south to the radio lift.";
                return game.Has("unseal") ? "Follow either aisle north. The registry is at the center of the back wall." :
                    "Open the west aisle at 1,3 to reach the registry at 3,6.";
            }
            if (S.area=="1A") return "Go north to the relief bin at 2,4. Head east past the steam purge to the ladder at 4,6.";
            if (S.area=="2A")
            {
                if (game.Has("open") || game.Has("diverted")) return "Both paths meet at the relief bin at 2,5. The ladder is two steps north.";
                return "Use the gate at 4,3 or prime the tanks at 1,1 and follow the amber pipe north.";
            }
            if (S.area=="3") return game.Has("rescued") ? "Follow the east branch south to the ladder at 7,1." :
                "Follow the west passage north. Turn east at the relief bin to reach Sol.";
            if (S.area=="2B") return game.Open(35,45) ?
                "Go west to flood control at 5,3. Head north past the relief bin, then east." :
                "At flood control, open the shutter or take the crew walk south. Both lead north.";
            return "Walk north to 7,4. Turn west to 5,4 and go north to the ladder at 5,6.";
        }

        void Guide()
        {
            Frame(F("Field guide   /   {0}",data.Areas[S.area].name));
            if (!game.MapAvailable)
            {
                ui.Plate("Compass",40,114,36,36,Mint);
                ui.Text(90,101,134,64,PositionLabel(),22,White,true);
                ui.Text(228,101,W-277,64,Route(),22);
                GuideControls();
                return;
            }
            ui.Button(26,101,M-30,60,"Route",()=>{page=0; Draw();},page==0);
            ui.Button(M+4,101,M-30,60,"Controls",()=>{page=1; Draw();},page==1);
            if (page==1) { GuideControls(); return; }

            var goal=Goal();
            float split=M-12, x=split+26, width=W-x-32;
            ui.Panel(26,175,split-26,511,Ink);
            ui.Plate("Compass",45,186,34,34,Mint);
            ui.Text(88,182,156,42,PositionLabel(),23,White,true);
            ui.Text(split-182,182,166,42,"North is up",20,Muted,true,true);
            Map(74,234,split-92,405,goal.target,true);

            ui.Icon(x,181,44,"Map_Flag",Blue);
            ui.Text(x+54,171,width-54,66,goal.text,25,White,true);
            ui.Text(x+6,241,width-12,118,Route(),22);
            ui.Box(x,369,width,2,"#28534F");
            ui.Text(x+6,378,width-12,62,"Step onto a site to interact. Amber bars block travel. Coordinates increase east and north.",20,Muted);
            int index=0;
            void Key(string icon,string name)
            {
                float u=x+index%2*width/2;
                int v=456+index/2*56;
                index++;
                MapSymbol(u,v,38,icon);
                ui.Text(u+50,v,width/2-55,38,name,21,White,true);
            }
            Key(HeadingIcon(S.facing),"You");
            Key("Map_Flag","Objective");
            Key("Chat","Contact");
            Key("Cart","Shop");
            Key("Chest","Supplies");
            Key("MapMarker","Travel");
            Key("Crosshair","Enemy");
            Key("WarningTriangle","Hazard");
        }

        void GuideControls()
        {
            int y=175;
            void Row(string name,Phrase body)
            {
                ui.Box(26,y,W-52,79);
                ui.Text(43,y+3,175,73,name,23,Mint,true);
                ui.Text(228,y+3,W-277,73,body,22);
                y+=86;
            }
            Row("Movement",F("{0} North increases the second coordinate.",Steps()));
            Row("Actions",InputHint("Space interacts or attacks. Tab and Shift+Tab move focus. Enter confirms. Esc goes back or pauses.",
                "X interacts or attacks. Move focus with the D-pad. A confirms. B goes back or pauses.",
                "Tap the highlighted action to interact or attack. Tap Back to return."));
            Row("View",InputHint("Drag to look around. H hides or restores the panel.",
                "Hold the right stick to look around. Click the left stick to hide or restore the panel.",
                "Hold, then drag to look. Tap Hide HUD for a wider view. Swipe low to step, higher to turn. Tap the eye to restore."));
            Row("Targeting",InputHint("Click a foe or its card. T cycles, Shift+T reverses. Selecting is free. Attack separately.",
                "Flick the right stick toward a foe or cycle with the left trigger. Selecting is free. Attack separately.",
                "Tap a foe or its card to select it for free. Tap Attack separately."));
            Row("Combat","Defend clears aim jams and restores 2 NE. Cover or foam stops pushes and jams. After Breach interrupts, the next charge resists Breach. Override works once per foe.");
            Row("Party","Spend points in Sheet. Open Rows to talk and finish favors. Coverage sells maps and insurance for game credits.");
        }

        void Coverage()
        {
            Frame(F("Coverage   /   {0} cr",S.credits));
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
            bool pending=game.Pending(member);
            ui.Text(50,325,W-100,78,pending ? file.errand : file.thanks,24,White,true);
            var where=F("{0} / {1} · {2},{3}",data.Areas[site.area].name,site.name,site.cell%10,site.cell/10);
            ui.Text(50,407,W-100,58,F("{0}    /    {1} +{2} {3}",pending?where:(Phrase)"Completed",perk.id,perk.amount,perk.stat),22,ui.Accent,true);
            ui.Text(35,480,W-70,80,game.ExchangeFor(member),21,Blue);
            bool can=game.AtErrand(member) && !game.Fighting && member.hp>0;
            Phrase label=!pending?"Favor complete":!can?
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

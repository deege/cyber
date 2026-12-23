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
                S.area=="vault" ? "Open the west aisle at 1,3. Copy the registry at 3,6. Follow the east aisle to the radio lift at 5,1." :
                "Follow the amber ladders. Open the pump gate at 4,3 on 02 A. Free Sol at 4,4 on 03 and head east, then south.";
            int y=101;
            void Row(string name,string body)
            {
                ui.Box(26,y,W-52,108);
                ui.Text(43,y+4,175,106,name,23,Mint,true);
                ui.Text(228,y+4,W-277,106,body,22);
                y+=115;
            }
            Row("Current route",route);
            Row("Navigation","North increases the second coordinate. Use WASD or the left stick to step, Q/E or shoulders to turn. Stand on a contact square to interact.");
            Row("Hide HUD","H or left stick click toggles the panel. Space or X interacts or attacks. In compact view swipe low to step, swipe high to turn, drag centrally to look. Tap the eye to restore the panel.");
            Row("Combat","Select the enemy name to switch targets. Kill shield aides first. Defend recharges 2 NE. Breach interrupts a windup. Override works once per target. Vent clears a hazard.");
            Row("Party","Sheet spends points on attributes and training. Rows opens Formation so you can talk and finish favors. Coverage sells maps and insurance for game credits.");
        }

        void Coverage()
        {
            Frame(F("Benefits   /   {0} cr",S.credits));
            ui.Text(34,101,W-68,77,"Life™ · 980 cr due. Vestige takes 1 cr per kill. All plans use fictional credits for this run only.",23,ui.Accent,true);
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
            ui.Portrait(34,119,184,kit.Portraits[kit.Role(member)]);
            ui.Text(246,104,W-282,116,file.text,26);
            string reaction=game.Has("subscribed") ? file.reaction : "No corporate coverage. We look after each other.";
            ui.Text(246,220,W-282,87,reaction,22,Mint);
            ui.Box(32,321,W-64,152);
            ui.Text(50,325,W-100,78,game.Pending(member) ? file.errand : file.thanks,24,White,true);
            var where=F("{0} / {1} · {2},{3}",data.Areas[site.area].name,site.name,site.cell%10,site.cell/10);
            ui.Text(50,407,W-100,58,F("{0}    /    {1} +{2} {3}",game.Pending(member)?where:(Phrase)"Completed",perk.id,perk.amount,perk.stat),22,ui.Accent,true);
            if (S.party.Any(m=>m.id==file.partner))
                ui.Text(35,480,W-70,80,file.exchange,21,Blue);
            bool can=game.AtErrand(member) && !game.Fighting && member.hp>0;
            ui.Button(32,564,W-64,70,can?F("Help {0}",member.name):game.Pending(member)?F("Visit the site with {0}",member.name):"Favor complete",
                can?()=>Play("favor "+member.id):null,true);
        }

        void Branches(Member member)
        {
            ui.Text(32,248,W-64,51,"Learn a foundation in Training, then spend 1 SP on one permanent branch per row.",22,Mint);
            int i=0;
            foreach (string root in Stats.Training)
            {
                int y=308+80*i++;
                int col=0;
                float width=(W-218)/2;
                ui.Text(32,y,151,69,root,23,member.learned.Contains(root)?White:Muted,true);
                foreach (var skill in data.Effects.Values.Where(x=>x.parent==root))
                {
                    bool learned=member.learned.Contains(skill.id);
                    var label=F(learned?"{0}  +{1} {2} · learned":"{0}  +{1} {2}",skill.id,skill.amount,skill.stat);
                    ui.Button(184+col++*width,y,width-8,69,label,game.CanTrain(member,skill.id)?()=>Play("train "+member.id+" "+skill.id):null);
                }
            }
        }
    }
}

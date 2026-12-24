using System;
using System.Linq;
using static Cyber.Phrase;
using static Cyber.Portal;

namespace Cyber
{
    /// <summary>Opening guidance follows the live quest, party and encounter. No tutorial commands or turns.</summary>
    internal sealed partial class Shell
    {
        bool guideNewGame=true, hintTouch, hintPad;
        bool Opening => S.area=="1A" || S.area=="city" && !game.Has("rescued");
        bool ShowingHints => S.guided && Opening;
        static Phrase TipsLabel(bool on) => on?"Guided opening   /   On":"Guided opening   /   Off";
        Phrase InputHint(Phrase keyboard,Phrase pad,Phrase touch) => hintTouch?touch:hintPad?pad:keyboard;

        /// <summary>The kiosk and guided entry share one real cancellation and journal entry.</summary>
        void Invoice()
        {
            var bill=game.Here;
            var cancel=bill.choices[0];
            bool denied=game.Has(cancel.flag);
            float x=M-345;
            ui.Box(-W,-720,W*3,2160,"#01090699");
            ui.Window(x-36,36,762,648,true);
            ui.Barcode(x,88);
            ui.Text(x+85,75,603,52,"VESTIGE CIVIC    /    INVOICE 000001",23,Mint,true);
            ui.Plate("GlowingLineThin",x,112,690,36,ui.Accent);
            ui.Text(x,146,685,73,"Life™ renewal",49,White,true);
            ui.Text(x,219,690,44,bill.text,24,Muted);
            ui.Panel(x,279,690,137);
            ui.Text(x+22,288,432,53,"Existence   /   one lifetime",24,White,true);
            ui.Text(x+458,288,207,53,F("{0} cr",bill.fee),28,White,true,true);
            ui.Box(x+21,345,648,2,Mint);
            ui.Text(x+22,352,432,53,F("Available   /   {0}",game.Lead.name),24,White,true);
            ui.Text(x+458,352,207,53,F("{0} cr",S.credits),28,S.credits<bill.fee?Red:Mint,true,true);
            Phrase prompt=denied?cancel.reply:"Insufficient funds. You may apply to stop existing.";
            ui.Text(x+3,422,682,76,prompt,24,denied?Gold:White,true);
            if (ShowingHints)
                ui.Text(x+3,499,680,46,denied?"You can turn off Guided opening in Pause.":InputHint("Tab selects a button. Enter confirms.",
                    "Use the D-pad to choose and the bottom face button to confirm.","Tap a button to respond."),21,Mint);
            if (denied) ui.Button(x,556,690,78,"Back to Arrears Row",Back,true);
            else
            {
                ui.Button(x+224,556,466,78,cancel.label,()=>Play("choose 0"),true,"Inventory_Notes");
                ui.Button(x,556,211,78,"Back",Back);
            }
        }

        /// <summary>Leave room for the action tray, hazard warnings, combat results and up to four vitals.</summary>
        void Orientation()
        {
            if (!ShowingHints || !note.Empty || Compact && !NearbyHazard().Empty && !game.Fighting) return;
            var (title,body)=S.area=="city"?StreetTip():IntakeTip();
            if (body.Empty) return;
            float cameraSpace=ShowCamera && !Compact && !game.Fighting ? 88 : 0;
            float w=Math.Min(588,W-Dock-36-cameraSpace);
            int y=game.Fighting?Compact?503:526:16;
            if (Compact)
            {
                ui.Panel(16,y,w,65,"#03140DEB");
                ui.Text(31,y+3,w-30,59,body,22,White,true);
                return;
            }
            ui.Panel(18,y,w,105,"#03140DF5",ui.Accent);
            ui.Plate("SignalFull",34,y+10,25,25,ui.Accent);
            ui.Text(71,y+4,w-65,35,F("ORIENTATION   /   {0}",title),20,ui.Accent,true);
            ui.Text(35,y+38,w-34,60,body,22,White,true);
        }

        Phrase TargetHint() => InputHint("T cycles targets","Left trigger cycles targets","Tap a foe to target");

        Phrase Steps() => InputHint("WASD steps one square. Q and E turn.",
            "Left stick steps one square. Shoulder buttons turn.",
            Compact?"Swipe low to step. Swipe left or right in the middle to turn.":"Tap arrows to step or turn. Swipe left or right to turn.");

        Phrase ContactHint(Phrase name) => InputHint(F("Press Space for {0}.",name),
            F("Press the left face button for {0}.",name),F("Tap {0}.",name));

        (Phrase,Phrase) StreetTip()
        {
            var site=game.Here;
            if (site?.id is "Ivy" or "Hex")
            {
                if (S.party.Any(m=>m.id==site.id))
                    return ("Crew",Compact?"Open the full HUD for Rows. Move your crew between fights for free.":"Open Rows to protect a rear ally with a front fighter.");
                return ("Recruitment",F("{0} Joining is free. You can come back later.",ContactHint(site.name)));
            }
            if (!game.Has("refused"))
                return ("Billing",site?.id=="bill"?ContactHint(site.name):F("Return to billing at 2,1. {0}",Steps()));
            if (!game.Has("flyer"))
            {
                if (site?.id=="courier") return ("Courier",F("{0} Pocket the flyer to unlock Intake 01.",ContactHint(site.name)));
                if (S.facing==0 && S.cell is 12 or 22)
                    return ("Movement",F(S.cell==12?"Step forward twice to reach the courier. {0}":"One step forward to the courier. {0}",Steps()));
                return ("Movement",F("Find the courier at 2,3. {0}",Steps()));
            }
            if (site?.id=="courier" && !S.journal.Any(entry=>entry.site=="Ivy"))
                return ("Recruitment","Ivy, a medic, is one step west. Go three steps north to Intake 01 with or without her.");
            if (site?.id=="hatch")
                return ("One-way entry",F("The hatch seals behind you. {0}",ContactHint(site.name)));
            if (S.cell==52)
                return ("Equipment",InputHint("Press I for your pack. C opens your sheet and equipped gear.",
                    "Top face button opens your pack. Select opens your sheet.",
                    Compact?"Tap the eye for Pack and Sheet.":"Tap Pack for supplies or Sheet to see equipped gear."));
            return ("Intake 01",F("Find the hatch at 2,6. {0}",Steps()));
        }

        (Phrase,Phrase) IntakeTip()
        {
            if (game.Fighting) return S.won==0?FirstTurnTip():default;
            if (S.won==1 && game.Searchable.Any())
            {
                bool other=game.Here!=null && game.Available(game.Here);
                return ("Recovery",other?"Choose Search remains for credits and supplies. XP is automatic.":
                    F("{0} Collect all to claim the payout.",ContactHint("Search remains")));
            }
            if (game.Here?.id=="lot" && (!game.Has("lot/0") || !game.Has("lot/1")))
                return ("Supplies",F("{0} Patches restore HP. Ampoules restore nano energy.",ContactHint(game.Here.name)));
            if (S.cell==12 && S.won==0)
                return ("Intake","Head north toward the relief bin. A nearby enemy starts turn-based combat.");
            if (game.Here?.id=="drop")
                return ("Orientation complete",F("{0} The next ladder is on your own time.",ContactHint(game.Here.name)));
            return default;
        }

        (Phrase,Phrase) FirstTurnTip()
        {
            Phrase title=F("{0}   /   one action",game.Actor.name);
            if (Compact && !tray) return (title,InputHint("Open Actions or use 1–6. H shows the HUD.",
                "Choose Actions with the D-pad. Left stick click shows the HUD.","Tap Actions for skills. Tap the eye for the full HUD."));
            if (!game.CanAttack(Mark))
            {
                if (game.Protected(game.Actor))
                    return (title,"Rear melee is blocked. Move to the front or defend for up to 2 NE.");
                if (game.Actor==game.Lead && Game.Distance(S.cell,Mark.cell)>1)
                    return (title,InputHint("Out of reach. Use WASD to step closer or press 4 to defend.",
                        "Out of reach. Step closer with the left stick or select Defend.",
                        Compact?"Out of reach. Swipe low to step closer or use the shield under Actions.":
                        "Out of reach. Tap an arrow to step closer or tap Defend."));
                return (title,"Out of reach. Only the party leader can move the crew. Defend restores up to 2 NE.");
            }
            if (Compact && !tray && (hintPad || hintTouch))
                return (title,"Select your weapon to attack. Open Actions for skills, items and defense.");
            if (CombatAction(1).click!=null)
                return (title,InputHint(F("Space attacks. Press 2 for {0} (2 NE) or 4 to defend (+2 NE).",data.Jobs[game.Actor.job].ability),
                    "Left face button attacks. Use the D-pad to select a skill or Defend (+2 NE).",
                    Compact?"Tap your weapon to attack. The shield under Actions defends (+2 NE).":
                    "Tap Attack or spend 2 NE on your class skill. Defend recovers up to 2 NE."));
            return (title,InputHint("Space attacks. Press 4 to defend and recover up to 2 NE.",
                "Left face button attacks. Select Defend to recover up to 2 NE.",
                Compact?"Tap your weapon to attack. The shield under Actions defends (+2 NE).":
                "Tap Attack or Defend. Defending restores up to 2 NE."));
        }
    }
}

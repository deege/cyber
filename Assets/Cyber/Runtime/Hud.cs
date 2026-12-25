using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        /// <summary>Keep the destination and its instructions together. A choice of routes has no single pin.</summary>
        (Phrase text,string target) Goal()
        {
            (Phrase,string) Quest(string flag)
            {
                var quest=data.Quests[flag];
                return (quest.hint,quest.target);
            }
            if (S.party.Any(game.AtErrand)) return ("Open Rows for a favor",null);
            if (S.area=="mile")
            {
                if (game.Has("proof")) return Quest("broadcast");
                return game.Has("power")?("Vault lift · 2,6","vaultLift"):Quest("power");
            }
            if (S.area == "city")
            {
                if (game.Has("second")) return game.Has("rail")?("FareWell · 5,5","FareWell Rail"):("Free crossing · 1,7","foot");
                if (!game.Has("refused")) return (game.Here?.id=="bill"?"Cancel Life™":"Check your bill at 2,1","bill");
                if (!game.Has("flyer")) return (game.Here?.id=="courier"?"Pocket the flyer":"Meet the courier at 2,3","courier");
                return (game.Here?.id=="hatch"?"Enter Intake. The hatch seals.":"Enter Intake at 2,6","hatch");
            }
            if (S.area=="vault")
            {
                if (game.Has("proof")) return ("Radio lift · 5,1","delivery");
                return Quest(game.Has("unseal")?"proof":"unseal");
            }
            if (S.area == "3" && !game.Has("rescued")) return Quest("rescued");
            if (S.area=="2A" && !game.Has("open") && !game.Has("diverted"))
                return game.Has("primed")?("West manifold · 1,3","manifold"):("East gate or west pump",null);
            if (S.area=="2B" && S.cell==35 && !game.Open(35,45)) return ("Drain here or go south",null);
            var ladder=data.Sites.Values.First(s=>s.area==S.area && s.kind=="ladder");
            return (F("Take the ladder at {0},{1}",ladder.cell%10,ladder.cell/10),ladder.id);
        }

        Phrase NearbyHazard()
        {
            var danger = data.Sites.Values.FirstOrDefault(s=>s.area==S.area && s.kind=="hazard"
                && Game.Distance(S.cell,s.cell)==1 && !S.seen.Contains(S.area+"/"+s.cell));
            if (danger!=null)
            {
                string side = "NESW"[Array.IndexOf(Catalog.Steps,danger.cell-S.cell)].ToString();
                return game.HazardLoss(danger) is int loss && loss>0 ?
                    F("{0} / {1} · -{2} HP",side,danger.name,loss) : F("{0} / {1} · safe",side,danger.name);
            }
            return default;
        }

        void Conversation()
        {
            var s = game.Here;
            Frame(F("Contact    /    {0}",s.name));
            bool portrait = !string.IsNullOrEmpty(s.model);
            if (portrait) ui.Portrait(45,130,180,kit.Portraits[s.model]);
            int x = portrait ? 252 : 45;
            string prompt = s.id == "Sol" && game.Has("rescued") ? "Sol is free. Take the eastern branch south to the return ladder." : s.text;
            var solved=game.CompletedControl(s);
            bool clear=s.id=="sluice" && game.Open(35,45);
            if (clear) prompt="North walk clear. The crew walk starts south of here. Check the shift board before punching out.";
            else if (solved!=null) prompt=solved.reply;
            ui.Text(x,111,W-x-52,215,prompt,30);
            if (clear || solved!=null || s.id=="Sol" && game.Has("rescued")) return;
            for (int i=0;i<s.choices.Length;i++)
            {
                int index=i;
                var c = s.choices[i];
                bool blocked = c.recruit && (S.party.Count==4 || S.party.Any(m=>m.id==s.Person))
                    || !string.IsNullOrEmpty(c.job) && !S.party.Any(m=>m.job==c.job && m.hp>0)
                    || !string.IsNullOrEmpty(c.gift) && game.Has(s.id+"/"+i);
                ui.Button(45,318+81*i,W-90,73,blocked ? F("{0}  /  unavailable",c.label) : c.label,
                    blocked ? null : () => Play("choose "+index),i==0);
            }
        }

        string ProgramBlock(Product p) => game.Actor.nano<p.energy ? "Low energy" :
            string.IsNullOrEmpty(p.effect) && !game.InRange(Mark,p.range) ? "Out of range" : null;

        void Programs()
        {
            Frame(F("Programs   /   {0} · {1} NE",game.Actor.name,game.Actor.nano));
            int i=0;
            foreach (var id in game.Actor.programs)
            {
                var p = data.Items[id];
                string block=ProgramBlock(p);
                Phrase info=block!=null ? block : !string.IsNullOrEmpty(p.effect) ? p.note :
                    F("{0} dmg to {1}",game.Resolved(Mark,game.NanoDamage(game.Actor,p)-game.Resistance(Mark)),TargetName(Mark));
                ui.Button(42,126+i*98,W-84,78,F("{0}    /    {1} NE    /    {2}",p.name,p.energy,info),block!=null ? null : ()=>
                {
                    if (string.IsNullOrEmpty(p.effect)) Play("cast "+id+" "+action);
                    else { action="cast "+id+" "; Open("Target"); }
                });
                i++;
            }
        }

        void Target()
        {
            Frame("Select recipient");
            int i=0;
            foreach (var m in S.party)
            {
                ui.Button(42,126+i*98,W-84,78,F("{0}    /    {1} HP",m.name,m.hp),
                    m.hp==0 && action!="medic " ? null : ()=>Play(action+m.id));
                i++;
            }
        }
    }
}

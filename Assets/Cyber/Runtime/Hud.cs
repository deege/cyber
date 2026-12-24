using System;
using System.Linq;
using static Cyber.Portal;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Shell
    {
        Phrase Goal()
        {
            if (S.party.Any(game.AtErrand)) return "Favor ready · Formation";
            if (S.area=="mile")
            {
                if (game.Has("proof")) return data.Quests["broadcast"].hint;
                return game.Has("power")?"Vault lift · 2,6":data.Quests["power"].hint;
            }
            if (S.area == "city")
            {
                if (game.Has("second")) return game.Has("rail")?"FareWell · 5,5":"Free crossing · 1,7";
                if (!game.Has("refused")) return data.Quests["refused"].hint;
                return !game.Has("flyer") ? "Courier  /  north of billing" : "Intake 01  /  north of courier";
            }
            var warning=NearbyHazard();
            if (!warning.Empty) return warning;
            if (S.area=="vault")
            {
                if (game.Has("proof")) return "Radio lift · 5,1";
                return data.Quests[game.Has("unseal")?"proof":"unseal"].hint;
            }
            if (S.area == "3" && !game.Has("rescued")) return data.Quests["rescued"].hint;
            if (S.area=="2A" && !game.Has("open") && !game.Has("diverted"))
                return game.Has("primed")?"West manifold · 1,3":"East gate or west pump";
            if (S.area=="2B" && S.cell==35 && !game.Open(35,45)) return "Drain here or go south";
            return F("Find ladder  /  {0}",data.Sites.Values.First(s => s.area == S.area && s.kind == "ladder").name);
        }

        Phrase NearbyHazard()
        {
            var danger = data.Sites.Values.FirstOrDefault(s=>s.area==S.area && s.kind=="hazard"
                && Game.Distance(S.cell,s.cell)==1 && !S.seen.Contains(S.area+"/"+s.cell));
            if (danger!=null)
            {
                string side = "NESW"[Array.IndexOf(Catalog.Steps,danger.cell-S.cell)].ToString();
                return game.Best("Detection")>=danger.trap ? F("{0} / {1} · safe",side,danger.name) : F("{0} / {1} · -{2} HP",side,danger.name,danger.loss);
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

        void Programs()
        {
            Frame(F("Programs   /   {0} NE",game.Actor.nano));
            int i=0;
            foreach (var id in game.Actor.programs)
            {
                var p = data.Items[id];
                ui.Button(42,126+i*98,W-84,78,F("{0}    /    {1} NE    /    {2}",p.name,p.energy,p.range>0 ? F("{0} dmg before resistance",game.NanoDamage(game.Actor,p)) : (Phrase)p.note),game.Actor.nano<p.energy ? null : ()=>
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
                ui.Button(42,126+i*98,W-84,78,F("{0}    /    {1} HP",m.name,m.hp),()=>Play(action+m.id));
                i++;
            }
        }
    }
}

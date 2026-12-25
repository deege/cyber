using System;
using System.Linq;

namespace Cyber
{
    internal sealed partial class Policy
    {
        /// <summary>Only a retry can switch combat decisions after the last transfer of a failed run.</summary>
        internal (int prefix,string style)? Retry { get; init; }

        /// <summary>Use targets, warnings, costs and projections shown in combat. Never peek at rolls or unrevealed spawns.</summary>
        string Decision()
        {
            bool retry=Retry.HasValue && Commands.Count>=Retry.Value.prefix;
            string style=retry?Retry.Value.style:Style;
            string cue=retry?"both":Plan.Cue;
            var a=G.Actor;
            var visible=G.Foes.Where(e=>G.Sight(S.cell,e.cell));
            bool novice=style=="inexperienced", careful=style=="cautious", tank=style=="tank";
            var target=novice?visible.First():visible.OrderBy(G.Shielded)
                .ThenByDescending(G.WindingUp).ThenBy(e=>e.hp).First();
            bool wind=G.WindingUp(target);
            bool skill=Plan.Without!=G.Data.Jobs[a.job].ability && a.nano>=2;
            string ability="ability "+target.id;
            string attack="attack "+target.id;
            var patient=S.party.OrderBy(m=>(double)m.hp/G.Sheet(m)["Health"]).First();
            int missing=G.Sheet(patient)["Health"]-patient.hp;
            if (a.job=="Medic" && skill && (patient.hp==0 || missing>=(careful?12:novice?30:21)))
                return "medic "+patient.id;
            if (patient.hp==0 && S.bag.Contains("shock")) return "use "+patient.id+" shock";
            string hint=cue=="default"?null:S.SupplyHint(G.Data,a);
            bool wounded=hint=="patch" && cue is "wounded" or "both";
            if ((wounded || G.Lead.hp<(careful?23:novice?10:16)) && S.bag.Contains("patch")) return "use lead patch";
            if (wind && careful && G.Type(target).allRows && !G.InFinalPhase(target) &&
                G.Threat(target).Render().StartsWith(a.rear?"REAR":"FRONT")) return "row "+a.id;
            if (skill && a.job=="Tech" && G.CanOverride(target) && (!novice || wind)) return ability;
            if (skill && a.job=="Fighter" && !G.Protected(a) && G.InRange(target,1)
                && (!novice || wind) && (style!="aggressive" || wind)) return ability;
            if (wind && style=="nano" && a.programs.Contains("shell") && a.nano>=G.Data.Items["shell"].energy
                && Plan.Without!="shell" && patient.hp>0 && !patient.statuses.Any(s=>s.id=="Foam"))
                return "cast shell "+patient.id;
            if (wind && !novice && Plan.Without!="vent" && G.Vent!=null &&
                (G.HazardLoss(G.Vent)==null || !G.CanAttack(target))) return "vent";
            if ((tank || careful) && (a.statuses.Any(s=>s.id=="Scrambled") ||
                wind && (!G.CanAttack(target) || a.nano<2))) return "defend";
            if (hint=="cell" && cue is "low" or "both") return "use "+a.id+" cell";
            bool surge=skill && a.job=="Caster" && G.InRange(target,3);
            if (surge && (G.Foes.Count>1 || style=="budget" || G.Resistance(target)>=5)) return ability;
            if (Plan.Without!="spark" && a.programs.Contains("spark") && a.nano>=G.Data.Items["spark"].energy &&
                G.InRange(target,G.Data.Items["spark"].range) && (!novice || !G.CanAttack(target)))
                return "cast spark "+target.id;
            if (surge && (!novice || !G.CanAttack(target))) return ability;
            if (style=="nano" && a.nano<2 && a.programs.Count>0)
                return S.bag.Contains("cell")?"use "+a.id+" cell":"defend";
            if (G.CanAttack(target)) return attack;
            if (G.Protected(a)) return "row "+a.id;
            if (a==G.Lead && Game.Distance(S.cell,target.cell)>1)
            {
                int step=Array.FindIndex(Catalog.Steps,d=>Game.Distance(S.cell+d,target.cell)==1);
                if (step>=0 && !G.Foes.Any(e=>e.cell==S.cell+Catalog.Steps[step]))
                    return "move "+((step-S.facing+4)%4);
            }
            var other=visible.FirstOrDefault(G.CanAttack);
            return other!=null?"attack "+other.id:"defend";
        }
    }
}

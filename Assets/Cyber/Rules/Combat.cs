using System;
using System.Collections.Generic;
using System.Linq;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Game
    {
        readonly List<string> order = new();
        readonly HashSet<string> winding = new(), overridden = new(), braced = new();
        readonly HashSet<string> billed = new();

        /// <summary>A second Breach still guards and hits, but cannot cancel the follow-up strike.</summary>
        internal bool Braced(Mutant e) => braced.Contains(e.id);
        readonly HashSet<string> bookedRear = new();
        internal Phrase Threat(Mutant e) => Type(e).allRows ?
            InFinalPhase(e) ? "BOTH ROWS · DEFEND" : bookedRear.Contains(e.id) ? "REAR · MOVE FRONT" : "FRONT · MOVE REAR" :
            Type(e).drain>0 && InFinalPhase(e) ? "SEIZURE · SPEND NE" : Braced(e) ? "BRACED · DEFEND" :
            Type(e).shove ? "ROW PUSH · DEFEND" : Type(e).status=="Scrambled" ? "AIM JAM · DEFEND" : "INCOMING SWEEP";
        internal bool Shielded(Mutant enemy) => Foes.Any(x => x != enemy && x.hp > 0 && Type(x).behavior == "ward");
        internal bool CanOverride(Mutant enemy) => !overridden.Contains(enemy.id) && InRange(enemy,3)
            && (order.Contains(enemy.id) || WindingUp(enemy));
        internal Site Vent => Data.Sites.Values.FirstOrDefault(site => site.area == S.area && site.kind == "hazard"
            && !S.seen.Contains(S.area + "/" + site.cell));
        /// <summary>Resolved damage for the most recent command. Zero is a miss or dodge.</summary>
        internal readonly List<(string enemy, int cell, string source, int amount, bool critical, string victim)> Impacts = new();
        internal string SupportPulse { get; private set; }
        internal readonly List<string> Strikes = new();
        internal bool WindingUp(Mutant e) => winding.Contains(e.id);
        internal readonly List<Mutant> Foes = new();
        internal bool Fighting => Foes.Count > 0;
        internal Mutant Boss => Foes.Find(e=>Type(e).phaseAt>0);
        internal bool InFinalPhase(Mutant e) => e.hp>0 && e.hp<=Type(e).phaseAt;
        internal int Armor(Mutant e) => InFinalPhase(e) && Type(e).allRows ? 0 : Type(e).armor;
        internal int Resistance(Mutant e) => InFinalPhase(e) && Type(e).drain>0 ? 0 : Type(e).resist;

        void Engage(Mutant e)
        {
            Foes.Add(e);
            var b=Type(e);
            if (b.phaseAt<=0) return;
            Say(F("{0}  /  {1}",b.name,InFinalPhase(e)?b.warning:b.intro));
            if (GroupCoverage(e)) Say("Group coverage for 3+ crew. Repeat hits on this boss deal one-third damage until the next round.");
        }
        internal Member Actor => Fighting && !Over ? S.party.Find(m => m.id == order[0]) : Lead;
        internal Beast Type(Mutant e) => Data.Beasts[Data.Spawns[e.id].beast];
        /// <summary>Remaining actor IDs in this round, excluding the current turn and incapacitated allies.</summary>
        internal IEnumerable<string> Upcoming => order.Skip(1).Where(id=>!S.party.Any(m=>m.id==id && m.hp==0));
        internal bool Protected(Member m) => m.rear && S.party.Any(x => !x.rear && x.hp > 0);
        internal bool Near(Mutant e) => e.revealed && InRange(e, 2);

        internal bool Sight(int a, int b)
        {
            if (a == b || a / 10 != b / 10 && a % 10 != b % 10) return false;
            int step = Math.Sign(b - a) * (a / 10 == b / 10 ? 1 : 10);
            while (a != b)
            {
                if (!Open(a, a + step)) return false;
                a += step;
            }
            return true;
        }

        void Begin(Mutant first, int advantage)
        {
            Say(F(advantage < 0 ? "Ambushed by {0}" : advantage > 0 ? "Intercepted {0}" : "Contact / {0}",Type(first).name));
            foreach (var foe in Local.Where(Near)) Engage(foe);
            Round(advantage);
            Resolve();
        }

        void Round(int advantage = 0)
        {
            billed.Clear();
            var speeds = S.party.Where(m => m.hp > 0).Select(m => (m.id, speed: Sheet(m)["Initiative"] + advantage))
                .Concat(Foes.Select(e => (e.id, speed: Type(e).initiative)));
            order.AddRange(speeds.OrderByDescending(x => x.speed).Select(x => x.id));
        }

        bool Row(Member m)
        {
            if (m == null || m.hp <= 0 || Fighting && m != Actor) return false;
            m.rear = !m.rear;
            Say(F(m.rear ? "{0} to rear" : "{0} to front",m.name));
            return !Fighting || EndAction();
        }

        bool Combat(string op, string id, string target)
        {
            var m = Actor;
            if (op == "vent" && Vent != null) return VentLine(Vent);
            if (op == "defend")
            {
                Apply(m, "Cover");
                m.statuses.RemoveAll(s=>s.id=="Scrambled");
                m.nano = Math.Min(Sheet(m)["Energy"],m.nano + 2);
                Say(F("{0} takes cover and recharges.",m.name));
                return EndAction();
            }
            if (op == "medic" && m.job == "Medic" && m.nano >= 2)
            {
                var ally = S.party.Find(x => x.id == id);
                if (ally == null) return false;
                Spend(2);
                Heal(ally, Sheet(m).MedicPower);
                ally.statuses.RemoveAll(s => Data.Effects[s.id].amount < 0);
                Apply(ally,"Foam");
                SupportPulse = "medic";
                Say(F("{0} stabilized and shielded.",ally.name));
                return EndAction();
            }
            if (op == "cast" && m.programs.Contains(id))
            {
                var program = Data.Items[id];
                if (m.nano < program.energy) return false;
                if (!string.IsNullOrEmpty(program.effect))
                {
                    var ally = S.party.Find(x => x.id == target && x.hp > 0);
                    if (ally == null) return false;
                    Apply(ally, program.effect);
                    SupportPulse = "shield";
                    Say(F("{0} / {1}",ally.name,program.name));
                }
                else
                {
                    var e = Foes.Find(x => x.id == target);
                    if (!InRange(e, program.range)) return false;
                    Hit(e, ProgramPower(m,program,e), program.id);
                }
                Spend(program.energy);
                return EndAction();
            }
            var foe = Foes.Find(x => x.id == id);
            if (op == "ability") return Ability(foe);
            if (op != "attack" || !CanAttack(foe)) return false;
            var stats = Sheet(m);
            bool gun = stats.Weapon?.ammo == true && S.bag.Remove("round");
            if (gun) S.ammo++;
            int power = stats[gun ? "Ranged" : "Melee"];
            string source = gun ? stats.Weapon.id : stats.Weapon?.id == "bar" ? "bar" : "strike";
            bool critical = Roll(ref S.combat) < stats["Critical"];
            if (critical) power *= 2;
            if (Roll(ref S.combat) >= stats["Accuracy"])
            {
                Impacts.Add((foe.id,foe.cell,source,0,false,null));
                Say(F("{0} missed.",m.name));
            }
            else Hit(foe, power - Armor(foe),source,critical);
            return EndAction();
        }

        internal int NanoDamage(Member m, Product program) => (program.power + Sheet(m)["Nano"]) *
            (program.percent > 0 ? program.percent : 100) / 100;

        /// <summary>Program power after resistance, before Hit applies shields and remaining health.</summary>
        internal int ProgramPower(Member m, Product program, Mutant foe) => NanoDamage(m,program) - Resistance(foe);

        internal static int VentPower(Site site) => site.loss * 3;

        /// <summary>Discharge a single pressurized pipe into the encounter and clear that grid hazard.</summary>
        bool VentLine(Site site)
        {
            S.seen.Add(S.area + "/" + site.cell);
            foreach (var enemy in Foes.Where(e => Sight(e.cell,S.cell)))
            {
                winding.Remove(enemy.id);
                Hit(enemy,VentPower(site),"vent");
            }
            Say(F("Line vented. {0}",Trigger(site)));
            return EndAction();
        }

        bool Ability(Mutant foe)
        {
            var m = Actor;
            if (m.nano < 2) return false;
            if (m.job == "Fighter" && !Protected(m) && InRange(foe, 1))
            {
                Apply(m, "Cover");
                Hit(foe,BreachPower(foe),Weapon(m)?.id=="bar" ? "bar" : "strike");
                if (!Braced(foe) && winding.Remove(foe.id)) braced.Add(foe.id);
            }
            else if (m.job == "Tech" && CanOverride(foe))
            {
                Hit(foe, Sheet(m).OverridePower,"override");
                overridden.Add(foe.id);
                if (!winding.Remove(foe.id)) order.Remove(foe.id);
            }
            else if (m.job == "Caster" && InRange(foe, 3))
            {
                int pulse = Sheet(m).PulsePower;
                Hit(foe,pulse,"nano");
                var other = Foes.FirstOrDefault(x => x != foe && InRange(x,3));
                if (other != null) Hit(other,pulse / 2,"nano");
            }
            else return false;
            Spend(2);
            return EndAction();
        }

        bool WithinSight(int from, int to, int range) => Distance(from, to) <= range && Sight(from, to);

        internal bool InRange(Mutant e, int range) => e != null && WithinSight(S.cell, e.cell, range);

        internal bool CanAttack(Mutant e)
        {
            var weapon = Weapon(Actor);
            bool dry = weapon?.ammo == true && !S.bag.Contains("round");
            int range = dry ? 1 : weapon?.range ?? 1;
            return InRange(e, range) && (!Protected(Actor) || range > 1);
        }

        void Spend(int cost)
        {
            Actor.nano -= cost;
            S.energy += cost;
        }

        /// <summary>Group coverage applies only to bosses facing at least three conscious characters.</summary>
        internal bool GroupCoverage(Mutant foe) => Type(foe).phaseAt>0 && S.party.Count(m=>m.hp>0)>=3;

        /// <summary>Misses never file a claim. The group rate replaces the aide discount to avoid stacking.</summary>
        internal bool RepeatClaim(Mutant foe) => billed.Contains(foe.id) && GroupCoverage(foe);

        internal int Resolved(Mutant foe,int damage)
        {
            if (RepeatClaim(foe)) damage/=3;
            else if (Shielded(foe)) damage/=2;
            return Math.Min(foe.hp,Math.Max(1,damage));
        }

        internal int BreachPower(Mutant foe) => Sheet(Actor)["Melee"] + (WindingUp(foe) && !Braced(foe) ? 6 : 2);

        void Hit(Mutant foe, int damage, string source, bool critical=false)
        {
            int value = Resolved(foe,damage);
            if (Type(foe).phaseAt>0) billed.Add(foe.id);
            Impacts.Add((foe.id,foe.cell,source,value,critical,null));
            bool opening=!InFinalPhase(foe);
            foe.hp -= value;
            S.dealt += value;
            Say(F("{0} hit {1} for {2}.",Actor.name,Type(foe).name,value));
            if (!opening || !InFinalPhase(foe)) return;
            // Never change a charged attack after the player has seen its warning.
            winding.Remove(foe.id);
            var b=Type(foe);
            Say(F("{0}  /  {1}  /  {2}",b.name,b.phase,b.warning));
        }

        void Apply(Member m, string id)
        {
            var effect = Data.Effects[id];
            if (effect.stacking == "refresh") m.statuses.RemoveAll(x => x.id == id);
            m.statuses.Add(new Status { id = id, left = effect.duration });
        }

        bool EndAction()
        {
            S.turns++;
            order.RemoveAt(0);
            foreach (var dead in Foes.Where(e => e.hp <= 0).ToList())
            {
                order.Remove(dead.id);
                winding.Remove(dead.id);
                Foes.Remove(dead);
                dead.unclaimed = true;
                Reward(Type(dead));
            }
            foreach (var e in Local.Where(e => Near(e) && !Foes.Contains(e))) Engage(e);
            if (Foes.All(e => !WithinSight(e.cell, S.cell, 2)))
            {
                if (Foes.Any()) Say("Contact broken.");
                Foes.Clear();
                winding.Clear();
                overridden.Clear();
                braced.Clear();
                bookedRear.Clear();
                billed.Clear();
                order.Clear();
                foreach (var m in S.party) m.statuses.Clear();
                return true;
            }
            Resolve();
            return true;
        }

        /// <summary>Advance enemy turns synchronously, stopping at a living player or immediate defeat.</summary>
        void Resolve()
        {
            while (!Over)
            {
                if (order.Count == 0) Round();
                var m = Actor;
                if (m != null && m.hp > 0)
                {
                    m.statuses.RemoveAll(s => --s.left <= 0);
                    return;
                }
                if (m == null)
                {
                    S.turns++;
                    EnemyTurn(Foes.Find(e => e.id == order[0]));
                }
                order.RemoveAt(0);
            }
        }

        internal IEnumerable<Member> Targets(Mutant e)
        {
            bool frontal = e.cell == Next(0) && Type(e).range == 1 && Type(e).behavior != "sweep";
            return S.party.Where(m => m.hp > 0 && !(frontal && Protected(m)));
        }

        void EnemyTurn(Mutant e)
        {
            var b = Type(e);
            if (!InRange(e, b.range))
            {
                var step = Catalog.Steps.Select(d => e.cell + d).Where(p =>
                    Open(e.cell, p) && p != S.cell && !Local.Any(x => x.cell == p))
                    .OrderBy(p => Distance(p, S.cell)).DefaultIfEmpty(-1).First();
                if (step >= 0) e.cell = step;
                Say(F("{0} advances.",b.name));
                return;
            }
            if (b.windupBonus > 0 && winding.Add(e.id))
            {
                if (b.allRows && !InFinalPhase(e))
                {
                    // Fix the operating list now so moving a patient can actually save them.
                    bool rear=Targets(e).OrderBy(m=>m.hp).First().rear;
                    if (rear) bookedRear.Add(e.id);
                    else bookedRear.Remove(e.id);
                    Say(rear ? "Rear row booked for surgery. Move to front." : "Front row booked for surgery. Move to rear.");
                }
                else if (Braced(e)) Say(F("{0} resists Breach until it strikes. Defend or use Override.",b.name));
                else if (b.shove) Say(F("{0} will knock a row back. Defend to hold position.",b.name));
                else if (b.status=="Scrambled") Say(F("{0} targets weapon sights. Defend to block the jam.",b.name));
                else if (InFinalPhase(e)) Say(F("{0} charges {1}. {2}",b.name,b.phase,b.warning));
                else Say(F("{0} winds up a row sweep. Defend or move away.",b.name));
                return;
            }
            winding.Remove(e.id);
            braced.Remove(e.id);
            Strikes.Add(e.id);
            var candidates = Targets(e).ToList();
            if (b.allRows && !InFinalPhase(e))
            {
                bool rear=bookedRear.Remove(e.id);
                candidates.RemoveAll(m=>m.rear!=rear);
                if (candidates.Count==0)
                {
                    Say("Operating table empty. ClotCo bills a cancellation fee of zero credits.");
                    return;
                }
            }
            var victim = b.behavior == "hunt" ? candidates.OrderBy(x => x.hp).First()
                : candidates[Roll(ref S.combat, candidates.Count)];
            foreach (var m in candidates)
            {
                bool both=b.allRows && InFinalPhase(e);
                if (m != victim && (b.behavior != "sweep" || !both && m.rear != victim.rear)) continue;
                Strike(e, m);
                if (Over) return;
            }
        }

        void Strike(Mutant e, Member m)
        {
            var b = Type(e);
            var stats = Sheet(m);
            if (Roll(ref S.combat) < stats["Evasion"]) {
                Impacts.Add((e.id,e.cell,e.id,0,false,m.name));
                Say(F("{0} dodged.",m.name));
                return;
            }
            int raw = b.damage + b.windupBonus + Roll(ref S.combat, 3) - stats["Defense"];
            int damage = Math.Min(m.hp, Math.Max(1, raw * (100 - stats["Physical"]) / 100));
            Impacts.Add((e.id,e.cell,e.id,damage,false,m.name));
            m.hp -= damage;
            if (b.drain>0 && InFinalPhase(e)) Repossess(e,m);
            S.taken += damage;
            Say(F("{0} hit {1} for {2}.",b.name,m.name,damage));
            bool covered=m.statuses.Any(s=>s.id=="Cover" || s.id=="Foam");
            if (m.hp>0 && b.shove && !covered && !m.rear)
            {
                m.rear=true;
                Say(F("{0} knocked to the rear.",m.name));
            }
            if (!string.IsNullOrEmpty(b.status) && (b.status!="Scrambled" || !covered) &&
                Roll(ref S.combat)>=stats["Neural"])
            {
                Apply(m,b.status);
                if (b.status=="Scrambled") Say(F("{0} lost 35 accuracy. Defend to reset sights.",m.name));
            }
            if (m.hp != 0) return;
            S.downs++;
            if (Recall(m)) return;
            if (m == Lead)
            {
                Defeat=F("{0} dealt {1} lethal damage at {2}/{3}",b.name,damage,S.area,S.cell);
                S.failure=Defeat.Render();
            }
            Say(F("{0} down.",m.name));
        }

        /// <summary>Repairs spend actual seized energy and never rewind the phase change.</summary>
        void Repossess(Mutant e,Member m)
        {
            int seized=Math.Min(m.nano,Type(e).drain);
            m.nano-=seized;
            int repair=Math.Min(Type(e).phaseAt-e.hp,seized*2);
            e.hp+=repair;
            Say(seized==0 ? (Phrase)"No energy to seize. Repairs denied." :
                F("Seized {0} NE from {1}. Trustee repaired {2} HP.",seized,m.name,repair));
        }

        /// <summary>Apply field or joining experience without reviving an incapacitated member.</summary>
        void GainExperience(Member m, int amount)
        {
            m.xp += amount;
            var job = Data.Jobs[m.job];
            while (m.xp >= (long)m.level * job.step)
            {
                m.level++;
                m.points++;
                m.skills += job.skillPoints;
                if (m.hp > 0) Heal(m, job.growth);
            }
        }

        void Reward(Beast b)
        {
            foreach (var m in S.party) GainExperience(m,b.xp);
            if (Foes.Count == 0) S.won++;
            Say(F("{0} recalled  /  +{1} XP per member",b.name,b.xp));
        }
    }
}

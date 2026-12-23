using System;
using System.Collections.Generic;
using System.Linq;

namespace Cyber
{
    internal sealed partial class Game
    {
        readonly List<string> order = new();
        readonly HashSet<string> winding = new();
        internal readonly List<string> Strikes = new();
        internal bool WindingUp(Mutant e) => winding.Contains(e.id);
        internal readonly List<Mutant> Foes = new();
        internal bool Fighting => Foes.Count > 0;
        internal Member Actor => Fighting && !Over ? S.party.Find(m => m.id == order[0]) : Lead;
        internal Beast Type(Mutant e) => Data.Beasts[Data.Spawns[e.id].beast];
        internal IEnumerable<string> Queue => order.Select(id =>
            S.party.Find(m => m.id == id)?.name ?? Type(Foes.Find(e => e.id == id)).name);
        internal bool Protected(Member m) => m.rear && S.party.Any(x => !x.rear && x.hp > 0);
        internal bool Near(Mutant e) => e.revealed && Distance(S.cell, e.cell) <= 2 && Sight(S.cell, e.cell);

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
            Foes.AddRange(Local.Where(Near));
            Say((advantage < 0 ? "Ambushed by " : advantage > 0 ? "Intercepted " : "Contact / ") + Type(first).name);
            Round(advantage);
            Resolve();
        }

        void Round(int advantage = 0)
        {
            var speeds = S.party.Where(m => m.hp > 0).Select(m => (m.id, speed: Sheet(m)["Initiative"] + advantage))
                .Concat(Foes.Select(e => (e.id, speed: Type(e).initiative)));
            order.AddRange(speeds.OrderByDescending(x => x.speed).Select(x => x.id));
        }

        bool Row(Member m)
        {
            if (m == null || m.hp <= 0 || Fighting && m != Actor) return false;
            m.rear = !m.rear;
            Say(m.name + (m.rear ? " to rear" : " to front"));
            return !Fighting || EndAction();
        }

        bool Combat(string op, string id, string target)
        {
            var m = Actor;
            if (op == "defend")
            {
                Apply(m, "Cover");
                Say(m.name + " takes cover.");
                return EndAction();
            }
            if (op == "medic" && m.job == "Medic" && m.nano >= 2)
            {
                var ally = S.party.Find(x => x.id == id);
                if (ally == null) return false;
                Spend(2);
                Heal(ally, 14 + Sheet(m)["Nano"]);
                ally.statuses.RemoveAll(s => Data.Effects[s.id].amount < 0);
                Say(ally.name + " stabilized.");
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
                    Say(ally.name + " / " + program.name);
                }
                else
                {
                    var e = Foes.Find(x => x.id == target);
                    if (!InRange(e, program.range)) return false;
                    Hit(e, program.power + Sheet(m)["Nano"]);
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
            if (Roll(ref S.combat) < stats["Critical"]) power *= 2;
            if (Roll(ref S.combat) >= stats["Accuracy"]) Say(m.name + " missed.");
            else Hit(foe, power - Type(foe).armor);
            return EndAction();
        }

        bool Ability(Mutant foe)
        {
            var m = Actor;
            if (m.nano < 2) return false;
            if (m.job == "Fighter" && !Protected(m) && InRange(foe, 1))
            {
                Apply(m, "Cover");
                Hit(foe, Sheet(m)["Melee"] + 3);
            }
            else if (m.job == "Tech" && InRange(foe, 3))
            {
                Hit(foe, Sheet(m)["Tech"] + 6);
                order.Remove(foe.id);
            }
            else if (m.job == "Caster" && InRange(foe, 3)) Hit(foe, Sheet(m)["Nano"] + 3);
            else return false;
            Spend(2);
            return EndAction();
        }

        internal bool InRange(Mutant e, int range) => e != null &&
            Distance(S.cell, e.cell) <= range && Sight(S.cell, e.cell);

        internal bool CanAttack(Mutant e)
        {
            var weapon = Sheet(Actor).Weapon;
            bool dry = weapon?.ammo == true && !S.bag.Contains("round");
            int range = dry ? 1 : weapon?.range ?? 1;
            return InRange(e, range) && (!Protected(Actor) || range > 1);
        }

        void Spend(int cost)
        {
            Actor.nano -= cost;
            S.energy += cost;
        }

        void Hit(Mutant foe, int damage)
        {
            int value = Math.Min(foe.hp, Math.Max(1, damage));
            foe.hp -= value;
            S.dealt += value;
            Say($"{Actor.name} hit {Type(foe).name} for {value}.");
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
                Reward(Type(dead));
            }
            foreach (var e in Local.Where(e => Near(e) && !Foes.Contains(e))) Foes.Add(e);
            if (!Foes.Any() || Foes.All(e => Distance(e.cell, S.cell) > 2 || !Sight(e.cell, S.cell)))
            {
                if (Foes.Any()) Say("Contact broken.");
                Foes.Clear();
                winding.Clear();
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
                Say(b.name + " advances.");
                return;
            }
            if (b.windupBonus > 0 && winding.Add(e.id))
            {
                Say(b.name + " winds up a row sweep. Defend or move away.");
                return;
            }
            winding.Remove(e.id);
            Strikes.Add(e.id);
            var candidates = Targets(e).ToList();
            var victim = b.behavior == "hunt" ? candidates.OrderBy(x => x.hp).First()
                : candidates[Roll(ref S.combat, candidates.Count)];
            foreach (var m in candidates)
            {
                if (m != victim && (b.behavior != "sweep" || m.rear != victim.rear)) continue;
                Strike(b, m);
                if (Over) return;
            }
        }

        void Strike(Beast b, Member m)
        {
            var stats = Sheet(m);
            if (Roll(ref S.combat) < stats["Evasion"]) { Say(m.name + " dodged."); return; }
            int raw = b.damage + b.windupBonus + Roll(ref S.combat, 3) - stats["Defense"];
            int damage = Math.Min(m.hp, Math.Max(1, raw * (100 - stats["Physical"]) / 100));
            m.hp -= damage;
            S.taken += damage;
            if (!string.IsNullOrEmpty(b.status) && Roll(ref S.combat) >= stats["Neural"]) Apply(m, b.status);
            Say($"{b.name} hit {m.name} for {damage}.");
            if (m.hp != 0) return;
            S.downs++;
            if (m == Lead) S.failure = $"{b.name} dealt {damage} lethal damage at {S.area}/{S.cell}";
            Say(m.name + " down.");
        }

        void Reward(Beast b)
        {
            S.credits += b.reward;
            foreach (var m in S.party)
            {
                m.xp += b.xp;
                var job = Data.Jobs[m.job];
                if (m.xp < m.level * job.step) continue;
                m.level++;
                m.points++;
                m.skills += job.skillPoints;
                Heal(m, job.growth);
            }
            if (Foes.Count == 0) S.won++;
            Say($"{b.name} recalled / +{b.reward} cr   +{b.xp} XP");
        }
    }
}

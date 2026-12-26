using System;
using System.Collections.Generic;
using System.Linq;
using static Cyber.Catalog;
using static Cyber.Phrase;

namespace Cyber
{
    /// <summary>Command boundary shared by live input, replay and decision policies.</summary>
    internal sealed partial class Game
    {
        internal const string Revision = "1.18";
        internal readonly Catalog Data;
        internal readonly State S;
        internal readonly List<string> Events = new();
        internal readonly List<(int turn,string area,int cell,Phrase line)> Messages = new();
        internal Phrase LastLine => Messages.Count==0?default:Messages[^1].line;
        internal Phrase Defeat { get; private set; }
        internal string Message { get; private set; }
        internal Member Lead => S.party[0];
        internal bool Over => S.success || Lead.hp <= 0;
        /// <summary>Only the first chapter result can resume into active gameplay.</summary>
        internal bool RescueCheckpoint => S.success && Lead.hp>0 && S.area=="city" && Has("rescued")
            && !Has("second") && !Has("broadcast");
        internal Site Here => Data.At(S.area,S.cell);
        internal IEnumerable<Mutant> Local => S.enemies.Where(e => e.hp > 0 && Data.Spawns[e.id].area == S.area);
        internal Stats Sheet(Member m) => new(Data, m);

        /// <summary>Read the equipped weapon without recalculating the entire sheet for a range or ammo check.</summary>
        internal Product Weapon(Member member)
        {
            Product weapon=null;
            foreach (string id in member.gear)
            {
                var item=Data.Items[id];
                if (item.slot=="Main") weapon=item;
            }
            return weapon;
        }
        internal int Best(string stat) => S.party.Where(m => m.hp > 0).Max(m => Sheet(m)[stat]);
        internal int Weight => S.bag.Sum(id => Data.Items[id].weight);
        internal int Capacity => S.party.Sum(m => Sheet(m)["Capacity"]);
        internal bool Has(string id) => string.IsNullOrEmpty(id) || S.flags.Contains(id);

        internal Game(Catalog data, State state)
        {
            Data = data;
            S = state;
            S.journal ??= new();
            if (S.schema != 1 || !data.Areas[S.area].Walk(S.cell) || S.packs.Any(id => !data.Versions.ContainsKey(id)))
                throw new ArgumentException("Incompatible save or missing pack.");
            foreach (var spawn in Data.Spawns.Values)
                if (!S.enemies.Any(e => e.id == spawn.id))
                    S.enemies.Add(new Mutant { id = spawn.id, cell = spawn.path[0],
                        hp = Data.Beasts[spawn.beast].hp, revealed = spawn.surprise == 0 });
            Discover();
        }

        internal static Game Start(Catalog data, int seed, string name, string job, int[] extra)
        {
            if (extra.Length != 7 || extra.Any(x => x < 0) || extra.Sum() != data.Points)
                throw new ArgumentException("Allocate all points.");
            uint n = (uint)seed;
            var g = new Game(data, new State { seed = seed, combat = n ^ 17391, patrol = n ^ 8527,
                checks = n ^ 31573, packs = data.Versions.Keys.ToList() });
            g.S.party.Add(g.Create("lead", name, job, extra));
            g.S.bag.AddRange(new[] { "patch", "patch", "cell" });
            if (g.Weapon(g.Lead).ammo) g.Give("round", 8);
            g.Say(F("Life™ invoice  /  {0} cr due. Select the billing kiosk.",data.Sites["bill"].fee));
            return g;
        }

        Member Create(string id, string name, string job, int[] extra)
        {
            var j = Data.Jobs[job];
            var m = new Member { id = id, name = name, job = job, gear = j.kit.ToList(),
                programs = j.programs.ToList(), stats = j.stats.Zip(extra, (a, b) => a + b).ToArray() };
            var stats = Sheet(m);
            m.hp = stats["Health"];
            m.nano = stats["Energy"];
            return m;
        }

        internal bool Act(string command)
        {
            Strikes.Clear();
            Impacts.Clear();
            SupportPulse = null;
            if (command=="continue" && RescueCheckpoint)
            {
                S.success=false;
                S.flags.Add("second");
                return Say("Sol marked Hollow Mile. Walk from 1,7 or take FareWell at 5,5.");
            }
            if (Over) return false;
            var parts = (command + "   ").Split(' ');
            string op = parts[0], id = parts[1], arg = parts[2];
            var member = S.party.FirstOrDefault(m => m.id == id);
            if (op == "move") return Move(int.Parse(id));
            if (op == "turn") return Turn(int.Parse(id));
            if (op == "use") return Use(member, arg);
            if (op == "row") return Row(member);
            if (Fighting) return Combat(op, id, arg);
            if (op == "collect") return Collect();
            if (op == "subscribe") return Subscribe(id);
            if (op == "clinic") return Treat(member);
            if (op == "choose") return Choose(int.Parse(id));
            if (op == "travel") return Travel();
            if (op == "buy" || op == "bulk" || op == "sell") return Trade(op, id);
            if (member == null) return false;
            if (op == "dismiss") return Dismiss(member);
            if (op == "favor") return Favor(member);
            if (op == "equip" || op == "remove") return Wear(member, arg, op == "equip");
            if (op == "train" && CanTrain(member,arg))
            {
                member.learned.Add(arg);
                member.skills--;
                return Say(F("{0} learned {1}",member.name,arg));
            }
            if (op != "raise" || member.points <= 0 || !Stats.Names.Contains(arg)) return false;
            member.stats[Array.IndexOf(Stats.Names, arg)]++;
            member.points--;
            return Say(F("{0} increased.",arg));
        }

        internal bool Say(Phrase line)
        {
            Messages.Add((S.turns,S.area,S.cell,line));
            string text=line.Render();
            Events.Add($"{S.turns}/{S.area}/{S.cell} {text}");
            Message = text;
            return true;
        }

        static int Roll(ref uint stream, int max = 100)
        {
            stream = unchecked(stream * 1664525u + 1013904223u);
            return (int)((stream >> 8) % max);
        }

        internal bool Open(int a, int b) => Data.Connected(S.area, a, b, S.flags);
        internal static int Distance(int a, int b) => Math.Abs(a / 10 - b / 10) + Math.Abs(a % 10 - b % 10);

        internal int Next(int direction) => S.cell + Steps[(S.facing + direction + 4) % 4];

        bool Turn(int delta)
        {
            if (Actor != Lead || Math.Abs(delta) != 1) return false;
            S.facing = (S.facing + delta + 4) % 4;
            return Advance(F("Facing {0}","NESW"[S.facing].ToString()));
        }

        /// <summary>Visited cells stay safe across retreats and schema 1 save reloads.</summary>
        bool Move(int direction)
        {
            if (Actor != Lead || direction < 0 || direction > 3) return false;
            int dest = Next(direction);
            if (!Open(S.cell, dest) || Local.Any(e => e.cell == dest)) return false;
            S.cell = dest;
            bool visited = S.seen.Contains(S.area + "/" + dest);
            Discover();
            var site = Here;
            if (!visited && site?.trap > 0) return Advance(Trigger(site));
            return Advance(site?.name ?? Data.Areas[S.area].name);
        }

        /// <summary>Null means detection bypasses the hazard. A hit always leaves the leader alive.</summary>
        internal int? HazardLoss(Site site) => Best("Detection") >= site.trap ? null :
            Math.Min(Lead.hp - 1, site.loss > 0 ? site.loss : 5);

        Phrase Trigger(Site site)
        {
            string hazard = site.kind == "hazard" ? site.name : "Collection needle";
            if (HazardLoss(site) is not int loss) return F("{0} / detected and bypassed.",hazard);
            Lead.hp -= loss;
            S.taken += loss;
            return F("{0} / -{1} HP",hazard,loss);
        }

        void Discover()
        {
            var key = S.area + "/" + S.cell;
            if (!S.seen.Contains(key)) S.seen.Add(key);
        }

        bool Advance(Phrase line)
        {
            Say(line);
            if (Fighting) return EndAction();
            S.turns++;
            foreach (var e in Local)
            {
                var spawn = Data.Spawns[e.id];
                if (!e.revealed && WithinSight(e.cell, S.cell, 2))
                {
                    e.revealed = true;
                    bool spotted = Best("Detection") + Roll(ref S.checks, 6) >= spawn.surprise;
                    Begin(e, spotted ? 20 : -20);
                    return true;
                }
                if (!e.revealed || spawn.path.Length < 2 || Roll(ref S.patrol, 3) == 0) continue;
                int i = (e.waypoint + 1) % spawn.path.Length;
                int next = spawn.path[i];
                if (Open(e.cell, next) && next != S.cell && !Local.Any(x => x.cell == next))
                {
                    e.waypoint = i;
                    e.cell = next;
                }
            }
            var enemy = Local.FirstOrDefault(Near);
            if (enemy != null) Begin(enemy, 0);
            return true;
        }

        bool Travel()
        {
            var site = Here;
            if (site == null || string.IsNullOrEmpty(site.to) || !Available(site)) return false;
            S.area = site.to;
            S.cell = site.arrival;
            S.facing = site.facing;
            S.turns++;
            Discover();
            if (site.id=="exit" && Has("rescued")) S.success = true;
            // Landing stations keep a low-health autosave recoverable without a purchase.
            bool treated = false, charged = false;
            int share = site.charge > 0 ? site.charge / S.party.Count(m => m.hp > 0) : 0;
            foreach (var m in S.party.Where(m => m.hp > 0))
            {
                var stats = Sheet(m);
                int charge = Math.Min(stats["Energy"],share);
                if (m.nano < charge)
                {
                    m.nano = charge;
                    charged = true;
                }
                int floor = stats["Health"] * site.recovery / 100;
                if (m.hp >= floor) continue;
                m.hp = floor;
                treated = true;
            }
            Phrase arrival = treated ? F("{0} Emergency care applied.",site.text) : site.text;
            return Say(charged ? F("Backup charge to {0} NE. {1}",share,arrival) : arrival);
        }

        /// <summary>Resolve the chosen switch setting from the saved flags, including alternate skill solutions.</summary>
        internal Choice CompletedControl(Site site) => site?.kind=="control"
            ? site.choices.FirstOrDefault(c=>!string.IsNullOrEmpty(c.flag) && Has(c.flag)) : null;

        bool Choose(int index)
        {
            var site = Here;
            if (site?.choices == null || index < 0 || index >= site.choices.Length || !Has(site.requires)
                || CompletedControl(site)!=null || site.id=="Sol" && Has("rescued")) return false;
            var c = site.choices[index];
            if (c.recruit && (S.party.Count >= 4 || S.party.Any(m => m.id == site.Person))) return false;
            if (!string.IsNullOrEmpty(c.job) && !S.party.Any(m=>m.job==c.job && m.hp>0)) return false;
            bool failed=!Has(c.requires) || !string.IsNullOrEmpty(c.check) && Best(c.check)<c.threshold;
            S.journal.Add(new Exchange {site=site.id,choice=index,failed=failed,turn=S.turns});
            if (failed) return Say(c.fail);
            if (!Has(c.flag)) S.flags.Add(c.flag);
            if (c.flag=="broadcast") S.success=true;
            string key = site.id + "/" + index;
            if (!string.IsNullOrEmpty(c.gift) && !Has(key))
            {
                Give(c.gift);
                S.flags.Add(key);
            }
            if (c.recruit)
            {
                var m = S.reserve.Find(x => x.id == site.Person);
                if (m == null)
                {
                    m = Create(site.Person, Data.Sites[site.Person].name, site.job, new int[Stats.Names.Length]);
                    GainExperience(m,site.experience);
                    if (Weapon(m)?.ammo == true) Give("round", 6);
                }
                S.reserve.Remove(m);
                S.party.Add(m);
            }
            if (!string.IsNullOrEmpty(c.flag) && Data.Edges.Any(edge=>edge.key==c.flag &&
                Local.Any(e=>e.cell==edge.b && S.cell==edge.a || e.cell==edge.a && S.cell==edge.b))) return Advance(c.reply);
            return Say(c.reply);
        }

        bool Dismiss(Member member)
        {
            if (member == Lead) return false;
            S.party.Remove(member);
            S.reserve.Add(member);
            return Say(F("{0} returned to {1}.",member.name,Data.Areas[member.id=="Sol" ? "city" : Data.Sites[member.id].area].name));
        }

        void Give(string id, int count = 1) => S.bag.AddRange(Enumerable.Repeat(id, count));

        /// <summary>Extra pack space needed at checkout. Weightless rounds never increase an existing overload.</summary>
        internal long SpaceNeeded(Product item,int count) =>
            item.weight==0 ? 0 : Math.Max(0,Weight+(long)item.weight*count-Capacity);

        bool Trade(string op, string id)
        {
            if (Here?.kind != "shop" || !Data.Items.TryGetValue(id, out var p) || p.kind=="Service") return false;
            if (op == "buy" || op == "bulk")
            {
                int count = op == "bulk" ? p.bulk : 1;
                int cost = op == "bulk" ? p.bulkCost : p.cost;
                if (count < 1 || !Here.stock.Contains(id) || S.credits < cost || SpaceNeeded(p,count)>0) return false;
                S.credits -= cost;
                S.purchases += cost;
                Give(id,count);
                if (count > 1) return Say(F("{0} x{1}  /  -{2} cr",p.name,count,cost));
            }
            else
            {
                if (!S.bag.Remove(id)) return false;
                S.credits += p.cost / 2;
                S.sales += p.cost / 2;
            }
            return Say(F("{0} / {1}",op,p.name));
        }

        internal IEnumerable<string> Replaced(Member m, Product p) => m.gear.Where(id =>
            Data.Items[id].slot == p.slot || p.twoHands && Data.Items[id].slot == "Off" ||
            p.slot == "Off" && Data.Items[id].twoHands);

        bool Wear(Member m, string id, bool equip)
        {
            if (!Data.Items.TryGetValue(id, out var p) || string.IsNullOrEmpty(p.slot)) return false;
            if (equip)
            {
                if (!S.bag.Remove(id)) return false;
                // Clamp HP and NE only against the finished loadout, as in the swap preview.
                foreach (var old in Replaced(m, p).ToList())
                {
                    m.gear.Remove(old);
                    Give(old);
                    Say(F("Removed {0}",Data.Items[old].name));
                }
                m.gear.Add(id);
            }
            else if (m.gear.Remove(id)) Give(id);
            else return false;
            var stats = Sheet(m);
            m.hp = Math.Min(m.hp, stats["Health"]);
            m.nano = Math.Min(m.nano, stats["Energy"]);
            return Say(F(equip ? "Installed {0}" : "Removed {0}",p.name));
        }

        bool Use(Member m, string id)
        {
            if (m == null || !S.bag.Contains(id)) return false;
            var item = Data.Items[id];
            if (item.kind == "Program" && !Fighting && !m.programs.Contains(id)) m.programs.Add(id);
            else if (m.hp > 0 && (id == "patch" || id == "cell"))
            {
                bool energy = id == "cell";
                int current = energy ? m.nano : m.hp;
                int max = Sheet(m)[energy ? "Energy" : "Health"];
                if (current >= max) return false;
                int restored = Math.Min(max, current + item.power);
                if (energy) m.nano = restored;
                else m.hp = restored;
            }
            else if (id == "shock" && m.hp <= 0) Heal(m, item.power);
            else return false;
            S.bag.Remove(id);
            S.supplies++;
            Say(F("{0} / {1}",m.name,item.name));
            return !Fighting || EndAction();
        }

        void Heal(Member m, int points) => m.hp = Math.Min(Sheet(m)["Health"], m.hp + points);
    }
}

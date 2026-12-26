using System;
using System.Collections.Generic;
using System.Linq;
using static Cyber.Phrase;

namespace Cyber
{
    /// <summary>Only non-combat snapshots can cross the persistence boundary.</summary>
    [Serializable] internal sealed class State
    {
        public int schema = 1, seed, credits = 1, cell = 12, facing, turns;
        public uint combat, patrol, checks;
        public string area = "city", failure;
        public bool success;
        // Older saves enter the HUD without opening orientation.
        public bool guided;
        public List<string> flags = new(), seen = new(), bag = new(), packs = new();
        public List<Member> party = new(), reserve = new();
        public List<Mutant> enemies = new();
        public List<Exchange> journal = new();
        public int won, taken, dealt, downs, ammo, energy, supplies;
        public int salvage, withheld, sales, purchases, care, coverage, fares, favors;

        /// <summary>Earlier saves carry their entire pre-statement balance forward.</summary>
        internal int OpeningBalance => credits-salvage-sales+withheld+purchases+care+coverage+fares+favors;

        /// <summary>Prioritize a wounded protagonist over an actor without enough energy for a class ability.</summary>
        internal string SupplyHint(Catalog data,Member actor)
        {
            var lead=party[0];
            if (lead.hp>0 && lead.hp*3<=new Stats(data,lead)["Health"] && bag.Contains("patch")) return "patch";
            return actor.nano<2 && bag.Contains("cell") ? "cell" : null;
        }

        /// <summary>Validate a decoded checkpoint through the same boundary in the player and the simulator.</summary>
        internal Game Restore(Catalog data)
        {
            var game=new Game(data,this);
            if (party.Count is <1 or >4 || party[0].id!="lead" || game.Over && !game.RescueCheckpoint || facing is <0 or >3 ||
                bag.Any(id=>!data.Items.TryGetValue(id,out var item) || item.kind=="Service") ||
                enemies.Any(e=>!data.Spawns.ContainsKey(e.id)))
                throw new ArgumentException("Invalid party or map data.");
            var ids=new HashSet<string>();
            foreach (var member in party.Concat(reserve))
            {
                if (!ids.Add(member.id) || string.IsNullOrEmpty(member.name) ||
                    member!=party[0] && (!data.Sites.TryGetValue(member.id,out var site) || site.Person!=member.id || site.job!=member.job) ||
                    member.programs.Distinct().Count()!=member.programs.Count ||
                    member.programs.Any(id=>!data.Items.TryGetValue(id,out var p) || p.kind!="Program"))
                    throw new ArgumentException("Invalid crew data.");
                var slots=new HashSet<string>();
                foreach (string id in member.gear)
                    if (!data.Items.TryGetValue(id,out var item) || string.IsNullOrEmpty(item.slot) ||
                        !slots.Add(item.slot) || item.twoHands && !slots.Add("Off"))
                        throw new ArgumentException("Invalid equipped items.");
                _=game.Sheet(member);
            }
            return game;
        }
    }

    /// <summary>Resolve the recorded conversation through the loaded language and content pack.</summary>
    [Serializable] internal sealed class Exchange
    {
        public string site;
        public int choice, turn;
        public bool failed;
    }

    [Serializable] internal sealed class Member
    {
        public string id, name, job;
        public int[] stats;
        public int hp, nano, xp, level = 1, points, skills;
        public bool rear;
        public List<string> gear = new(), programs = new(), learned = new();
        public List<Status> statuses = new();
    }

    [Serializable] internal sealed class Status
    {
        public string id;
        public int left;
    }

    [Serializable] internal sealed class Mutant
    {
        public string id;
        public int cell, hp, waypoint;
        public bool revealed;
        // Missing in earlier saves, whose defeated enemies have already paid out.
        public bool unclaimed;
    }

    /// <summary>Rebuild effective values from sources so replacing gear never leaves residual bonuses.</summary>
    internal sealed class Stats
    {
        internal static readonly string[] Names = { "Strength", "Reflexes", "Vitality", "Tech", "Focus", "Perception", "Presence" };
        internal static readonly string[] Slots = { "Head", "Body", "Hands", "Legs", "Feet", "Main", "Off", "Neural", "Ocular", "Dermal", "Internal" };
        internal static readonly string[] Training = { "Brawl", "Optics", "Circuit", "Triage" };
        internal readonly Dictionary<string, int> Values = new(23);
        internal int this[string key] => Values.TryGetValue(key, out var v) ? v : 0;
        internal readonly Product Weapon;
        internal int MedicPower => 14 + this["Nano"];
        internal int OverridePower => this["Tech"] + 6;
        internal int PulsePower => this["Nano"] + 3;
        internal readonly List<Phrase> Sources;

        /// <summary>Supply a proposed loadout to preview the same totals without changing the member.</summary>
        internal Stats(Catalog data, Member m, bool inspect=false, IEnumerable<string> gear=null)
        {
            if (inspect) Sources=new List<Phrase>();
            for (int i = 0; i < Names.Length; i++) Values.Add(Names[i], m.stats[i]);
            foreach (var id in gear ?? m.gear)
            {
                var item = data.Items[id];
                if (item.slot == "Main") Weapon = item;
                if (!string.IsNullOrEmpty(item.effect)) Add(data.Effects[item.effect], item.name);
            }
            foreach (var id in m.learned) Add(data.Effects[id], id);
            foreach (var s in m.statuses) Add(data.Effects[s.id], inspect ? F("{0} x{1}",s.id,s.left) : default);
            int reflex = this["Reflexes"], vit = this["Vitality"], focus = this["Focus"];
            int strength = this["Strength"], perception = this["Perception"];
            Increase("Health", 22 + vit * 4 + m.level * data.Jobs[m.job].growth);
            Increase("Energy", 5 + focus * 3 + m.level);
            Increase("Melee", 3 + strength + (Weapon?.ammo == false ? Weapon.power : 0));
            Increase("Ranged", 2 + reflex + (Weapon?.ammo == true ? Weapon.power : 0));
            Increase("Accuracy", 78 + reflex * 3);
            Increase("Evasion", reflex * 3);
            Increase("Defense", vit / 3);
            Increase("Initiative", reflex + m.level);
            Increase("Nano", this["Tech"] + m.level);
            Increase("Critical", perception * 3);
            Increase("Physical", vit * 3);
            Increase("Neural", focus * 4);
            Increase("Capacity", 14 + 4 * strength);
            Increase("Detection", perception * 2);
            Increase("Influence", this["Presence"] * 2);
        }

        void Add(Effect e, Phrase source)
        {
            Increase(e.stat, e.amount);
            Sources?.Add(F("{0}  {1} {2}",source,e.amount.ToString("+#;-#",System.Globalization.CultureInfo.InvariantCulture),e.stat));
        }

        void Increase(string key, int amount) => Values[key] = this[key] + amount;
    }
}

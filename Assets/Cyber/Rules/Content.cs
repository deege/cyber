using System;
using System.Collections.Generic;
using System.Linq;

namespace Cyber
{
    // Plain field records are shared by Unity JsonUtility and the CLI serializer.
    [Serializable] internal sealed class Pack
    {
        public string id, revision;
        public int schema, points;
        public Job[] jobs;
        public Product[] products;
        public Effect[] effects;
        public Beast[] beasts;
        public Area[] areas;
        public Site[] sites;
        public Spawn[] spawns;
        public Quest[] quests;
        public Edge[] edges;
        public string[] scenes;
    }

    [Serializable] internal sealed class Job
    {
        public string id, ability, brief;
        public int[] stats;
        public string[] kit, programs;
        public int step, growth, skillPoints;
    }

    [Serializable] internal sealed class Product
    {
        public string id, name, kind, slot, effect, note, revision, service;
        public int cost, range, power, energy, weight, percent, bulk, bulkCost;
        public bool twoHands, ammo;
    }

    [Serializable] internal sealed class Effect
    {
        public string id, stat, stacking, parent;
        public int amount, duration;
    }

    [Serializable] internal sealed class Beast
    {
        public string id, name, behavior, status, model;
        public string intro, phase, warning;
        public int phaseAt, drain;
        public bool allRows, shove;
        public int hp, initiative, range, damage, armor, reward, xp, windupBonus, resist, ammo;
    }

    [Serializable] internal sealed class Spawn
    {
        public string id, area, beast;
        public int[] path;
        public int surprise;
    }

    [Serializable] internal sealed class Area
    {
        public string id, name, parent, scene, color;
        public string[] rows;
        public bool Walk(int p) => p >= 0 && p / 10 < rows.Length &&
            p % 10 < rows[p / 10].Length && rows[p / 10][p % 10] != '#';
    }

    [Serializable] internal sealed class Edge
    {
        public string area, key, blockedBy;
        public int a, b;
        public int[] hidden;

        /// <summary>A flood shutter starts open, closes on diversion and stays open after relief.</summary>
        internal bool Open(List<string> flags) =>
            !string.IsNullOrEmpty(blockedBy) && !flags.Contains(blockedBy) ||
            !string.IsNullOrEmpty(key) && flags.Contains(key);
    }

    [Serializable] internal sealed class Quest
    {
        public string id, target, hint;
    }

    [Serializable] internal sealed class Site
    {
        public string id, area, name, kind, text, requires, to, job, model, contact;
        public string errand, destination, perk, thanks, reaction, partner, exchange;
        public string discovery, reflection, response;
        internal string Person => string.IsNullOrEmpty(contact) ? id : contact;
        public int cell, arrival, facing, recovery, trap, loss, fee, charge, experience;
        public string[] stock;
        public Choice[] choices;
    }

    [Serializable] internal sealed class Choice
    {
        public string label, reply, flag, check, gift, fail, job, requires;
        public int threshold;
        public bool recruit;
    }

    /// <summary>Merge all manifests before resolving cross-pack references.</summary>
    internal sealed class Catalog
    {
        internal readonly Dictionary<string, Job> Jobs = new();
        internal readonly Dictionary<string, Product> Items = new();
        internal readonly Dictionary<string, Effect> Effects = new();
        internal readonly Dictionary<string, Beast> Beasts = new();
        internal readonly Dictionary<string, Area> Areas = new();
        internal readonly Dictionary<string, Site> Sites = new();
        readonly Dictionary<(string,int), Site> locations = new();
        internal Site At(string area,int cell) => locations.TryGetValue((area,cell),out var site) ? site : null;
        internal readonly Dictionary<string, Spawn> Spawns = new();
        internal readonly Dictionary<string, Quest> Quests = new();
        internal readonly List<Edge> Edges = new();
        internal readonly HashSet<string> Scenes = new();
        internal readonly Dictionary<string, string> Versions = new();
        internal readonly int Points;
        internal static readonly int[] Steps = { 10, 1, -10, -1 };

        internal Catalog(params Pack[] packs)
        {
            Points = packs.First(p => p.id == "base").points;
            foreach (var p in packs)
            {
                Require(p.schema == 1 && !string.IsNullOrEmpty(p.revision), p.id);
                Versions.Add(p.id, p.revision);
                foreach (var j in p.jobs) Jobs.Add(j.id, j);
                foreach (var i in p.products) Items.Add(i.id, i);
                foreach (var e in p.effects) Effects.Add(e.id, e);
                foreach (var b in p.beasts) Beasts.Add(b.id, b);
                foreach (var a in p.areas) Areas.Add(a.id, a);
                foreach (var s in p.sites) Sites.Add(s.id, s);
                foreach (var s in p.spawns) Spawns.Add(s.id, s);
                foreach (var q in p.quests) Quests.Add(q.id, q);
                foreach (var scene in p.scenes) Require(Scenes.Add(scene), scene);
                Edges.AddRange(p.edges);
            }
            Validate();
        }

        static void Require(bool ok, string id)
        {
            if (!ok) throw new ArgumentException("Invalid content: " + id);
        }

        internal bool Connected(string area, int a, int b, List<string> flags)
        {
            if (!Areas[area].Walk(b) || Math.Abs(a / 10 - b / 10) + Math.Abs(a % 10 - b % 10) != 1)
                return false;
            return !Edges.Any(e => e.area == area && (e.a == a && e.b == b || e.b == a && e.a == b)
                && !e.Open(flags));
        }

        void Validate()
        {
            foreach (var effect in Effects.Values)
                Require((effect.stacking == "refresh" || effect.stacking == "add")
                    && (string.IsNullOrEmpty(effect.parent) || Stats.Training.Contains(effect.parent)), effect.id);
            foreach (var skill in Stats.Training) Require(Effects.ContainsKey(skill), skill);
            foreach (var j in Jobs.Values)
                Require(j.stats.Length == 7 && j.step > 0 && j.kit.Concat(j.programs).All(Items.ContainsKey), j.id);
            foreach (var i in Items.Values)
                Require((i.bulk==0 && i.bulkCost==0 || i.bulk>1 && i.bulkCost>1 &&
                    i.bulkCost>=(long)(i.cost/2)*i.bulk && i.bulkCost<(long)i.cost*i.bulk)
                    && i.cost > 1 && (string.IsNullOrEmpty(i.slot) || Stats.Slots.Contains(i.slot))
                    && (string.IsNullOrEmpty(i.effect) || Effects.ContainsKey(i.effect)), i.id);
            foreach (var b in Beasts.Values)
            {
                Require(string.IsNullOrEmpty(b.status) || Effects.ContainsKey(b.status), b.id);
                if (b.phaseAt!=0 || !string.IsNullOrEmpty(b.phase))
                    Require(b.phaseAt>0 && b.phaseAt<b.hp && b.windupBonus>0 && b.behavior=="sweep"
                        && !string.IsNullOrEmpty(b.intro) && !string.IsNullOrEmpty(b.phase)
                        && !string.IsNullOrEmpty(b.warning) && b.drain>=0, b.id);
            }
            foreach (var a in Areas.Values)
                Require(Scenes.Contains(a.scene) && (string.IsNullOrEmpty(a.parent) || Areas.ContainsKey(a.parent)), a.id);
            foreach (var s in Spawns.Values)
                Require(s.id != "lead" && !Sites.ContainsKey(s.id) && Beasts.ContainsKey(s.beast) && s.path.Length > 0 && s.path.All(Areas[s.area].Walk), s.id);
            foreach (var q in Quests.Values) Require(Sites.ContainsKey(q.target), q.id);
            foreach (var e in Edges)
                Require(Areas[e.area].Walk(e.a) && Areas[e.area].Walk(e.b) &&
                    (e.hidden==null || e.hidden.All(Areas[e.area].Walk)) &&
                    (string.IsNullOrEmpty(e.blockedBy) || Quests.ContainsKey(e.blockedBy)) &&
                    (string.IsNullOrEmpty(e.key) || Quests.ContainsKey(e.key)), e.area);
            foreach (var s in Sites.Values)
            {
                if (!string.IsNullOrEmpty(s.destination))
                    Require((s.fee==0 || s.fee>1) && Sites.ContainsKey(s.destination) && Effects.ContainsKey(s.perk) && Sites.ContainsKey(s.partner), s.id);
                if (!string.IsNullOrEmpty(s.discovery))
                    Require(Quests.ContainsKey(s.discovery) && !string.IsNullOrEmpty(s.reflection)
                        && !string.IsNullOrEmpty(s.response) && Sites.ContainsKey(s.partner),s.id);
                if (!string.IsNullOrEmpty(s.contact)) Require(Sites[s.contact].job==s.job, s.id);
                if (s.kind == "control")
                    Require(s.choices!=null && s.choices.Any(c=>!string.IsNullOrEmpty(c.flag)),s.id);
                if (s.kind == "hazard")
                    Require(s.trap > 0 && s.loss > 0 && s.choices?.Length > 0, s.id);
                Require(s.charge>=0 && s.experience>=0 && locations.TryAdd((s.area,s.cell),s) &&
                    Areas[s.area].Walk(s.cell) && (string.IsNullOrEmpty(s.to) || Areas[s.to].Walk(s.arrival))
                    && (string.IsNullOrEmpty(s.requires) || Quests.ContainsKey(s.requires))
                    && (string.IsNullOrEmpty(s.job) || Jobs.ContainsKey(s.job))
                    && (s.stock == null || s.stock.All(Items.ContainsKey)), s.id);
                foreach (var c in s.choices ?? Array.Empty<Choice>())
                    Require((string.IsNullOrEmpty(c.job) || Jobs.ContainsKey(c.job))
                        && (!c.recruit || Jobs.ContainsKey(s.job)) && (string.IsNullOrEmpty(c.flag) || Quests.ContainsKey(c.flag))
                        && (string.IsNullOrEmpty(c.requires) || Quests.ContainsKey(c.requires) && !string.IsNullOrEmpty(c.fail))
                        && (string.IsNullOrEmpty(c.gift) || Items.ContainsKey(c.gift))
                        && (string.IsNullOrEmpty(c.check) || Stats.Names.Contains(c.check)), s.id);
            }
            ValidateRoute();
        }

        /// <summary>Flood only open edges, granting flags when their authored source becomes reachable.</summary>
        void ValidateRoute()
        {
            var reached = new HashSet<(string, int)> { ("city", 12) };
            var flags = new List<string>();
            int size;
            do
            {
                size = reached.Count + flags.Count;
                foreach (var (area, pos) in reached.ToArray())
                {
                    foreach (var d in Steps)
                        if (Connected(area, pos, pos + d, flags)) reached.Add((area, pos + d));
                    foreach (var s in Sites.Values.Where(s => s.area == area && s.cell == pos))
                    {
                        if (!string.IsNullOrEmpty(s.requires) && !flags.Contains(s.requires)) continue;
                        foreach (var c in s.choices ?? Array.Empty<Choice>())
                            if (!string.IsNullOrEmpty(c.flag) && !flags.Contains(c.flag) &&
                                (string.IsNullOrEmpty(c.requires) || flags.Contains(c.requires))) flags.Add(c.flag);
                        if (!string.IsNullOrEmpty(s.to)) reached.Add((s.to, s.arrival));
                    }
                }
            } while (size < reached.Count + flags.Count);
            foreach (var q in Quests.Values)
            {
                var site = Sites[q.target];
                Require(reached.Contains((site.area, site.cell)) && flags.Contains(q.id), q.id);
            }
            foreach (var s in Sites.Values.Where(s => !string.IsNullOrEmpty(s.to)))
                Require(reached.Contains((s.area, s.cell)), s.id);
        }
    }
}

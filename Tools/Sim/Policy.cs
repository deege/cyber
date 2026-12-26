using System;
using System.Collections.Generic;
using System.Linq;

namespace Cyber
{
    /// <summary>Authored itinerary with state-dependent party, supply and combat decisions.</summary>
    internal sealed partial class Policy
    {
        readonly bool nano, solo, lose, crew, gunner, frugal, balanced;
        internal readonly List<(string key,int turns,int taken,int energy,int ammo,bool lost)> Battles=new();
        string encounter;
        int start, damage, power, rounds;
        readonly string scope, variant;
        internal int Spent, DryAttacks;
        internal readonly Game G;
        internal readonly List<string> Commands = new();
        internal bool Complete => scope=="encounter" ? G.S.won>0 : G.S.success && (scope!="demo" || G.Has("broadcast"));
        internal string Last => Commands.LastOrDefault();

        internal Policy(Catalog data, int seed, string policy, bool fixedStart, string scope, string variant="standard")
        {
            this.scope = scope;
            this.variant = variant;
            gunner=policy=="gun-heavy";
            frugal=policy=="frugal";
            balanced=policy=="balanced";
            crew = policy == "crew";
            nano = policy == "nano";
            lose = policy == "failure";
            solo = data.Jobs.ContainsKey(policy) || lose;
            string job = solo && !lose ? policy : fixedStart || gunner ? "Tech" : nano ? "Caster" : balanced ? "Medic" : "Fighter";
            var extra = new int[Stats.Names.Length];
            extra[fixedStart || gunner ? 1 : nano ? 3 : 2] = data.Points;
            if (balanced && !fixedStart) { extra[2]=data.Points/2; extra[1]=data.Points-extra[2]; }
            G = Game.Start(data, seed, "Ash", job, extra);
        }

        internal void Run()
        {
            if (audit!=null) { Tour(); return; }
            Do("choose 0");
            Walk("NN");
            Do("choose 0");
            if (!solo && !frugal && (scope == "campaign" || scope == "demo"))
            {
                Walk(nano ? "EEEN" : "W");
                Do("choose 0");
                Do("row " + (nano ? "lead" : "Ivy"));
                Walk(nano ? "SWW" : "E");
                bool armory=nano || balanced || gunner;
                if (!nano) Walk(armory?"E":"SW");
                Do("sell patch");
                if (!nano && !gunner && !balanced)
                {
                    Do("sell patch");
                    Do("remove Ivy coat");
                    Do("sell coat");
                    Do("buy mesh");
                    Do("equip lead mesh");
                }
                else { Do("buy round"); if (gunner) Do("buy round"); }
                Walk(armory ? "W" : "EN");
                if (crew)
                {
                    Walk("EEEN");
                    Do("choose 0");
                    Do("row Hex");
                    Walk("SWWW");
                }
            }
            if (variant=="Ivy" || variant=="Hex")
            {
                Walk(variant=="Ivy"?"W":"EEEN");
                Do("choose 0");
                Do("row "+variant);
                Walk(variant=="Ivy"?"E":"SWWW");
            }
            Walk("NNN");
            Do("travel");
            Walk("NNNEENN");
            if (scope == "encounter" || G.Over) return;
            Do("travel");
            if (variant=="detour") WestWalk();
            else
            {
                Walk("NNEE");
                Do("choose " + (G.Best("Tech") >= 4 ? 1 : 0));
                Walk("NNWWNN");
            }
            Do("travel");
            Walk("NNNEE");
            Do(variant!="Sol" && (solo || !nano && !crew) ? "choose 1" : "choose 0");
            Walk("EEESSS");
            Do("travel");
            if (variant=="detour") CrewWalk();
            else Walk("NNWWNNEENN");
            Do("travel");
            Walk("NNNWWNN");
            Do("travel");
            if (scope=="demo" && G.S.success) SecondDistrict();
        }

        void WestWalk()
        {
            Walk("W");
            Do("choose 0");
            Walk("ENNW");
            Do("choose 1");
            Walk("NNENN");
        }

        void CrewWalk()
        {
            Walk("NNWWSWWN");
            Do("choose 2");
            Walk("WW");
            Do("choose 0");
            Do("equip lead treads");
            Walk("EENEENEENN");
        }

        void SecondDistrict()
        {
            Do("continue");
            if (!solo && !frugal)
            {
                Do("subscribe where");
                Do("subscribe recall");
                if (nano) Do("subscribe rail");
            }
            if (variant=="refill")
            {
                Walk("SSWWWSSE");
                Do("bulk round");
                Walk("WNNWNN");
            }
            else Walk(nano?"SS":"SSWWWWNN");
            Do("travel");
            Walk("N");
            if (variant=="Rue" || variant=="Ada")
            {
                Walk(variant=="Rue"?"W":"EEE");
                Do("choose 0");
                Do("row "+variant);
                Walk(variant=="Rue"?"E":"WWW");
            }
            if (!solo && !crew && !frugal)
            {
                if (!nano) Walk("W");
                Do("choose 0");
                if (nano) Do("row Ada");
                else Walk("E");
            }
            Walk(nano?"NN":"NNEEE");
            Do("choose 0");
            Walk("WWWNN");
            Do("travel");
            Walk("NNW");
            Do("choose 0");
            while (G.Fighting && !G.Over) Fight();
            Walk("NNEEN");
            Do("choose 0");
            Walk("SEESSSS");
            Do("travel");
            Do("choose 0");
        }

        void Walk(string route)
        {
            foreach (char step in route)
            {
                if (G.Over || scope == "encounter" && G.S.won > 0) return;
                int dir = ("NESW".IndexOf(step) - G.S.facing + 4) % 4;
                Do("move " + dir);
                int stop = G.S.cell;
                while (G.Fighting && !G.Over) Fight();
                while (!G.Over && G.S.cell!=stop)
                {
                    int back=Array.FindIndex(new[]{0,1,2,3},d=>G.Open(G.S.cell,G.Next(d)) &&
                        Game.Distance(G.Next(d),stop)<Game.Distance(G.S.cell,stop));
                    Do("move "+back);
                    while (G.Fighting && !G.Over) Fight();
                }
                if (G.Over) return;
                if (audit!=null) { Prepare(); continue; }
                if (G.Here?.kind == "cache" && G.S.area!="city" || G.Here?.id=="vaultAid")
                {
                    Do("choose 0");
                    if (nano || solo || frugal || balanced) Do("choose 1");
                    if (G.Best("Perception") >= 3 && G.Here.kind=="cache")
                    {
                        Do("choose 2");
                        if (!G.Lead.gear.Contains("optic")) Do("equip lead optic");
                    }
                }
                foreach (var m in G.S.party)
                {
                    if (m.points > 0) Do($"raise {m.id} " + (nano ? "Tech" : gunner ? "Reflexes" : balanced && m.level%2==0 ? "Vitality" : "Strength"));
                    if (m.skills>0 && G.Has("second"))
                    {
                        var branch=G.Data.Effects.Values.FirstOrDefault(x=>!string.IsNullOrEmpty(x.parent) && G.CanTrain(m,x.id));
                        if (branch!=null) Do($"train {m.id} {branch.id}");
                    }
                    if (m.skills > 0 && Stats.Training.Any(x=>!m.learned.Contains(x)))
                        Do($"train {m.id} " + (nano ? new[]{"Circuit","Optics","Triage","Brawl"} : Stats.Training)
                            .First(x => !m.learned.Contains(x)));
                }
                if (G.Lead.hp < G.Sheet(G.Lead)["Health"] - 15 && G.S.bag.Contains("patch")) Do("use lead patch");
                if (G.Lead.nano < 5 && G.S.bag.Contains("cell")) Do("use lead cell");
            }
        }

        void Fight()
        {
            if (audit!=null) { Do(Decision()); return; }
            var a = G.Actor;
            var e = G.Foes.Where(x=>G.Sight(G.S.cell,x.cell)).OrderBy(x => Game.Distance(G.S.cell, x.cell)).First();
            if (lose) Do("defend");
            else if (G.Lead.hp < 13 && G.S.bag.Contains("patch")) Do("use lead patch");
            else if (a.job == "Medic" && a.nano >= 2 && G.Lead.hp < 24) Do("medic lead");
            else if (variant=="spark3-guard" && G.WindingUp(e) && a.nano<G.Data.Items["spark3"].energy) Do("defend");
            else if (gunner && G.Sheet(a).Weapon?.ammo==true && G.S.bag.Contains("round") && G.CanAttack(e)) Do("attack "+e.id);
            else if (a.job=="Tech" && a.nano>=2 && G.CanOverride(e) && (G.WindingUp(e) || G.Resistance(e)>0))
                Do("ability "+e.id);
            else if (G.WindingUp(e) && !G.CanAttack(e) && G.Vent!=null) Do("vent");
            else if (a.programs.Contains("spark3") && a.nano>=G.Data.Items["spark3"].energy) Do("cast spark3 "+e.id);
            else if (a.programs.Contains("spark") && a.nano >= 3) Do("cast spark " + e.id);
            else if (a.nano >= 2 && a.job != "Medic" && (a.job != "Tech" || G.CanOverride(e)) && (a.job != "Fighter" || G.CanAttack(e)))
                Do("ability " + e.id);
            else if (G.CanAttack(e)) Do("attack " + e.id);
            else if (G.Protected(a)) Do("row " + a.id);
            else if (a == G.Lead && Game.Distance(G.S.cell, e.cell) > 1)
                Do("move " + Array.FindIndex(new[]{0,1,2,3}, d => Game.Distance(G.Next(d),e.cell) == 1));
            else Do("defend");
        }

        void Do(string action)
        {
            if (G.Over && action!="continue") return;
            int turn=G.S.turns, taken=G.S.taken, credits=G.S.credits;
            bool dry=action.StartsWith("attack ") && G.Weapon(G.Actor)?.ammo==true && !G.S.bag.Contains("round");
            audit?.Before(G,action);
            if (Commands.Count>=500) throw new InvalidOperationException($"Command limit at {G.S.area}/{G.S.cell} after {Last}");
            if (!G.Act(action))
            {
                if (audit!=null && (action.StartsWith("buy ") || action.StartsWith("bulk ")))
                {
                    var p=G.Data.Items[action.Split(' ')[1]];
                    int count=action.StartsWith("bulk ")?p.bulk:1;
                    if (G.Here?.stock?.Contains(p.id)==true && G.Weight+p.weight*count>G.Capacity)
                    {
                        audit.ShortSpace++;
                        return;
                    }
                }
                throw new InvalidOperationException($"{G.S.area}/{G.S.cell}: {action} after {Last} / {G.Message}");
            }
            Spent+=Math.Max(0,credits-G.S.credits);
            if (dry) DryAttacks++;
            Commands.Add(action);
            if (audit!=null) audit.After(G,action);
            else TrackEncounter(turn,taken);
            if (audit?.Plan.Loot!="leave" && G.Searchable.Any()) Do("collect");
        }

        /// <summary>Record comparison deltas from the turn that initiated combat.</summary>
        void TrackEncounter(int turn,int taken)
        {
            if (encounter==null && G.Fighting)
            {
                encounter=G.S.area+"/"+string.Join("+",G.Foes.Select(e=>e.id));
                start=turn;
                damage=taken;
                power=G.S.energy;
                rounds=G.S.ammo;
            }
            if (encounter!=null && (!G.Fighting || G.Over))
            {
                Battles.Add((encounter,G.S.turns-start,G.S.taken-damage,G.S.energy-power,G.S.ammo-rounds,G.Over));
                encounter=null;
            }
        }
    }
}

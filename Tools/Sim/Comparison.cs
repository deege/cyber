using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Cyber
{
    /// <summary>Emit one row per encounter and a route total for each paired cohort.</summary>
    internal static class Comparison
    {
        internal static void Report(Catalog data,int count,string scope,bool same,bool trace)
        {
            Console.WriteLine("content,rules,scope,fixed,policy,gear,encounter,runs,losses,meanTurns,meanDamageTaken,meanNE,meanRounds,meanDryAttacks,meanSupplies,meanSpent,meanCredits,meanDowns");
            foreach (var policy in new[]{"tank","nano","balanced","gun-heavy","frugal","Fighter","Tech","Medic","Caster"})
                foreach (var kit in Variants(policy,scope)) Cohort(data,count,scope,same,policy,kit,trace);
        }

        static string[] Variants(string policy,string scope)
        {
            if (policy=="Caster") return new[]{"spark","spark3","spark3-guard"};
            if (policy=="Medic") return scope=="demo" ? new[]{"standard","gun","rifle","bar","refill"}
                : new[]{"standard","gun","rifle","bar"};
            if (policy=="Fighter" && scope=="demo") return new[]{"standard","Ivy","Hex","Sol","Rue","Ada"};
            if (policy=="Fighter" && scope=="campaign") return new[]{"standard","Ivy","Hex","Sol"};
            return new[]{"standard"};
        }

        static void Cohort(Catalog data,int count,string scope,bool same,string policy,string kit,bool trace)
        {
            var rows=new List<(string key,int turns,int taken,int energy,int ammo,bool lost)>();
            var totals=new List<(int dry,int supplies,int spent,int credits,int downs)>();
            foreach (int seed in Enumerable.Range(1,count))
            {
                var run=new Policy(data,seed,policy,same,scope,kit);
                var g=run.G;
                if (policy=="Caster") g.Lead.programs[0]=kit=="spark3-guard"?"spark3":kit;
                else if (policy=="Medic" && (kit is "gun" or "rifle" or "bar"))
                {
                    // Controlled solo fixtures retain the same stats, bag and command policy.
                    g.Lead.gear.RemoveAll(id=>data.Items[id].slot=="Main" || data.Items[id].slot=="Off");
                    g.Lead.gear.Add(kit);
                }
                run.Run();
                rows.AddRange(run.Battles);
                var s=g.S;
                bool won=scope=="encounter"?s.won>0:s.success && (scope!="demo" || g.Has("broadcast"));
                if (!won && trace)
                    Console.Error.WriteLine(JsonSerializer.Serialize(new {
                        seed, content=data.Versions["base"], rules=Game.Revision, scope, same, policy, kit,
                        s.area, s.cell, s.turns, s.failure, run.Last, run.Commands, g.Events
                    }));
                totals.Add((run.DryAttacks,s.supplies,run.Spent,s.credits,s.downs));
                rows.Add(("total",s.turns,s.taken,s.energy,s.ammo,!won));
            }
            foreach (var group in rows.GroupBy(r=>r.key))
            {
                Console.Write(FormattableString.Invariant($"{data.Versions["base"]},{Game.Revision},{scope},{same},{policy},{kit},{group.Key},{group.Count()},{group.Count(r=>r.lost)},{group.Average(r=>r.turns):F2},{group.Average(r=>r.taken):F2},{group.Average(r=>r.energy):F2},{group.Average(r=>r.ammo):F2}"));
                Console.WriteLine(group.Key!="total"?",,,,,":FormattableString.Invariant(
                    $",{totals.Average(t=>t.dry):F2},{totals.Average(t=>t.supplies):F2},{totals.Average(t=>t.spent):F2},{totals.Average(t=>t.credits):F2},{totals.Average(t=>t.downs):F2}"));
            }
        }
    }
}

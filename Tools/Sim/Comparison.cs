using System;
using System.Collections.Generic;
using System.Linq;

namespace Cyber
{
    /// <summary>Emit one row per encounter and a route total for each paired cohort.</summary>
    internal static class Comparison
    {
        internal static void Report(Catalog data,int count,string scope,bool same)
        {
            Console.WriteLine("content,rules,scope,fixed,policy,gear,encounter,runs,losses,meanTurns,meanDamageTaken,meanNE,meanRounds");
            foreach (var policy in new[]{"tank","nano","balanced","gun-heavy","frugal","Medic","Caster"})
            {
                var kits=policy=="Medic"?new[]{"standard","gun","rifle","bar"}:policy=="Caster"?new[]{"spark","spark3"}:new[]{"standard"};
                foreach (var kit in kits) Cohort(data,count,scope,same,policy,kit);
            }
        }

        static void Cohort(Catalog data,int count,string scope,bool same,string policy,string kit)
        {
            var rows=new List<(string key,int turns,int taken,int energy,int ammo,bool lost)>();
            foreach (int seed in Enumerable.Range(1,count))
            {
                var run=new Policy(data,seed,policy,same,scope);
                var g=run.G;
                if (policy=="Caster") g.Lead.programs[0]=kit;
                else if (kit!="standard")
                {
                    // Controlled solo fixtures retain the same stats, bag and command policy.
                    g.Lead.gear.RemoveAll(id=>data.Items[id].slot=="Main" || data.Items[id].slot=="Off");
                    g.Lead.gear.Add(kit);
                }
                run.Run();
                rows.AddRange(run.Battles);
                var s=g.S;
                bool won=scope=="encounter"?s.won>0:s.success && (scope!="demo" || g.Has("broadcast"));
                rows.Add(("total",s.turns,s.taken,s.energy,s.ammo,!won));
            }
            foreach (var group in rows.GroupBy(r=>r.key))
                Console.WriteLine(FormattableString.Invariant($"{data.Versions["base"]},{Game.Revision},{scope},{same},{policy},{kit},{group.Key},{group.Count()},{group.Count(r=>r.lost)},{group.Average(r=>r.turns):F2},{group.Average(r=>r.taken):F2},{group.Average(r=>r.energy):F2},{group.Average(r=>r.ammo):F2}"));
        }
    }
}

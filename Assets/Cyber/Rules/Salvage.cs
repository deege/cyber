using System;
using System.Collections.Generic;
using System.Linq;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Game
    {
        /// <summary>Only reachable remains can be searched. Recompute at collection, even after a load.</summary>
        internal IEnumerable<Mutant> Searchable => S.enemies.Where(e => !Fighting && !Over &&
            e.unclaimed && e.hp == 0 && Data.Spawns[e.id].area == S.area &&
            (S.cell == e.cell || InRange(e,3)));

        internal Salvage Receipt() => new(Searchable.Select(Type));

        bool Collect()
        {
            var bodies = Searchable.ToArray();
            if (bodies.Length == 0) return false;
            var loot = new Salvage(bodies.Select(Type));
            foreach (var body in bodies) body.unclaimed = false;
            S.credits += loot.Net;
            S.salvage += loot.Gross;
            S.withheld += loot.Fees;
            if (loot.Rounds > 0) Give("round",loot.Rounds);
            return Say(F("Recovered {0} cr and {1} rounds. Life™ took {2} cr.",loot.Net,loot.Rounds,loot.Fees));
        }
    }

    /// <summary>The receipt and actual payout use the same per-enemy deductions.</summary>
    internal sealed class Salvage
    {
        internal readonly List<Beast> Sources = new();
        internal readonly int Gross, Fees, Rounds, Experience;
        internal int Net => Gross - Fees;

        internal Salvage(IEnumerable<Beast> sources)
        {
            foreach (var source in sources)
            {
                Sources.Add(source);
                Gross += source.reward;
                Fees += Math.Min(1,source.reward);
                Rounds += source.ammo;
                Experience += source.xp;
            }
        }
    }
}

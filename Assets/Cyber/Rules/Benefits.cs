namespace Cyber
{
    /// <summary>Single-run benefits, billed only in credits. Coverage lives in stable save flags.</summary>
    internal sealed partial class Game
    {
        internal int Deductible => Has("plus") ? 2 : 9;
        internal bool MapAvailable => S.area=="city" || S.area=="1A" || Has("where");
        internal bool Available(Site site) => Has(site.requires) && (site.kind!="rail" || Has("rail"))
            && !(site.id=="hatch" && Has("rescued"));

        bool Subscribe(string id)
        {
            if (!Data.Items.TryGetValue(id,out var plan) || plan.kind!="Service" || Has(id)
                || S.credits<plan.cost) return false;
            S.credits-=plan.cost;
            S.flags.Add(id);
            if (!Has("subscribed")) S.flags.Add("subscribed");
            return Say(plan.name+" / -"+plan.cost+" cr. Coverage active.");
        }

        bool Treat(Member m)
        {
            if (Here?.id!="care" || m==null || m.hp<=0 || m.hp>=Sheet(m)["Health"] || S.credits<Deductible)
                return false;
            S.credits-=Deductible;
            Heal(m,Sheet(m)["Health"]);
            return Say(m.name+" treated / -"+Deductible+" cr.");
        }

        bool Recall(Member member)
        {
            if (member==Lead || !S.flags.Remove("recall")) return false;
            Heal(member,18);
            member.statuses.Clear();
            return Say("Recall™ / "+member.name+" revived. Policy exhausted.");
        }
    }
}

using static Cyber.Phrase;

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
            if (id=="rail") S.fares+=plan.cost;
            else S.coverage+=plan.cost;
            S.flags.Add(id);
            if (!Has("subscribed")) S.flags.Add("subscribed");
            return Say(F("{0} / -{1} cr. Coverage active.",plan.name,plan.cost));
        }

        bool Treat(Member m)
        {
            if (Here?.id!="care" || m==null || m.hp<=0 || S.credits<Deductible) return false;
            int health=Sheet(m)["Health"];
            if (m.hp>=health) return false;
            S.credits-=Deductible;
            S.care+=Deductible;
            m.hp=health;
            return Say(F("{0} treated / -{1} cr.",m.name,Deductible));
        }

        bool Recall(Member member)
        {
            if (member==Lead || !S.flags.Remove("recall")) return false;
            Heal(member,18);
            member.statuses.Clear();
            return Say(F("Recall™ / {0} revived. Policy exhausted.",member.name));
        }
    }
}

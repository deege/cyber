using System.Linq;
using static Cyber.Phrase;

namespace Cyber
{
    internal sealed partial class Game
    {
        /// <summary>Each foundation unlocks a permanent choice of one of its specializations.</summary>
        internal bool CanTrain(Member member, string id)
        {
            if (Fighting || member.skills<=0 || member.learned.Contains(id)) return false;
            if (Stats.Training.Contains(id)) return true;
            if (!Data.Effects.TryGetValue(id,out var skill) || string.IsNullOrEmpty(skill.parent)) return false;
            return member.learned.Contains(skill.parent) &&
                !member.learned.Any(other=>Data.Effects[other].parent==skill.parent);
        }

        internal bool Pending(Member m) => m!=Lead && !string.IsNullOrEmpty(Data.Sites[m.id].perk)
            && !m.learned.Contains(Data.Sites[m.id].perk);

        internal bool AtErrand(Member m) => Pending(m) && Here?.id==Data.Sites[m.id].destination;

        bool Favor(Member member)
        {
            if (!AtErrand(member) || member.hp<=0) return false;
            var profile=Data.Sites[member.id];
            if (S.credits<profile.fee) return false;
            S.credits-=profile.fee;
            S.favors+=profile.fee;
            member.learned.Add(profile.perk);
            return Say(F("{0} / {1}",member.name,profile.thanks));
        }
    }
}

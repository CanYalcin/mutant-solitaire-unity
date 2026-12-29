using System.Linq;
using Game.Core;

namespace Game.Balance
{
    /// <summary>
    /// Plays like a person: only with commands a player has and only with open cards. The careful one looks for the
    /// longest chain, the careless one takes any card that fits and often forgets the skills.
    /// </summary>
    public sealed class Bot
    {
        private const int k_CarelessCastPercent = 60;

        private readonly bool m_IsCareful;
        private readonly GameRandom m_Random;

        public Bot(bool isCareful, GameRandom random)
        {
            m_IsCareful = isCareful;
            m_Random = random;
        }

        /// <summary>Gives the fight one command. False when the fight refused it, which is a bug.</summary>
        public bool Act(Fight fight)
        {
            bool canSwap = fight.Spare != null && fight.SpareTurns == 0;
            int[] moves = Enumerable.Range(0, fight.ColumnCount).Where(fight.CanTake).ToArray();
            if (moves.Length > 0)
            {
                if (!m_IsCareful || fight.NextFitsAnything)
                    return fight.Take(moves[m_Random.Next(moves.Length)]);
                (int length, int column) = LongestChain(fight, fight.Current.Rank);
                return canSwap && LongestChain(fight, fight.Spare.Rank).length > length ? fight.SwapSpare() : fight.Take(column);
            }
            if (canSwap && LongestChain(fight, fight.Spare.Rank).length > 0)
                return fight.SwapSpare();
            if (fight.CanUseElement)
                return fight.UseElement();
            // the class skill, then the basic ones, then the bought ones in any order, however they are laid out
            foreach (SkillId id in fight.Run.Skills.OrderBy(id => Skills.Get(id).Kind).ThenBy(_ => m_Random.Next(1000)))
            {
                if (!fight.CanCast(id) || !IsWorthIt(fight, id))
                    continue;
                if (m_IsCareful || m_Random.Next(100) < k_CarelessCastPercent)
                    return fight.Cast(id, Target(fight, id));
                break;
            }
            return fight.Draw();
        }

        public void Visit(Shop shop, Run run)
        {
            SkillId[] offer = shop.Skills.Where(id => !OnlyShows(id)).ToArray();
            m_Random.Shuffle(offer);
            if (offer.Length > 0)
                shop.Buy(offer.OrderByDescending(id => Value(run, id)).First());
            while (shop.Items.Count > 0 && run.Items.Count < Run.ItemSlots && shop.Buy(shop.Items[0]))
            {
            }
            // new skills take the slots of the basic ones
            while (run.SkillBag.Any(id => !IsBasic(id)) && run.Skills.Any(IsBasic))
            {
                run.Toggle(run.Skills.First(IsBasic));
                run.Toggle(run.SkillBag.First(id => !IsBasic(id)));
            }
        }

        private static int Value(Run run, SkillId id)
        {
            SkillDefinition skill = Skills.Get(id);
            return (skill.Element == run.Element ? 1 : 0) + (skill.Type == run.HeroType ? 1 : 0);
        }

        private static bool IsBasic(SkillId id) => Skills.Get(id).Kind == SkillKind.Basic;

        // a bot gets nothing from seeing more
        private static bool OnlyShows(SkillId id) => id == SkillId.Peek || id == SkillId.CoffeeFortune;

        private static bool IsWorthIt(Fight fight, SkillId id) => id switch
        {
            SkillId.Plaster => fight.Health + Skills.Get(id).Amount <= Fight.MaxHealth,
            SkillId.Vaccine => fight.Armor < Skills.Get(id).Amount,
            _ => !OnlyShows(id)
        };

        private static int Target(Fight fight, SkillId id) =>
            Enumerable.Range(0, fight.ColumnCount).Where(i => fight.CanTarget(id, i)).OrderByDescending(i => fight.Column(i).Count).FirstOrDefault();

        /// <summary>The longest chain with the front cards, and the column it starts with.</summary>
        private static (int length, int column) LongestChain(Fight fight, int rank, int usedColumns = 0)
        {
            (int length, int column) best = (0, -1);
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                if ((usedColumns & 1 << i) != 0 || fight.LockedFor(i) > 0 || fight.Column(i).Count == 0 || !Ranks.Fits(fight.Column(i)[^1].Rank, rank))
                    continue;
                int length = 1 + LongestChain(fight, fight.Column(i)[^1].Rank, usedColumns | 1 << i).length;
                if (length > best.length)
                    best = (length, i);
            }
            return best;
        }
    }
}

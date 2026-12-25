using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ShownFightTests
    {
        /// <summary>Whatever the rules do, their events must tell it: the screen knows nothing else.</summary>
        [Test]
        public void TheEventsTellTheWholeFight([Values] HeroClass hero, [Values(Element.Poison, Element.Electricity)] Element element)
        {
            var random = new GameRandom(11);
            var seen = new HashSet<FightEventKind>();
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                for (uint seed = 0; seed < 100; seed++)
                {
                    var run = new Run(hero, element, seed);
                    foreach (SkillDefinition skill in Skills.All.Where(skill => !run.Wears(skill.Id)))
                        run.Wear(skill.Id);
                    var fight = new Fight(run, enemy);
                    var shown = new ShownFight(fight);
                    for (int commands = 0; fight.Outcome == Outcome.None && commands < 5000; commands++)
                    {
                        if (!BalanceTests.Command(fight, (SkillId)random.Next(Skills.All.Count), random.Next(fight.ColumnCount), random.Next(20)))
                            continue;
                        foreach (FightEvent happened in fight.Events)
                        {
                            shown.Apply(happened);
                            seen.Add(happened.Kind);
                        }
                        string expected = Describe(new ShownFight(fight));
                        if (Describe(shown) != expected)
                            Assert.Fail($"{string.Join(", ", fight.Events.Select(e => e.Kind))}\nshown: {Describe(shown)}\nfight: {expected}");
                    }
                }
            }
            Assert.That(seen, Is.SupersetOf(new[] { FightEventKind.LockTicked, FightEventKind.ColumnUnlocked, FightEventKind.FutureShown, FightEventKind.CardAdded, FightEventKind.GuardUsed }));
            Assert.That(seen.Contains(FightEventKind.SpareTicked), Is.EqualTo(hero == HeroClass.Rogue));
        }

        [Test]
        public void TheCopyDoesNotFollowTheFightByItself()
        {
            Fight fight = Boards.Fight("6H 7H | 9H", "5S");
            var shown = new ShownFight(fight);
            fight.Take(0);
            fight.ChangeAllNumbers();
            Assert.That(shown.Column(0).Select(Boards.Show), Is.EqualTo(new[] { "6H", "7H" }));
            Assert.That((Boards.Show(shown.Current), shown.Chain), Is.EqualTo(("5S", 0)));
        }

        /// <summary>With items at the start, which also a real run has.</summary>
        [Test]
        public void ItAlsoFollowsRealRuns([Values] HeroClass hero)
        {
            var bot = new Bot(false, new GameRandom(3));
            for (uint seed = 0; seed < 100; seed++)
            {
                var run = new Run(hero, Element.Poison, seed);
                while (!run.IsWon && !run.IsLost)
                {
                    Fight fight = run.StartFight();
                    var shown = new ShownFight(fight);
                    while (fight.Outcome == Outcome.None)
                    {
                        bot.Act(fight);
                        foreach (FightEvent happened in fight.Events)
                            shown.Apply(happened);
                    }
                    Assert.That(Describe(shown), Is.EqualTo(Describe(new ShownFight(fight))));
                    if (!run.IsWon && !run.IsLost)
                        bot.Visit(run.OpenShop(), run);
                }
            }
        }

        internal static string Describe(ShownFight fight)
        {
            string Show(Card card) => card == null ? "-" : $"{card.Id}:{Boards.Show(card)}{(card.IsOpen ? "" : "?")}";
            IEnumerable<int> columns = Enumerable.Range(0, fight.ColumnCount);
            return $"{string.Join(" | ", columns.Select(i => string.Join(" ", fight.Column(i).Select(Show))))}, locks {string.Join(" ", columns.Select(i => $"{fight.LockedFor(i)}/{Show(fight.KeyOf(i))}"))}, " +
                $"hand {Show(fight.Current)} {Show(fight.Spare)} {fight.SpareTurns}, health {fight.Health} {fight.Armor} {fight.IsGuarded}, " +
                $"energy {string.Join(" ", Enumerable.Range(0, 4).Select(i => fight.Energy((CardType)i)))}, chain {fight.Chain} {fight.Charges} {fight.NextFitsAnything}, " +
                $"enemy {fight.ChargingCard?.Id} {fight.ChargeTurns} {fight.SkillBan} {string.Join(" ", Enumerable.Range(0, fight.KnownCount).Select(i => fight.KnownCard(i).Id))}, gold {fight.Gold}, {fight.Outcome}";
        }
    }
}

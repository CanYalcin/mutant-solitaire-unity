using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class BalanceTests
    {
        // Measured over 8000 runs. These are no goals: the heroes are balanced later, with what players say. The test only
        // notices when a change moves them without anybody meaning to.
        [TestCase(HeroClass.Warrior, Element.Poison, true, 27)]
        [TestCase(HeroClass.Warrior, Element.Electricity, true, 58)]
        [TestCase(HeroClass.Rogue, Element.Poison, true, 76)]
        [TestCase(HeroClass.Rogue, Element.Electricity, true, 98)]
        [TestCase(HeroClass.Warrior, Element.Poison, false, 6)]
        [TestCase(HeroClass.Warrior, Element.Electricity, false, 18)]
        [TestCase(HeroClass.Rogue, Element.Poison, false, 59)]
        [TestCase(HeroClass.Rogue, Element.Electricity, false, 83)]
        public void WinRatesStayWhereTheyWereMeasured(HeroClass hero, Element element, bool isCareful, double percent) =>
            Assert.That(BalanceReport.Play(hero, element, isCareful, 2000, 1).WinRate * 100, Is.EqualTo(percent).Within(3));

        [Test]
        public void TheSameSeedPlaysTheSameRuns()
        {
            BalanceResult first = BalanceReport.Play(HeroClass.Rogue, Element.Poison, true, 50, 7);
            BalanceResult second = BalanceReport.Play(HeroClass.Rogue, Element.Poison, true, 50, 7);
            Assert.That(second.LostAt, Is.EqualTo(first.LostAt));
            Assert.That(second.DrawsPerFight, Is.EqualTo(first.DrawsPerFight));
        }

        [Test]
        public void NoFightEverBreaksARule([Values] HeroClass hero, [Values(Element.Poison, Element.Electricity)] Element element)
        {
            var bot = new Bot(false, new GameRandom(3));
            for (uint seed = 0; seed < 500; seed++)
            {
                var run = new Run(hero, element, seed);
                while (!run.IsWon && !run.IsLost)
                {
                    Fight fight = run.StartFight();
                    for (int commands = 0; fight.Outcome == Outcome.None; commands++)
                    {
                        Assert.That(commands, Is.LessThan(5000), "the fight never ends");
                        Assert.That(bot.Act(fight), Is.True, "refused command");
                        Check(fight);
                    }
                    if (!run.IsWon && !run.IsLost)
                        bot.Visit(run.OpenShop(), run);
                }
            }
        }

        /// <summary>The bot leaves out some skills, so here every command and every skill comes at random.</summary>
        [Test]
        public void NoCommandEverBreaksARule([Values] HeroClass hero, [Values(Element.Poison, Element.Electricity)] Element element)
        {
            var random = new GameRandom(5);
            var used = new HashSet<SkillId>();
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                for (uint seed = 0; seed < 100; seed++)
                {
                    var run = new Run(hero, element, seed);
                    foreach (SkillDefinition skill in Skills.All.Where(skill => !run.Wears(skill.Id)))
                        run.Wear(skill.Id);
                    var fight = new Fight(run, enemy);
                    for (int commands = 0; fight.Outcome == Outcome.None; commands++)
                    {
                        Assert.That(commands, Is.LessThan(5000), "the fight never ends");
                        fight.GainEnergy((CardType)random.Next(4), random.Next(2));
                        var skill = (SkillId)random.Next(Skills.All.Count);
                        string before = State(fight);
                        bool isDone = Command(fight, skill, random.Next(fight.ColumnCount + 2) - 1, random.Next(20));
                        if (!isDone && (fight.Events.Count > 0 || State(fight) != before))
                            Assert.Fail($"a refused command changed {before} to {State(fight)}");
                        if (isDone && fight.Events[0].Kind == FightEventKind.SkillUsed)
                            used.Add(skill);
                        Check(fight);
                        int end = fight.Events.ToList().FindIndex(e => e.Kind == FightEventKind.FightWon || e.Kind == FightEventKind.FightLost);
                        if (end >= 0 != (fight.Outcome != Outcome.None) || end >= 0 && end != fight.Events.Count - 1)
                            Assert.Fail($"{fight.Outcome}: {string.Join(", ", fight.Events.Select(e => e.Kind))}");
                    }
                    for (int command = 0; command < 20; command++)
                        Assert.That(Command(fight, SkillId.Headbutt, 0, command), Is.False, "the fight is over");
                }
            }
            Assert.That(used, Has.Count.EqualTo(Skills.All.Count));
        }

        internal static bool Command(Fight fight, SkillId skill, int column, int choice) => choice switch
        {
            0 => fight.Draw(),
            1 => fight.SwapSpare(),
            2 => fight.UseElement(),
            < 12 => fight.Cast(skill, column),
            _ => fight.Take(column)
        };

        private static string State(Fight fight) =>
            $"{Boards.Show(fight)}, {fight.Current.Id} {fight.Spare?.Id} {fight.SpareTurns}, health {fight.Health} {fight.Armor}, " +
            $"energy {fight.Energy(CardType.Sword)} {fight.Energy(CardType.Staff)} {fight.Energy(CardType.Potion)} {fight.Energy(CardType.Mask)}, " +
            $"chain {fight.Chain} {fight.Charges} {fight.NextFitsAnything}, enemy {fight.ChargeTurns} {fight.NextHitBonus} {fight.SkillBan} {fight.IsGuarded} {fight.KnownCount}, gold {fight.Run.Gold}";

        // plain ifs, because this runs after every command of thousands of fights
        private static void Check(Fight fight)
        {
            if (fight.Health < 0 || fight.Health > Fight.MaxHealth || fight.Health == 0 != (fight.Outcome == Outcome.Lost))
                Assert.Fail($"health {fight.Health}, {fight.Outcome}");
            if (fight.CardsLeft == 0 != (fight.Outcome == Outcome.Won))
                Assert.Fail($"{fight.CardsLeft} cards left, {fight.Outcome}");
            if (fight.Armor < 0 || fight.Run.Gold < 0 || fight.Charges < 0 || fight.Charges > Fight.MaxCharges || fight.SpareTurns < 0)
                Assert.Fail($"armor {fight.Armor}, gold {fight.Run.Gold}, charges {fight.Charges}, spare {fight.SpareTurns}");
            for (int type = 0; type < 4; type++)
            {
                if (fight.Energy((CardType)type) < 0 || fight.Energy((CardType)type) > Fight.MaxEnergy)
                    Assert.Fail($"{fight.Energy((CardType)type)} {(CardType)type} energy");
            }
            bool isFree = fight.Outcome != Outcome.None;
            int locks = 0;
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                isFree |= fight.Column(i).Count > 0 && fight.LockedFor(i) == 0;
                locks += fight.LockedFor(i) > 0 ? 1 : 0;
                if (fight.LockedFor(i) > 0 != (fight.KeyOf(i) != null))
                    Assert.Fail($"column {i}: locked for {fight.LockedFor(i)}, key {fight.KeyOf(i)?.Id}");
                if (fight.Column(i).Count > Fight.MaxColumnLength || fight.Column(i).Count > 0 && !fight.Column(i)[^1].IsOpen || fight.LockedFor(i) < 0)
                    Assert.Fail($"column {i}: {fight.Column(i).Count} cards, locked for {fight.LockedFor(i)}");
            }
            if (!isFree || locks > 1)
                Assert.Fail($"{locks} locks, a free column: {isFree}");
        }
    }
}

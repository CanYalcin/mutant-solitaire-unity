using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ElementTests
    {
        // the last column is a long chain that starts at the ace; taking it earns the charges
        private const string k_Chain = "KH QH JH 10H 9H 8H 7H 6H 5H 4H 3H 2H";

        private static Fight Charged(Element element, int charges, string rest, EnemyDefinition enemy = null)
        {
            Fight fight = Boards.Fight($"{rest} | {k_Chain}", "AS", HeroClass.Rogue, element, enemy);
            for (int i = 0; i < charges * Fight.CardsPerCharge; i++)
                fight.Take(fight.ColumnCount - 1);
            Assert.That(fight.Charges, Is.EqualTo(charges));
            return fight;
        }

        [Test]
        public void TheElementSpendsAllChargesAtOnce([Values(1, 2, 3)] int charges)
        {
            Fight fight = Charged(Element.Poison, charges, "9M 9M 9M 9M | 9M 9M 9M 9M");
            int cards = fight.CardsLeft, chain = fight.Chain, energy = fight.Energy(CardType.Heart);
            Assert.That(fight.UseElement(), Is.True);
            Assert.That(cards - fight.CardsLeft, Is.EqualTo(new[] { 1, 3, 6 }[charges - 1]));
            Assert.That((fight.Charges, fight.Chain, fight.Energy(CardType.Heart)), Is.EqualTo((0, chain, energy)));
            Assert.That(fight.Events[0].Kind, Is.EqualTo(FightEventKind.ElementUsed));
            Assert.That(fight.UseElement(), Is.False, "no charges left");
        }

        [TestCase(1, 1)]
        [TestCase(2, 3)]
        [TestCase(3, 5)]
        public void ElectricCardsCanBeTakenOneAfterAnother(int charges, int cards)
        {
            Fight fight = Charged(Element.Electricity, charges, "9M 7M | 9M 7M | 9M 7M | 9M 7M | 9M 7M | 9M 7M");
            fight.UseElement();
            int[] columns = fight.Events.Where(e => e.Kind == FightEventKind.CardChanged).Select(e => e.Column).ToArray();
            Assert.That(columns, Has.Length.EqualTo(cards).And.Unique);
            foreach (int column in columns)
                Assert.That(fight.Take(column), Is.True);
        }

        [Test]
        public void ElectricityWithEveryColumnLockedKeepsItsCharges()
        {
            EnemyDefinition enemy = Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9));
            Fight fight = Charged(Element.Electricity, 1, "9M | 9M", enemy);
            for (int i = 0; i < 3; i++)
                fight.Draw();
            Assert.That(fight.CanUseElement, Is.False);
            Assert.That(fight.UseElement(), Is.False);
            Assert.That((fight.Charges, fight.Events.Count), Is.EqualTo((1, 0)));
        }

        [Test]
        public void ElectricityLeavesLockedColumnsAlone()
        {
            EnemyDefinition enemy = Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9));
            Fight fight = Charged(Element.Electricity, 3, "9M 7M | 9M 7M | 9M 7M", enemy);
            fight.Draw();
            fight.UseElement();
            int[] columns = fight.Events.Where(e => e.Kind == FightEventKind.CardChanged).Select(e => e.Column).ToArray();
            Assert.That(columns, Has.Length.EqualTo(2));
            Assert.That(columns.Select(fight.LockedFor), Is.All.Zero);
        }

        [Test]
        public void PoisonAlsoHitsLockedColumns()
        {
            Fight fight = Charged(Element.Poison, 1, "9M 9M", Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9)));
            fight.Draw();
            fight.Draw();
            Assert.That((fight.LockedFor(0) > 0, fight.LockedFor(1) > 0), Is.EqualTo((true, true)));
            int cards = fight.CardsLeft;
            Assert.That(fight.UseElement(), Is.True);
            Assert.That(fight.CardsLeft, Is.EqualTo(cards - 1));
        }

        [Test]
        public void ASkillBanDoesNotStopTheElement()
        {
            Fight fight = Charged(Element.Poison, 1, "9M 9M", Boards.Enemy(new EnemyCard("Ban", EnemyEffect.BanSkills, amount: 1)));
            fight.Draw();
            Assert.That(fight.SkillBan, Is.EqualTo(1));
            Assert.That(fight.UseElement(), Is.True);
        }

        [Test]
        public void SixHitsOnTwoCardsWinOnce()
        {
            Fight fight = Boards.Fight($"9M 9M | {k_Chain}", "AS", HeroClass.Rogue);
            for (int i = 0; i < 12; i++)
                fight.Take(1);
            int gold = fight.Run.Gold;
            fight.UseElement();
            Assert.That(fight.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(fight.Events.Count(e => e.Kind == FightEventKind.FightWon), Is.EqualTo(1));
            Assert.That(fight.Run.Gold - gold, Is.EqualTo(10 + 12));
        }
    }
}

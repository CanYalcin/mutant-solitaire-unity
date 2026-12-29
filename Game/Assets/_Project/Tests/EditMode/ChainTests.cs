using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    public class ChainTests
    {
        [Test]
        public void MoreThanTenEnergyIsLost()
        {
            Fight fight = Boards.Fight("9P 7P 6P", "5S");
            fight.GainEnergy(CardType.Potion, 9);
            fight.Take(0);
            Assert.That((fight.Energy(CardType.Potion), fight.Events.Count(e => e.Kind == FightEventKind.EnergyGained)), Is.EqualTo((10, 1)));
            fight.Take(0);
            Assert.That((fight.Energy(CardType.Potion), fight.Events.Count(e => e.Kind == FightEventKind.EnergyGained)), Is.EqualTo((10, 0)), "nothing flies to a full box");
            fight.GainEnergy(CardType.Staff, 12);
            Assert.That((fight.Energy(CardType.Staff), fight.Events[^1].Amount, fight.Events[^1].After), Is.EqualTo((10, 10, 10)));
        }

        [TestCase(4, 5, true)]
        [TestCase(4, 3, true)]
        [TestCase(12, 0, true)]
        [TestCase(0, 12, true)]
        [TestCase(4, 4, false)]
        [TestCase(4, 6, false)]
        public void OneHigherOrLowerFits(int a, int b, bool expected) => Assert.That(Ranks.Fits(a, b), Is.EqualTo(expected));

        [Test]
        public void TakingGivesEnergyOfTheCardsType()
        {
            Fight fight = Boards.Fight("2S 6P | 9M", "5S");
            Assert.That(fight.Column(0)[0].IsOpen, Is.False);
            Assert.That(fight.Take(0), Is.True);
            Assert.That((fight.Energy(CardType.Potion), fight.Chain, fight.Current.Rank), Is.EqualTo((1, 1, 5)));
            Assert.That(fight.Column(0)[0].IsOpen, Is.True);
            Assert.That(fight.Events.Select(e => e.Kind), Is.EqualTo(new[] { FightEventKind.CardTaken, FightEventKind.EnergyGained, FightEventKind.CardOpened }));
        }

        [Test]
        public void ASecondQuickTapOnlyCountsWhenTheNextCardFits()
        {
            Fight fight = Boards.Fight("2S 6P | 9M", "5S");
            fight.Take(0);
            Assert.That(fight.Take(0), Is.False);
            Assert.That((fight.Events.Count, fight.CardsLeft, fight.Chain), Is.EqualTo((0, 2, 1)));
        }

        [Test]
        public void AColumnThatIsEmptyOrDoesNotExistIsRefused([Values(-1, 0, 7)] int column)
        {
            Fight fight = Boards.Fight(" | 6P", "5S");
            Assert.That(fight.Take(column), Is.False);
        }

        [TestCase(3, 0)]
        [TestCase(4, 1)]
        [TestCase(12, 3)]
        [TestCase(16, 3)]
        public void FourCardsGiveAChargeAndThreeAreTheMost(int cards, int charges)
        {
            Fight fight = Boards.Fight("9M | 4S 3S 2S AS KS QS JS 10S 9S 8S 7S 6S 5S 4S 3S 2S", "AS");
            for (int i = 0; i < cards; i++)
                Assert.That(fight.Take(1), Is.True);
            Assert.That(fight.Charges, Is.EqualTo(charges));
        }

        [Test]
        public void DrawingEndsTheChainAndKeepsTheCharges()
        {
            Fight fight = Boards.Fight("9M | 5P 4P 3P 2P", "AS");
            for (int i = 0; i < 4; i++)
                fight.Take(1);
            Assert.That(fight.Draw(), Is.True);
            Assert.That((fight.Chain, fight.LastChain, fight.Charges), Is.EqualTo((0, 4, 1)));
            Assert.That(fight.Current.Type, Is.EqualTo(CardType.Sword));
            Assert.That(fight.Events[0].Kind, Is.EqualTo(FightEventKind.ChainEnded));
            Assert.That(fight.Events.Count(e => e.Kind == FightEventKind.CardDrawn), Is.EqualTo(1));
        }

        [Test]
        public void ADrawnCardGivesOneEnergyOfTheClass()
        {
            Fight fight = Boards.Fight("9M", "5S", HeroClass.Rogue);
            fight.Draw();
            Assert.That((fight.Energy(CardType.Mask), fight.Energy(CardType.Sword)), Is.EqualTo((1, 0)));
        }

        [Test]
        public void TheClassDeckHasEveryRankOnce()
        {
            Fight fight = Boards.Fight("9M", "5S", HeroClass.Rogue, enemy: Boards.Enemy(new EnemyCard("Nothing", EnemyEffect.Damage)));
            // one card is already the spare
            int[] drawn = Enumerable.Range(0, 12).Select(_ => { fight.Draw(); return fight.Current.Rank; }).Append(fight.Spare.Rank).ToArray();
            Assert.That(drawn, Is.EquivalentTo(Enumerable.Range(0, 13)));
        }

        [Test]
        public void ASwappedSpareCardIsBackAfterThreeDraws([Values] bool isTakenFirst)
        {
            Fight fight = Boards.Fight("9M 9M 9M 9M", "5S", HeroClass.Rogue);
            fight.Spare.Rank = fight.Column(0)[^1].Rank - 1;
            Card spare = fight.Spare;
            Assert.That(fight.SwapSpare(), Is.True);
            Assert.That(fight.Current, Is.SameAs(spare));
            if (isTakenFirst)
            {
                Assert.That(fight.Take(0), Is.True);
                Assert.That(fight.SpareTurns, Is.EqualTo(3));
                Assert.That(fight.SwapSpare(), Is.False);
            }
            for (int i = 2; i >= 0; i--)
            {
                fight.Draw();
                Assert.That(fight.SpareTurns, Is.EqualTo(i));
                if (i > 0)
                    Assert.That(fight.SwapSpare(), Is.False);
            }
            Assert.That(fight.Events.Any(e => e.Kind == FightEventKind.SpareReady), Is.True);
            Assert.That(fight.SwapSpare(), Is.True);
        }

        [Test]
        public void ASwapCanBeTakenBackAsIfNothingHadHappened()
        {
            Fight fight = Boards.Fight("9M 9M | 6M", "5S", HeroClass.Rogue);
            (Card current, Card spare) = (fight.Current, fight.Spare);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(fight.SwapSpare() && fight.SwapSpare(), Is.True);
                Assert.That((fight.Current, fight.Spare, fight.SpareTurns), Is.EqualTo((current, spare, 0)));
            }
            Assert.That(fight.Take(1), Is.True);
            Assert.That(fight.SpareTurns, Is.Zero, "nothing was used");
            fight.Draw();
            Assert.That(fight.SwapSpare(), Is.True);
        }

        [Test]
        public void ANewCurrentCardOfASkillEndsTheChanceToTakeItBack()
        {
            Fight fight = Boards.Fight("9M 9M", "5S", HeroClass.Rogue);
            fight.GainEnergy(CardType.Mask, 9);
            fight.SwapSpare();
            Assert.That(fight.Cast(SkillId.FakeCharger), Is.True);
            Assert.That((fight.SwapSpare(), fight.SpareTurns), Is.EqualTo((false, 3)));
        }

        [Test]
        public void OnlyTheRogueHasASpareCard()
        {
            Fight fight = Boards.Fight("9M", "5S");
            Assert.That(fight.Spare, Is.Null);
            Assert.That(fight.SwapSpare(), Is.False);
        }

        [Test]
        public void ClearingTheBoardWinsAndPaysTenPlusTheBestChain()
        {
            Fight fight = Boards.Fight("6S", "5S", HeroClass.Rogue);
            fight.Take(0);
            Assert.That((fight.Outcome, fight.Run.Gold), Is.EqualTo((Outcome.Won, 16)));
            Assert.That(fight.Events[fight.Events.Count - 1].Kind, Is.EqualTo(FightEventKind.FightWon));
            Assert.That(fight.Draw() || fight.SwapSpare() || fight.Take(0), Is.False);
        }

        [Test]
        public void TheSameSeedPlaysTheSameFight()
        {
            Assert.That(Play(7), Is.EqualTo(Play(7)));
            Assert.That(Play(7), Is.Not.EqualTo(Play(8)));

            static string Play(uint seed)
            {
                Fight fight = new Run(HeroClass.Rogue, Element.Poison, seed).StartFight();
                string log = Boards.Show(fight);
                for (int i = 0; i < 9; i++)
                {
                    fight.Draw();
                    log += string.Concat(fight.Events.Select(e => $" {e.Kind} {e.Id} {e.After}"));
                }
                return log;
            }
        }

        [Test]
        public void TakingAllocatesNothing()
        {
            Fight fight = Boards.Fight("9M | 9S 8S 7S 6S 5S 4S 3S 2S", "AS");
            fight.Take(1); // the first call compiles
            Assert.That(() => { fight.Take(1); fight.Take(1); fight.Take(1); fight.Take(1); }, Is.Not.AllocatingGCMemory());
            Assert.That(fight.Chain, Is.EqualTo(5));
        }
    }
}

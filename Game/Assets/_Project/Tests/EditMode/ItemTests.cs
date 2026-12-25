using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ItemTests
    {
        private static Fight With(ItemId item)
        {
            var run = new Run(HeroClass.Rogue, Element.Poison, 1);
            run.PutOn(item);
            return new Fight(run, Enemies.All[0]);
        }

        [TestCase(ItemId.BluntBreadKnife, CardType.Sword)]
        [TestCase(ItemId.BrokenSelfieStick, CardType.Staff)]
        [TestCase(ItemId.HalfEatenChocolateHeart, CardType.Heart)]
        [TestCase(ItemId.LadderedStocking, CardType.Mask)]
        public void FourItemsGiveTwoEnergy(ItemId item, CardType type)
        {
            Fight fight = With(item);
            Assert.That(Enumerable.Range(0, 4).Select(t => fight.Energy((CardType)t)), Is.EqualTo(Enumerable.Range(0, 4).Select(t => t == (int)type ? 2 : 0)));
            Assert.That(fight.Events.Select(e => (e.Kind, e.Id)).First(), Is.EqualTo((FightEventKind.ItemUsed, (int)item)));
        }

        [Test]
        public void TheLastToiletRollGivesFourArmor() => Assert.That(With(ItemId.LastToiletRoll).Armor, Is.EqualTo(4));

        [Test]
        public void TheDoNotDisturbSignSkipsTheFirstTurn()
        {
            Fight fight = With(ItemId.DoNotDisturbSign);
            fight.Draw();
            Assert.That(fight.Events.Any(e => e.Kind == FightEventKind.EnemyPlayed), Is.False);
            Assert.That(fight.Events.Any(e => e.Kind == FightEventKind.EnemySkipped), Is.True);
            fight.Draw();
            Assert.That(fight.Events.Any(e => e.Kind == FightEventKind.EnemyPlayed), Is.True);
        }
    }
}

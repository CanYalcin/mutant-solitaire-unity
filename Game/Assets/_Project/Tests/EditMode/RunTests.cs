using System;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class RunTests
    {
        [Test]
        public void AFightLaysTheSkillsOutByTypeAndThenByCost()
        {
            var run = new Run(HeroClass.Rogue, Element.Poison, 1);
            run.Add(SkillId.MicrowavedFish);
            run.Add(SkillId.ExpiredMilk);
            foreach (SkillId id in new[] { SkillId.Headbutt, SkillId.AnyCard, SkillId.Plaster })
            {
                run.Toggle(id);
                run.Toggle(id);
            }
            run.StartFight();
            Assert.That(run.Skills, Is.EqualTo(new[] { SkillId.Headbutt, SkillId.ExpiredMilk, SkillId.ShuffleAndHope, SkillId.Plaster, SkillId.AnyCard, SkillId.MicrowavedFish }));
        }

        [Test]
        public void ACheapSkillLiesBeforeADearOne()
        {
            var run = new Run(HeroClass.Warrior, Element.Poison, 1);
            run.Add(SkillId.Headbutt);
            run.StartFight();
            Assert.That(run.Skills.Take(2), Is.EqualTo(new[] { SkillId.Headbutt, SkillId.Smash }), "2 energy before 3");
        }

        private static Run NewRun(HeroClass hero = HeroClass.Warrior) => new Run(hero, Element.Poison, 1);

        /// <summary>Destroys every card.</summary>
        private static void Win(Fight fight)
        {
            while (fight.Outcome == Outcome.None)
                fight.DestroyRandom(1);
        }

        [TestCase(HeroClass.Warrior, SkillId.Smash, SkillId.ShuffleAndHope, SkillId.Plaster, SkillId.BackDoor)]
        [TestCase(HeroClass.Rogue, SkillId.AnyCard, SkillId.Headbutt, SkillId.ShuffleAndHope, SkillId.Plaster)]
        public void ARunStartsWithTheClassSkillAndTheOtherThreeBasics(HeroClass hero, params SkillId[] skills)
        {
            Run run = NewRun(hero);
            Assert.That(run.Skills, Is.EqualTo(skills));
            Assert.That((run.Gold, run.Items.Count, run.SkillBag.Count, run.ItemBag.Count), Is.EqualTo((5, 0, 0, 0)));
        }

        [Test]
        public void AHeroNeedsAnElement() => Assert.Throws<ArgumentException>(() => new Run(HeroClass.Warrior, Element.None, 1));

        [Test]
        public void TheFiveEnemiesComeInOrderAndTheFifthWinEndsTheRun()
        {
            Run run = NewRun();
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                Assert.That(run.IsWon, Is.False);
                Fight fight = run.StartFight();
                Assert.That(fight.Enemy, Is.SameAs(enemy));
                Win(fight);
            }
            Assert.That(run.IsWon, Is.True);
            Assert.Throws<InvalidOperationException>(() => run.StartFight());
        }

        [Test]
        public void ALostFightEndsTheRun()
        {
            Run run = NewRun();
            Fight fight = run.StartFight();
            while (fight.Outcome == Outcome.None)
                fight.Draw();
            Assert.That((fight.Outcome, run.IsLost, run.IsWon), Is.EqualTo((Outcome.Lost, true, false)));
            Assert.Throws<InvalidOperationException>(() => run.StartFight());
        }

        [Test]
        public void AFightCannotBeRestarted()
        {
            Run run = NewRun();
            run.StartFight();
            Assert.Throws<InvalidOperationException>(() => run.StartFight());
        }

        [Test]
        public void OnlyGoldCarriesOverToTheNextFight()
        {
            Run run = NewRun();
            Fight fight = run.StartFight();
            for (int i = 0; i < 3; i++)
                fight.Draw();
            fight.GainArmor(5);
            Win(fight);
            int gold = run.Gold;
            Assert.That(gold, Is.GreaterThanOrEqualTo(15));
            fight = run.StartFight();
            Assert.That((fight.Health, fight.Armor, fight.Charges, fight.Chain, run.Gold), Is.EqualTo((10, 0, 0, 0, gold)));
            Assert.That(Enumerable.Range(0, 4).Sum(type => fight.Energy((CardType)type)), Is.Zero);
        }

        [Test]
        public void ASkillInTheBagCannotBeCast()
        {
            Run run = NewRun();
            run.Toggle(SkillId.Smash);
            Fight fight = run.StartFight();
            fight.GainEnergy(CardType.Sword, 9);
            Assert.That(run.SkillBag, Is.EqualTo(new[] { SkillId.Smash }));
            Assert.That(fight.Cast(SkillId.Smash, 0), Is.False);
        }

        [Test]
        public void NothingIsSwappedDuringAFight()
        {
            Run run = NewRun();
            run.Add(ItemId.LastToiletRoll);
            Fight fight = run.StartFight();
            Assert.That(run.Toggle(SkillId.Smash) || run.Toggle(ItemId.LastToiletRoll), Is.False);
            Win(fight);
            Assert.That(run.Toggle(SkillId.Smash) && run.Toggle(ItemId.LastToiletRoll), Is.True);
        }

        [Test]
        public void AFullRowTakesNothingFromTheBag()
        {
            Run run = NewRun();
            foreach (SkillId id in new[] { SkillId.Headbutt, SkillId.Peek, SkillId.Vaccine })
                run.Add(id);
            foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
                run.Add(id);
            Assert.That((run.Skills.Count, run.SkillBag.Count, run.Items.Count, run.ItemBag.Count), Is.EqualTo((6, 1, 4, 2)));
            Assert.That(run.Toggle(SkillId.Vaccine) || run.Toggle(run.ItemBag[0]), Is.False);
            Assert.That(run.Toggle(SkillId.Headbutt) && run.Toggle(SkillId.Vaccine), Is.True);
            Assert.That(run.SkillBag, Is.EqualTo(new[] { SkillId.Headbutt }));
        }

        [Test]
        public void WhatIsNotOwnedCannotBeMoved() =>
            Assert.That(NewRun().Toggle(SkillId.Peek) || NewRun().Toggle(ItemId.LastToiletRoll), Is.False);

        [Test]
        public void SwappingKeepsThePlaces()
        {
            Run run = NewRun();
            foreach (SkillId id in new[] { SkillId.Headbutt, SkillId.Peek, SkillId.Vaccine, SkillId.JumpStart })
                run.Add(id);
            Assert.That(run.Swap(SkillId.ShuffleAndHope, SkillId.Vaccine), Is.True);
            Assert.That(run.Skills, Is.EqualTo(new[] { SkillId.Smash, SkillId.Vaccine, SkillId.Plaster, SkillId.BackDoor, SkillId.Headbutt, SkillId.Peek }));
            Assert.That(run.SkillBag, Is.EqualTo(new[] { SkillId.ShuffleAndHope, SkillId.JumpStart }));
        }

        [Test]
        public void OnlyAWornThingAndOneFromTheBagCanBeSwapped()
        {
            Run run = NewRun();
            foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
                run.Add(id);
            ItemId worn = run.Items[0], other = run.ItemBag[0];
            Assert.That(run.Swap(worn, run.Items[1]) || run.Swap(other, worn) || run.Swap(SkillId.Smash, SkillId.Peek), Is.False);
            Fight fight = run.StartFight();
            Assert.That(run.Swap(worn, other), Is.False, "not during a fight");
            Win(fight);
            Assert.That(run.Swap(worn, other), Is.True);
        }

        [Test]
        public void TheRunKnowsWhichEnemyComesNext()
        {
            Run run = NewRun();
            Assert.That(run.NextIndex, Is.Zero);
            Win(run.StartFight());
            Assert.That((run.FightIndex, run.NextIndex), Is.EqualTo((0, 1)));
            run.StartFight();
            Assert.That(run.FightIndex, Is.EqualTo(1));
        }

        [Test]
        public void ARunThatIsGivenUpIsLostWhereItStood([Values] bool isDuringAFight)
        {
            var run = new Run(HeroClass.Rogue, Element.Electricity, 1);
            Fight fight = run.StartFight();
            if (!isDuringAFight)
                fight.DestroyRandom(100);
            run.GiveUp();
            Assert.That((run.IsLost, run.IsWon, run.IsFighting), Is.EqualTo((true, false, false)));
            Assert.That(run.FightIndex, Is.EqualTo(isDuringAFight ? 0 : 1), "after a win the next enemy is the one it gave up against");
            Assert.That(() => run.StartFight(), Throws.InvalidOperationException);
        }

        [Test]
        public void ARunThatIsOverCannotBeGivenUp()
        {
            var run = new Run(HeroClass.Rogue, Element.Electricity, 1) { FightIndex = Enemies.All.Count - 1 };
            run.StartFight().DestroyRandom(100);
            run.GiveUp();
            Assert.That((run.IsWon, run.IsLost, run.FightIndex), Is.EqualTo((true, false, Enemies.All.Count - 1)));
        }
    }
}

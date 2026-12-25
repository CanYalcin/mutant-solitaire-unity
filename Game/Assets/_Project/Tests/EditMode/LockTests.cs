using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class LockTests
    {
        /// <summary>The enemy has locked one of the columns. The hero has 9 energy of every type.</summary>
        private static Fight Locked(string columns, out int locked, Element element = Element.Poison, int draws = 9)
        {
            Fight fight = Boards.Fight(columns, "5S", HeroClass.Rogue, element, Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: draws)));
            for (int type = 0; type < 4; type++)
                fight.GainEnergy((CardType)type, 9);
            fight.Draw();
            locked = Enumerable.Range(0, fight.ColumnCount).Single(i => fight.LockedFor(i) > 0);
            return fight;
        }

        private static bool Happened(Fight fight, FightEventKind kind, int column) => fight.Events.Any(e => e.Kind == kind && e.Column == column);

        [Test]
        public void TheKeyLiesOnTheFrontCardOfAnotherColumn()
        {
            Fight fight = Locked("9M 9M | 9M 9M | ", out int locked);
            int other = 1 - locked;
            Assert.That(fight.KeyOf(locked), Is.SameAs(fight.Column(other)[^1]));
            Assert.That(fight.Events[^1].Kind, Is.EqualTo(FightEventKind.KeyPlaced));
            Assert.That((fight.Events[^1].Column, fight.Events[^1].Id), Is.EqualTo((other, fight.KeyOf(locked).Id)));
        }

        [Test]
        public void TakingTheKeyOpensTheLock()
        {
            Fight fight = Locked("9M 9M | 9M 9M", out int locked);
            fight.LetNextFit();
            Assert.That(fight.Take(1 - locked), Is.True);
            Assert.That((fight.LockedFor(locked), fight.KeyOf(locked)), Is.EqualTo((0, (Card)null)));
            Assert.That(Happened(fight, FightEventKind.ColumnUnlocked, locked), Is.True);
        }

        [Test]
        public void DestroyingTheKeyOpensTheLockToo()
        {
            Fight fight = Locked("9M 9M | 9M 9M", out int locked);
            fight.Cast(SkillId.Smash, 1 - locked);
            Assert.That(fight.LockedFor(locked), Is.Zero);
            Assert.That(Happened(fight, FightEventKind.ColumnUnlocked, locked), Is.True);
        }

        [Test]
        public void TheKeyDisappearsWhenTheLockOpensByItself()
        {
            Fight fight = Locked("9M 9M | 9M 9M", out int locked, draws: 1);
            for (int draw = 0; draw < 8; draw++)
            {
                fight.Draw(); // opens it, then the enemy locks a column again
                Assert.That(Happened(fight, FightEventKind.ColumnUnlocked, locked), Is.True);
                locked = fight.LockedFor(0) > 0 ? 0 : 1;
                Assert.That((fight.KeyOf(locked) != null, fight.KeyOf(1 - locked) != null), Is.EqualTo((true, false)));
            }
        }

        [Test]
        public void WithoutAColumnForTheKeyNothingIsLocked()
        {
            Fight fight = Boards.Fight("9M 9M | ", "5S", enemy: Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9)));
            fight.Draw();
            Assert.That(fight.LockedFor(0), Is.Zero);
            Assert.That(fight.Events[^1].Kind, Is.EqualTo(FightEventKind.NothingHappened));
        }

        [Test]
        public void NothingIsLockedWhileAColumnIsLocked()
        {
            Fight fight = Locked("9M 9M | 9M 9M | 9M 9M", out int locked); // the enemy has no other card
            fight.Draw();
            Assert.That(Enumerable.Range(0, 3).Where(i => fight.LockedFor(i) > 0), Is.EqualTo(new[] { locked }));
            Assert.That(fight.Events[^1].Kind, Is.EqualTo(FightEventKind.NothingHappened));
        }

        [Test]
        public void ASecondLockGoesBackIntoTheDeckBehindTheKnownCards()
        {
            EnemyCard Poke(string id) => new EnemyCard(id, EnemyEffect.Damage, damage: 1);
            var places = new HashSet<int>();
            for (uint seed = 0; seed < 100; seed++)
            {
                EnemyDefinition enemy = Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9), Poke("A"), Poke("B"), Poke("C"));
                Fight fight = Boards.Fight(new Run(HeroClass.Warrior, Element.Poison, seed), "9M | 9M", "5S", enemy);
                for (int i = 0; i < 4; i++)
                    fight.Draw(); // the first deck, so a column is locked
                fight.ShowFuture(3);
                EnemyCard[] known = Enumerable.Range(0, 3).Select(fight.KnownCard).ToArray();
                if (known[0].Effect != EnemyEffect.LockColumn)
                    continue;

                fight.Draw();
                Assert.That(fight.Events.Single(e => e.Kind == FightEventKind.EnemyPlayed).EnemyCard, Is.SameAs(known[1]));
                Assert.That((fight.KnownCount, fight.KnownCard(0)), Is.EqualTo((1, known[2])));

                fight.Destroy(fight.LockedFor(0) > 0 ? 1 : 0); // the key
                EnemyCard[] rest = { fight.NextEnemyCard(), fight.NextEnemyCard(), fight.NextEnemyCard() };
                Assert.That(rest[0], Is.SameAs(known[2]));
                Assert.That(rest.Select(card => card.Id), Is.Unique.And.Contains("Lock").And.Not.Contains(known[1].Id));
                places.Add(System.Array.IndexOf(rest, known[0]));
            }
            Assert.That(places, Is.EquivalentTo(new[] { 1, 2 }), "any place behind the known cards");
        }

        [Test]
        public void ALockAtTheEndOfTheDeckIsNotPlayedTwice()
        {
            for (uint seed = 0; seed < 50; seed++)
            {
                EnemyDefinition enemy = Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9, copies: 2), new EnemyCard("A", EnemyEffect.Damage, damage: 1));
                Fight fight = Boards.Fight(new Run(HeroClass.Warrior, Element.Poison, seed), "9M | 9M", "5S", enemy);
                for (int i = 0; i < 8; i++)
                {
                    bool isLocked = fight.LockedFor(0) + fight.LockedFor(1) > 0;
                    fight.Draw();
                    EnemyCard played = fight.Events.Single(e => e.Kind == FightEventKind.EnemyPlayed).EnemyCard;
                    Assert.That(isLocked && played.Effect == EnemyEffect.LockColumn, Is.False, $"seed {seed}, draw {i}");
                }
            }
        }

        [Test]
        public void RandomHitsNeverHitALockedColumn()
        {
            for (int i = 0; i < 20; i++)
            {
                Fight fight = Locked("9M 9M 9M 9M | 9M 9M 9M 9M | 9M 9M 9M 9M", out int locked);
                fight.DestroyRandom(1);
                Assert.That(Happened(fight, FightEventKind.CardDestroyed, locked), Is.False);
            }
        }

        [Test]
        public void BackDoorReachesALockedColumn()
        {
            Fight fight = Locked("8M 9M | 8M 9M", out int locked);
            Assert.That(fight.Cast(SkillId.BackDoor, locked), Is.True);
            Assert.That((fight.Column(locked).Count, fight.LockedFor(locked)), Is.EqualTo((2, 9)));
        }

        [Test]
        public void TheKeyStaysInFrontWhenItsCardMovesBack()
        {
            Fight fight = Locked("8M 9M | 8M 9M", out int locked);
            fight.Cast(SkillId.BackDoor, 1 - locked);
            Assert.That(fight.KeyOf(locked), Is.SameAs(fight.Column(1 - locked)[^1]));
            Assert.That(fight.Events[^1].Kind, Is.EqualTo(FightEventKind.KeyPlaced));
        }

        [TestCase(SkillId.Smash)]
        [TestCase(SkillId.ThrownSlipper)]
        [TestCase(SkillId.ExpiredMilk)]
        [TestCase(SkillId.ShockingDoorHandle)]
        [TestCase(SkillId.UncoveredSneeze)]
        public void ALockedColumnCannotBePicked(SkillId id)
        {
            Fight fight = Locked("9M 9M 9M | 9M 9M 9M", out int locked);
            Assert.That(fight.CanTarget(id, locked) || fight.Cast(id, locked), Is.False);
            Assert.That(fight.CanTarget(id, 1 - locked), Is.True);
        }

        [Test]
        public void HeadbuttTakesTheLongestColumnThatIsNotLocked()
        {
            for (uint seed = 0; seed < 20; seed++)
            {
                Fight fight = Boards.Fight(new Run(HeroClass.Warrior, Element.Poison, seed), "9M 9M 9M | 9M 9M | 9M", "5S", Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9)));
                fight.Draw();
                fight.GainEnergy(CardType.Sword, 2);
                int longest = fight.LockedFor(0) > 0 ? 1 : 0;
                fight.Cast(SkillId.Headbutt);
                Assert.That(fight.Events[1].Column, Is.EqualTo(longest));
            }
        }

        [Test]
        public void SneezeLeavesALockedNeighbourAlone()
        {
            int tried = 0;
            for (uint seed = 0; seed < 50; seed++)
            {
                Fight fight = Boards.Fight(new Run(HeroClass.Rogue, Element.Electricity, seed), "9M 9M | 9M 9M | 9M 9M", "5S", Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9)));
                fight.Draw();
                if (fight.LockedFor(0) == 0 || fight.KeyOf(0) != fight.Column(2)[^1])
                    continue;
                fight.GainEnergy(CardType.Staff, 4);
                fight.Cast(SkillId.UncoveredSneeze, 1);
                Assert.That(Enumerable.Range(0, 3).Select(i => fight.Column(i).Count), Is.EqualTo(new[] { 2, 1, 1 }));
                tried++;
            }
            Assert.That(tried, Is.Positive);
        }
    }
}

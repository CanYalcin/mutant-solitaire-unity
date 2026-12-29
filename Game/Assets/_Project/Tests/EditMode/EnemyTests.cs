using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class EnemyTests
    {
        private static Fight Against(params EnemyCard[] deck) => Boards.Fight("9M 9M | 9M 9M", "5S", HeroClass.Rogue, enemy: Boards.Enemy(deck));

        private static EnemyCard Hit(int damage, int wait = 0) => new EnemyCard("Hit", EnemyEffect.Damage, damage: damage, wait: wait);

        private static FightEvent Last(Fight fight, FightEventKind kind) => fight.Events.Last(e => e.Kind == kind);

        private static bool Happened(Fight fight, FightEventKind kind) => fight.Events.Any(e => e.Kind == kind);

        [Test]
        public void EveryEnemyHasItsCards()
        {
            string Text(EnemyCard c) => $"{c.Id} {c.Effect} {c.Amount}/{c.Damage}/{c.Wait} x{c.Copies}";
            Assert.That(Enemies.All.Select(enemy => string.Join(", ", enemy.Deck.Select(Text))), Is.EqualTo(new[]
            {
                "QuickQuestion Damage 0/1/0 x2, HereFirst BanSkills 1/0/0 x1, SavedMyPlace AddCards 1/0/0 x1",
                "SuitsYou Damage 0/2/0 x2, NeedABag TakeGold 2/0/0 x1, CanIHelp TakeEnergy 2/0/0 x1, OfferEndsToday Damage 0/5/2 x1",
                "RentDay GoldOrDamage 4/5/2 x1, RentIncrease NextHitStronger 2/0/0 x1, SonMovesIn LockColumn 2/0/0 x1, DepositDeduction TakeEnergy 2/0/0 x1, NailInTheWall Damage 0/3/0 x2",
                "RedLight BanSkills 1/0/0 x1, RoadClosed LockColumn 2/0/0 x1, Ticket GoldOrDamage 4/4/2 x1, PullOver Damage 0/3/0 x3, SpeedCamera DamageAfterLongChain 0/4/1 x1",
                "GetTheManager NextHitStronger 2/0/0 x1, LostTheReceipt TakeGold 3/0/0 x1, PostAboutThis BanSkills 1/0/0 x1, IAmTheCustomer Damage 0/6/2 x1, BoughtAYearAgo AddCards 7/0/2 x1, ExchangeThis NewNumbers 0/0/0 x1, Unbelievable Damage 0/3/0 x1"
            }));
        }

        [Test]
        public void AnEnemyThatFindsNothingToLockOrFillSaysSo()
        {
            Fight locked = Boards.Fight("9M | 9M", "5S", enemy: Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9)));
            locked.Draw();
            locked.Draw();
            Assert.That(Happened(locked, FightEventKind.NothingHappened), Is.True);
            Fight full = Boards.Fight("9M 9M 9M 9M 9M 9M 9M 9M 9M", "5S", enemy: Boards.Enemy(new EnemyCard("Add", EnemyEffect.AddCards, amount: 2)));
            full.Draw();
            Assert.That(Happened(full, FightEventKind.NothingHappened), Is.True);
        }

        [Test]
        public void AWeakHitHurtsAtOnce()
        {
            Fight fight = Against(Hit(3));
            fight.Draw();
            Assert.That((fight.Health, fight.ChargingCard), Is.EqualTo((7, (EnemyCard)null)));
        }

        [Test]
        public void AHitOfFourAlwaysWaitsATurn()
        {
            Fight fight = Against(Hit(4));
            fight.Draw();
            Assert.That((fight.Health, fight.ChargeTurns), Is.EqualTo((10, 1)));
            Assert.That(Happened(fight, FightEventKind.ChargeStarted), Is.True);
            fight.Draw();
            Assert.That((fight.Health, fight.ChargingCard), Is.EqualTo((6, (EnemyCard)null)));
        }

        [Test]
        public void AChargingEnemyPlaysNothingElse()
        {
            Fight fight = Against(Hit(5, wait: 2));
            fight.Draw();
            fight.Draw();
            Assert.That((fight.Health, fight.ChargeTurns), Is.EqualTo((10, 1)));
            Assert.That(Happened(fight, FightEventKind.ChargeTicked), Is.True);
            fight.Draw();
            Assert.That(fight.Health, Is.EqualTo(5));
        }

        [Test]
        public void AStrongerNextHitCanPushAHitOverTheLimit()
        {
            // a deck of two cards: draw until the hit follows the bonus
            Fight fight = Against(new EnemyCard("Louder", EnemyEffect.NextHitStronger, amount: 2), Hit(2));
            while (fight.NextHitBonus == 0)
                fight.Draw();
            while (fight.ChargingCard == null)
                fight.Draw();
            int health = fight.Health, bonus = fight.NextHitBonus;
            Assert.That((Last(fight, FightEventKind.EnemyPlayed).Amount, Last(fight, FightEventKind.ChargeStarted).Amount), Is.EqualTo((bonus, bonus)));
            fight.Draw();
            Assert.That(Last(fight, FightEventKind.ChargeReleased).Amount, Is.EqualTo(bonus));
            Assert.That(health - fight.Health, Is.EqualTo(2 + bonus));
            Assert.That(fight.NextHitBonus, Is.Zero);
        }

        [Test]
        public void TheWholeDeckIsPlayedBeforeItIsShuffled()
        {
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                Fight fight = Boards.Fight("9M", "5S", HeroClass.Rogue, enemy: enemy);
                int size = enemy.Deck.Sum(card => card.Copies);
                for (int round = 0; round < 3; round++)
                {
                    List<EnemyCard> played = Enumerable.Range(0, size).Select(_ => fight.NextEnemyCard()).ToList();
                    foreach (EnemyCard card in enemy.Deck)
                        Assert.That(played.Count(c => c == card), Is.EqualTo(card.Copies), $"{enemy.Id} {card.Id}");
                }
            }
        }

        [Test]
        public void ArmorIsHitFirstAndOnlyRealDamageAngersTheWarrior()
        {
            Fight fight = Boards.Fight("9M", "5S", enemy: Boards.Enemy(Hit(3)));
            fight.GainArmor(3);
            fight.Draw();
            Assert.That((fight.Health, fight.Armor, fight.Energy(CardType.Sword)), Is.EqualTo((10, 0, 1)), "only the draw gives energy");
            Assert.That(Happened(fight, FightEventKind.Hurt), Is.False);
            fight.GainArmor(2);
            fight.Draw();
            Assert.That((fight.Health, fight.Armor, fight.Energy(CardType.Sword)), Is.EqualTo((9, 0, 3)));
            Assert.That(Last(fight, FightEventKind.Blocked).Amount, Is.EqualTo(2));
        }

        [TestCase(5, 10)]
        [TestCase(6, 7)]
        public void ALongChainMeansMoreThanFive(int chain, int health)
        {
            Fight fight = Boards.Fight("9M | 7P 6P 5P 4P 3P 2P", "AS", enemy: Boards.Enemy(new EnemyCard("Camera", EnemyEffect.DamageAfterLongChain, damage: 3)));
            for (int i = 0; i < chain; i++)
                fight.Take(1);
            fight.Draw();
            Assert.That(fight.Health, Is.EqualTo(health));
            Assert.That(Happened(fight, FightEventKind.NothingHappened), Is.EqualTo(health == 10));
        }

        [TestCase(3, 3, 7)]
        [TestCase(4, 0, 10)]
        [TestCase(9, 5, 10)]
        public void WithoutEnoughGoldRentHurts(int gold, int goldAfter, int health)
        {
            Fight fight = Against(new EnemyCard("Rent", EnemyEffect.GoldOrDamage, amount: 4, damage: 3));
            fight.Run.Gold = gold;
            fight.Draw();
            Assert.That((fight.Run.Gold, fight.Health), Is.EqualTo((goldAfter, health)));
        }

        [Test]
        public void ItTakesOnlyTheGoldThatIsThere()
        {
            Fight fight = Against(new EnemyCard("Bag", EnemyEffect.TakeGold, amount: 2));
            fight.Run.Gold = 1;
            fight.Draw();
            Assert.That((fight.Run.Gold, Last(fight, FightEventKind.GoldTaken).Amount), Is.EqualTo((0, 1)));
        }

        [Test]
        public void ItTakesTheHighestEnergy()
        {
            Fight fight = Boards.Fight("9M | 4T 3T 2T", "AS", enemy: Boards.Enemy(new EnemyCard("Help", EnemyEffect.TakeEnergy, amount: 2)));
            for (int i = 0; i < 3; i++)
                fight.Take(1);
            fight.Draw();
            Assert.That((fight.Energy(CardType.Staff), fight.Energy(CardType.Sword)), Is.EqualTo((1, 1)));
        }

        [Test]
        public void ABanLastsUntilTheNextDraw()
        {
            Fight fight = Against(new EnemyCard("Queue", EnemyEffect.BanSkills, amount: 1), Hit(0));
            while (!Happened(fight, FightEventKind.SkillsBanned))
                fight.Draw();
            Assert.That(fight.SkillBan, Is.EqualTo(1));
            do
                fight.Draw();
            while (Happened(fight, FightEventKind.SkillsBanned));
            Assert.That(fight.SkillBan, Is.Zero);
        }

        [Test]
        public void ALockedColumnCannotBeTakenForTwoDraws()
        {
            Fight fight = Boards.Fight("6M | 6M", "5S", HeroClass.Rogue, enemy: Boards.Enemy(new EnemyCard("Son", EnemyEffect.LockColumn, amount: 2)));
            fight.Draw();
            int locked = fight.LockedFor(0) > 0 ? 0 : 1;
            Assert.That(fight.LockedFor(locked), Is.EqualTo(2));
            fight.Current.Rank = 4;
            Assert.That((fight.CanTake(1 - locked), fight.Take(locked)), Is.EqualTo((true, false)));
            fight.Draw();
            Assert.That(fight.LockedFor(locked), Is.EqualTo(1));
            fight.Draw();
            Assert.That(Happened(fight, FightEventKind.ColumnUnlocked), Is.True);
        }

        [Test]
        public void NewNumbersChangeOnlyFrontCards()
        {
            Fight fight = Boards.Fight("2M 9M | 3P 9P", "5S", enemy: Boards.Enemy(new EnemyCard("Exchange", EnemyEffect.NewNumbers)));
            fight.Draw();
            Assert.That(fight.Events.Count(e => e.Kind == FightEventKind.CardChanged), Is.EqualTo(2));
            Assert.That((fight.Column(0)[0].Rank, fight.Column(1)[0].Rank), Is.EqualTo((1, 2)));
        }

        [Test]
        public void AddedCardsNeverMakeAColumnLongerThanNine()
        {
            const string nine = "9M 9M 9M 9M 9M 9M 9M 9M 9M";
            EnemyDefinition enemy = Boards.Enemy(new EnemyCard("Bought", EnemyEffect.AddCards, amount: 7));
            Fight fight = Boards.Fight($"{nine} | {nine} | 9M 9M 9M 9M 9M 9M 9M 9M | ", "5S", enemy: enemy);
            fight.Draw();
            Assert.That(fight.CardsLeft, Is.EqualTo(33));
            fight.Draw();
            fight.Draw();
            Assert.That(fight.CardsLeft, Is.EqualTo(36), "the board is full");
            for (int i = 0; i < 4; i++)
            {
                Assert.That(fight.Column(i).Count, Is.EqualTo(9));
                Assert.That(fight.Column(i).Select(card => card.IsOpen), Is.EqualTo(Enumerable.Repeat(false, 8).Append(true)), "only the front card is open");
            }
        }

        [Test]
        public void HealthStopsAtZeroAndTheFightIsOver()
        {
            Fight fight = Boards.Fight("6M", "5S", HeroClass.Rogue, enemy: Boards.Enemy(Hit(9, wait: 1)));
            for (int i = 0; i < 4; i++)
                fight.Draw();
            Assert.That((fight.Health, fight.Outcome), Is.EqualTo((0, Outcome.Lost)));
            Assert.That(fight.Events[fight.Events.Count - 1].Kind, Is.EqualTo(FightEventKind.FightLost));
            Assert.That(fight.Draw() || fight.Take(0) || fight.SwapSpare(), Is.False);
            Assert.That(fight.Events, Is.Empty);
        }

        [Test]
        public void EveryEnemyFitsOnTheBoard()
        {
            Assert.That(Enemies.All.Select(enemy => (enemy.Id, enemy.Columns, enemy.Cards, enemy.Deck.Sum(card => card.Copies))), Is.EqualTo(new[]
            {
                (EnemyId.QueueCutter, 5, 20, 4),
                (EnemyId.SalesStaff, 6, 27, 5),
                (EnemyId.Landlord, 6, 30, 6),
                (EnemyId.TrafficOfficer, 7, 38, 7),
                (EnemyId.AngryCustomer, 7, 42, 7)
            }));
            foreach (EnemyDefinition enemy in Enemies.All)
            {
                Fight fight = Boards.NewFight(enemy);
                Assert.That(fight.CardsLeft, Is.EqualTo(enemy.Cards));
                Assert.That(Enumerable.Range(0, fight.ColumnCount).Max(i => fight.Column(i).Count), Is.LessThanOrEqualTo(Fight.MaxColumnLength));
                Assert.That(fight.ColumnCount, Is.LessThanOrEqualTo(Fight.MaxColumns));
            }
        }
    }
}

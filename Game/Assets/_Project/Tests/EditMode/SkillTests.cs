using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class SkillTests
    {
        /// <summary>A fight with 9 energy of every type. The hero's element is poison unless told otherwise.</summary>
        private static Fight Rich(string columns, string current = "5S", Element element = Element.Poison, HeroClass hero = HeroClass.Rogue, EnemyDefinition enemy = null)
        {
            Fight fight = Boards.Fight(columns, current, hero, element, enemy);
            for (int type = 0; type < 4; type++)
                fight.GainEnergy((CardType)type, 9);
            return fight;
        }

        private static EnemyDefinition Lock => Boards.Enemy(new EnemyCard("Lock", EnemyEffect.LockColumn, amount: 9));

        private static bool Happened(Fight fight, FightEventKind kind) => fight.Events.Any(e => e.Kind == kind);

        [Test]
        public void EverySkillHasItsPriceAndType()
        {
            Assert.That(string.Join(", ", Skills.All.Select(s => $"{s.Id} {s.Kind} {s.Type} {s.Cost}{(s.Element == Element.None ? "" : $" {s.Element}")}")), Is.EqualTo(
                "Smash Class Sword 3, AnyCard Class Mask 3, " +
                "Headbutt Basic Sword 2, ShuffleAndHope Basic Staff 2, Plaster Basic Potion 2, BackDoor Basic Mask 2, " +
                "ThrownSlipper Shop Sword 3, ExpiredMilk Shop Sword 4 Poison, ShockingDoorHandle Shop Sword 4 Electricity, " +
                "CoffeeFortune Shop Staff 2, UncoveredSneeze Shop Staff 4 Poison, ForkInTheSocket Shop Staff 3 Electricity, " +
                "Vaccine Shop Potion 3, DetoxTea Shop Potion 3 Poison, JumpStart Shop Potion 3 Electricity, " +
                "Peek Shop Mask 3, MicrowavedFish Shop Mask 3 Poison, FakeCharger Shop Mask 2 Electricity"));
        }

        [Test]
        public void ASkillCostsEnergyOfItsTypeAndNotTheChain()
        {
            Fight fight = Rich("9M 9M | 6P");
            fight.Take(1);
            Assert.That(fight.Cast(SkillId.Headbutt), Is.True);
            Assert.That((fight.Energy(CardType.Sword), fight.Chain), Is.EqualTo((7, 1)));
            Assert.That(fight.Events[0].Kind, Is.EqualTo(FightEventKind.SkillUsed));
        }

        [Test]
        public void WithoutEnoughEnergyOrDuringABanNothingIsCast()
        {
            Fight poor = Boards.Fight("9M 9M", "5S");
            poor.GainEnergy(CardType.Sword, 1);
            Assert.That(poor.Cast(SkillId.Headbutt), Is.False);
            Fight banned = Rich("9M 9M", enemy: Boards.Enemy(new EnemyCard("Ban", EnemyEffect.BanSkills, amount: 1)));
            banned.Draw();
            Assert.That(banned.Cast(SkillId.Headbutt), Is.False);
        }

        [Test]
        public void ATargetIsNeededWhereTheSkillAsksForOne([Values(-1, 1, 2)] int column)
        {
            Fight fight = Rich("9M 9M | ");
            Assert.That(fight.Cast(SkillId.Smash, column), Is.False);
            Assert.That((fight.Energy(CardType.Sword), fight.Events.Count), Is.EqualTo((9, 0)));
        }

        [Test]
        public void SmashDestroysTheChosenCard()
        {
            Fight fight = Rich("9M 8M | 7M 6M");
            fight.Cast(SkillId.Smash, 1);
            Assert.That(Boards.Show(fight), Is.EqualTo("9M 8M | 7M"));
        }

        [Test]
        public void AnyCardLetsOneCardFit()
        {
            Fight fight = Rich("9M 9M | 9M");
            fight.Cast(SkillId.AnyCard);
            Assert.That(fight.Cast(SkillId.AnyCard), Is.False, "it is active already");
            Assert.That(fight.Take(0), Is.True);
            Assert.That(fight.Take(0), Is.False, "only one");
        }

        [Test]
        public void AnyCardEndsWithTheNextDraw()
        {
            Fight fight = Rich("9M");
            fight.Cast(SkillId.AnyCard);
            fight.Draw();
            Assert.That(fight.NextFitsAnything, Is.False);
        }

        [Test]
        public void HeadbuttHitsTheLongestColumn()
        {
            Fight fight = Rich("9M | 7M 6M 5M | 3M 2M");
            fight.Cast(SkillId.Headbutt);
            Assert.That(Boards.Show(fight), Is.EqualTo("9M | 7M 6M | 3M 2M"));
        }

        [Test]
        public void ShuffleAndHopeChangesEveryFrontCard()
        {
            Fight fight = Rich("9M 8M | 7M | ");
            fight.Cast(SkillId.ShuffleAndHope);
            Assert.That(fight.Events.Count(e => e.Kind == FightEventKind.CardChanged), Is.EqualTo(2));
        }

        [Test]
        public void PlasterHealsThreeButNotAboveTen()
        {
            Fight fight = Rich("9M", enemy: Boards.Enemy(new EnemyCard("Hit", EnemyEffect.Damage, damage: 2)));
            Assert.That(fight.Cast(SkillId.Plaster), Is.False, "at full health");
            Assert.That((fight.Energy(CardType.Potion), fight.Events.Count), Is.EqualTo((9, 0)), "a refused skill costs nothing");
            fight.Draw();
            fight.Cast(SkillId.Plaster);
            Assert.That((fight.Health, fight.Events.Last().Amount), Is.EqualTo((10, 2)));
            fight.Draw();
            fight.Draw();
            fight.Cast(SkillId.Plaster);
            Assert.That(fight.Health, Is.EqualTo(9));
        }

        [Test]
        public void BackDoorSendsTheFrontCardToTheBack()
        {
            Fight fight = Rich("9M 8M 7M | 5M");
            Assert.That(fight.Cast(SkillId.BackDoor, 1), Is.False, "a single card has nowhere to go");
            fight.Cast(SkillId.BackDoor, 0);
            Assert.That(Boards.Show(fight), Is.EqualTo("7M 9M 8M | 5M"));
            Assert.That(fight.Column(0).Select(card => card.IsOpen), Is.EqualTo(new[] { false, false, true }));
        }

        [Test]
        public void ThrownSlipperMakesAChargingEnemyWait()
        {
            Fight fight = Rich("9M 8M", enemy: Boards.Enemy(new EnemyCard("Hit", EnemyEffect.Damage, damage: 5)));
            fight.Draw();
            fight.Cast(SkillId.ThrownSlipper, 0);
            Assert.That((fight.ChargeTurns, fight.CardsLeft), Is.EqualTo((2, 1)));
            Assert.That(Happened(fight, FightEventKind.ChargeDelayed), Is.True);
        }

        [Test]
        public void ThrownSlipperStopsAfterTheWin()
        {
            Fight fight = Rich("9M", enemy: Boards.Enemy(new EnemyCard("Hit", EnemyEffect.Damage, damage: 5)));
            fight.Draw();
            fight.Cast(SkillId.ThrownSlipper, 0);
            Assert.That(fight.Events[^1].Kind, Is.EqualTo(FightEventKind.FightWon));
            Assert.That(fight.ChargeTurns, Is.EqualTo(1));
        }

        [TestCase(Element.Electricity, 3)]
        [TestCase(Element.Poison, 4)]
        public void ExpiredMilkDestroysTheFrontOfAColumn(Element element, int cards)
        {
            Fight fight = Rich("9M 9M 9M 9M 9M | 9M", element: element);
            fight.Cast(SkillId.ExpiredMilk, 0);
            Assert.That(fight.Column(0).Count, Is.EqualTo(5 - cards));
        }

        [TestCase(Element.Poison, 1)]
        [TestCase(Element.Electricity, 2)]
        public void ShockingDoorHandleMakesTheCardsUnderneathFollow(Element element, int cards)
        {
            Fight fight = Rich("KM KM KM KM | KM", element: element);
            fight.Cast(SkillId.ShockingDoorHandle, 0);
            Assert.That(fight.Events.Count(e => e.Kind == FightEventKind.CardChanged), Is.EqualTo(cards));
            for (int i = 0; i < cards; i++)
                Assert.That(fight.Take(0), Is.True);
        }

        [Test]
        public void ShockingDoorHandleOpensACardBeforeItChanges()
        {
            Fight fight = Rich("KM KM KM", element: Element.Electricity);
            fight.Cast(SkillId.ShockingDoorHandle, 0);
            int second = fight.Column(0)[^2].Id;
            Assert.That(fight.Events.Where(e => e.Id == second && e.Column == 0).Select(e => e.Kind), Is.EqualTo(new[] { FightEventKind.CardOpened, FightEventKind.CardChanged }));
        }

        [Test]
        public void ShockingDoorHandleWorksOnTheLastCard()
        {
            Fight fight = Rich("KM | KM", element: Element.Electricity);
            fight.Cast(SkillId.ShockingDoorHandle, 0);
            Assert.That(fight.CardsLeft, Is.EqualTo(1));
        }

        [Test]
        public void CoffeeFortuneShowsTheNextThreeCards()
        {
            Fight fight = Rich("9M", enemy: Enemies.All[1]);
            Assert.That(fight.KnownCount, Is.Zero);
            fight.Cast(SkillId.CoffeeFortune);
            EnemyCard[] known = Enumerable.Range(0, fight.KnownCount).Select(fight.KnownCard).ToArray();
            Assert.That(known, Has.Length.EqualTo(3));
            Assert.That(fight.Cast(SkillId.CoffeeFortune), Is.False, "nothing new to see");
            Assert.That(Enumerable.Range(0, 3).Select(_ => fight.NextEnemyCard()), Is.EqualTo(known));
            Assert.That(fight.KnownCount, Is.Zero);
        }

        [TestCase(Element.Electricity, 3)]
        [TestCase(Element.Poison, 4)]
        public void UncoveredSneezeHitsTheNeighbours(Element element, int cards)
        {
            Fight fight = Rich("9M 9M | 9M 9M | 9M 9M | 9M 9M", element: element);
            fight.Cast(SkillId.UncoveredSneeze, 1);
            Assert.That(fight.CardsLeft, Is.EqualTo(8 - cards));
            Assert.That(Enumerable.Range(0, 3).All(i => fight.Column(i).Count < 2), Is.True);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void UncoveredSneezeWorksAtTheEdge(int column)
        {
            Fight fight = Rich("9M 9M | 9M 9M | 9M 9M | 9M 9M", element: Element.Electricity);
            fight.Cast(SkillId.UncoveredSneeze, column);
            Assert.That(fight.CardsLeft, Is.EqualTo(6));
        }

        [TestCase(Element.Poison, 1)]
        [TestCase(Element.Electricity, 2)]
        public void ForkInTheSocketMakesCardsFollow(Element element, int cards)
        {
            Fight fight = Rich("KM KM | KM KM | KM KM", element: element);
            fight.Cast(SkillId.ForkInTheSocket);
            int[] columns = fight.Events.Where(e => e.Kind == FightEventKind.CardChanged).Select(e => e.Column).ToArray();
            Assert.That(columns, Has.Length.EqualTo(cards));
            foreach (int column in columns)
                Assert.That(fight.Take(column), Is.True);
        }

        [Test]
        public void VaccineGivesArmorAndStopsTheNextTrick()
        {
            Fight fight = Rich("9M", enemy: Boards.Enemy(new EnemyCard("Ban", EnemyEffect.BanSkills, amount: 1)));
            fight.Cast(SkillId.Vaccine);
            Assert.That(fight.Armor, Is.EqualTo(3));
            fight.Draw();
            Assert.That((fight.SkillBan, Happened(fight, FightEventKind.GuardUsed)), Is.EqualTo((0, true)));
            fight.Draw();
            Assert.That(fight.SkillBan, Is.EqualTo(1), "only the next one");
        }

        [Test]
        public void VaccineDoesNotStopDamage()
        {
            Fight fight = Rich("9M", enemy: Boards.Enemy(new EnemyCard("Hit", EnemyEffect.Damage, damage: 3)));
            fight.Cast(SkillId.Vaccine);
            fight.Draw();
            Assert.That((fight.Armor, fight.IsGuarded), Is.EqualTo((0, true)));
        }

        [TestCase(Element.Electricity, 1)]
        [TestCase(Element.Poison, 2)]
        public void DetoxTeaHealsTwoAndDestroysCards(Element element, int cards)
        {
            Fight fight = Rich("9M 9M | 9M 9M", element: element, enemy: Boards.Enemy(new EnemyCard("Hit", EnemyEffect.Damage, damage: 3)));
            fight.Draw();
            fight.Cast(SkillId.DetoxTea);
            Assert.That((fight.Health, fight.CardsLeft), Is.EqualTo((9, 4 - cards)));
        }

        [TestCase(Element.Poison, 1)]
        [TestCase(Element.Electricity, 2)]
        public void JumpStartGivesEveryOtherEnergy(Element element, int energy)
        {
            var run = new Run(HeroClass.Warrior, element, 1);
            run.Wear(SkillId.JumpStart);
            Fight fight = Boards.Fight(run, "9M", "5S");
            fight.GainEnergy(CardType.Potion, 5);
            fight.Cast(SkillId.JumpStart);
            Assert.That(Enumerable.Range(0, 4).Select(type => fight.Energy((CardType)type)), Is.EqualTo(new[] { energy, energy, 2, energy }));
        }

        [Test]
        public void JumpStartIsNotWastedOnFullEnergy()
        {
            Fight fight = Rich("9M");
            fight.GainEnergy(CardType.Sword, 1);
            fight.GainEnergy(CardType.Mask, 1);
            Assert.That(fight.CanCast(SkillId.JumpStart), "there is room for one staff");
            fight.GainEnergy(CardType.Staff, 1);
            Assert.That(fight.CanCast(SkillId.JumpStart), Is.False);
        }

        [Test]
        public void PeekOpensTheCardBehindEveryFrontCard()
        {
            Fight fight = Rich("9M 9M 9M | 9M");
            fight.Cast(SkillId.Peek);
            Assert.That(fight.Column(0).Select(card => card.IsOpen), Is.EqualTo(new[] { false, true, true }));
            Assert.That(fight.Cast(SkillId.Peek), Is.False, "nothing left to open");
        }

        [TestCase(Element.Electricity, 1)]
        [TestCase(Element.Poison, 2)]
        public void MicrowavedFishDestroysRandomCards(Element element, int cards)
        {
            Fight fight = Rich("9M 9M | 9M 9M", element: element);
            fight.Cast(SkillId.MicrowavedFish);
            Assert.That(fight.CardsLeft, Is.EqualTo(4 - cards));
        }

        [Test]
        public void FakeChargerKeepsTheChainAndTheEnemyQuiet()
        {
            Fight fight = Rich("9M | 6M");
            fight.Take(1);
            Card before = fight.Current;
            fight.Cast(SkillId.FakeCharger);
            Assert.That(fight.Current, Is.Not.SameAs(before));
            Assert.That((fight.Chain, fight.Health), Is.EqualTo((1, 10)));
        }

        [Test]
        public void AMatchingFakeChargerAlwaysFits([Range(1, 20)] int seed)
        {
            Fight fight = Boards.Fight(new Run(HeroClass.Rogue, Element.Electricity, (uint)seed), "9M | 3M", "KS");
            fight.GainEnergy(CardType.Mask, 2);
            fight.Cast(SkillId.FakeCharger);
            Assert.That(fight.CanTake(0) || fight.CanTake(1), Is.True);
        }

        [Test]
        public void AMatchingFakeChargerFitsAColumnThatIsNotLocked([Range(1, 20)] int seed)
        {
            Fight fight = Boards.Fight(new Run(HeroClass.Rogue, Element.Electricity, (uint)seed), "9M | 3M", "KS", Lock);
            fight.GainEnergy(CardType.Mask, 2);
            fight.Draw();
            fight.Cast(SkillId.FakeCharger);
            Assert.That(fight.CanTake(0) || fight.CanTake(1), Is.True);
        }

        [Test]
        public void SkillsNeitherUseNorChargeTheElement([Values(SkillId.Smash, SkillId.ExpiredMilk)] SkillId id)
        {
            Fight fight = Rich("9M 9M 9M 9M 9M 9M | 9M | KP 5P 4P 3P 2P", "AS");
            for (int i = 0; i < 4; i++)
                fight.Take(2);
            int cards = fight.CardsLeft;
            fight.Cast(id, 0);
            Assert.That((fight.Charges, cards - fight.CardsLeft), Is.EqualTo((1, id == SkillId.Smash ? 1 : 4)));
        }

        [Test]
        public void ASkillCanWinTheFight()
        {
            Fight fight = Rich("9M 9M");
            fight.Cast(SkillId.ExpiredMilk, 0);
            Assert.That(fight.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(fight.Cast(SkillId.Headbutt), Is.False);
        }
    }
}

using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    public class FightScreenTests
    {
        private static readonly Vector2 s_Nowhere = new Vector2(-170, 340);

        private GameObject m_Root;
        private FightScreen m_Screen;

        private Fight Fight => m_Screen.Fight;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Table");
            m_Screen = new FightScreen(TableViewTests.PainterFor(m_Root));
            m_Screen.Resize(Stage.MinHeight);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Root);

        [Test]
        public void ATapTakesACard()
        {
            Begin("9H | 6H", "5S");
            Tap(Column(1));
            Assert.That(Boards.Show(Fight.Current), Is.EqualTo("6H"));
            Tap(Column(0));
            Assert.That(Boards.Show(Fight), Is.EqualTo("9H | "), "9 does not fit");
        }

        [Test]
        public void AFastPlayerDoesNotWaitForTheCards()
        {
            Begin("6H | 7H | 8S", "5S");
            Tap(Column(0));
            Tap(Column(1)); // the 6 is still on its way
            Tap(Column(2));
            Assert.That(Fight.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void ADoubleTapOnTheDeckDrawsOnce()
        {
            Begin("9H | 9H", "5S");
            DoubleTap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Health, Is.EqualTo(9), "one turn of the enemy");
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Health, Is.EqualTo(8), "a second tap on purpose");
        }

        [Test]
        public void ADoubleTapOnASkillCastsItOnce()
        {
            Begin("9H | 6H 6H 6H", "5S");
            DoubleTap(Skill(SkillId.Headbutt));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ADoubleTapOnASkillWithATargetKeepsItWaiting()
        {
            Begin("9H | 6H", "5S");
            DoubleTap(Skill(SkillId.Smash));
            Assert.That(m_Screen.Aimed, Is.EqualTo(SkillId.Smash));
        }

        [Test]
        public void ADoubleTapOnTheDeckOnlyTakesASkillBack()
        {
            Begin("9H | 6H", "5S");
            Card current = Fight.Current;
            Tap(Skill(SkillId.Smash));
            DoubleTap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.Aimed, Is.Null);
            Assert.That(Fight.Current, Is.EqualTo(current));
        }

        [Test]
        public void ADoubleTapDoesNotTakeACardNobodyHasSeenYet([Values] bool isSkill)
        {
            Begin(isSkill ? "9H 6H 9H | 9H" : "9H 5H 6H | 9H", "5S"); // the middle card would fit
            if (isSkill)
                Tap(Skill(SkillId.Smash));
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Fight.LetNextFit();
            Tap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2), "a second tap on purpose");
        }

        [Test]
        public void ADoubleTapOnATargetDoesNotTakeTheOpenCardBehindIt()
        {
            Begin("9H 6H 9S | 9H", "5S");
            Fight.OpenSecondCards();
            m_Screen.Refresh();
            Tap(Skill(SkillId.Smash));
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ADoubleTapThatDriftsAcrossTheDeckDrawsOnce()
        {
            Begin("9H | 9H", "5S");
            Rect deck = m_Screen.Layout.Deck;
            Tap(deck.min + new Vector2(5, 5));
            Tap(deck.max - new Vector2(5, 5));
            Assert.That(Fight.Health, Is.EqualTo(9));
        }

        [Test]
        public void ATapThatMissedCanBeCorrectedAtOnce()
        {
            Begin("9H | 6H 6H", "5S");
            Rect deck = m_Screen.Layout.Deck;
            Tap(new Vector2(deck.xMax + 4, deck.center.y));
            Tap(new Vector2(deck.xMax - 4, deck.center.y));
            Assert.That(Fight.Health, Is.EqualTo(9));
            Rect smash = m_Screen.Layout.Skill(0);
            Rect next = m_Screen.Layout.Skill(1);
            Tap(new Vector2(smash.xMax - 1, smash.center.y));
            Tap(new Vector2(next.xMin + 1, next.center.y));
            Assert.That(m_Screen.Aimed, Is.Null, "the second skill was used");
        }

        [Test]
        public void TheLongestColumnDoesNotCoverTheElementButton()
        {
            const string nine = "9H 9H 9H 9H 9H 9H 9H 9H 9H";
            Begin($"9H | 9H | 9H | {nine} | 9H | 9H | 9H", "8S");
            Rect element = m_Screen.Layout.Element;
            Assert.That(m_Screen.Table.ColumnAt(new Vector2(0, element.yMax - 1), m_Screen.Layout), Is.EqualTo(-1));
            Assert.That(m_Screen.Table.ColumnAt(new Vector2(0, element.yMax + 1), m_Screen.Layout), Is.EqualTo(3));
        }

        [Test]
        public void ACardThatWasAlreadyOpenCanBeTakenAtOnce()
        {
            Begin("9H 7H 6H | 9H", "5S");
            Fight.OpenSecondCards();
            m_Screen.Refresh();
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2));
        }

        [Test]
        public void ADoubleTapOnTheResultDoesNothingInTheNextFight()
        {
            Begin("6H", "5S");
            Tap(Column(0));
            m_Screen.Tick(FightScreen.ResultTime);
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.IsDone);
            m_Screen.Begin(Boards.Fight("9H", "5S"));
            Card current = Fight.Current;
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Current, Is.EqualTo(current));
        }

        [Test]
        public void TheDeckTheElementAndTheSpareCardHaveTheirButtons()
        {
            Begin("9H 5H 4H 5H 4H | 9H 9H 9H", "5S", HeroClass.Rogue);
            for (int i = 0; i < 4; i++)
            {
                Tap(Column(0));
                m_Screen.Tick(1);
            }
            Assert.That(Fight.Charges, Is.EqualTo(1));
            Tap(m_Screen.Layout.Element.center);
            Assert.That(Fight.Charges, Is.Zero);
            Card spare = Fight.Spare;
            Tap(m_Screen.Layout.Spare.center);
            Assert.That(Fight.Current, Is.EqualTo(spare));
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Spare.center);
            Assert.That(Fight.Current, Is.EqualTo(spare), "not again so soon");
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Current, Is.Not.EqualTo(spare));
        }

        [Test]
        public void ASkillWithoutATargetWorksAtOnce()
        {
            Begin("9H | 6H 6H", "5S");
            Tap(Skill(SkillId.Headbutt));
            Assert.That(Boards.Show(Fight), Is.EqualTo("9H | 6H"));
        }

        [Test]
        public void ASkillWithATargetWaitsForAColumn()
        {
            Begin("9H | 6H", "5S");
            Tap(Skill(SkillId.Smash));
            Assert.That(m_Screen.Aimed, Is.EqualTo(SkillId.Smash));
            Tap(Column(1));
            Assert.That(Boards.Show(Fight), Is.EqualTo("9H | "));
            Assert.That(Boards.Show(Fight.Current), Is.EqualTo("5S"), "destroyed, not taken");
            Assert.That(m_Screen.Aimed, Is.Null);
        }

        [Test]
        public void AnotherTapTakesTheSkillBackForFree([Values("skill", "deck", "element", "nowhere")] string where)
        {
            Begin("9H | 6H", "5S");
            Card current = Fight.Current;
            int energy = Fight.Energy(CardType.Sword);
            Tap(Skill(SkillId.Smash));
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(where switch
            {
                "skill" => Skill(SkillId.Smash),
                "deck" => m_Screen.Layout.Deck.center,
                "element" => m_Screen.Layout.Element.center,
                _ => s_Nowhere
            });
            Assert.That(m_Screen.Aimed, Is.Null);
            Assert.That(Fight.Energy(CardType.Sword), Is.EqualTo(energy));
            Assert.That(Fight.Current, Is.EqualTo(current), "the same tap must not draw a card");
        }

        [Test]
        public void AColumnThatCannotBePickedKeepsTheSkillWaiting()
        {
            Begin("9H | 6H 6H", "5S");
            Tap(Skill(SkillId.BackDoor));
            Tap(Column(0));
            Assert.That(m_Screen.Aimed, Is.EqualTo(SkillId.BackDoor));
        }

        [Test]
        public void AnotherSkillTakesThePlaceOfTheWaitingOne()
        {
            Begin("9H | 6H 6H", "5S");
            Tap(Skill(SkillId.Smash));
            Tap(Skill(SkillId.BackDoor));
            Assert.That(m_Screen.Aimed, Is.EqualTo(SkillId.BackDoor));
        }

        [Test]
        public void AFingerThatRestsOnASkillOnlyReads()
        {
            Begin("9H | 6H 6H", "5S");
            m_Screen.Press(Skill(SkillId.Headbutt));
            Assert.That(m_Screen.Hint.Bubble.IsVisible, Is.False);
            m_Screen.Tick(FightScreen.HoldTime + .01f);
            Assert.That(m_Screen.Hint.Bubble.IsVisible);
            Assert.That(m_Screen.Hint.Bubble.Title, Is.EqualTo("Headbutt"));
            m_Screen.Release(Skill(SkillId.Headbutt));
            Assert.That(m_Screen.Hint.Bubble.IsVisible, Is.False);
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void AFingerThatLeavesASkillCastsNothing()
        {
            Begin("9H | 6H 6H", "5S");
            m_Screen.Press(Skill(SkillId.Headbutt));
            m_Screen.Move(s_Nowhere);
            m_Screen.Release(Skill(SkillId.Headbutt));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3), "coming back does not count");
            m_Screen.Press(Skill(SkillId.Headbutt));
            m_Screen.Tick(FightScreen.HoldTime + .01f);
            m_Screen.Move(s_Nowhere);
            Assert.That(m_Screen.Hint.Bubble.IsVisible, Is.False);
        }

        [Test]
        public void AnotherFightInTheMiddleOfAMoveLeavesNothingBehind()
        {
            Begin("9H 9H | 6H 6H", "5S");
            Tap(Column(1));
            Tap(Skill(SkillId.Smash));
            m_Screen.Press(Skill(SkillId.Headbutt));
            m_Screen.Tick(FightScreen.HoldTime + .01f);
            Begin("9S", "5S");
            m_Screen.Tick(.01f);
            Assert.That(m_Screen.Aimed, Is.Null);
            Assert.That(m_Screen.Hint.Bubble.IsVisible, Is.False);
            Assert.That(m_Screen.Table.Views.Select(view => view.Card.Id), Is.EquivalentTo(new[] { Fight.Current.Id, Fight.Column(0)[0].Id }));
            m_Screen.Release(Skill(SkillId.Headbutt));
            Assert.That(Fight.CardsLeft, Is.EqualTo(1));
        }

        [Test]
        public void TheResultWaitsForATapOfItsOwn()
        {
            Begin("6H", "5S");
            Tap(Column(0));
            Tap(Column(0));
            Assert.That(m_Screen.IsDone, Is.False, "a tap of the fight that came too late");
            m_Screen.Tick(FightScreen.ResultTime);
            Tap(s_Nowhere);
            Assert.That(m_Screen.IsDone);
        }

        [Test]
        public void TheEnemySaysItsLastCard()
        {
            Begin("9H | 9H", "5S", enemy: Boards.Enemy(new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 1)));
            Assert.That(m_Screen.Enemy.Bubble.IsVisible, Is.False);
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.Enemy.Bubble.Title, Is.EqualTo("Red light"));
            Assert.That(m_Screen.Enemy.Bubble.Text, Is.EqualTo("No skills for 1 turn"));
        }

        [Test]
        public void TheEnemySaysWhenItsCardDoesNothing()
        {
            Begin("9H", "5S", enemy: Boards.Enemy(new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2)));
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.Enemy.Bubble.Text, Does.EndWith(Texts.NothingHappens));
        }

        [Test]
        public void TheSeenCardsOfTheEnemyAreListedUntilTheyArePlayed()
        {
            Begin("9H", "5S", enemy: Boards.Enemy(new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 1), new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1)));
            Tap(Skill(SkillId.CoffeeFortune));
            Assert.That(m_Screen.Enemy.Known.text.Split('\n').Length, Is.EqualTo(3));
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.Enemy.Known.text.Split('\n').Length, Is.EqualTo(2));
        }

        [Test]
        public void EverythingMovesWithALateSafeArea()
        {
            Begin("9H | 9H", "5S");
            Tap(Skill(SkillId.CoffeeFortune));
            Tap(m_Screen.Layout.Deck.center);
            m_Screen.Resize(760);
            m_Screen.Tick(1);
            Assert.That(m_Screen.Enemy.Bubble.Area.yMax, Is.EqualTo(m_Screen.Layout.Bubble.yMax).Within(.01f));
            Assert.That(m_Screen.Enemy.Known.transform.localPosition.y, Is.EqualTo(m_Screen.Layout.Known.center.y).Within(.01f));
        }

        [Test]
        public void ShowingTheFightAgainAllocatesNothing()
        {
            // a changed number does in the editor, where TextMeshPro also keeps it as a string; the phone tells for the rest
            Begin("9H 6H 4H | 5S 5S", "5S");
            Tap(Column(0));
            Tap(Column(1));
            Assert.That(() =>
            {
                m_Screen.Draw();
                m_Screen.Tick(.016f);
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        /// <summary>The first six skills of the table have a slot, with energy for all of them.</summary>
        private void Begin(string columns, string current, HeroClass hero = HeroClass.Warrior, EnemyDefinition enemy = null)
        {
            Fight fight = Boards.Fight(columns, current, hero, enemy: enemy ?? Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1)));
            for (int i = 0; i < 4; i++)
                fight.GainEnergy((CardType)i, 9);
            m_Screen.Begin(fight);
            m_Screen.Tick(1);
        }

        private void DoubleTap(Vector2 point)
        {
            Tap(point);
            m_Screen.Tick(.1f);
            Tap(point);
        }

        private void Tap(Vector2 point)
        {
            m_Screen.Press(point);
            m_Screen.Tick(.016f);
            m_Screen.Release(point);
        }

        private Vector2 Column(int column) => m_Screen.Layout.Column(column, 0, 0).center;

        private Vector2 Skill(SkillId id) => m_Screen.Layout.Skill(Fight.Run.Skills.ToList().IndexOf(id)).center;
    }
}

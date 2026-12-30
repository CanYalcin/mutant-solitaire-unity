using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    public class FightScreenTests
    {
        private static readonly Vector2 s_Nowhere = new Vector2(-170, 340);

        private static readonly EnemyCard s_Lock = new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2);

        private GameObject m_Root;
        private FightScreen m_Screen;
        private Progress m_Progress;

        private Fight Fight => m_Screen.Fight;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Table");
            m_Progress = new Progress();
            m_Screen = new FightScreen(TableViewTests.PainterFor(m_Root), new Feedback(m_Progress, SoundTests.Sounds, _ => { }, _ => { }), m_Progress, () => { });
            m_Screen.Resize(Stage.MinHeight);
        }

        [TearDown]
        public void TearDown()
        {
            Texts.Language = Language.English;
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ATapTakesACard()
        {
            Begin("9P | 6P", "5S");
            Tap(Column(1));
            Assert.That(Boards.Show(Fight.Current), Is.EqualTo("6P"));
            Tap(Column(0));
            Assert.That(Boards.Show(Fight), Is.EqualTo("9P | "), "9 does not fit");
        }

        [Test]
        public void AFastPlayerDoesNotWaitForTheCards()
        {
            Begin("6P | 7P | 8S", "5S");
            Tap(Column(0));
            Tap(Column(1)); // the 6 is still on its way
            Tap(Column(2));
            Assert.That(Fight.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void ADoubleTapOnTheDeckDrawsOnce()
        {
            Begin("9P | 9P", "5S");
            DoubleTap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Health, Is.EqualTo(9), "one turn of the enemy");
            Wait();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Health, Is.EqualTo(8), "a second tap on purpose");
        }

        [Test]
        public void ADoubleTapOnASkillCastsItOnce()
        {
            Begin("9P | 6P 6P 6P", "5S");
            DoubleTap(Skill(SkillId.Headbutt));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ADoubleTapOnASkillWithATargetKeepsItWaiting()
        {
            Begin("9P | 6P", "5S");
            DoubleTap(Skill(SkillId.Smash));
            Assert.That(m_Screen.Director.Aimed, Is.EqualTo(SkillId.Smash));
        }

        [Test]
        public void ADoubleTapOnTheDeckOnlyTakesASkillBack()
        {
            Begin("9P | 6P", "5S");
            Card current = Fight.Current;
            Tap(Skill(SkillId.Smash));
            DoubleTap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.Director.Aimed, Is.Null);
            Assert.That(Fight.Current, Is.EqualTo(current));
        }

        [Test]
        public void ADoubleTapDoesNotTakeACardNobodyHasSeenYet([Values] bool isSkill)
        {
            Begin(isSkill ? "9P 6P 9P | 9P" : "9P 5P 6P | 9P", "5S"); // the middle card would fit
            if (isSkill)
                Tap(Skill(SkillId.Smash));
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
            Wait();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Fight.LetNextFit();
            Tap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2), "a second tap on purpose");
        }

        [Test]
        public void ADoubleTapOnATargetDoesNotTakeTheOpenCardBehindIt()
        {
            Begin("9P 6P 9S | 9P", "5S");
            Fight.OpenSecondCards();
            m_Screen.Refresh();
            Tap(Skill(SkillId.Smash));
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ADoubleTapThatDriftsAcrossTheDeckDrawsOnce()
        {
            Begin("9P | 9P", "5S");
            Rect deck = m_Screen.Layout.Deck;
            Tap(deck.min + new Vector2(5, 5));
            Tap(deck.max - new Vector2(5, 5));
            Assert.That(Fight.Health, Is.EqualTo(9));
        }

        [Test]
        public void OnlyTheSkillsOfTheRunAreShown()
        {
            m_Screen.Begin(new Run(HeroClass.Warrior, Element.Poison, 1).StartFight());
            Assert.That(Visible("Skill"), Is.EqualTo(4));
            Assert.That(m_Screen.Layout.Skill(0).xMin, Is.EqualTo(-m_Screen.Layout.Skill(3).xMax).Within(.01f));
            Begin("9P | 6P 6P", "5S");
            Assert.That(Visible("Skill"), Is.EqualTo(6), "after more were bought");
        }

        [Test]
        public void ATapThatMissedCanBeCorrectedAtOnce()
        {
            Begin("9P | 6P 6P", "5S");
            Rect deck = m_Screen.Layout.Deck;
            Tap(new Vector2(deck.xMax + 4, deck.center.y));
            Tap(new Vector2(deck.xMax - 4, deck.center.y));
            Assert.That(Fight.Health, Is.EqualTo(9));

            Begin("9P | 6P 6P", "5S");
            Rect headbutt = m_Screen.Layout.Skill(0);
            Rect smash = m_Screen.Layout.Skill(1);
            Tap(new Vector2(smash.xMin + 1, smash.center.y));
            Assert.That(m_Screen.Director.Aimed, Is.EqualTo(SkillId.Smash));
            Tap(new Vector2(headbutt.xMax - 1, headbutt.center.y));
            Assert.That((m_Screen.Director.Aimed, Fight.Energy(CardType.Sword)), Is.EqualTo(((SkillId?)null, 7)), "the second skill was used");
        }

        [Test]
        public void TheLongestColumnDoesNotCoverTheElementButton()
        {
            const string nine = "9P 9P 9P 9P 9P 9P 9P 9P 9P";
            Begin($"9P | 9P | 9P | {nine} | 9P | 9P | 9P", "8S");
            Rect element = m_Screen.Layout.Element;
            Assert.That(m_Screen.Director.Table.ColumnAt(new Vector2(0, element.yMax - 1), m_Screen.Layout), Is.EqualTo(-1));
            Assert.That(m_Screen.Director.Table.ColumnAt(new Vector2(0, element.yMax + 1), m_Screen.Layout), Is.EqualTo(3));
        }

        [Test]
        public void ACardThatWasAlreadyOpenCanBeTakenAtOnce()
        {
            Begin("9P 7P 6P | 9P", "5S");
            Fight.OpenSecondCards();
            m_Screen.Refresh();
            DoubleTap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2));
        }

        [Test]
        public void ADoubleTapOnTheResultDoesNothingInTheNextFight()
        {
            Begin("6P", "5S");
            Tap(Column(0));
            m_Screen.Tick(FightScreen.EndTime + FightScreen.ResultTime);
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(m_Screen.IsDone);
            m_Screen.Begin(Boards.Fight("9P", "5S"));
            Card current = Fight.Current;
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Current, Is.EqualTo(current));
        }

        [Test]
        public void TheDeckTheElementAndTheSpareCardHaveTheirButtons()
        {
            Begin("9P 5P 4P 5P 4P | 9P 9P 9P", "5S", HeroClass.Rogue);
            for (int i = 0; i < 4; i++)
            {
                Tap(Column(0));
                m_Screen.Tick(1);
            }
            Assert.That(Fight.Charges, Is.EqualTo(1));
            Tap(m_Screen.Layout.Element.center);
            Assert.That(Fight.Charges, Is.Zero);
            Wait();
            Card spare = Fight.Spare;
            Tap(m_Screen.Layout.Spare.center);
            Assert.That(Fight.Current, Is.EqualTo(spare));
            Tap(m_Screen.Layout.Spare.center);
            Assert.That(Fight.Current, Is.EqualTo(spare), "a double tap does not take it back");
            Wait();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Spare.center);
            Assert.That(Fight.Spare, Is.EqualTo(spare), "taken back");
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(Fight.Current, Is.Not.EqualTo(spare));
        }

        [Test]
        public void AnHourglassTellsHowLongTheSpareCardIsAway()
        {
            Begin("9P 9P 9P", "5S", HeroClass.Rogue);
            SpriteRenderer clock = m_Root.transform.Find("Cards/Spare Clock").GetComponent<SpriteRenderer>();
            Tap(m_Screen.Layout.Spare.center);
            Wait();
            Assert.That(clock.enabled, Is.False, "it can still be taken back");
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Assert.That(clock.enabled);
            Assert.That(clock.GetComponentInChildren<TextMeshPro>().text, Is.EqualTo("2"));
            Rect card = m_Screen.Layout.Spare;
            Assert.That((clock.bounds.min.x, clock.bounds.max.x), Is.EqualTo((card.xMin, card.xMax)).Using<float>((a, b) => Mathf.Abs(a - b) < .1f ? 0 : 1), "as wide as the card it belongs to");
            Assert.That(clock.bounds.min.y, Is.EqualTo(m_Screen.Layout.Current.yMin).Within(1), "both cards end on one line");
        }

        [Test]
        public void ASkillWithoutATargetWorksAtOnce()
        {
            Begin("9P | 6P 6P", "5S");
            Tap(Skill(SkillId.Headbutt));
            Assert.That(Boards.Show(Fight), Is.EqualTo("9P | 6P"));
        }

        [Test]
        public void ASkillWithATargetWaitsForAColumn()
        {
            Begin("9P | 6P", "5S");
            Tap(Skill(SkillId.Smash));
            Assert.That(m_Screen.Director.Aimed, Is.EqualTo(SkillId.Smash));
            Tap(Column(1));
            Wait();
            Assert.That(Boards.Show(Fight), Is.EqualTo("9P | "));
            Assert.That(Boards.Show(Fight.Current), Is.EqualTo("5S"), "destroyed, not taken");
            Assert.That(m_Screen.Director.Aimed, Is.Null);
        }

        [Test]
        public void AnotherTapTakesTheSkillBackForFree([Values("skill", "deck", "element", "nowhere")] string where)
        {
            Begin("9P | 6P", "5S");
            Card current = Fight.Current;
            int energy = Fight.Energy(CardType.Sword);
            Tap(Skill(SkillId.Smash));
            Wait();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(where switch
            {
                "skill" => Skill(SkillId.Smash),
                "deck" => m_Screen.Layout.Deck.center,
                "element" => m_Screen.Layout.Element.center,
                _ => s_Nowhere
            });
            Assert.That(m_Screen.Director.Aimed, Is.Null);
            Assert.That(Fight.Energy(CardType.Sword), Is.EqualTo(energy));
            Assert.That(Fight.Current, Is.EqualTo(current), "the same tap must not draw a card");
        }

        [Test]
        public void AColumnThatCannotBePickedKeepsTheSkillWaiting()
        {
            Begin("9P | 6P 6P", "5S");
            Tap(Skill(SkillId.BackDoor));
            Tap(Column(0));
            Assert.That(m_Screen.Director.Aimed, Is.EqualTo(SkillId.BackDoor));
        }

        [Test]
        public void AnotherSkillTakesThePlaceOfTheWaitingOne()
        {
            Begin("9P | 6P 6P", "5S");
            Tap(Skill(SkillId.Smash));
            Tap(Skill(SkillId.BackDoor));
            Assert.That(m_Screen.Director.Aimed, Is.EqualTo(SkillId.BackDoor));
        }

        [Test]
        public void AFingerThatRestsOnASkillOnlyReads()
        {
            Begin("9P | 6P 6P", "5S");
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
            Begin("9P | 6P 6P", "5S");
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
            Begin("9P 9P | 6P 6P", "5S");
            Tap(Column(1));
            Tap(Skill(SkillId.Smash));
            m_Screen.Press(Skill(SkillId.Headbutt));
            m_Screen.Tick(FightScreen.HoldTime + .01f);
            Begin("9S", "5S");
            m_Screen.Tick(.01f);
            Assert.That(m_Screen.Director.Aimed, Is.Null);
            Assert.That(m_Screen.Hint.Bubble.IsVisible, Is.False);
            Assert.That(m_Screen.Director.Table.Views.Select(view => view.Card.Id), Is.EquivalentTo(new[] { Fight.Current.Id, Fight.Column(0)[0].Id }));
            m_Screen.Release(Skill(SkillId.Headbutt));
            Assert.That(Fight.CardsLeft, Is.EqualTo(1));
        }

        [Test]
        public void TheResultWaitsForATapOfItsOwn()
        {
            Begin("6P", "5S");
            Tap(Column(0));
            Tap(Column(0));
            Assert.That(m_Screen.IsDone, Is.False, "a tap of the fight that came too late");
            m_Screen.Tick(FightScreen.EndTime + FightScreen.ResultTime);
            Tap(s_Nowhere);
            Assert.That(m_Screen.IsDone);
        }

        [Test]
        public void TheLastCardOfTheEnemyStaysOpen()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 1)));
            Assert.That(m_Screen.Director.Enemy.Open.IsVisible, Is.False);
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Assert.That(m_Screen.Director.Enemy.Open.Title, Is.EqualTo("Red light"));
            Assert.That(m_Screen.Director.Enemy.Open.Text, Is.EqualTo("No skills for 1 turn"));
        }

        [Test]
        public void ItSaysWhenACardOfTheEnemyDoesNothing()
        {
            Begin("9P", "5S", enemy: Boards.Enemy(new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 2)));
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Assert.That(m_Screen.Director.Enemy.Open.Text, Does.EndWith(Texts.NothingHappens));
        }

        [Test]
        public void TheSeenCardsOfTheEnemyStayUntilTheyArePlayed()
        {
            Begin("9P", "5S", enemy: Boards.Enemy(new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 1), new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1)));
            Assert.That(KnownCards(), Is.Empty);
            Tap(Skill(SkillId.CoffeeFortune));
            Wait();
            string[] seen = KnownCards();
            Assert.That(seen, Is.EqualTo(Enumerable.Range(0, 3).Select(i => "Action_" + Fight.KnownCard(i).Id)));
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Assert.That(PlayedCard(), Is.EqualTo(seen[0]));
            Assert.That(KnownCards(), Is.EqualTo(seen.Skip(1)));
        }

        [Test]
        public void EveryCardOfTheEnemyShowsItsPicture()
        {
            foreach (EnemyCard card in Enemies.All.SelectMany(enemy => enemy.Deck))
            {
                Begin("9P | 9P", "5S", enemy: Boards.Enemy(card));
                Assert.That(PlayedCard(), Is.Null, "a new fight");
                Tap(m_Screen.Layout.Deck.center);
                m_Screen.Tick(.2f);
                Assert.That(PlayedCard(), Is.EqualTo("Action_" + card.Id));
                Wait();
                Assert.That(PlayedCard(), Is.EqualTo("Action_" + card.Id), "until the next card");
            }
        }

        [Test]
        public void EveryCardIsTurnedOverFromTheDeckOfTheEnemy()
        {
            Begin("9P | 9P", "5S");
            for (int i = 0; i < 2; i++) // also when the same card comes again
            {
                Tap(m_Screen.Layout.Deck.center);
                TickUntilTheEnemyPlays();
                Transform card = m_Screen.Director.Enemy.Open.Front;
                Assert.That(card.localPosition.x, Is.EqualTo(m_Screen.Layout.Known(0).center.x).Within(5), "it starts at the deck");
                Assert.That(card.localScale.x, Is.Zero, "with its back up");
                SpriteRenderer back = m_Root.transform.Find("EnemyCardBack").GetComponent<SpriteRenderer>();
                Assert.That(back.enabled && back.transform.localScale.x > .5f);
                Wait();
                m_Screen.Tick(1);
                Assert.That((Vector2)card.localPosition, Is.EqualTo(m_Screen.Director.Enemy.Open.Area.center));
                Assert.That(card.localScale, Is.EqualTo(Vector3.one));
                Assert.That(back.enabled, Is.False);
            }
        }

        [Test]
        public void ACardThePlayerKnowsIsNeverClosedAgain()
        {
            Begin("9P | 9P", "5S");
            Fight.ShowFuture(3);
            m_Screen.Refresh();
            Tap(m_Screen.Layout.Deck.center);
            for (int i = 0; i < 20; i++)
            {
                m_Screen.Tick(.016f);
                Assert.That(m_Screen.Director.Enemy.Open.Front.localScale.x, Is.GreaterThan(.2f));
            }
        }

        [Test]
        public void ACardThePlayerDoesNotKnowIsTurnedOverAlsoBesideKnownOnes()
        {
            Begin("9P | 9P", "5S");
            Fight.ShowFuture(1);
            m_Screen.Refresh();
            // the known one was a second lock and went back into the deck
            m_Screen.Director.Enemy.Hear(new FightEvent(FightEventKind.EnemyPlayed, enemyCard: new EnemyCard("RentDay", EnemyEffect.TakeGold, amount: 1)));
            Assert.That(m_Screen.Director.Enemy.Open.Front.localScale.x, Is.Zero);
        }

        [Test]
        public void TwoKnownCardsCanGoAtOnce()
        {
            Begin("9P | 9P", "5S");
            Fight.ShowFuture(3);
            m_Screen.Refresh();
            m_Screen.Director.Shown.Apply(new FightEvent(FightEventKind.EnemyPlayed, after: 1, enemyCard: Fight.KnownCard(1)));
            m_Screen.Director.Draw();
            m_Screen.Tick(1);
            Assert.That(KnownCards().Length, Is.EqualTo(1));
            Assert.That((Vector2)m_Screen.Director.Enemy.Deck.Known[0].transform.position, Is.EqualTo(m_Screen.Layout.Known(0).center));
        }

        [Test]
        public void TheHourglassCountsTheTurnsUntilTheHit()
        {
            Begin("9P 9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("Ticket", EnemyEffect.Damage, damage: 4, wait: 2)));
            Assert.That(Hourglass(), Is.Null);
            Draw();
            Assert.That(Hourglass(), Is.EqualTo("2"));
            Draw();
            Assert.That(Hourglass(), Is.EqualTo("1"));
            Tap(Skill(SkillId.ThrownSlipper));
            Tap(Column(0));
            Wait();
            Assert.That(Hourglass(), Is.EqualTo(Fight.ChargeTurns.ToString()).And.Not.EqualTo("1"), "it waits longer");
            while (Fight.ChargingCard != null)
                Draw();
            Assert.That(Hourglass(), Is.Null);
            Assert.That(PlayedCard(), Is.EqualTo("Action_Ticket"));

            void Draw()
            {
                Tap(m_Screen.Layout.Deck.center);
                Wait();
                m_Screen.Tick(1);
            }

            string Hourglass()
            {
                Transform clock = m_Root.transform.Find("EnemyCard/Clock");
                return clock.GetComponent<SpriteRenderer>().enabled ? clock.GetComponentInChildren<TextMeshPro>().text : null;
            }
        }

        [Test]
        public void AFightThatIsShownAnewHasNoHourglassWithoutItsCard()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("Ticket", EnemyEffect.Damage, damage: 4, wait: 2)));
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            m_Screen.Refresh();
            Assert.That(m_Screen.Director.Enemy.Open.IsVisible, Is.EqualTo(m_Root.transform.Find("EnemyCard/Clock").GetComponent<SpriteRenderer>().enabled));
        }

        [Test]
        public void TheKnownCardsMoveUpWhenOneIsPlayed()
        {
            Begin("9P | 9P", "5S");
            Fight.ShowFuture(3);
            m_Screen.Refresh();
            Transform second = m_Screen.Director.Enemy.Deck.Known[1].transform;
            Vector3 place = second.position;
            Tap(m_Screen.Layout.Deck.center);
            TickUntilTheEnemyPlays();
            Transform next = m_Screen.Director.Enemy.Deck.Known[0].transform;
            Assert.That(next.position.y, Is.EqualTo(place.y).Within(1), "from the place behind");
            Wait();
            m_Screen.Tick(1);
            Assert.That((Vector2)next.position, Is.EqualTo(m_Screen.Layout.Known(0).center));
        }

        [Test]
        public void ASkippedTurnShowsWhy()
        {
            var run = new Run(HeroClass.Warrior, Element.Poison, 1);
            run.Add(ItemId.DoNotDisturbSign);
            m_Screen.Begin(Boards.Fight(run, "9P | 9P", "5S"));
            m_Screen.Tick(1);
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Assert.That(PlayedCard(), Is.EqualTo("Item_DoNotDisturbSign"));
            Assert.That(m_Screen.Director.Enemy.Open.Text, Is.EqualTo(Texts.Skips));
        }

        private void TickUntilTheEnemyPlays()
        {
            float lean = 0;
            for (int i = 0; i < 100 && lean == 0; i++)
            {
                m_Screen.Tick(.002f);
                lean = m_Root.transform.Find("Enemy/Picture").localRotation.z;
            }
        }

        private string PlayedCard() => NameOf(m_Screen.Director.Enemy.Open.Picture);

        private string[] KnownCards() => m_Screen.Director.Enemy.Deck.Known.Select(NameOf).Where(name => name != null).ToArray();

        private static string NameOf(SpriteRenderer picture) => picture.enabled ? picture.sprite.name : null;

        [Test]
        public void EverythingMovesWithALateSafeArea()
        {
            Begin("9P | 9P", "5S");
            Tap(Skill(SkillId.CoffeeFortune));
            Wait();
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            m_Screen.Resize(760);
            m_Screen.Tick(1);
            Assert.That(m_Screen.Director.Enemy.Open.Area.yMax, Is.EqualTo(m_Screen.Layout.EnemyCard.yMax).Within(.01f));
            Assert.That(m_Screen.Director.Enemy.Open.Front.localPosition.y, Is.EqualTo(m_Screen.Director.Enemy.Open.Area.center.y).Within(.01f));
            Assert.That(m_Screen.Director.Enemy.Deck.Known[0].transform.localPosition.y, Is.EqualTo(m_Screen.Layout.Known(0).center.y).Within(.01f));
        }

        [Test]
        public void ShowingTheFightAgainAllocatesNothing()
        {
            // a changed number does in the editor, where TextMeshPro also keeps it as a string; the phone tells for the rest
            Begin("9P 6P 4P | 5S 5S", "5S", enemy: Enemies.All[4]);
            Fight.ShowFuture(3);
            m_Screen.Refresh();
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            m_Screen.Tick(1);
            Assert.That(PlayedCard(), Is.Not.Null);
            Assert.That(KnownCards().Length, Is.EqualTo(2));
            Assert.That(() =>
            {
                m_Screen.Director.Draw();
                m_Screen.Tick(.016f);
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void TheScreenDoesNotKnowTheEndBeforeItIsShown()
        {
            Begin("9P | 9P", "5S");
            Tap(m_Screen.Layout.Deck.center);
            Assert.That((Fight.Health, m_Screen.Director.Shown.Health), Is.EqualTo((9, 10)), "the fist is still on its way");
            Wait();
            Assert.That(m_Screen.Director.Shown.Health, Is.EqualTo(9));
        }

        [Test]
        public void TapsInTheTurnOfTheEnemyDoNothing()
        {
            Begin("9P | 9P", "5S");
            Tap(m_Screen.Layout.Deck.center);
            Fight.LetNextFit();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Deck.center);
            Tap(Skill(SkillId.Smash));
            Tap(Column(0));
            m_Screen.Tick(.3f);
            Assert.That(m_Screen.IsBusy, "nor do they make it faster");
            Wait();
            Assert.That((Fight.CardsLeft, Fight.Health, m_Screen.Director.Aimed), Is.EqualTo((2, 9, (SkillId?)null)));
            Tap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(1), "it is over");
        }

        [Test]
        public void ATapDuringASkillIsCarriedOutAfterIt()
        {
            Begin("9P 9P | 9P", "5S");
            Tap(Skill(SkillId.Smash));
            Tap(Column(1));
            Assert.That(m_Screen.IsBusy);
            Fight.LetNextFit(); // so that the tap takes the card
            Tap(Column(0));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2));
            float seconds = 0;
            while (Fight.CardsLeft == 2 && seconds < 1)
            {
                m_Screen.Tick(.016f);
                seconds += .016f;
            }
            Assert.That(seconds, Is.LessThan(.25f));
            Wait();
            Assert.That(Fight.CardsLeft, Is.EqualTo(1), "only once");
        }

        [Test]
        public void ATapOnACardThatChangesMeanwhileIsForgotten()
        {
            Begin("9P | 9P", "5S");
            Fight.LetNextFit();
            Tap(Skill(SkillId.ShuffleAndHope));
            bool isChanged = Fight.Column(0)[0].Rank != 8;
            Tap(Column(0));
            Wait();
            Assert.That(Fight.CardsLeft, Is.EqualTo(isChanged ? 2 : 1));
        }

        [Test]
        public void ADoubleTapOnTheDeckDoesNotWaitForItsSecondTurn()
        {
            Begin("9P | 9P", "5S");
            DoubleTap(m_Screen.Layout.Deck.center);
            Wait();
            Wait();
            Assert.That(Fight.Health, Is.EqualTo(9));
        }

        [Test]
        public void TheIgnoredTapOfADoubleTapDoesNotHurryASkill()
        {
            Begin("9P | 6P 6P 6P", "5S");
            DoubleTap(Skill(SkillId.Headbutt));
            m_Screen.Tick(.1f);
            Assert.That(m_Screen.IsBusy);
        }

        [Test]
        public void ATapOnACardThatIsDestroyedMeanwhileIsForgotten()
        {
            Begin("9P 6P 9P | 9P", "5S"); // the middle card would fit
            Tap(Skill(SkillId.Smash));
            Tap(Column(0));
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Assert.That(m_Screen.Director.Shown.Column(0).Count, Is.EqualTo(3), "the skill is still on its way");
            Tap(Column(0));
            Wait();
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ATapOnACardThatIsStillClosedIsForgotten()
        {
            Begin("9P 6P 9P | 9P", "5S"); // the middle card would fit
            Tap(Skill(SkillId.Smash));
            Tap(Column(0));
            while (m_Screen.Director.Shown.Column(0).Count == 3)
                m_Screen.Tick(.016f);
            Assert.That(m_Screen.Director.Shown.Column(0)[^1].IsOpen, Is.False);
            Tap(Column(0));
            Wait();
            Assert.That(Fight.CardsLeft, Is.EqualTo(3));
        }

        [Test]
        public void ASkillThatWaitsKeepsItsTargetFromBeingTaken()
        {
            Begin("9P | 9P 9P", "5S");
            Fight.LetNextFit();
            Tap(Skill(SkillId.ShuffleAndHope));
            Tap(Skill(SkillId.Smash));
            Tap(Column(0));
            Wait();
            Assert.That((Fight.CardsLeft, m_Screen.Director.Aimed), Is.EqualTo((3, (SkillId?)SkillId.Smash)));
        }

        [Test]
        public void NothingFliesIntoAnotherFight()
        {
            Begin("9P 5P 6P", "5S");
            Tap(Column(0));
            Fight.LetNextFit();
            Tap(Column(0));
            Tap(Column(0));
            Assert.That((m_Screen.Director.Flights.Count, Rising().Count()), Is.Not.EqualTo((0, 0)));
            m_Screen.Begin(Boards.Fight("6P | 4P", "5S"));
            Assert.That((m_Screen.Director.Flights.Count, Rising().Count()), Is.EqualTo((0, 0)));
        }

        [Test]
        public void AnotherFightInTheMiddleOfATurnForgetsTheRest()
        {
            Begin("9P | 9P", "5S");
            Tap(m_Screen.Layout.Deck.center);
            Tap(Column(1));
            m_Screen.Begin(Boards.Fight("6P | 4P", "5S"));
            Assert.That(m_Screen.IsBusy, Is.False);
            m_Screen.Tick(1);
            Assert.That((m_Screen.Director.Shown.Health, Fight.CardsLeft), Is.EqualTo((10, 2)));
        }

        [Test]
        public void TheLastHitIsSeenBeforeTheResult()
        {
            Begin("9P", "5S", enemy: Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 3)));
            while (Fight.Outcome == Outcome.None)
            {
                Tap(m_Screen.Layout.Deck.center);
                if (Fight.Outcome == Outcome.None)
                    Wait();
                m_Screen.Tick(FightScreen.DoubleTapTime);
            }
            Assert.That(m_Screen.Director.Shown.Outcome, Is.EqualTo(Outcome.None));
            Tap(s_Nowhere);
            Wait();
            Assert.That(m_Screen.Director.Shown.Outcome, Is.EqualTo(Outcome.Lost));
            Tap(s_Nowhere);
            Assert.That(m_Screen.IsDone, Is.False);
            m_Screen.Tick(FightScreen.EndTime + FightScreen.ResultTime);
            Tap(s_Nowhere);
            Assert.That(m_Screen.IsDone);
        }

        [Test]
        public void TheChainRisesFromTheSecondCardOnAndShinesAtEveryFourth()
        {
            Begin("9P 5P 4P 5P 4P | 9P", "5S");
            var seen = new List<string>();
            for (int i = 0; i < 4; i++)
            {
                Tap(Column(0));
                seen.Add(string.Join(" ", Rising().Select(text => text.text + (text.color.b < .5f ? "!" : ""))));
                if (i > 0)
                    Assert.That(Bottom(Rising().Single()), Is.GreaterThan(m_Screen.Layout.Column(0, 3 - i, 0).yMin + TableLayout.CardHeight), "the new front card stays free");
                m_Screen.Tick(FightScreen.DoubleTapTime); // the last number is still there
            }
            m_Screen.Tick(1);
            Assert.That(seen, Is.EqualTo(new[] { "", "x2", "x3", "x4!" }));
            Assert.That(Rising(), Is.Empty);
        }

        [Test]
        public void EnergyCountsWhenItArrives()
        {
            Begin("9P | 6P 6P", "5S");
            TextMeshPro potions = m_Root.GetComponentsInChildren<TextMeshPro>().Where(text => text.name == "Amount").ElementAt((int)CardType.Potion);
            Tap(Column(1));
            var box = potions.transform.parent.GetComponent<SpriteRenderer>();
            Assert.That((potions.text, m_Screen.Director.Shown.Energy(CardType.Potion), box.color), Is.EqualTo(("9", 10, Color.white)));
            m_Screen.Tick(.4f);
            m_Screen.Tick(0);
            Assert.That(potions.text, Is.EqualTo("10"));
            Assert.That(box.color, Is.Not.EqualTo(Color.white), "it is full");
            Assert.That(m_Screen.Director.Flights.Count, Is.Zero);
        }

        [Test]
        public void TheEnergySaysHowMuchFits()
        {
            Begin("9P | 9P", "5S");
            Fight.GainEnergy(CardType.Potion, 10);
            m_Screen.Refresh();
            Transform box = m_Root.GetComponentsInChildren<Transform>().Where(part => part.name == "Energy").ElementAt((int)CardType.Potion);
            TextMeshPro[] words = box.GetComponentsInChildren<TextMeshPro>();
            Assert.That(words.Select(text => text.text), Is.EqualTo(new[] { "10", "/10" }));
            foreach (TextMeshPro text in words)
                text.ForceMeshUpdate();
            Bounds amount = words[0].GetComponent<Renderer>().bounds;
            Bounds most = words[1].GetComponent<Renderer>().bounds;
            Assert.That(amount.min.x, Is.GreaterThan(box.Find("Symbol").GetComponent<Renderer>().bounds.max.x));
            Assert.That(most.min.x, Is.GreaterThan(amount.max.x - 1));
            Assert.That(most.max.x, Is.LessThan(box.GetComponent<Renderer>().bounds.max.x - 3));
        }

        [Test]
        public void AHitCountsWhenTheFistArrives()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 2)));
            TextMeshPro health = m_Root.GetComponentsInChildren<TextMeshPro>().Single(text => text.name == "Health");
            Tap(m_Screen.Layout.Deck.center);
            for (int i = 0; i < 100 && Flying("Fist") == 0; i++)
                m_Screen.Tick(.016f);
            Assert.That((Flying("Fist"), health.text), Is.EqualTo((1, "10")));
            for (int i = 0; i < 100 && Flying("Fist") > 0; i++)
                m_Screen.Tick(.016f);
            Assert.That((health.text, Rising().Single().text), Is.EqualTo(("8", "-2")));
        }

        [Test]
        public void TheShieldIsHitBeforeTheHeart()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 3)));
            Fight.GainArmor(1);
            m_Screen.Refresh();
            Tap(m_Screen.Layout.Deck.center);
            var seen = new List<(int, int)>();
            do
            {
                (int, int) now = (m_Screen.Director.Shown.Armor, m_Screen.Director.Shown.Health);
                if (seen.Count == 0 || seen[^1] != now)
                    seen.Add(now);
                m_Screen.Tick(.016f);
            }
            while (m_Screen.IsBusy);
            Assert.That(seen, Is.EqualTo(new[] { (1, 10), (0, 10), (0, 8) }));
        }

        [TestCase(EnemyEffect.TakeGold, "Coin")]
        [TestCase(EnemyEffect.TakeEnergy, "Symbol_Sword")]
        public void WhatTheEnemyTakesFliesToIt(EnemyEffect effect, string picture)
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("PullOver", effect, amount: 3)));
            Tap(m_Screen.Layout.Deck.center);
            for (int i = 0; i < 100 && Rising().Count() == 0; i++)
                m_Screen.Tick(.016f);
            Assert.That(Rising().Single().text, Is.EqualTo("-3"));
            m_Screen.Tick(.1f);
            Assert.That(Flying(picture), Is.EqualTo(3));
            Wait();
            m_Screen.Tick(1);
            Assert.That(m_Screen.Director.Flights.Count, Is.Zero);
        }

        [Test]
        public void TheEnemyStandsStillAgainAfterItsStrongHit()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 4, wait: 2)));
            Transform enemy = m_Root.transform.Find("Enemy/Picture");
            (Vector3, Vector3) before = (enemy.localPosition, enemy.localScale);
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            m_Screen.Tick(1);
            Assert.That(enemy.localScale.x, Is.GreaterThan(before.Item2.x * 1.02f), "it swells");
            Assert.That(enemy.GetComponent<SpriteRenderer>().bounds.min.x, Is.GreaterThan(-Stage.Width / 2 - 1));
            for (int i = 0; i < 2; i++)
            {
                Tap(m_Screen.Layout.Deck.center);
                Wait();
                m_Screen.Tick(1);
            }
            Assert.That(Fight.Health, Is.EqualTo(6));
            Assert.That(Vector3.Distance(enemy.localPosition, before.Item1), Is.LessThan(.01f));
            Assert.That(enemy.localScale.x, Is.EqualTo(before.Item2.x).Within(.001f));
        }

        [Test]
        public void TheLockComesBeforeItsKey()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(s_Lock));
            Tap(m_Screen.Layout.Deck.center);
            var seen = new List<(int, int, int)>();
            do
            {
                (int, int, int) now = (Visible("Lock"), Flying("Key"), Visible("Key"));
                if (seen.Count == 0 || seen[^1] != now)
                    seen.Add(now);
                m_Screen.Tick(.016f);
            }
            while (m_Screen.IsBusy);
            seen.Remove((1, 1, 1)); // both for one frame, never none
            Assert.That(seen, Is.EqualTo(new[] { (0, 0, 0), (1, 0, 0), (1, 1, 0), (1, 0, 1) }));
        }

        [Test]
        public void TheOpenedColumnCanBeTakenWhileTheKeyStillFlies()
        {
            Begin("6P 6P | 6P 6P", "5S", enemy: Boards.Enemy(s_Lock));
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            int locked = Fight.LockedFor(0) > 0 ? 0 : 1;
            Fight.LetNextFit();
            m_Screen.Refresh();
            Tap(Column(1 - locked));
            Assert.That((Visible("Lock"), Visible("Key"), Flying("Key")), Is.EqualTo((0, 0, 1)));
            Fight.LetNextFit();
            Tap(Column(locked));
            Assert.That(Fight.CardsLeft, Is.EqualTo(2));
            m_Screen.Tick(1);
            Assert.That(m_Screen.Director.Flights.Count, Is.Zero);
        }

        [Test]
        public void NoKeyFliesToALockThatOpensByItself()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("RoadClosed", EnemyEffect.LockColumn, amount: 1)));
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(m_Screen.Layout.Deck.center); // opens it, then the enemy locks a column again
            Assert.That(Visible("Lock"), Is.Zero);
            while (Visible("Lock") == 0)
            {
                Assert.That(Flying("Key"), Is.Zero);
                m_Screen.Tick(.016f);
            }
        }

        [Test]
        public void TheBanStandsStillAfterItsSlam()
        {
            Begin("9P | 9P", "5S", enemy: Boards.Enemy(new EnemyCard("RedLight", EnemyEffect.BanSkills, amount: 2)));
            Transform ban = m_Root.transform.Find("Player/Ban");
            Tap(m_Screen.Layout.Deck.center);
            for (int i = 0; i < 200 && Visible("Ban") == 0; i++)
                m_Screen.Tick(.016f);
            Assert.That(ban.localScale.x, Is.GreaterThan(1.2f));
            Wait();
            m_Screen.Tick(1);
            Assert.That(ban.localScale.x, Is.EqualTo(1));
        }

        [Test]
        public void ACardIsDestroyedWhenTheSkillArrives()
        {
            Begin("9P | 9P", "5S");
            Tap(Skill(SkillId.Smash));
            Tap(Column(1));
            for (int i = 0; i < 100 && Flying("Skill_Smash") == 0; i++)
                m_Screen.Tick(.016f);
            Assert.That((Flying("Skill_Smash"), m_Screen.Director.Shown.Column(1).Count), Is.EqualTo((1, 1)));
            for (int i = 0; i < 100 && Flying("Skill_Smash") > 0; i++)
                m_Screen.Tick(.016f);
            Assert.That(m_Screen.Director.Shown.Column(1).Count, Is.Zero);
        }

        [Test]
        public void EverySkillLeavesEverythingInItsPlace([Values] SkillId id, [Values(Element.Poison, Element.Electricity)] Element element)
        {
            Begin("9P 9P 9P 9P 9P | 9P 9P 9P 9P 9P | 9P 9P 9P 9P 9P", "5S", element: element, enemy: Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 4, wait: 1)));
            for (int i = 0; i < 3; i++)
                Assert.That(Fight.Draw());
            Assert.That((Fight.Health, Fight.ChargingCard != null), Is.EqualTo((6, true)), "something to heal and to delay");
            m_Screen.Refresh();
            Assert.That(Fight.Cast(id, 1));
            m_Screen.Play();
            CheckThatAllIsStill();
        }

        [Test]
        public void EveryElementLeavesEverythingInItsPlace([Values(Element.Poison, Element.Electricity)] Element element, [Values(1, 2, 3)] int charges)
        {
            Begin("9P 9P 9P 9P 9P | 9P 9P 9P 9P 9P | 9P 9P 9P 9P 9P", "5S", element: element);
            for (int i = 0; i < charges * Fight.CardsPerCharge; i++)
            {
                Fight.LetNextFit();
                Assert.That(Fight.Take(i % 3));
            }
            m_Screen.Refresh();
            Tap(m_Screen.Layout.Element.center);
            for (int i = 0; i < 100 && Flying("Element_" + element) == 0; i++)
                m_Screen.Tick(.016f);
            Assert.That(Flying("Element_" + element), Is.EqualTo(1));
            CheckThatAllIsStill();
        }

        [Test]
        public void TheGoldOfAWonFightComesFromTheEnemy()
        {
            Begin("6P", "5S");
            Tap(Column(0));
            m_Screen.Tick(.1f);
            Assert.That(Flying("Coin"), Is.GreaterThan(1));
            Assert.That(Rising().Single().text, Is.EqualTo("+" + (Fight.Run.Gold - 5)));
            m_Screen.Tick(1);
            Assert.That(m_Screen.Director.Flights.Count, Is.Zero);
        }

        [Test]
        public void FlyingPicturesAllocateNothing()
        {
            Begin("9P | 9P", "5S");
            Assert.That(() =>
            {
                for (int i = 0; i < 8; i++)
                    m_Screen.Director.Flights.LaunchEnergy(CardType.Potion, 1, Vector2.zero, Vector2.one, .2f);
                m_Screen.Director.Flights.Tick(.1f);
                m_Screen.Director.Flights.Clear();
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        /// <summary>However wildly somebody taps, in the end the screen shows the fight as it is.</summary>
        [Test]
        public void WildTappingNeverBreaksThePicture([Values] HeroClass hero)
        {
            var random = new GameRandom(9);
            for (uint seed = 0; seed < 5; seed++)
            {
                var run = new Run(hero, Element.Electricity, seed);
                Fight fight = new Fight(run, Enemies.All[(int)seed]);
                m_Screen.Begin(fight);
                for (int i = 0; i < 600 && fight.Outcome == Outcome.None; i++)
                {
                    Tap(random.Next(8) switch
                    {
                        0 => m_Screen.Layout.Deck.center,
                        1 => m_Screen.Layout.Element.center,
                        2 => m_Screen.Layout.Spare.center,
                        3 => m_Screen.Layout.Skill(random.Next(4)).center,
                        _ => m_Screen.Layout.Column(random.Next(fight.ColumnCount), 0, 0).center
                    });
                    m_Screen.Tick(random.Next(30) * .01f);
                }
                Wait();
                m_Screen.Tick(1);
                Assert.That(ShownFightTests.Describe(m_Screen.Director.Shown), Is.EqualTo(ShownFightTests.Describe(new ShownFight(fight))));
            }
        }

        [Test]
        public void AWrongCardIsExplainedOnlyInTheFirstFight([Values] bool isFirst)
        {
            LearnAllBut(Tip.OneHigherOrLower);
            Begin("9P | 6P 9P | 4S", "5S", isFirst: isFirst);
            Assert.That(ShownTip, Is.Null, "nobody has done anything wrong");
            Tap(Column(0));
            Assert.That(ShownTip, Is.EqualTo(isFirst ? Tip.OneHigherOrLower : (Tip?)null));
            Tap(Column(2));
            Assert.That((ShownTip, m_Progress.Knows(Tip.OneHigherOrLower)), Is.EqualTo(((Tip?)null, isFirst)));
            Tap(Column(0));
            Assert.That(ShownTip, Is.Null, "it has been followed once");
        }

        [Test]
        public void TheRuleHangsUnderTheWrongCardAndCoversNoOther()
        {
            LearnAllBut(Tip.OneHigherOrLower);
            Begin("9P | 9P 9P 9P 9P 9P | 4S", "5S", isFirst: true);
            foreach (int column in new[] { 0, 1 })
            {
                Tap(Column(column));
                Assert.That(ShownTip, Is.EqualTo(Tip.OneHigherOrLower));
                Assert.That(m_Screen.TipView.Area.yMax, Is.LessThan(m_Screen.Layout.Column(1, 4, 0).yMin));
                Assert.That(Tail.x, Is.EqualTo(Column(column).x).Within(.1f));
            }
        }

        [Test]
        public void ALockedCardIsNotCalledWrong()
        {
            LearnAllBut(Tip.OneHigherOrLower);
            Begin("6P 6P | 4S 9P | 4S", "5S", enemy: Boards.Enemy(s_Lock), isFirst: true);
            Tap(m_Screen.Layout.Deck.center);
            Wait();
            Fight.LetNextFit();
            int locked = Enumerable.Range(0, 3).First(i => m_Screen.Director.Shown.LockedFor(i) > 0);
            m_Screen.Tick(FightScreen.DoubleTapTime);
            Tap(Column(locked));
            Assert.That(ShownTip, Is.Null);
        }

        [Test]
        public void ThatNothingFitsIsSaidUntilACardWasDrawn()
        {
            LearnAllBut(Tip.Draw);
            Begin("9P | 6P", "5S");
            Assert.That(ShownTip, Is.Null, "the 6 fits");
            Tap(Column(1));
            Assert.That(ShownTip, Is.EqualTo(Tip.Draw));
            Assert.That(Tail.x, Is.EqualTo(m_Screen.Layout.Deck.center.x));
            Assert.That(m_Screen.TipView.Area.yMin, Is.GreaterThan(m_Screen.Layout.Deck.yMax));
            Tap(Column(0));
            Assert.That(ShownTip, Is.EqualTo(Tip.Draw), "a wrong card does not help");
            Tap(m_Screen.Layout.Deck.center);
            Assert.That(ShownTip, Is.Null);
            Wait();
            m_Screen.Tick(1);
            Assert.That((ShownTip, m_Progress.Knows(Tip.Draw)), Is.EqualTo(((Tip?)null, true)));
        }

        [Test]
        public void ASpareThatFitsIsBetterThanDrawing()
        {
            LearnAllBut(Tip.Draw);
            const string names = "A23456789TJQK";
            int spare = Boards.Fight("9P", "5S", HeroClass.Rogue).Spare.Rank;
            string Name(int rank) => names[rank % 13].ToString().Replace("T", "10");
            Begin($"9P {Name(spare + 1)}P", Name(spare + 7) + "S", HeroClass.Rogue);
            Assert.That((Fight.Spare.Rank, Fight.CanTake(0)), Is.EqualTo((spare, false)));
            Assert.That(ShownTip, Is.Null);
            Begin($"9P {Name(spare + 4)}P", Name(spare + 7) + "S", HeroClass.Rogue);
            Assert.That(ShownTip, Is.EqualTo(Tip.Draw), "neither of them fits");
        }

        [Test]
        public void AFastPlayerIsNotToldAboutSkills()
        {
            LearnAllBut(Tip.ReadSkill, Tip.UseSkill);
            Begin("9P 9P | 7P 6P", "5S");
            m_Screen.Tick(1);
            Assert.That(ShownTip, Is.EqualTo(Tip.ReadSkill));
            Tap(Column(1));
            m_Screen.Tick(FightScreen.TipPause - .1f);
            Assert.That(ShownTip, Is.Null, "the energy under it can be seen while cards are taken");
            m_Screen.Tick(.2f);
            Assert.That(ShownTip, Is.EqualTo(Tip.ReadSkill));
        }

        [Test]
        public void TheFirstReadySkillIsReadAndThenUsed()
        {
            LearnAllBut(Tip.ReadSkill, Tip.UseSkill);
            Begin("9P 9P | 6P 6P 6P", "5S");
            m_Screen.Tick(1);
            Assert.That(ShownTip, Is.EqualTo(Tip.ReadSkill));
            int slot = Enumerable.Range(0, Run.SkillSlots).First(i => Fight.CanCast(Fight.Run.Skills[i]));
            Assert.That(Tail.x, Is.EqualTo(m_Screen.Layout.Skill(slot).center.x));
            Vector2 skill = Skill(SkillId.Headbutt);
            m_Screen.Press(skill);
            m_Screen.Tick(FightScreen.HoldTime + .1f);
            Assert.That((ShownTip, m_Screen.Hint.Bubble.IsVisible), Is.EqualTo(((Tip?)null, true)), "one bubble at a time");
            m_Screen.Release(skill);
            m_Screen.Tick(FightScreen.TipPause);
            Assert.That(ShownTip, Is.EqualTo(Tip.UseSkill));
            Tap(skill);
            Wait();
            m_Screen.Tick(FightScreen.TipPause);
            Assert.That((ShownTip, m_Progress.Knows(Tip.UseSkill)), Is.EqualTo(((Tip?)null, true)));
        }

        [Test]
        public void TheSkillThatWasReadIsTheOneToUse()
        {
            LearnAllBut(Tip.ReadSkill, Tip.UseSkill);
            Begin("9P 9P | 6P 6P 6P", "5S");
            int last = Enumerable.Range(0, Run.SkillSlots).Last(i => Fight.CanCast(Fight.Run.Skills[i]));
            Vector2 skill = m_Screen.Layout.Skill(last).center;
            m_Screen.Press(skill);
            m_Screen.Tick(FightScreen.HoldTime + .1f);
            m_Screen.Release(skill);
            m_Screen.Tick(FightScreen.TipPause);
            Assert.That((ShownTip, Tail.x), Is.EqualTo(((Tip?)Tip.UseSkill, skill.x)));
        }

        [Test]
        public void ASkillWithATargetIsOnlyUsedOnceItHasHit()
        {
            LearnAllBut(Tip.UseSkill);
            Begin("9P 9P | 6P 6P", "5S");
            Tap(Skill(SkillId.Smash));
            m_Screen.Tick(FightScreen.TipPause);
            Assert.That((ShownTip, m_Progress.Knows(Tip.UseSkill)), Is.EqualTo(((Tip?)null, false)), "the frames show where to tap");
            Tap(Column(0));
            Assert.That(m_Progress.Knows(Tip.UseSkill));
        }

        [Test]
        public void NothingIsSaidWithoutAReadySkill()
        {
            LearnAllBut(Tip.ReadSkill, Tip.UseSkill);
            m_Screen.Begin(Boards.Fight("9P | 6P", "5S"));
            m_Screen.Tick(FightScreen.TipPause);
            Assert.That(ShownTip, Is.Null);
        }

        [Test]
        public void EveryTipFitsOnTheStage([Values] Tip tip, [Values] Language language)
        {
            Texts.Language = language;
            foreach (float x in new[] { -160f, 0, 160 })
            {
                m_Screen.TipView.Show(tip, new Vector2(x, 300), isUnder: false);
                TextMeshPro words = m_Root.GetComponentsInChildren<TextMeshPro>().Single(text => text.name == "Words" && text.transform.parent.name == "Tip");
                words.ForceMeshUpdate();
                Bounds bounds = words.textBounds;
                Rect area = m_Screen.TipView.Area;
                Assert.That(bounds.size.x, Is.LessThan(area.width - 12));
                Assert.That(bounds.size.y, Is.LessThan(area.height - 6));
                Assert.That(area.xMin, Is.GreaterThanOrEqualTo(-Stage.Width / 2 + 7.9f));
                Assert.That(area.xMax, Is.LessThanOrEqualTo(Stage.Width / 2 - 7.9f));
            }
        }

        private Tip? ShownTip => m_Screen.TipView.Shown;

        private Vector2 Tail => m_Root.GetComponentsInChildren<Transform>().Single(part => part.name == "Tail" && part.parent.name == "Tip").localPosition;

        private void LearnAllBut(params Tip[] tips)
        {
            foreach (Tip tip in System.Enum.GetValues(typeof(Tip)))
            {
                if (!tips.Contains(tip))
                    m_Progress.Learn(tip);
            }
        }

        /// <summary>The first six skills by type and cost have a slot, with energy for all of them.</summary>
        private void Begin(string columns, string current, HeroClass hero = HeroClass.Warrior, EnemyDefinition enemy = null, Element element = Element.Poison, bool isFirst = false)
        {
            Fight fight = Boards.Fight(columns, current, hero, element, enemy ?? Boards.Enemy(new EnemyCard("PullOver", EnemyEffect.Damage, damage: 1)));
            for (int i = 0; i < 4; i++)
                fight.GainEnergy((CardType)i, 9);
            m_Screen.Begin(fight, isFirst);
            m_Screen.Tick(1);
        }

        /// <summary>No picture is left in the air and no card keeps the size, turn or colour it had on its way.</summary>
        private void CheckThatAllIsStill()
        {
            Wait();
            m_Screen.Tick(1);
            Assert.That(m_Screen.Director.Flights.Count, Is.Zero);
            Assert.That(ShownFightTests.Describe(m_Screen.Director.Shown), Is.EqualTo(ShownFightTests.Describe(new ShownFight(Fight))));
            SpriteRenderer[] cards = m_Root.GetComponentsInChildren<SpriteRenderer>().Where(picture => picture.name == "Card" && picture.enabled).ToArray();
            Assert.That(cards.Length, Is.EqualTo(Fight.CardsLeft + (Fight.Spare == null ? 1 : 2)));
            foreach (SpriteRenderer card in cards)
            {
                Assert.That(card.color, Is.EqualTo(Color.white));
                Assert.That(card.transform.localScale.y, Is.EqualTo(card.transform.localScale.x).Within(.001f));
                Assert.That(card.transform.localScale.x, Is.GreaterThan(.8f));
            }
        }

        private int Visible(string name) => m_Root.GetComponentsInChildren<SpriteRenderer>().Count(picture => picture.name == name && picture.enabled);

        private int Flying(string picture) => m_Root.GetComponentsInChildren<SpriteRenderer>().Count(flight => flight.name == "Flight" && flight.enabled && flight.sprite.name == picture);

        private static float Bottom(TextMeshPro text)
        {
            text.ForceMeshUpdate();
            return text.transform.TransformPoint(text.textBounds.min).y;
        }

        private IEnumerable<TextMeshPro> Rising() => m_Root.GetComponentsInChildren<TextMeshPro>().Where(text => text.transform.parent.name == "Rising Numbers" && text.enabled);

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

        /// <summary>Until everything has been shown and a waiting tap is carried out.</summary>
        private void Wait()
        {
            do
                m_Screen.Tick(.016f);
            while (m_Screen.IsBusy);
        }

        private Vector2 Column(int column) => m_Screen.Layout.Column(column, 0, 0).center;

        private Vector2 Skill(SkillId id) => m_Screen.Layout.Skill(Fight.Run.Skills.ToList().IndexOf(id)).center;
    }
}

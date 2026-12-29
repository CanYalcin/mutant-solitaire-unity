using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Game.Tests
{
    public class FlowTests : MenuTest
    {
        [Test]
        public void ADoubleTapOnGoOutDoesNothingOnTheTable()
        {
            var go = new Vector2(25, 50); // there is a skill at this place of the table
            Tap(go);
            Assert.That(Flow.Current, Is.SameAs(Flow.Table));
            Flow.Tick(.1f);
            Flow.Current.Press(go);
            Wait(FightScreen.HoldTime + .1f);
            Assert.That(Flow.Table.Hint.Bubble.IsVisible, Is.False);
            Flow.Current.Release(go);
            Flow.Current.Press(go);
            Wait(FightScreen.HoldTime + .1f);
            Assert.That(Flow.Table.Hint.Bubble.IsVisible, "a later one counts");
        }

        [Test]
        public void ADoubleTapThatClosesTheSettingsDoesNotStartARun()
        {
            Tap("Settings");
            Vector2 done = Place("Done");
            Tap(done);
            Flow.Tick(.2f);
            Tap(done);
            Assert.That(Flow.Current, Is.SameAs(Flow.Heroes));
        }

        [Test]
        public void TheLongestRunIsKeptWhenTheGameIsClosedDuringAFight()
        {
            Tap("Go");
            End(Outcome.Won);
            Tap(new Vector2(0, 300));
            Wait();
            Tap("Fight");
            Start(Saved);
            Assert.That(Words("Longest Run"), Is.EqualTo("Longest run: Fight 2 of 5"));
        }

        [Test]
        public void TheChoiceIsKeptWithoutARun([Values] bool isBack)
        {
            Tap("Next");
            Tap("Electricity");
            if (isBack)
                Assert.That(Flow.GoBack(), Is.True);
            else
                Flow.LoseFocus();
            Start(Saved);
            Assert.That((Flow.Progress.Hero, Flow.Progress.Element), Is.EqualTo((HeroClass.Rogue, Element.Electricity)));
        }

        [Test]
        public void ALostRunIsKeptAsTheLongest()
        {
            Tap("Go");
            End(Outcome.Lost);
            Assert.That(Look("Enemy").GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("Enemy_QueueCutter_1"), "it laughs");
            Assert.That((Words("How Far"), Words("Last Word"), IsThere("Record")), Is.EqualTo(("Fight 1 of 5", "Get in line!", false)));
            Tap("Another");
            Assert.That(Words("Longest Run"), Is.EqualTo("Longest run: Fight 1 of 5"));
            Start(Saved);
            Assert.That(Words("Longest Run"), Is.EqualTo("Longest run: Fight 1 of 5"));
        }

        [Test]
        public void AgainStartsAtOnceWithTheSameHero()
        {
            Tap("Next");
            Tap("Electricity");
            Tap("Go");
            Run first = Flow.Run;
            End(Outcome.Lost);
            Tap("Again");
            Assert.That(Flow.Current, Is.SameAs(Flow.Table));
            Assert.That((Flow.Run.Hero, Flow.Run.Element, Flow.Run.FightIndex), Is.EqualTo((HeroClass.Rogue, Element.Electricity, 0)));
            Assert.That(Flow.Run, Is.Not.SameAs(first));
        }

        [Test]
        public void OnlyALongerRunIsCelebrated()
        {
            foreach (bool isRecord in new[] { true, false })
            {
                Flow.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = 2 });
                End(Outcome.Lost);
                Assert.That(IsThere("Record"), Is.EqualTo(isRecord));
            }
        }

        [Test]
        public void TapsOfTheLostFightDoNotStartTheNextOne()
        {
            Tap("Go");
            End(Outcome.Lost);
            Flow.Current.IsShown = true; // it has just come
            Flow.Tick(FightScreen.ResultTime - .1f);
            Tap(Place("Again"));
            Assert.That(Look("Again").gameObject.activeInHierarchy);
        }

        [Test]
        public void EveryWonFightLeadsToTheNextEnemyAndTheLastOneToTheEnd()
        {
            Tap("Go");
            for (int i = 0; i < Enemies.All.Count; i++)
            {
                Assert.That(Flow.Table.Fight.Enemy, Is.SameAs(Enemies.All[i]));
                End(Outcome.Won);
                if (i == Enemies.All.Count - 1)
                    break;
                Assert.That(Flow.Current, Is.SameAs(Flow.Table), "the result waits for a tap");
                Tap(new Vector2(0, 300));
                Wait();
                Assert.That(Words("Title"), Is.EqualTo($"Fight {i + 2} of 5"));
                Assert.That(Words("About"), Is.EqualTo($"{Texts.Name(Enemies.All[i + 1].Id)} {Texts.About(Enemies.All[i + 1].Id)}"));
                Tap("Fight");
            }
            Assert.That((Words("Title"), Words("How Far"), Words("Last Word"), IsThere("Record")), Is.EqualTo(("You beat them all!", "All 5 fights!", "I want a refund!", true)));
            Assert.That(Look("Enemy").GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("Enemy_AngryCustomer_2"), "it cries");
            Tap("Another");
            Assert.That(Words("Longest Run"), Is.EqualTo("Longest run: all 5 fights!"));
        }

        [Test]
        public void TheWordsOnTheTableFitTheirBoxes([Values] Language language)
        {
            Phone = language;
            Start(null);
            Tap("Go");
            End(Outcome.Won);
            AssertThatItFits("Result", "Result Text");
            Assert.That(Words("Result"), Is.EqualTo($"{Texts.Won}\n{Texts.GoOn}"));
            Look("Ban Text").GetComponent<TextMeshPro>().text = Texts.SkillBan(2);
            AssertThatItFits("Ban", "Ban Text");
        }

        private void AssertThatItFits(string box, string name)
        {
            var text = Look(box).Find(name).GetComponent<TextMeshPro>();
            text.ForceMeshUpdate();
            Vector2 room = Look(box).GetComponent<SpriteRenderer>().size;
            Assert.That(text.textBounds.size.x, Is.LessThan(room.x - 10), text.text);
            Assert.That(text.textBounds.size.y, Is.LessThan(room.y), text.text);
        }

        [Test]
        public void EverythingFits([Values(Stage.MinHeight, 760)] float height, [Values] Language language)
        {
            Phone = language;
            Start(null, height);
            for (int i = 0; i < Enemies.All.Count; i++)
            {
                Flow.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = i, Gold = 88 });
                Wait();
                End(Outcome.Lost);
                AssertThatEverythingFits("lost " + i, height);
                Flow.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = i, Gold = 88 });
                Wait();
                End(Outcome.Won);
                Tap(new Vector2(0, 300));
                Wait();
                AssertThatEverythingFits("won " + i, height);
            }
        }

        [Test]
        public void OnlyTheFirstFightOfTheFirstRunExplainsAWrongCard([Values] bool isNewLanguage)
        {
            Tap("Go");
            if (isNewLanguage)
            {
                Tap("Settings");
                Tap("Turkish");
                Tap("Done");
            }
            Assert.That(ExplainsAWrongCard(), "the first fight");
            End(Outcome.Won);
            Tap(new Vector2(0, 300));
            Wait();
            Tap("Fight");
            Assert.That(ExplainsAWrongCard(), Is.False, "the second fight");
            End(Outcome.Lost);
            Tap("Again");
            Assert.That(ExplainsAWrongCard(), Is.False, "the second run");
        }

        private bool ExplainsAWrongCard()
        {
            Fight fight = Flow.Table.Fight;
            for (int draws = 0; draws < 5; draws++)
            {
                for (int i = 0; i < fight.ColumnCount; i++)
                {
                    if (fight.CanTake(i) || fight.LockedFor(i) > 0 || !CanTakeAny(fight))
                        continue;
                    Tap(Flow.Table.Layout.Column(i, 0, 0).center);
                    Wait(.1f);
                    return Flow.Table.TipView.Shown == Tip.OneHigherOrLower;
                }
                Tap(Flow.Table.Layout.Deck.center);
                Wait(4);
            }
            throw new AssertionException("no wrong card beside a right one");
        }

        private static bool CanTakeAny(Fight fight)
        {
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                if (fight.CanTake(i))
                    return true;
            }
            return false;
        }
    }
}

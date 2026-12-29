using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class TextTests
    {
        private static IEnumerable<EnemyCard> Cards => Enemies.All.SelectMany(enemy => enemy.Deck);
        private static IEnumerable<SkillId> Ids => (SkillId[])Enum.GetValues(typeof(SkillId));

        private GameObject m_Root;

        [SetUp]
        public void SetUp() => m_Root = new GameObject("Table");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Root);

        [Test]
        public void EverySkillHasItsOwnName() => Assert.That(Ids.Select(Texts.Name), Is.Unique);

        [Test]
        public void EveryEnemyCardHasItsOwnName() => Assert.That(Cards.Select(Texts.Name), Is.Unique);

        [Test]
        public void TheTextsOfSkillsHaveTheNumbersOfTheRules()
        {
            foreach (SkillDefinition skill in Skills.All)
            {
                foreach (int amount in new[] { skill.Amount, skill.MatchedAmount }.Where(amount => amount > 0))
                {
                    if (skill.Id != SkillId.FakeCharger) // there it only means yes
                        Assert.That(Texts.Effect(skill.Id, amount), Does.Contain(amount.ToString()));
                }
                if (skill.MatchedAmount > 0)
                    Assert.That(Texts.Effect(skill.Id, skill.MatchedAmount), Is.Not.EqualTo(Texts.Effect(skill.Id, skill.Amount)));
            }
        }

        [Test]
        public void TheTextsPromiseNoMoreThanTheRules()
        {
            Assert.That(Texts.Effect(SkillId.AnyCard, 0), Does.Contain("draw"), "a draw ends it");
            Assert.That(Texts.Effect(SkillId.Headbutt, 0), Does.Contain("not locked"));
            Assert.That(Texts.Effect(SkillId.Vaccine, 3), Does.Contain("no damage on it"), "cards that take gold or hurt are not stopped");
            Assert.That(Texts.Effect(SkillId.ShockingDoorHandle, 1), Does.Not.Contain("cards"));
        }

        [Test]
        public void TheTextsOfEnemyCardsHaveTheNumbersOfTheRules()
        {
            foreach (EnemyCard card in Cards)
            {
                string text = Texts.Effect(card, 0);
                if (card.Amount > 0)
                    Assert.That(text, Does.Contain(card.Amount.ToString()), card.Id);
                if (card.Damage > 0)
                {
                    Assert.That(text, Does.Contain($"{card.Damage} damage"), card.Id);
                    Assert.That(Texts.Effect(card, 2), Does.Contain($"{card.Damage + 2} damage"), card.Id);
                }
            }
        }

        [Test]
        public void TheTextsOfItemsHaveTheNumbersOfTheRules()
        {
            var ids = (ItemId[])Enum.GetValues(typeof(ItemId));
            Assert.That(ids.Select(Texts.Name), Is.Unique);
            Assert.That(ids.Select(Texts.Effect), Is.Unique);
            Assert.That(ids.Count(id => Texts.Effect(id).Contains($"{Fight.ItemEnergy} {CardName(id)} energy")), Is.EqualTo(4));
            Assert.That(Texts.Effect(ItemId.LastToiletRoll), Does.Contain($"{Fight.ItemArmor} armor"));

            static string CardName(ItemId id) => id <= ItemId.WornOutShoe ? ((CardType)(int)id).ToString().ToLowerInvariant() : "no";
        }

        [TestCase(Element.Poison, "destroys 1 random card.", "it is 6.")]
        [TestCase(Element.Electricity, "makes 1 front card fit yours.", "it is 5.")]
        public void TheTextsOfElementsHaveTheNumbersOfTheRules(Element element, string first, string most) =>
            Assert.That(Texts.Effect(element), Does.Contain(first).And.EndWith(most));

        [Test]
        public void EveryTextFitsItsPlace()
        {
            Painter painter = TableViewTests.PainterFor(m_Root);
            var layout = new TableLayout(Stage.MinHeight, 7);
            var open = new OpenCardView(painter);
            foreach (EnemyCard card in Cards)
            {
                open.Show(painter.Art.Action(card), Texts.Name(card), $"{Texts.Effect(card, 2)}. {Texts.NothingHappens}");
                open.Place(layout);
                Assert.That(open.Area.yMin, Is.GreaterThanOrEqualTo(layout.EnemyCard.yMin), card.Id);
                AssertThatNothingIsCut(card.Id);
            }
            var hint = new BubbleView(painter, "Hint", HintView.Width);
            foreach (SkillId id in Ids)
            {
                hint.Show(Vector2.zero, 0, Texts.Name(id), Texts.Effect(id, Skills.Get(id).MatchedAmount));
                Assert.That(hint.Area.height, Is.LessThan(110), id.ToString());
                AssertThatNothingIsCut(id.ToString());
            }
        }

        /// <summary>The eye goes from the text over the hourglass to the player's own cards.</summary>
        [Test]
        public void TheHourglassHangsBetweenTheTextAndTheColumns()
        {
            var layout = new TableLayout(Stage.MinHeight, 7);
            Painter painter = TableViewTests.PainterFor(m_Root);
            var open = new OpenCardView(painter);
            foreach (EnemyCard card in Cards.Where(card => card.Wait > 0 || card.Damage > 0)) // a hit that has become strong waits too
            {
                open.Show(painter.Art.Action(card), Texts.Name(card), Texts.Effect(card, 2));
                open.ShowClock(2, true);
                open.Place(layout);
                TextMeshPro text = m_Root.transform.Find("EnemyCard/Text").GetComponent<TextMeshPro>();
                text.ForceMeshUpdate();
                Bounds clock = m_Root.transform.Find("EnemyCard/Clock").GetComponent<SpriteRenderer>().bounds;
                Assert.That(clock.max.y, Is.LessThan(text.transform.TransformPoint(text.textBounds.min).y), card.Id + ": its text");
                Assert.That(clock.min.y, Is.GreaterThan(layout.Column(0, 0, 0).yMax), card.Id + ": the columns");
                Assert.That(clock.center.x, Is.EqualTo(layout.EnemyCard.center.x).Within(.01f));
            }
        }

        [Test]
        public void ThereIsRoomForEveryCardTheFortuneShows() =>
            Assert.That(Skills.Get(SkillId.CoffeeFortune).Amount, Is.LessThanOrEqualTo(TableLayout.KnownCards));

        private void AssertThatNothingIsCut(string id)
        {
            foreach (TextMeshPro text in m_Root.GetComponentsInChildren<TextMeshPro>())
            {
                if (!text.enabled)
                    continue;
                text.ForceMeshUpdate();
                Assert.That(text.textBounds.size.x, Is.LessThanOrEqualTo(text.rectTransform.rect.width + .5f), id);
                Assert.That(text.textBounds.size.y, Is.LessThanOrEqualTo(text.rectTransform.rect.height + 2), id);
            }
        }
    }
}

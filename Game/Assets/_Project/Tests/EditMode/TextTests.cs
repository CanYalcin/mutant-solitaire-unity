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
        public void TearDown()
        {
            Texts.Language = Language.English;
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void EverySkillHasItsOwnName([Values] Language language)
        {
            Texts.Language = language;
            Assert.That(Ids.Select(Texts.Name), Is.Unique);
        }

        [Test]
        public void EveryEnemyCardHasItsOwnName([Values] Language language)
        {
            Texts.Language = language;
            Assert.That(Cards.Select(Texts.Name), Is.Unique);
        }

        [Test]
        public void EveryTextIsTranslatedAndCanBeWritten()
        {
            string[] english = All().ToArray();
            Texts.Language = Language.Turkish;
            string[] turkish = All().ToArray();
            Assert.That(english.Where((text, i) => text == turkish[i]), Is.Empty);
            Assert.That(turkish.Where(string.IsNullOrWhiteSpace), Is.Empty);
            foreach (string name in new[] { "ExtraBold", "SemiBold" })
            {
                TMP_FontAsset font = TableViewTests.Font(name);
                Assert.That(string.Concat(english.Concat(turkish)).Where(letter => letter > ' ' && !font.HasCharacter(letter)).Distinct(), Is.Empty, name);
            }
        }

        /// <summary>"5'ten" is right and "2'ten" is not.</summary>
        [Test]
        public void NoNumberHasATurkishEnding()
        {
            Texts.Language = Language.Turkish;
            Assert.That(All().Where(text => System.Text.RegularExpressions.Regex.IsMatch(text, @"\d['’\p{L}]")), Is.Empty);
        }

        private static IEnumerable<string> All()
        {
            var texts = new List<string>();
            texts.AddRange(typeof(Texts).GetProperties().Where(property => property.PropertyType == typeof(string)).Select(property => (string)property.GetValue(null)));
            texts.AddRange(Enumerable.Range(0, Texts.JokeCount).Select(Texts.Joke));
            texts.AddRange(((Page[])Enum.GetValues(typeof(Page))).Select(Texts.Name));
            texts.AddRange(((HeroClass[])Enum.GetValues(typeof(HeroClass))).SelectMany(hero => new[] { Texts.Name(hero), Texts.Rule(hero) }));
            texts.AddRange(new[] { Element.Poison, Element.Electricity }.SelectMany(element => new[] { Texts.Name(element), Texts.Effect(element) }));
            texts.AddRange(((EnemyId[])Enum.GetValues(typeof(EnemyId))).SelectMany(id => new[] { Texts.Name(id), Texts.About(id), Texts.LastWord(id, true), Texts.LastWord(id, false) }));
            texts.AddRange(Cards.SelectMany(card => new[] { Texts.Name(card), Texts.Effect(card, 0) }));
            texts.AddRange(Skills.All.SelectMany(skill => new[] { Texts.Name(skill.Id), Texts.Effect(skill.Id, skill.Amount), Texts.Effect(skill.Id, skill.MatchedAmount) }));
            texts.AddRange(((ItemId[])Enum.GetValues(typeof(ItemId))).SelectMany(id => new[] { Texts.Name(id), Texts.Effect(id) }));
            texts.AddRange(new[] { Texts.Buy(8), Texts.After(3), Texts.After(-3), Texts.WhereItIs(true), Texts.WhereItIs(false), Texts.LongestRun(0), Texts.LongestRun(2), Texts.LongestRun(9) });
            texts.AddRange(((Tip[])Enum.GetValues(typeof(Tip))).Select(Texts.Say));
            return texts;
        }

        [Test]
        public void TheTextsOfSkillsHaveTheNumbersOfTheRules([Values] Language language)
        {
            Texts.Language = language;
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
            Texts.Language = Language.Turkish;
            Assert.That(Texts.Effect(SkillId.AnyCard, 0), Does.Contain("çekince biter"));
            Assert.That(Texts.Effect(SkillId.Headbutt, 0), Does.Contain("kilitli olmayan").IgnoreCase);
            Assert.That(Texts.Effect(SkillId.Vaccine, 3), Does.Contain("hasar yazmayan ilk"), "hits before it change nothing");
            Assert.That(Texts.Effect(SkillId.ForkInTheSocket, 1), Does.Contain("uydur"), "it is done to the card");
            Assert.That(Texts.Effect(SkillId.ShockingDoorHandle, 1), Does.Contain("uydur"));
        }

        [Test]
        public void TheTextsOfEnemyCardsHaveTheNumbersOfTheRules([Values] Language language)
        {
            Texts.Language = language;
            string damage = language == Language.English ? "damage" : "hasar";
            foreach (EnemyCard card in Cards)
            {
                string text = Texts.Effect(card, 0);
                if (card.Amount > 0)
                    Assert.That(text, Does.Contain(card.Amount.ToString()), card.Id);
                if (card.Damage > 0)
                {
                    Assert.That(text, Does.Contain($"{card.Damage} {damage}"), card.Id);
                    Assert.That(Texts.Effect(card, 2), Does.Contain($"{card.Damage + 2} {damage}"), card.Id);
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
        public void EveryTextFitsItsPlace([Values] Language language)
        {
            Texts.Language = language;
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
        public void TheHourglassHangsBetweenTheTextAndTheColumns([Values] Language language)
        {
            Texts.Language = language;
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

using System;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public class ShopScreenTests : MenuTest
    {
        private ShopScreen Shop => (ShopScreen)Flow.Current;
        private string[] Skills => Flow.Run.Skills.Select(Texts.Name).ToArray();

        [Test]
        public void ATapTellsAndAnotherOneBuys()
        {
            Open(20);
            Thing thing = Shop.Goods[1].Thing.Value;
            Assert.That(IsThere("Buy"), Is.False);
            Tap("Good 1");
            Assert.That(Words("Words"), Is.EqualTo($"{thing.Name} {thing.Effect(Flow.Run)}"));
            Assert.That((Words("Buy"), Words("After")), Is.EqualTo(("Buy 8", "After that you have 12 gold.")));
            Tap("Buy");
            Assert.That(Flow.Run.Gold, Is.EqualTo(12));
            Assert.That(Skills, Does.Contain(thing.Name));
            Assert.That(Words("Words"), Does.StartWith("Sold! It is ready for the next fight."));
            Assert.That((IsThere("Good 1"), IsThere("Buy")), Is.EqualTo((false, false)), "a gap");
            Assert.That(Shop.Goods.Count(good => good.IsShown), Is.EqualTo(7), "nothing else has moved up");
        }

        [Test]
        public void ADoubleTapDoesNotBuy([Values(0, 2, 5)] int good)
        {
            Open(20);
            Tap(Place("Good " + good));
            Flow.Tick(.1f);
            Tap(Place("Buy"));
            Assert.That(Flow.Run.Gold, Is.EqualTo(20));
            Wait();
            Tap("Buy");
            Assert.That(Flow.Run.Gold, Is.LessThan(20), "a tap on purpose");
        }

        [Test]
        public void ASecondTapThatIsHeldDoesNotBuyEither()
        {
            Open(20);
            Tap(Place("Good 0"));
            Flow.Tick(.2f);
            Flow.Current.Press(Place("Buy"));
            Wait(.3f);
            Flow.Current.Release(Place("Buy"));
            Assert.That(Flow.Run.Gold, Is.EqualTo(20));
        }

        [Test]
        public void ThePriceBelongsToTheThing([Values(1, 6)] int good)
        {
            Open(20);
            SpriteRenderer price = Object.FindObjectsByType<SpriteRenderer>()
                .Where(label => label.name == "Price").OrderBy(label => Vector2.Distance(label.transform.position, Place("Good " + good))).First();
            Tap(new Vector2(price.bounds.center.x, price.bounds.min.y + 2));
            Assert.That(Words("Words"), Does.StartWith(Shop.Goods[good].Thing.Value.Name));
        }

        [Test]
        public void TheFrameLiesBehindTheButton([Values(0, 4)] int good)
        {
            Open(20);
            Tap("Good " + good);
            Assert.That(Look("Buy").Find("Box").GetComponent<SpriteRenderer>().sortingOrder, Is.GreaterThan(Look("Good " + good).Find("Frame").GetComponent<SpriteRenderer>().sortingOrder));
        }

        [Test]
        public void ADoubleTapOnBuyBuysOnce()
        {
            Open(50);
            Tap("Good 0");
            Vector2 buy = Place("Buy");
            Tap(buy);
            Flow.Tick(.1f);
            Tap(buy);
            Wait();
            Tap(buy);
            Assert.That(Flow.Run.Gold, Is.EqualTo(42));
        }

        [Test]
        public void WhatIsTooExpensiveCanOnlyBeRead()
        {
            Open(5);
            Tap("Good 0");
            Assert.That(Words("Words"), Does.StartWith(Shop.Goods[0].Thing.Value.Name));
            Assert.That(Words("After"), Is.EqualTo("You need 3 more gold."));
            Tap("Buy");
            Assert.That((Flow.Run.Gold, IsThere("Good 0")), Is.EqualTo((5, true)));
        }

        [Test]
        public void AFreeSlotLightsUpWhileThereIsRoom()
        {
            Open(60);
            Tap("Good 0");
            Assert.That(Marked(), Is.EqualTo(new[] { 4 }), "the first free skill slot");
            Tap("Good 4");
            Assert.That(Marked(), Is.EqualTo(new[] { Run.SkillSlots }), "the first free item slot");
            Tap("Buy");
            Assert.That(Marked(), Is.Empty);
        }

        [Test]
        public void WithoutAFreeSlotItGoesIntoTheBag()
        {
            Open(60);
            foreach (string good in new[] { "Good 0", "Good 1", "Good 2" })
            {
                Tap(good);
                Tap("Buy");
            }
            Assert.That(Words("Words"), Does.Contain("in the bag, no slot was free"));
            Assert.That(Flow.Run.SkillBag.Count, Is.EqualTo(1));
        }

        [Test]
        public void LeavingAndComingBackKeepsTheGaps()
        {
            Open(60);
            Tap("Good 0");
            Tap("Buy");
            Tap("Skills");
            Tap("Shop");
            Assert.That((IsThere("Good 0"), IsThere("Good 1")), Is.EqualTo((false, true)));
        }

        [Test]
        public void ANewShopIsAnnouncedUntilItIsVisited()
        {
            Open(5, isOpen: false);
            Assert.That(IsThere("New"));
            Tap("Skills");
            Tap("Done");
            Assert.That(IsThere("New"));
            Tap("Shop");
            Tap("Done");
            Assert.That(IsThere("New"), Is.False);
            Tap("Fight");
            End(Outcome.Won);
            Tap(new Vector2(0, 300));
            Wait();
            Assert.That(IsThere("New"));
        }

        [Test]
        public void AnOwnThingLeadsToItsPage()
        {
            Open(60);
            Tap("Own 2");
            Assert.That(Words("Title"), Is.EqualTo("Skills"));
            Assert.That(Words("About"), Does.StartWith("Plaster"));
        }

        [Test]
        public void AnEmptyShopStillHasItsKeeper()
        {
            var run = new Run(HeroClass.Warrior, Element.Poison, 1);
            foreach (SkillDefinition skill in Core.Skills.All.Where(skill => skill.Kind != SkillKind.Class && !run.Skills.Contains(skill.Id)))
                run.Add(skill.Id);
            foreach (ItemId item in Enum.GetValues(typeof(ItemId)))
                run.Add(item);
            Open(20, run);
            Assert.That(Shop.Goods.Any(good => good.IsShown), Is.False);
            AssertThatEverythingFits("empty");
        }

        [Test]
        public void EveryWordOfTheShopkeeperFits([Values(Stage.MinHeight, 760)] float height, [Values] Language language)
        {
            Phone = language;
            Start(null, height);
            foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass)))
            {
                foreach (Element element in new[] { Element.Poison, Element.Electricity })
                {
                    for (uint seed = 0; seed < 6; seed++)
                    {
                        Open(seed % 2 == 0 ? 80 : 0, new Run(hero, element, seed));
                        AssertThatEverythingFits("joke", height);
                        for (int i = 0; i < Shop.Goods.Count; i++)
                        {
                            Tap(Place("Good " + i));
                            AssertThatEverythingFits(Shop.Goods[i].Thing.Value.Name, height);
                            if (seed != 0)
                                continue;
                            Flow.Tick(ShopScreen.BuyTime);
                            Tap(Place("Buy"));
                            AssertThatEverythingFits("sold", height);
                        }
                    }
                }
            }
        }

        private int[] Marked() => Enumerable.Range(0, Shop.Slots.Count).Where(i => Shop.Slots[i].IsMarked).ToArray();

        private void Open(int gold, Run run = null, bool isOpen = true)
        {
            run ??= new Run(HeroClass.Warrior, Element.Poison, 1);
            Flow.Play(run);
            End(Outcome.Won);
            run.Gold = gold;
            Tap(new Vector2(0, 300));
            Wait();
            if (isOpen)
                Tap("Shop");
        }
    }
}

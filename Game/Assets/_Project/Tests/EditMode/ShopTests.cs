using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ShopTests
    {
        private static Run RunWith(int gold, uint seed = 1, Element element = Element.Poison) =>
            new Run(HeroClass.Warrior, element, seed) { Gold = gold };

        [Test]
        public void TheShopOffersOneSkillOfEveryTypeAndFourItems()
        {
            for (uint seed = 0; seed < 200; seed++)
            {
                Run run = RunWith(0, seed);
                run.Add(ItemId.LastToiletRoll);
                Shop shop = run.OpenShop();
                Assert.That(shop.Skills.Select(id => Skills.Get(id).Type), Is.EqualTo(new[] { CardType.Sword, CardType.Staff, CardType.Heart, CardType.Mask }));
                Assert.That(shop.Skills.Any(id => run.Skills.Contains(id) || Skills.Get(id).Kind == SkillKind.Class), Is.False);
                Assert.That(shop.Items, Has.Count.EqualTo(4).And.Unique.And.No.Member(ItemId.LastToiletRoll));
            }
        }

        [Test]
        public void OneSkillHasTheHerosElementWhileAnyIsLeft([Values(Element.Poison, Element.Electricity)] Element element)
        {
            for (uint seed = 0; seed < 200; seed++)
            {
                Run run = RunWith(0, seed, element);
                foreach (SkillDefinition skill in Skills.All.Where(s => s.Element == element).Skip(1))
                    run.Add(skill.Id); // one is left
                Assert.That(run.OpenShop().Skills.Count(id => Skills.Get(id).Element == element), Is.EqualTo(1));
            }
        }

        [Test]
        public void LeavingAndComingBackIsNoFreeReroll()
        {
            Run run = RunWith(8);
            Shop shop = run.OpenShop();
            shop.Buy(shop.Skills[0]);
            Assert.That(run.OpenShop(), Is.SameAs(shop));
            run.StartFight().DestroyRandom(100);
            Assert.That(run.OpenShop(), Is.Not.SameAs(shop), "after the next fight");
        }

        [Test]
        public void AnEmptyTypeLeavesAGap()
        {
            Run run = RunWith(0);
            foreach (SkillDefinition skill in Skills.All.Where(s => s.Type == CardType.Sword && s.Kind != SkillKind.Class))
                run.Add(skill.Id);
            Assert.That(run.OpenShop().Skills.Select(id => Skills.Get(id).Type), Is.EqualTo(new[] { CardType.Staff, CardType.Heart, CardType.Mask }));
        }

        [Test]
        public void WhoeverOwnsEverythingFindsAnEmptyShop()
        {
            Run run = RunWith(10);
            foreach (SkillDefinition skill in Skills.All.Where(s => s.Kind != SkillKind.Class && !run.Skills.Contains(s.Id)))
                run.Add(skill.Id);
            foreach (ItemId item in System.Enum.GetValues(typeof(ItemId)))
                run.Add(item);
            Shop shop = run.OpenShop();
            Assert.That((shop.Skills.Count, shop.Items.Count), Is.EqualTo((0, 0)));
            Assert.That(shop.Reroll(), Is.False, "gold for nothing");
            Assert.That(run.Gold, Is.EqualTo(10));
        }

        [Test]
        public void BoughtSkillsFillSlotsThenTheBag()
        {
            Run run = RunWith(24);
            Shop shop = run.OpenShop();
            SkillId[] offer = shop.Skills.ToArray();
            for (int i = 0; i < 3; i++)
                Assert.That(shop.Buy(offer[i]), Is.True);
            Assert.That(run.Skills.Skip(4), Is.EqualTo(offer.Take(2)));
            Assert.That(run.SkillBag, Is.EqualTo(offer.Skip(2).Take(1)));
            Assert.That((run.Gold, shop.Skills.Count), Is.EqualTo((0, 1)));
        }

        [Test]
        public void ItemsCostSixAndRerollingTwo()
        {
            Run run = RunWith(8);
            Shop shop = run.OpenShop();
            ItemId item = shop.Items[0];
            Assert.That(shop.Buy(item) && shop.Reroll(), Is.True);
            Assert.That(run.Gold, Is.Zero);
            Assert.That(run.Items, Is.EqualTo(new[] { item }));
            Assert.That(shop.Items, Has.Count.EqualTo(4).And.No.Member(item));
        }

        [Test]
        public void NothingIsBoughtWithoutGold()
        {
            Run run = RunWith(1);
            Shop shop = run.OpenShop();
            SkillId[] skills = shop.Skills.ToArray();
            Assert.That(shop.Buy(skills[0]) || shop.Buy(shop.Items[0]) || shop.Reroll(), Is.False);
            Assert.That(run.Gold, Is.EqualTo(1));
            Assert.That(shop.Skills, Is.EqualTo(skills));
        }

        [Test]
        public void NothingIsBoughtDuringAFight()
        {
            Run run = RunWith(100);
            Shop shop = run.OpenShop();
            run.StartFight();
            Assert.That(shop.Buy(shop.Skills[0]) || shop.Buy(shop.Items[0]) || shop.Reroll(), Is.False);
        }

        [Test]
        public void WhatIsNotOfferedCannotBeBought()
        {
            Run run = RunWith(100);
            Shop shop = run.OpenShop();
            SkillId skill = shop.Skills[0];
            Assert.That(shop.Buy(SkillId.AnyCard), Is.False);
            Assert.That(shop.Buy(skill), Is.True);
            Assert.That(shop.Buy(skill), Is.False, "only once");
            Assert.That(run.Gold, Is.EqualTo(92));
        }
    }
}

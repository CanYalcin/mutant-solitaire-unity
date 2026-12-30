using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The shopkeeper tells what the picked thing does, its price turns into the button that buys it.</summary>
    internal sealed class ShopScreen : PageScreen
    {
        /// <summary>The price has just become the button. The second tap of a double tap must not buy.</summary>
        public const float BuyTime = .35f;

        private const int k_Places = 4; // on each shelf
        private const float k_ShelfScale = .5f;
        private const float k_PriceBelow = 20;
        private static readonly Color s_Wood = new Color32(0x8a, 0x5a, 0x34, 0xff);
        private static readonly Color s_Price = new Color32(0xff, 0xd3, 0x4d, 0xff);

        private readonly Action<Thing> m_Look;
        private readonly SpriteRenderer m_Keeper;
        private readonly SpriteRenderer m_Counter;
        private readonly SpriteRenderer[] m_Shelves = new SpriteRenderer[2];
        private readonly BoxView m_Words;
        private readonly SpriteRenderer m_Tail;
        private readonly ThingView[] m_Goods = new ThingView[2 * k_Places];
        private readonly PriceTag[] m_Prices = new PriceTag[2 * k_Places];
        private readonly ButtonView m_Buy;
        private readonly TextMeshPro m_After;
        private readonly TextMeshPro m_Yours;
        private readonly ThingView[] m_Slots = new ThingView[Run.SkillSlots + Run.ItemSlots];
        private readonly Thing?[] m_Offer = new Thing?[2 * k_Places]; // what is sold leaves a gap
        private Shop m_Shop;
        private bool m_HasSold; // and nothing has been picked since
        private bool m_HadSlot; // for what was sold last
        private int m_Joke = -1;
        private float m_PickAge;
        private bool m_CanBuy;

        /// <param name="look">Shows one of the player's own things on its page.</param>
        public ShopScreen(Painter painter, Feedback feedback, Action<Page> open, Action done, Action settings, Action<Thing> look) : base(painter, feedback, Page.Shop, open, done, settings)
        {
            m_Look = look;
            m_Keeper = painter.Picture("Shopkeeper", painter.Art.Shopkeeper, Order.Enemy);
            m_Counter = CreateShelf("Counter");
            m_Words = new BoxView(painter, "Words", 18, 14, isCentered: false);
            m_Tail = painter.Picture("Tail", painter.Art.BubbleTail, Order.Panel + 1);
            for (int i = 0; i < m_Shelves.Length; i++)
                m_Shelves[i] = CreateShelf("Shelf");
            for (int i = 0; i < m_Goods.Length; i++)
            {
                int place = i;
                m_Goods[i] = Add(new ThingView(painter, "Good " + i, i < k_Places, () => Pick(place)));
                m_Prices[i] = new PriceTag(painter);
            }
            for (int i = 0; i < m_Slots.Length; i++)
            {
                int slot = i;
                m_Slots[i] = Add(new ThingView(painter, "Own " + i, i < Run.SkillSlots, () => m_Look(m_Slots[slot].Thing.Value)));
            }
            m_Buy = Add(new ButtonView(painter, "Buy", ButtonView.Good, 17, "", BuyPicked, painter.Art.Coin, Order.Mark + 2) { Sound = null }); // over the frame
            m_Buy.TextAt(new Vector2(-10, 0)).PictureAt(new Vector2(25, 0), .85f);
            m_After = Label("After", "");
            m_Yours = Label("Yours", Texts.Yours);
        }

        internal IReadOnlyList<ThingView> Goods => m_Goods;
        internal IReadOnlyList<ThingView> Slots => m_Slots;

        public override void Enter(Run run, Thing? picked)
        {
            base.Enter(run, picked);
            m_HasSold = false;
            m_Joke++;
            Shop shop = run.OpenShop();
            if (shop == m_Shop)
                return;
            m_Shop = shop;
            for (int i = 0; i < k_Places; i++)
            {
                m_Offer[i] = i < shop.Skills.Count ? new Thing(shop.Skills[i]) : null;
                m_Offer[k_Places + i] = i < shop.Items.Count ? new Thing(shop.Items[i]) : null;
            }
        }

        public override void Tick(float seconds)
        {
            base.Tick(seconds);
            m_PickAge += seconds;
        }

        public override void Press(Vector2 point)
        {
            m_CanBuy = m_PickAge >= BuyTime; // however long the finger stays then
            base.Press(point);
        }

        protected override void Draw()
        {
            base.Draw();
            m_Keeper.transform.localScale = Vector3.one * (128 / m_Keeper.sprite.bounds.size.x);
            m_Keeper.transform.localPosition = Place(1, 2, 46, 128, 114.7f).center;
            Put(m_Counter, Place(1, -10, 158, 370, 14));
            DrawWords();
            m_Buy.IsShown = false;
            for (int i = 0; i < m_Goods.Length; i++)
                DrawGood(i);
            for (int i = 0; i < m_Shelves.Length; i++)
                Put(m_Shelves[i], Place(.6f, 8, i == 0 ? 260 : 364, 334, 10));
            m_After.enabled = Picked.HasValue;
            m_After.transform.localPosition = Place(.5f, 175, 402, 0, 22).center;
            if (Picked.HasValue)
                m_After.text = Texts.After(Run.Gold - Picked.Value.Price);
            m_Yours.alignment = TextAlignmentOptions.Left;
            Rect yours = Place(.3f, 12, 442, 326, 22);
            m_Yours.rectTransform.sizeDelta = yours.size;
            m_Yours.transform.localPosition = yours.center;
            for (int i = 0; i < m_Slots.Length; i++)
                DrawSlot(i);
        }

        private void DrawWords()
        {
            Rect area = Place(1, 134, 46, 208, 108);
            if (Picked.HasValue)
                m_Words.Show(area, Picked.Value.Name, Picked.Value.Effect(Run));
            else if (m_HasSold)
                m_Words.Show(area, Texts.Sold, Texts.WhereItIs(m_HadSlot) + " " + Texts.Joke(m_Joke));
            else
                m_Words.Show(area, Texts.Joke(m_Joke), Texts.TapToSee);
            m_Tail.transform.localPosition = new Vector2(area.xMin - 5, area.center.y + 6);
        }

        private void DrawGood(int place)
        {
            Thing? thing = m_Offer[place];
            bool isThere = thing.HasValue && (thing.Value.IsSkill ? m_Shop.Skills.Contains(thing.Value.Skill) : m_Shop.Items.Contains(thing.Value.Item));
            bool isPicked = isThere && thing.Equals(Picked);
            m_Goods[place].IsShown = isThere;
            m_Prices[place].IsShown = isThere && !isPicked;
            if (!isThere)
                return;
            bool isSkill = thing.Value.IsSkill;
            float x = 46 + place % k_Places * 86;
            float bottom = isSkill ? 260 : 364;
            float width = 58;
            float height = isSkill ? 76 : 58;
            bool canPay = Run.Gold >= thing.Value.Price;
            m_Goods[place].Show(thing, Place(.6f, x - width / 2, bottom - height, width, height), isPicked, !canPay, k_PriceBelow);
            m_Prices[place].Show(thing.Value.Price, Place(.6f, x - 20, bottom + k_PriceBelow - 22, 40, 22).center);
            if (!isPicked)
                return;
            m_Buy.IsShown = true;
            m_Buy.Text = Texts.Buy(thing.Value.Price);
            m_Buy.Color = canPay ? ButtonView.Good : ButtonView.Off;
            m_Buy.Place(Place(.6f, x - 41, bottom - 5, 82, 38));
        }

        private void DrawSlot(int slot)
        {
            bool isSkill = slot < Run.SkillSlots;
            int index = isSkill ? slot : slot - Run.SkillSlots;
            Thing? thing = Thing.InSlot(Run, isSkill, index);
            // there is still room for the picked thing; a skill then goes to its place in the row
            bool isNext = !thing.HasValue && Picked.HasValue && Picked.Value.IsSkill == isSkill && (index == 0 || Thing.InSlot(Run, isSkill, index - 1).HasValue);
            m_Slots[slot].Show(thing, Place(.3f, 8 + slot * 33 + (isSkill ? 0 : 6), 466, 31, isSkill ? 40.5f : 31), isNext);
        }

        private void Pick(int place)
        {
            if (!m_Offer[place].Equals(Picked))
                m_PickAge = 0;
            Picked = m_Offer[place];
            Draw();
        }

        private void BuyPicked()
        {
            if (!m_CanBuy)
                return;
            Thing thing = Picked.Value;
            m_HadSlot = Thing.HasFreeSlot(Run, thing.IsSkill);
            bool isSold = thing.Buy(m_Shop);
            Feedback.Play(isSold ? Sound.Gold : Sound.No);
            if (!isSold)
                return;
            m_HasSold = true;
            m_Joke++;
            Picked = null;
            Draw();
            foreach (ThingView slot in m_Slots)
            {
                if (thing.Equals(slot.Thing))
                    slot.Hop();
            }
        }

        private SpriteRenderer CreateShelf(string name)
        {
            SpriteRenderer shelf = Painter.Box(name, Painter.Art.Tag, Order.Panel);
            shelf.color = s_Wood;
            shelf.transform.localScale = Vector3.one * k_ShelfScale;
            return shelf;
        }

        private static void Put(SpriteRenderer shelf, Rect area)
        {
            shelf.size = area.size / k_ShelfScale;
            shelf.transform.localPosition = area.center;
        }

        private sealed class PriceTag
        {
            private readonly SpriteRenderer m_Label;
            private readonly NumberView m_Price;

            public PriceTag(Painter painter)
            {
                m_Label = painter.Box("Price", painter.Art.Tag, Order.Mark);
                m_Label.color = s_Price;
                m_Label.size = new Vector2(40, 22);
                Transform coin = painter.Picture("Coin", painter.Art.Coin, Order.Mark + 1, m_Label.transform).transform;
                coin.localPosition = new Vector2(-8.5f, 0);
                coin.localScale = Vector3.one * .7f;
                m_Price = painter.Number("Number", 13.5f, m_Label.transform);
                m_Price.Text.transform.localPosition = new Vector2(8, 0);
            }

            public bool IsShown { set => m_Label.gameObject.SetActive(value); }

            public void Show(int price, Vector2 place)
            {
                m_Label.transform.localPosition = place;
                m_Price.Show(price);
            }
        }
    }
}

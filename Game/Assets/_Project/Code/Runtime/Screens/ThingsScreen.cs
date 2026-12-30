using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>All skills or all items of the run: what comes along above, what stays in the bag below, the words between.</summary>
    internal sealed class ThingsScreen : PageScreen
    {
        private const int k_Row = 6;
        private static readonly Vector2 s_ButtonRoom = new Vector2(130, 41);

        private readonly bool m_IsSkill;
        private readonly ThingView[] m_Slots;
        private readonly ThingView[] m_Bag;
        private readonly BoxView m_Box;
        private readonly ButtonView m_Move;
        private readonly TextMeshPro m_SlotsLabel;
        private readonly TextMeshPro m_BagLabel;
        private readonly TextMeshPro m_Nothing;
        private bool m_IsSwapping; // the next tap on a slot tells what goes out
        private bool m_HasSwapped; // with the last tap

        public ThingsScreen(Painter painter, Feedback feedback, Page page, Action<Page> open, Action done, Action settings) : base(painter, feedback, page, open, done, settings)
        {
            m_IsSkill = page == Page.Skills;
            m_Slots = new ThingView[Thing.SlotCount(m_IsSkill)];
            for (int i = 0; i < m_Slots.Length; i++)
            {
                int slot = i;
                m_Slots[i] = Add(new ThingView(painter, "Slot " + i, m_IsSkill, () => TapSlot(slot)) { DoubleTapped = MoveTapped });
            }
            // a run can own every skill but the one of the other class, and all of it can be put away
            m_Bag = new ThingView[m_IsSkill ? Skills.All.Count - 1 : Enum.GetValues(typeof(ItemId)).Length];
            for (int i = 0; i < m_Bag.Length; i++)
            {
                int place = i;
                m_Bag[i] = Add(new ThingView(painter, "Bag " + i, m_IsSkill, () => Pick(m_Bag[place].Thing)) { DoubleTapped = MoveTapped });
            }
            m_Box = new BoxView(painter, "About", 18, 14, isCentered: false);
            m_Move = Add(new ButtonView(painter, "Move", ButtonView.Good, 16, "", MovePicked, painter.Art.Arrow, Order.Mark));
            m_SlotsLabel = Label("Slots", Texts.InTheNextFight);
            m_BagLabel = Label("Bag", Texts.InTheBag);
            m_Nothing = Label("Nothing", Texts.NothingYet);
        }

        internal IReadOnlyList<ThingView> Slots => m_Slots;

        public override void Enter(Run run, Thing? picked)
        {
            base.Enter(run, picked);
            m_IsSwapping = false;
        }

        protected override void Draw()
        {
            base.Draw();
            Put(m_SlotsLabel, Place(1, 12, 48, 326, 22));
            float height = m_IsSkill ? 68 : 57;
            for (int i = 0; i < m_Slots.Length; i++)
            {
                Rect area = m_IsSkill ? Place(1, 8 + i * 56.5f, 72, 52, height) : Place(1, 28 + i * 78, 72, 57, height);
                Thing? thing = Thing.InSlot(Run, m_IsSkill, i);
                m_Slots[i].Show(thing, area, m_IsSwapping || thing.HasValue && thing.Equals(Picked));
            }
            float y = 72 + height + 12;
            DrawBox(y);
            y += 110;
            Put(m_BagLabel, Place(1, 12, y, 326, 22));
            m_Nothing.enabled = !Thing.InBag(Run, m_IsSkill, 0).HasValue;
            Put(m_Nothing, Place(1, 12, y + 24, 326, 22));
            for (int i = 0; i < m_Bag.Length; i++)
            {
                Thing? thing = Thing.InBag(Run, m_IsSkill, i);
                m_Bag[i].IsShown = thing.HasValue;
                if (thing.HasValue)
                    m_Bag[i].Show(thing, Place(1, 8 + i % k_Row * 56.5f, y + 26 + i / k_Row * 76, 52, m_IsSkill ? 68 : 52), thing.Equals(Picked));
            }
        }

        private void DrawBox(float y)
        {
            Rect box = Place(1, 8, y, 334, 100);
            m_Move.IsShown = Picked.HasValue;
            if (!Picked.HasValue)
            {
                m_Box.Show(box, m_IsSkill ? Texts.YourSkills : Texts.YourItems, Texts.OnlySlotsWork);
                return;
            }
            bool isWorn = IsWorn(Picked.Value);
            bool needsSwap = !isWorn && !Thing.HasFreeSlot(Run, m_IsSkill);
            m_Box.Show(box, Picked.Value.Name, m_IsSwapping ? Texts.WhichGoesOut : Picked.Value.Effect(Run), s_ButtonRoom);
            m_Move.Place(Place(1, 206, y + 8, 128, 37));
            m_Move.Text = m_IsSwapping ? Texts.Cancel : needsSwap ? Texts.Swap : isWorn ? Texts.PutAway : Texts.TakeAlong;
            m_Move.Color = m_IsSwapping ? ButtonView.Quiet : isWorn ? ButtonView.Main : ButtonView.Good;
            m_Move.TextAt(new Vector2(m_IsSwapping ? 0 : -9, 0)).PictureAt(new Vector2(50, 0), m_IsSwapping ? 0 : .5f, isWorn ? -90 : 90);
        }

        private bool IsWorn(Thing thing)
        {
            for (int i = 0; i < m_Slots.Length; i++)
            {
                if (thing.Equals(Thing.InSlot(Run, m_IsSkill, i)))
                    return true;
            }
            return false;
        }

        private void Pick(Thing? thing)
        {
            Picked = thing;
            m_IsSwapping = m_HasSwapped = false;
            Draw();
        }

        private void TapSlot(int slot)
        {
            Thing worn = m_Slots[slot].Thing.Value;
            if (!m_IsSwapping)
            {
                Pick(worn);
                return;
            }
            worn.SwapFor(Picked.Value, Run);
            Pick(Picked);
            m_HasSwapped = true;
            HopPicked();
        }

        /// <summary>The second tap on a thing moves it, but it never throws something else out.</summary>
        private void MoveTapped()
        {
            if (!m_HasSwapped && (IsWorn(Picked.Value) || Thing.HasFreeSlot(Run, m_IsSkill)))
                MovePicked();
        }

        private void MovePicked()
        {
            Thing thing = Picked.Value;
            if (m_IsSwapping || !IsWorn(thing) && !Thing.HasFreeSlot(Run, m_IsSkill))
            {
                m_IsSwapping = !m_IsSwapping;
                Draw();
                return;
            }
            thing.Toggle(Run);
            Draw();
            HopPicked();
        }

        /// <summary>It may lie in another place now, so the eye needs help.</summary>
        private void HopPicked()
        {
            foreach (ThingView view in IsWorn(Picked.Value) ? m_Slots : m_Bag)
            {
                if (view.IsMarked)
                    view.Hop();
            }
        }

        private static void Put(TextMeshPro label, Rect area)
        {
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.sizeDelta = area.size;
            label.transform.localPosition = area.center;
        }
    }
}

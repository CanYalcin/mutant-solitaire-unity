using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Every picture of the game by what it shows. Filled by the menu Game/Collect Art.</summary>
    public sealed class ArtSet : ScriptableObject
    {
        public const int Moods = 3;

        [Header("By type and rank")]
        [SerializeField] private Sprite[] m_Cards;
        [SerializeField] private Sprite[] m_AnyCards;
        [Header("By type")]
        [SerializeField] private Sprite[] m_Symbols;
        [SerializeField] private Sprite[] m_WhiteSymbols;
        [SerializeField] private Sprite[] m_SkillFrames;
        [Header("By id")]
        [SerializeField] private Sprite[] m_Skills;
        [SerializeField] private Sprite[] m_Items;
        [SerializeField] private Sprite[] m_Actions;
        [SerializeField] private Sprite[] m_Enemies;
        [SerializeField] private Sprite[] m_Elements;
        [SerializeField] private Sprite[] m_ElementsOff;
        [Header("By hero class")]
        [SerializeField] private Sprite[] m_HeroBacks;
        [SerializeField] private Sprite[] m_Heroes;
        [Header("Menus")]
        [SerializeField] private Sprite m_Shopkeeper;
        [SerializeField] private Sprite m_ShopTab;
        [SerializeField] private Sprite m_SkillsTab;
        [SerializeField] private Sprite m_ItemEmpty;
        [SerializeField] private Sprite m_Picked;
        [SerializeField] private Sprite m_Tag;
        [SerializeField] private Sprite m_Arrow;
        [SerializeField] private Sprite m_Gear;
        [SerializeField] private Sprite m_Sound;
        [SerializeField] private Sprite m_Vibration;
        [SerializeField] private Sprite m_Licences;
        [SerializeField] private Sprite m_Credits;
        [Header("Single")]
        [SerializeField] private Sprite m_EnemyBack;
        [SerializeField] private Sprite m_ActionFront;
        [SerializeField] private Sprite m_ActionBack;
        [SerializeField] private Sprite m_Target;
        [SerializeField] private Sprite m_Lock;
        [SerializeField] private Sprite m_Key;
        [SerializeField] private Sprite m_SkillEmpty;
        [SerializeField] private Sprite m_Heart;
        [SerializeField] private Sprite m_Shield;
        [SerializeField] private Sprite m_Clock;
        [SerializeField] private Sprite m_Pill;
        [SerializeField] private Sprite m_Bubble;
        [SerializeField] private Sprite m_BubbleTail;
        [SerializeField] private Sprite m_ElementRing;
        [SerializeField] private Sprite m_ElementQuarter;
        [SerializeField] private Sprite m_Badge;
        [SerializeField] private Sprite m_Coin;
        [SerializeField] private Sprite m_Fist;
        [SerializeField] private Sprite m_Background;
        [SerializeField] private Material m_PictureMaterial;
        [SerializeField] private Material m_OutlinedFont;
        [SerializeField] private TextAsset m_FontLicence;

        public Sprite EnemyBack => m_EnemyBack;

        /// <summary>The empty front of a small card of the enemy.</summary>
        public Sprite ActionFront => m_ActionFront;

        public Sprite ActionBack => m_ActionBack;

        /// <summary>The frame around a card that a skill can pick.</summary>
        public Sprite Target => m_Target;

        public Sprite Lock => m_Lock;
        public Sprite Key => m_Key;
        public Sprite SkillEmpty => m_SkillEmpty;
        public Sprite Heart => m_Heart;
        public Sprite Shield => m_Shield;
        public Sprite Clock => m_Clock;
        public Sprite Pill => m_Pill;
        public Sprite Bubble => m_Bubble;

        /// <summary>Points to the left.</summary>
        public Sprite BubbleTail => m_BubbleTail;

        public Sprite ElementRing => m_ElementRing;

        /// <summary>The upper right part of the ring.</summary>
        public Sprite ElementQuarter => m_ElementQuarter;

        public Sprite Badge => m_Badge;
        public Sprite Coin => m_Coin;

        /// <summary>Comes from above.</summary>
        public Sprite Fist => m_Fist;

        public Sprite Background => m_Background;

        public Sprite Shopkeeper => m_Shopkeeper;
        public Sprite ShopTab => m_ShopTab;
        public Sprite SkillsTab => m_SkillsTab;
        public Sprite ItemEmpty => m_ItemEmpty;

        /// <summary>The frame around what the player has picked.</summary>
        public Sprite Picked => m_Picked;

        /// <summary>A small label, for prices.</summary>
        public Sprite Tag => m_Tag;

        /// <summary>Points to the right.</summary>
        public Sprite Arrow => m_Arrow;

        public Sprite Gear => m_Gear;
        public Sprite Sound => m_Sound;
        public Sprite Vibration => m_Vibration;
        public Sprite Licences => m_Licences;
        public Sprite Credits => m_Credits;

        /// <summary>Unlit and without the SRP Batcher, so Unity joins all pictures into a few draw calls.</summary>
        public Material PictureMaterial => m_PictureMaterial;

        /// <summary>The bold font in any colour with a dark outline.</summary>
        public Material OutlinedFont => m_OutlinedFont;

        /// <summary>It has to come with the font.</summary>
        public string FontLicence => m_FontLicence.text;

        public Sprite Face(CardType type, int rank) => m_Cards[(int)type * Ranks.Count + rank];

        /// <summary>With a question mark for its number.</summary>
        public Sprite AnyFace(CardType type) => m_AnyCards[(int)type];

        public Sprite Symbol(CardType type) => m_Symbols[(int)type];

        public Sprite WhiteSymbol(CardType type) => m_WhiteSymbols[(int)type];

        public Sprite SkillFrame(CardType type) => m_SkillFrames[(int)type];

        public Sprite Skill(SkillId id) => m_Skills[(int)id];

        public Sprite Item(ItemId id) => m_Items[(int)id];

        /// <summary>What the card of the enemy shows, without its frame.</summary>
        public Sprite Action(EnemyCard card)
        {
            for (int i = 0; i < Enemies.CardIds.Count; i++)
            {
                if (Enemies.CardIds[i] == card.Id)
                    return m_Actions[i];
            }
            throw new ArgumentOutOfRangeException(nameof(card), card.Id, null);
        }

        /// <summary>Mood 0 is normal, 1 laughs, 2 cries.</summary>
        public Sprite Enemy(EnemyId id, int mood) => m_Enemies[(int)id * Moods + mood];

        public Sprite Element(Element element, bool isCharged) => (isCharged ? m_Elements : m_ElementsOff)[(int)element - 1];

        public Sprite HeroBack(HeroClass hero) => m_HeroBacks[(int)hero];

        public Sprite Hero(HeroClass hero) => m_Heroes[(int)hero];
    }
}

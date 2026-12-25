using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Makes the pictures and texts of the table.</summary>
    internal sealed class Painter
    {
        private static readonly Color s_Ink = new Color32(0x2a, 0x20, 0x36, 0xff);

        private readonly TMP_FontAsset m_Bold;
        private readonly TMP_FontAsset m_Normal;
        private readonly Transform m_Root;

        public Painter(ArtSet art, TMP_FontAsset bold, TMP_FontAsset normal, Transform root)
        {
            Art = art;
            m_Bold = bold;
            m_Normal = normal;
            m_Root = root;
        }

        public ArtSet Art { get; }

        public Transform Group(string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(m_Root, false);
            return group;
        }

        public SpriteRenderer Picture(string name, Sprite sprite, int order, Transform parent = null)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent != null ? parent : m_Root, false);
            renderer.sharedMaterial = Art.PictureMaterial;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        public TextMeshPro Text(string name, float size, int order, Transform parent = null, bool isBold = true)
        {
            var text = new GameObject(name).AddComponent<TextMeshPro>();
            text.transform.SetParent(parent != null ? parent : m_Root, false);
            text.isOrthographic = true; // the size is in units then
            text.font = isBold ? m_Bold : m_Normal;
            text.fontSize = size;
            text.color = s_Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            text.sortingOrder = order;
            return text;
        }

        public NumberView Number(string name, float size, Transform parent) => new NumberView(Text(name, size, Order.Text, parent));
    }

    /// <summary>What is drawn over what. The groups share pictures of one atlas or one font, which keeps the draw calls low.</summary>
    internal static class Order
    {
        public const int Background = 0;
        public const int Enemy = 1;
        public const int Panel = 10;
        public const int Icon = 20;
        public const int Mark = 30;
        public const int Card = 100; // plus its place in the column
        public const int OldHand = 119;
        public const int Hand = 120;
        public const int CardMark = 130;
        public const int Text = 200;
        public const int Flight = 250;
        public const int Rising = 260;
        public const int Hint = 300;
        public const int HintText = 310;
    }
}

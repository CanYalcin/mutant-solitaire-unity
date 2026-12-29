using System.Linq;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Makes the pictures and texts of the table and the menus.</summary>
    internal sealed class Painter
    {
        private static readonly Color s_Ink = new Color32(0x2a, 0x20, 0x36, 0xff);
        private static readonly string s_Longest = string.Concat(Enumerable.Repeat("88 ", 40));

        private readonly TMP_FontAsset m_Bold;
        private readonly TMP_FontAsset m_Normal;
        private readonly Transform m_Root;
        private readonly int m_Lift;

        /// <param name="lift">Added to every order, for something that lies over a whole screen.</param>
        public Painter(ArtSet art, TMP_FontAsset bold, TMP_FontAsset normal, Transform root, int lift = 0)
        {
            Art = art;
            m_Bold = bold;
            m_Normal = normal;
            m_Root = root;
            m_Lift = lift;
        }

        public ArtSet Art { get; }

        /// <summary>Everything this painter makes hangs on it.</summary>
        public GameObject Root => m_Root.gameObject;

        /// <summary>The same painter with a root of its own, which can be hidden as a whole.</summary>
        public Painter On(string name, int lift = 0) => new Painter(Art, m_Bold, m_Normal, Group(name), m_Lift + lift);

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
            renderer.sortingOrder = order + m_Lift;
            return renderer;
        }

        /// <summary>A box that can have any size without bending its corners.</summary>
        public SpriteRenderer Box(string name, Sprite sprite, int order, Transform parent = null)
        {
            SpriteRenderer box = Picture(name, sprite, order, parent);
            box.drawMode = SpriteDrawMode.Sliced;
            return box;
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
            text.sortingOrder = order + m_Lift;
            return text;
        }

        /// <summary>A text of more than one line. It starts hidden.</summary>
        public TextMeshPro Lines(string name, float size, int order, Transform parent, TextAlignmentOptions alignment, bool isBold)
        {
            TextMeshPro text = Text(name, size, order, parent, isBold);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.pivot = new Vector2(.5f, 1);
            text.lineSpacing = isBold ? -60 : -25; // the font has much air between its lines
            // the first long text costs a late frame, better now than in the first turn of the enemy
            Fill(text, s_Longest, 100);
            text.ForceMeshUpdate();
            text.enabled = false;
            return text;
        }

        /// <summary>Returns the height the words need.</summary>
        public static float Fill(TextMeshPro text, string words, float width)
        {
            text.text = words;
            float height = text.GetPreferredValues(words, width, 0).y;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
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
        public const int Question = 400; // the lift of a whole screen over another
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Import settings of the pictures that tools/art draws. The size is set so that one world unit is one unit of the
    /// stage, which is 350 units wide.
    /// </summary>
    internal sealed class ArtImport : AssetPostprocessor
    {
        private const string k_Art = "Assets/_Project/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(k_Art, StringComparison.Ordinal))
                return;
            string folder = assetPath.Substring(k_Art.Length).Split('/')[0];
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.spritePixelsPerUnit = folder switch
            {
                "Cards" => 280f / 44f,
                "Background" => 1080f / 350f,
                _ => 4f
            };
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            // round corners are small, so a tight outline would save little and cost many vertices
            settings.spriteMeshType = folder is "Enemies" or "People" ? SpriteMeshType.Tight : SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            importer.SetTextureSettings(settings);
            importer.spriteBorder = Path.GetFileNameWithoutExtension(assetPath) switch
            {
                "Pill" => Vector4.one * 44,
                "Bubble" => Vector4.one * 72,
                "Picked" => Vector4.one * 64,
                "Tag" => Vector4.one * 42,
                _ => Vector4.zero
            };
            // the atlas compresses its pictures itself, twice would only blur them
            bool isAlone = folder is "Enemies" or "People" or "Background";
            importer.textureCompression = isAlone ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = isAlone,
                maxTextureSize = 4096,
                format = TextureImporterFormat.ASTC_6x6
            });
        }

        [MenuItem("Game/Collect Art")]
        private static void Collect()
        {
            const string path = k_Art + "ArtSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<ArtSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ArtSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            string[] types = Enum.GetNames(typeof(CardType));
            string[] elements = Enum.GetNames(typeof(Element)).Skip(1).ToArray();
            var target = new SerializedObject(set);
            Fill(target, "m_Cards", types.SelectMany(type => Enumerable.Range(0, Ranks.Count).Select(rank => $"Cards/Card_{type}_{rank}")));
            Fill(target, "m_AnyCards", types.Select(type => $"Cards/Card_{type}_Any"));
            Fill(target, "m_Symbols", types.Select(type => $"Ui/Symbol_{type}"));
            Fill(target, "m_WhiteSymbols", types.Select(type => $"Ui/SymbolWhite_{type}"));
            Fill(target, "m_SkillFrames", types.Select(type => $"Ui/SkillFrame_{type}"));
            Fill(target, "m_Skills", Enum.GetNames(typeof(SkillId)).Select(id => $"Ui/Skill_{id}"));
            Fill(target, "m_Items", Enum.GetNames(typeof(ItemId)).Select(id => $"Ui/Item_{id}"));
            Fill(target, "m_Actions", Enemies.CardIds.Select(id => $"Ui/Action_{id}"));
            Fill(target, "m_Enemies", Enum.GetNames(typeof(EnemyId)).SelectMany(id => Enumerable.Range(0, ArtSet.Moods).Select(mood => $"Enemies/Enemy_{id}_{mood}")));
            Fill(target, "m_Elements", elements.Select(element => $"Ui/Element_{element}"));
            Fill(target, "m_ElementsOff", elements.Select(element => $"Ui/ElementOff_{element}"));
            Fill(target, "m_HeroBacks", new[] { "Cards/Back_Sword", "Cards/Back_Mask" });
            Fill(target, "m_Heroes", Enum.GetNames(typeof(HeroClass)).Select(hero => $"People/Hero_{hero}"));
            target.FindProperty("m_Shopkeeper").objectReferenceValue = Load("People/Shopkeeper");
            target.FindProperty("m_EnemyBack").objectReferenceValue = Load("Cards/Back_Enemy");
            target.FindProperty("m_Background").objectReferenceValue = Load("Background/Street");
            foreach (string name in new[] { "Target", "Lock", "Key" })
                target.FindProperty("m_" + name).objectReferenceValue = Load("Cards/" + name);
            foreach (string name in new[] { "SkillEmpty", "Heart", "Shield", "Clock", "Pill", "Bubble", "BubbleTail", "ElementRing", "ElementQuarter", "Badge", "Coin", "Fist", "ActionFront", "ActionBack", "ShopTab", "SkillsTab", "ItemEmpty", "Picked", "Tag", "Arrow", "Gear", "Sound", "Vibration", "Licences", "Credits" })
                target.FindProperty("m_" + name).objectReferenceValue = Load("Ui/" + name);
            target.FindProperty("m_OutlinedFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Fonts/Baloo2-ExtraBold Outline.mat");
            target.FindProperty("m_FontLicence").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Fonts/OFL.txt");
            target.FindProperty("m_PictureMaterial").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            target.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(set);
        }

        private static void Fill(SerializedObject target, string property, IEnumerable<string> names)
        {
            SerializedProperty list = target.FindProperty(property);
            string[] all = names.ToArray();
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = Load(all[i]);
        }

        private static Sprite Load(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{k_Art}{name}.png");
            return sprite != null ? sprite : throw new FileNotFoundException($"{name}.png is missing. Run the export in tools/art.");
        }
    }
}

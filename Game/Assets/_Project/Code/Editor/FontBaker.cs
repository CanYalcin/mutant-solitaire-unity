using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor
{
    /// <summary>Bakes the letters of both languages into fixed atlases, so the font files themselves stay out of the build.</summary>
    internal static class FontBaker
    {
        private const string k_Letters =
            "ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZabcçdefgğhıijklmnoöpqrsştuüvwxyz0123456789 .,:;!?'\"’‘“”-–+/()%&×…";

        private const string k_Fonts = "Assets/_Project/Fonts/";

        [MenuItem("Game/Bake Fonts")]
        private static void Bake()
        {
            foreach (string name in new[] { "Baloo2-ExtraBold", "Baloo2-SemiBold" })
            {
                string path = $"{k_Fonts}{name} SDF.asset";
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{k_Fonts}{name}.ttf");
                TMP_FontAsset baked = TMP_FontAsset.CreateFontAsset(font, 80, 9, GlyphRenderMode.SDFAA, 1024, 1024);
                baked.TryAddCharacters(k_Letters, out string missing);
                if (!string.IsNullOrEmpty(missing) || baked.atlasTextures.Length > 1)
                    throw new System.InvalidOperationException($"{name}: missing \"{missing}\", {baked.atlasTextures.Length} atlases");
                baked.atlasPopulationMode = AtlasPopulationMode.Static;
                baked.name = name + " SDF";
                baked.material.name = name + " Material";
                baked.material.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
                baked.atlasTexture.name = name + " Atlas";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(baked, path);
                AssetDatabase.AddObjectToAsset(baked.material, baked);
                AssetDatabase.AddObjectToAsset(baked.atlasTexture, baked);
            }
            Outline();
            AssetDatabase.SaveAssets();
        }

        /// <summary>A second material for the bold font. Its colour comes from the text.</summary>
        private static void Outline()
        {
            const string path = k_Fonts + "Baloo2-ExtraBold Outline.mat";
            var material = new Material(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_Fonts + "Baloo2-ExtraBold SDF.asset").material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", .32f);
            material.SetFloat("_FaceDilate", .32f);
            material.SetColor("_OutlineColor", new Color32(0x2a, 0x20, 0x36, 0xff));
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
        }
    }
}

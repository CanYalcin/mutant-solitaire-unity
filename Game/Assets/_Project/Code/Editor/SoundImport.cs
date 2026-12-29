using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Import settings of the sounds that tools/sound makes. They are short and few, so they wait ready in memory.</summary>
    internal sealed class SoundImport : AssetPostprocessor
    {
        private const string k_Sounds = "Assets/_Project/Audio/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(k_Sounds, StringComparison.Ordinal))
                return;
            var importer = (AudioImporter)assetImporter;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.PCM,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
                preloadAudioData = true
            };
        }

        [MenuItem("Game/Collect Sounds")]
        private static void Collect()
        {
            const string path = k_Sounds + "SoundSet.asset";
            var set = AssetDatabase.LoadAssetAtPath<SoundSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SoundSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            var target = new SerializedObject(set);
            Fill(target.FindProperty("m_Takes"), Enumerable.Range(0, SoundSet.TakeCount).Select(i => $"Take_{i}"));
            Fill(target.FindProperty("m_Clips"), Enum.GetNames(typeof(Sound)));
            target.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(set);
        }

        private static void Fill(SerializedProperty list, IEnumerable<string> names)
        {
            string[] all = names.ToArray();
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{k_Sounds}{all[i]}.wav");
                list.GetArrayElementAtIndex(i).objectReferenceValue = clip != null ? clip : throw new FileNotFoundException($"{all[i]}.wav is missing. Run the export in tools/sound.");
            }
        }
    }
}

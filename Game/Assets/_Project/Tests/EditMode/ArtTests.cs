using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Tests
{
    public class ArtTests
    {
        private const string k_Art = "Assets/_Project/Art/";

        private static ArtSet Art => AssetDatabase.LoadAssetAtPath<ArtSet>(k_Art + "ArtSet.asset");

        [Test]
        public void EverythingHasItsPicture()
        {
            var missing = new List<string>();
            SerializedProperty property = new SerializedObject(Art).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script" && property.propertyPath.StartsWith("m_") &&
                    property.objectReferenceValue == null && !property.propertyPath.StartsWith("m_CorrespondingSourceObject") && !property.propertyPath.StartsWith("m_Prefab") && property.name != "m_GameObject")
                    missing.Add(property.propertyPath);
            }
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void PicturesAreFoundByWhatTheyShow()
        {
            Assert.That(Art.Face(CardType.Potion, 12).name, Is.EqualTo("Card_Potion_12"));
            foreach (CardType type in Enum.GetValues(typeof(CardType)))
                Assert.That(Art.AnyFace(type).name, Is.EqualTo($"Card_{type}_Any"));
            foreach (SkillId id in Enum.GetValues(typeof(SkillId)))
                Assert.That(Art.Skill(id).name, Is.EqualTo("Skill_" + id));
            foreach (EnemyId id in Enum.GetValues(typeof(EnemyId)))
                Assert.That(Art.Enemy(id, 2).name, Is.EqualTo($"Enemy_{id}_2"));
            foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
                Assert.That(Art.Item(id).name, Is.EqualTo("Item_" + id));
            foreach (EnemyCard card in Enemies.All.SelectMany(enemy => enemy.Deck))
                Assert.That(Art.Action(card).name, Is.EqualTo("Action_" + card.Id));
            Assert.That(Art.Element(Element.Electricity, true).name, Is.EqualTo("Element_Electricity"));
            Assert.That(Art.Element(Element.Poison, false).name, Is.EqualTo("ElementOff_Poison"));
            Assert.That(Art.HeroBack(HeroClass.Rogue).name, Is.EqualTo("Back_Mask"));
            Assert.That(Art.Hero(HeroClass.Rogue).name, Is.EqualTo("Hero_Rogue"));
        }

        [TestCase("Cards")]
        [TestCase("Ui")]
        public void EachFolderFitsOnePage(string folder)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>($"{k_Art}{folder}.spriteatlasv2");
            string[] pictures = AssetDatabase.FindAssets("t:Sprite", new[] { k_Art + folder });
            Assert.That(atlas.spriteCount, Is.EqualTo(pictures.Length));
            var sprites = new Sprite[atlas.spriteCount];
            atlas.GetSprites(sprites);
            Assert.That(sprites.Select(sprite => sprite.texture).Distinct().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ACardIs44UnitsWide()
        {
            Assert.That(Art.Face(CardType.Sword, 0).bounds.size.x, Is.EqualTo(44).Within(.01f));
            Assert.That(Art.EnemyBack.bounds.size, Is.EqualTo(Art.Face(CardType.Mask, 9).bounds.size));
        }

        [Test]
        public void TheFontsHaveEveryLetterOfBothLanguages([Values("ExtraBold", "SemiBold")] string weight)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/_Project/Fonts/Baloo2-{weight} SDF.asset");
            const string letters = "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZQWXÂÎÛâîûabcçdefgğhıijklmnoöprsştuüvyzqwx0123456789 .,:;!?'\"’“”-+/()%";
            Assert.That(letters.Where(letter => !font.HasCharacter(letter)), Is.Empty);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Fonts/OFL.txt").text, Does.Contain("The Baloo 2 Project Authors").And.Contain("PERMISSION & CONDITIONS"));
        }
    }
}

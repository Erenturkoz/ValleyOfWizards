using System.IO;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace BuyucuArena.Tests.UI
{
    public class UiFontTests
    {
        private const string Turkish = "çğıİöşüÇĞÖŞÜ";

        [TestCase(UiAssetBuilder.BodyFontPath, "AlegreyaSans-Regular.ttf")]
        [TestCase(UiAssetBuilder.BoldFontPath, "AlegreyaSans-Bold.ttf")]
        [TestCase(UiAssetBuilder.TitleFontPath, "CinzelDecorative-Bold.ttf")]
        [TestCase(UiAssetBuilder.NumericFontPath, "Inter-SemiBold.ttf")]
        public void FontAssetExistsAndIsDynamicFromTheBundledFont(string assetPath, string sourceFile)
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
            Assert.IsNotNull(asset, assetPath);
            Assert.AreEqual(AtlasPopulationMode.Dynamic, asset.atlasPopulationMode);
            var source = new SerializedObject(asset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(source, "A dynamic font asset needs its source font at runtime");
            Assert.AreEqual(sourceFile, Path.GetFileName(AssetDatabase.GetAssetPath(source)));
        }

        [TestCase("AlegreyaSans-Regular.ttf")]
        [TestCase("AlegreyaSans-Bold.ttf")]
        [TestCase("Inter-SemiBold.ttf")]
        public void BodyFontsCoverTurkish(string file)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/" + file);
            Assert.IsNotNull(font);
            foreach (char c in Turkish) Assert.IsTrue(font.HasCharacter(c), $"{file} lacks '{c}'");
        }

        [Test]
        public void TitleFontDrawsTheGameTitleAndFallsBackToAlegreya()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/CinzelDecorative-Bold.ttf");
            foreach (char c in "Büyücü Arena") Assert.IsTrue(font.HasCharacter(c), $"Cinzel lacks '{c}'");
            var title = AssetDatabase.LoadAssetAtPath<FontAsset>(UiAssetBuilder.TitleFontPath);
            var bold = AssetDatabase.LoadAssetAtPath<FontAsset>(UiAssetBuilder.BoldFontPath);
            CollectionAssert.Contains(title.fallbackFontAssetTable, bold);
        }

        [Test]
        public void CommonStyleSheetUsesTheFontAssets()
        {
            string uss = File.ReadAllText(UiAssetBuilder.CommonStylePath);
            StringAssert.Contains("Fonts/AlegreyaSans-Regular.asset", uss);
            StringAssert.Contains("Fonts/AlegreyaSans-Bold.asset", uss);
            StringAssert.Contains("Fonts/CinzelDecorative-Bold.asset", uss);
            StringAssert.Contains("Fonts/Inter-SemiBold.asset", uss);
            StringAssert.Contains(".numeric", uss);
            StringAssert.Contains(".unity-base-text-field__input", uss);
        }

        [Test]
        public void NumericFontCoversNumberGlyphs()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Fonts/Inter-SemiBold.ttf");
            Assert.IsNotNull(font);
            foreach (char c in "0123456789:/,.") Assert.IsTrue(font.HasCharacter(c), $"Inter lacks '{c}'");
        }
    }
}

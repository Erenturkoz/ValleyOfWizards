using System.IO;
using System.Text.RegularExpressions;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class ClassPaletteStyleSyncTests
    {
        private static string Uss => File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(Application.dataPath), "Assets/_Project/UI/Common.uss"));

        private static string Hex(byte kit) => "#" + ColorUtility.ToHtmlStringRGB(ClassPalette.ColorOf(kit));

        [TestCase("fire", 0)]
        [TestCase("frost", 1)]
        [TestCase("storm", 2)]
        [TestCase("water", 3)]
        [TestCase("earth", 4)]
        public void UssVariableMatchesPalette(string name, int kit)
        {
            var match = Regex.Match(Uss, @"--ba-" + name + @":\s*(#[0-9A-Fa-f]{6})\s*;");
            Assert.IsTrue(match.Success, $"--ba-{name} not found in Common.uss");
            Assert.AreEqual(Hex((byte)kit), match.Groups[1].Value.ToUpperInvariant());
        }

        [TestCase("fire", 0)]
        [TestCase("frost", 1)]
        [TestCase("storm", 2)]
        [TestCase("water", 3)]
        [TestCase("earth", 4)]
        public void SelectedClassLiteralMatchesPaletteRgb(string name, int kit)
        {
            var match = Regex.Match(Uss,
                @"\.button--selected\.class-" + name + @"\s*\{\s*background-color:\s*rgba\((\d+),\s*(\d+),\s*(\d+),");
            Assert.IsTrue(match.Success, $".button--selected.class-{name} rgba literal not found");
            Color32 c = ClassPalette.ColorOf((byte)kit);
            Assert.AreEqual(c.r, int.Parse(match.Groups[1].Value));
            Assert.AreEqual(c.g, int.Parse(match.Groups[2].Value));
            Assert.AreEqual(c.b, int.Parse(match.Groups[3].Value));
        }
    }
}

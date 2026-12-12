using BuyucuArena.Spells;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public class EnergyBarModelTests
    {
        [TestCase(73.9f, 100f, "73 / 100")]
        [TestCase(0f, 100f, "0 / 100")]
        [TestCase(100f, 100f, "100 / 100")]
        [TestCase(-5f, 100f, "0 / 100")]
        [TestCase(150f, 100f, "100 / 100")]
        [TestCase(30.5f, 120f, "30 / 120")]
        public void Label_ShowsWholeEnergyOverMax(float current, float max, string text)
        {
            Assert.That(EnergyBarModel.Label(current, max), Is.EqualTo(text));
        }

        [Test]
        public void Label_ReusesCachedStringsForDefaultMax()
        {
            Assert.That(EnergyBarModel.Label(42.1f, 100f), Is.SameAs(EnergyBarModel.Label(42.9f, 100f)));
        }

        [Test]
        public void Fraction_IsClampedAndSafeWithoutMax()
        {
            Assert.That(EnergyBarModel.Fraction(25f, 100f), Is.EqualTo(0.25f));
            Assert.That(EnergyBarModel.Fraction(250f, 100f), Is.EqualTo(1f));
            Assert.That(EnergyBarModel.Fraction(-1f, 100f), Is.Zero);
            Assert.That(EnergyBarModel.Fraction(10f, 0f), Is.Zero);
        }

        [Test]
        public void Slot_UnaffordableOnlyWhenReadyAndOpen()
        {
            var texture = new Texture2D(2, 2);
            var spell = ScriptableObject.CreateInstance<SpellDefinition>();
            spell.DisplayName = "Test";
            try
            {
                Assert.That(HudSlotViewModel.Create(0, 1, spell, 0f, 0f, false).State, Is.EqualTo(HudSlotViewModel.StateNoPower));
                Assert.That(HudSlotViewModel.Create(0, 1, spell, 0f, 0f, true).State, Is.EqualTo(HudSlotViewModel.StateReady));
                Assert.That(HudSlotViewModel.Create(0, 1, spell, 2f, 3f, false).State, Is.EqualTo(HudSlotViewModel.StateCooling));
                Assert.That(HudSlotViewModel.Create(3, 1, spell, 0f, 0f, false).State, Is.EqualTo(HudSlotViewModel.StateLocked));
                Assert.That(HudSlotViewModel.Create(3, 8, null, 0f, 0f, false).State, Is.EqualTo(HudSlotViewModel.StateEmpty));
                Assert.That(HudSlotViewModel.Create(0, 1, spell, 0f, 0f).Unaffordable, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(spell);
                Object.DestroyImmediate(texture);
            }
        }
    }
}

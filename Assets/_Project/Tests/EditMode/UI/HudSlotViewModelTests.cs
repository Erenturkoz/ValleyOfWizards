using BuyucuArena.Spells;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class HudSlotViewModelTests
    {
        private SpellDefinition _spell;
        private Texture2D _texture;

        [SetUp]
        public void SetUp()
        {
            _texture = new Texture2D(4, 4);
            _spell = ScriptableObject.CreateInstance<SpellDefinition>();
            _spell.Id = 11;
            _spell.DisplayName = "Kıvılcım";
            _spell.Icon = Sprite.Create(_texture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_spell.Icon);
            Object.DestroyImmediate(_spell);
            Object.DestroyImmediate(_texture);
        }

        [Test]
        public void SlotsUseTheSixKeysInOrder()
        {
            Assert.That(SpellSlots.ShortKeys, Is.EqualTo(new[] { "Sol", "Sağ", "Q", "E", "F", "R" }));
            Assert.That(SpellSlots.Keys, Is.EqualTo(new[] { "Sol tık", "Sağ tık", "Q", "E", "F", "R" }));
            Assert.That(SpellSlots.LockText(2), Is.EqualTo("Q — Level 3"));
            Assert.That(SpellSlots.LockText(5), Is.EqualTo("R — Level 15"));
        }

        [TestCase(2, 2, "Lv 3")]
        [TestCase(3, 6, "Lv 7")]
        [TestCase(4, 11, "Lv 12")]
        [TestCase(5, 14, "Lv 15")]
        public void LockedSlot_ShowsLockLevelAndNoIconOrCooldown(int slot, int level, string label)
        {
            var model = HudSlotViewModel.Create(slot, level, _spell, 3f, 5f);

            Assert.That(model.Locked, Is.True);
            Assert.That(model.LockLabel, Is.EqualTo(label));
            Assert.That(model.Icon, Is.Null);
            Assert.That(model.OnCooldown, Is.False);
            Assert.That(model.CooldownFraction, Is.Zero);
        }

        [TestCase(2, 3)]
        [TestCase(3, 7)]
        [TestCase(4, 12)]
        [TestCase(5, 15)]
        public void SlotUnlocksAtItsLevel(int slot, int level)
        {
            Assert.That(HudSlotViewModel.Create(slot, level, _spell, 0f, 0f).Locked, Is.False);
        }

        [Test]
        public void ReadySlot_ShowsIconNameAndKeyWithoutCooldown()
        {
            var model = HudSlotViewModel.Create(2, 5, _spell, 0f, 0f);

            Assert.That(model.Locked, Is.False);
            Assert.That(model.Empty, Is.False);
            Assert.That(model.Key, Is.EqualTo("Q"));
            Assert.That(model.Name, Is.EqualTo("Kıvılcım"));
            Assert.That(model.Icon, Is.SameAs(_spell.Icon));
            Assert.That(model.CooldownText, Is.Empty);
            Assert.That(model.CooldownFraction, Is.Zero);
        }

        [Test]
        public void OpenSlotWithoutSpell_IsEmpty()
        {
            var model = HudSlotViewModel.Create(3, 8, null, 0f, 0f);

            Assert.That(model.Locked, Is.False);
            Assert.That(model.Empty, Is.True);
            Assert.That(model.Icon, Is.Null);
        }

        [Test]
        public void CoolingSlot_ShowsSweepFractionAndSeconds()
        {
            var model = HudSlotViewModel.Create(0, 1, _spell, 2.5f, 5f);

            Assert.That(model.OnCooldown, Is.True);
            Assert.That(model.CooldownFraction, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(model.CooldownText, Is.EqualTo("2,5"));
        }

        [TestCase(12.3f, "13")]
        [TestCase(10f, "10")]
        [TestCase(4.21f, "4,3")]
        [TestCase(0.04f, "")]
        [TestCase(0f, "")]
        public void CooldownLabel_WholeSecondsFromTenDecimalBelow(float remaining, string text)
        {
            Assert.That(HudSlotViewModel.CooldownLabel(remaining), Is.EqualTo(text));
        }

        [Test]
        public void RepeatedFrames_ReuseLockAndCooldownLabels()
        {
            var locked = HudSlotViewModel.Create(3, 1, _spell, 0f, 0f);
            Assert.That(HudSlotViewModel.Create(3, 1, _spell, 0f, 0f).LockLabel, Is.SameAs(locked.LockLabel));
            Assert.That(HudSlotViewModel.CooldownLabel(4.21f), Is.SameAs(HudSlotViewModel.CooldownLabel(4.29f)));
            Assert.That(HudSlotViewModel.CooldownLabel(12.1f), Is.SameAs(HudSlotViewModel.CooldownLabel(12.9f)));
            Assert.That(HudSlotViewModel.CooldownLabel(150f), Is.SameAs(HudSlotViewModel.CooldownLabel(150f)));
        }

        [TestCase(9.99f, "10,0")]
        [TestCase(10f, "10")]
        public void CooldownCache_PreservesFormattingAtTenSeconds(float remaining, string text)
        {
            Assert.That(HudSlotViewModel.CooldownLabel(remaining), Is.EqualTo(text));
        }

        [Test]
        public void CooldownLongerThanTrackedTotal_ClampsToFull()
        {
            Assert.That(HudSlotViewModel.Create(1, 1, _spell, 5f, 0f).CooldownFraction, Is.EqualTo(1f));
        }
    }
}

using BuyucuArena.Progression;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Progression
{
    public class SlotUnlockTests
    {
        private static readonly int[] Levels = { 2, 4, 5, 6, 7, 9 };

        private static SpellKit KitWith(params (int index, int slot, byte grant)[] entries)
        {
            var kit = ScriptableObject.CreateInstance<SpellKit>();
            var options = new SpellModifier[12];
            foreach (var e in entries)
            {
                var m = ScriptableObject.CreateInstance<SpellModifier>();
                m.TargetSlot = e.slot;
                m.GrantSpellId = e.grant;
                options[e.index] = m;
            }
            typeof(SpellKit).GetField("pickOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(kit, options);
            return kit;
        }

        [Test] public void GrantInThirdPick_UnlocksAtLevelFive()
        {
            var kit = KitWith((4, 2, 9), (5, 2, 0));
            Assert.That(SlotUnlock.LevelForSlot(kit, 2, Levels), Is.EqualTo(5));
        }

        [Test] public void FirstGrantingPickWins()
        {
            var kit = KitWith((1, 2, 7), (4, 2, 9));
            Assert.That(SlotUnlock.LevelForSlot(kit, 2, Levels), Is.EqualTo(2));
        }

        [Test] public void NonGrantingModifierIsIgnored()
        {
            var kit = KitWith((0, 2, 0), (1, 0, 0));
            Assert.That(SlotUnlock.LevelForSlot(kit, 2, Levels), Is.EqualTo(SlotUnlock.NotFound));
        }

        [Test] public void OtherSlotIsIgnored()
        {
            var kit = KitWith((4, 1, 9));
            Assert.That(SlotUnlock.LevelForSlot(kit, 2, Levels), Is.EqualTo(SlotUnlock.NotFound));
        }

        [Test] public void NullInputs_ReturnNotFound()
        {
            Assert.That(SlotUnlock.LevelForSlot(null, 2, Levels), Is.EqualTo(SlotUnlock.NotFound));
            Assert.That(SlotUnlock.LevelForSlot(KitWith(), 2, null), Is.EqualTo(SlotUnlock.NotFound));
        }
    }
}

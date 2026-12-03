using BuyucuArena.Combat;
using BuyucuArena.Common;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class AssistTrackerTests
    {
        private static AssistTracker NewTracker() =>
            new AssistTracker(windowTicks: (uint)TickMath.SecondsToTicks(10f, 1f / 60f));

        [Test]
        public void Assists_IncludeDamagersInWindow_ExcludeKiller()
        {
            var tracker = NewTracker();
            tracker.RecordDamage(victim: 1, attacker: 7, tick: 100);
            tracker.RecordDamage(victim: 1, attacker: 7, tick: 150);
            tracker.RecordDamage(victim: 1, attacker: 8, tick: 200);
            tracker.RecordDamage(victim: 1, attacker: 9, tick: 250);
            tracker.RecordDamage(victim: 2, attacker: 10, tick: 250);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 300),
                Is.EquivalentTo(new[] { 7, 8 }));
        }

        [Test]
        public void Assists_IncludeConsumedStatusApplier()
        {
            var tracker = NewTracker();
            tracker.RecordConsumedStatus(victim: 1, applier: 7, tick: 100);
            tracker.RecordConsumedStatus(victim: 1, applier: 7, tick: 150);
            tracker.RecordDamage(victim: 1, attacker: 8, tick: 150);
            tracker.RecordConsumedStatus(victim: 1, applier: 8, tick: 150);
            tracker.RecordConsumedStatus(victim: 1, applier: 9, tick: 150);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 200),
                Is.EquivalentTo(new[] { 7, 8 }));
        }

        [Test]
        public void Assists_ExcludeOutsideWindow_SelfAndNoAttacker()
        {
            var tracker = NewTracker();
            tracker.RecordDamage(victim: 1, attacker: 7, tick: 99);
            tracker.RecordConsumedStatus(victim: 1, applier: 8, tick: 99);
            tracker.RecordDamage(victim: 1, attacker: 1, tick: 650);
            tracker.RecordConsumedStatus(victim: 1, applier: 1, tick: 650);
            tracker.RecordDamage(victim: 1, attacker: HitInfo.NoAttacker, tick: 650);
            tracker.RecordConsumedStatus(victim: 1, applier: HitInfo.NoAttacker, tick: 650);
            tracker.RecordDamage(victim: 1, attacker: 10, tick: 101);
            tracker.RecordConsumedStatus(victim: 1, applier: 11, tick: 101);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 700),
                Is.EquivalentTo(new[] { 10, 11 }));
        }

        [Test]
        public void ClearVictim_ForgetsHistory()
        {
            var tracker = NewTracker();
            tracker.RecordDamage(victim: 1, attacker: 7, tick: 100);
            tracker.RecordConsumedStatus(victim: 1, applier: 8, tick: 100);
            tracker.RecordDamage(victim: 2, attacker: 10, tick: 100);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 150),
                Is.EquivalentTo(new[] { 7, 8 }));
            tracker.ClearVictim(victim: 1);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 150), Is.Empty);
            Assert.That(tracker.AssistsFor(victim: 2, killer: 9, tick: 150),
                Is.EquivalentTo(new[] { 10 }));
            tracker.RecordDamage(victim: 1, attacker: 11, tick: 160);
            Assert.That(tracker.AssistsFor(victim: 1, killer: 9, tick: 170),
                Is.EquivalentTo(new[] { 11 }));
            tracker.ClearVictim(victim: 3);
        }
    }
}

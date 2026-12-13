using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.Feedback;
using BuyucuArena.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    /// <summary>Reads the generated dash assets: run the Spell and Feedback builders first.</summary>
    public sealed class DashEffectAssetTests
    {
        private static readonly string[] Names = { "Fire", "Frost", "Storm", "Water", "Earth" };

        private static DashDefinition Load(string name)
        {
            var dash = AssetDatabase.LoadAssetAtPath<DashDefinition>($"{DashAssetBuilder.Folder}/{name}Dash.asset");
            Assert.IsNotNull(dash, $"{name}Dash asset missing; run Build Spell Assets");
            return dash;
        }

        [Test]
        public void EveryClassDashHasAPooledEffect()
        {
            foreach (var name in Names)
            {
                var dash = Load(name);
                Assert.IsNotNull(dash.Visual, $"{name} dash has no effect; run Build Feedback Assets");
                Assert.IsNotNull(dash.Visual.GetComponent<PooledEffect>(), $"{name} dash effect is not pooled");
            }
        }

        [Test]
        public void TheFiveEffectsAreFiveDifferentPrefabs()
        {
            var paths = Names.Select(n => AssetDatabase.GetAssetPath(Load(n).Visual)).ToArray();
            Assert.AreEqual(Names.Length, paths.Distinct().Count());
        }

        [Test]
        public void StormBlinksWithAThinArcAndLightningAtBothEnds()
        {
            var storm = Load("Storm");
            Assert.AreEqual(DashKind.Blink, storm.Kind);
            Assert.IsNotNull(storm.Visual.GetComponentInChildren<LineRenderer>(true), "departure needs the arc");
            Assert.IsNotNull(storm.LandVisual, "arrival needs its own lightning");
            Assert.IsNull(storm.LandVisual.GetComponentInChildren<LineRenderer>(true), "only one arc per blink");
            Assert.IsNotNull(storm.LandVisual.GetComponent<PooledEffect>());
        }

        [Test]
        public void EarthSlamsWithDustAndACrackAtTheSlamRadius()
        {
            var earth = Load("Earth");
            Assert.Greater(earth.SlamRadius, 0f);
            Assert.IsNotNull(earth.LandVisual, "the slam needs its own effect");
            Assert.IsTrue(earth.LandVisual.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.name == "Cracks"), "ground crack");
            Assert.IsTrue(earth.LandVisual.GetComponentsInChildren<ParticleSystem>(true).Any(p => p.name.StartsWith("Dust")), "dust");
        }

        [Test]
        public void NoDashEffectCarriesALightOrAudio()
        {
            foreach (var name in Names)
            {
                var dash = Load(name);
                foreach (var prefab in new[] { dash.Visual, dash.LandVisual }.Where(x => x != null))
                {
                    Assert.IsEmpty(prefab.GetComponentsInChildren<Light>(true), $"{name}: realtime light");
                    Assert.IsEmpty(prefab.GetComponentsInChildren<AudioSource>(true), $"{name}: audio");
                }
            }
        }

        [Test]
        public void KitOrderMatchesTheSoundAndAnimationTables()
        {
            // Kit 0..4 = Ateş, Buz, Fırtına, Su, Toprak: DashSounds and the animator's Dash0..Dash4 states rely on it.
            Assert.AreEqual(DashKind.Dash, Load("Fire").Kind);
            Assert.AreEqual(DashKind.Slide, Load("Frost").Kind);
            Assert.AreEqual(DashKind.Blink, Load("Storm").Kind);
            Assert.AreEqual(2, Load("Water").Charges);
            Assert.Greater(Load("Earth").SlamRadius, 0f);
        }
    }
}

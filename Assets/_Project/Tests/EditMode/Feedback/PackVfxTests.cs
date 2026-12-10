using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.Elements;
using BuyucuArena.Feedback;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    /// <summary>
    /// Guards the pack-based spell effects: every spell has its visuals, nothing renders with a
    /// built-in shader, and no third-party script or light rides along on our prefabs.
    /// These read generated assets: run the "Build Feedback Assets" builder first.
    /// </summary>
    public class PackVfxTests
    {
        private static SpellCatalog LoadSpells()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            Assert.IsNotNull(catalog, "Spell catalog missing; run Build Spell Assets");
            return catalog;
        }

        private static ElementCatalog LoadElements()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            Assert.IsNotNull(catalog, "Element catalog missing; run Build Spell Assets");
            return catalog;
        }

        private static IEnumerable<(string label, GameObject prefab)> AllVisuals()
        {
            foreach (var spell in LoadSpells().Spells)
            {
                string n = spell.name;
                yield return ($"{n}.Cast", spell.CastVisual);
                yield return ($"{n}.Projectile", spell.ProjectileVisual);
                yield return ($"{n}.Impact", spell.ImpactVisual);
                yield return ($"{n}.Telegraph", spell.TelegraphVisual);
                yield return ($"{n}.Decor", spell.AreaDecorVisual);
            }
            var elements = LoadElements();
            foreach (var kind in new[] { StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned })
                if (elements.TryGetStatus(kind, out var status)) yield return ($"Status.{kind}", status.Visual);
            for (byte zone = 1; zone <= 2; zone++)
                if (elements.TryGetZone(zone, out var definition)) yield return ($"Zone.{zone}", definition.Visual);
            for (byte reaction = 1; reaction <= 6; reaction++)
                if (elements.TryGetReaction(reaction, out var definition)) yield return ($"Reaction.{reaction}", definition.Visual);
        }

        private static IEnumerable<(string label, GameObject prefab)> Present() =>
            AllVisuals().Where(v => v.prefab != null);

        [Test]
        public void EverySpellHasItsVisuals()
        {
            foreach (var spell in LoadSpells().Spells)
            {
                Assert.IsNotNull(spell.ImpactVisual, $"{spell.name} has no impact visual");
                if (spell.Kind == SpellKind.Projectile)
                {
                    Assert.IsNotNull(spell.CastVisual, $"{spell.name} has no cast visual");
                    Assert.IsNotNull(spell.ProjectileVisual, $"{spell.name} has no projectile visual");
                }
                else
                {
                    Assert.IsNotNull(spell.TelegraphVisual, $"{spell.name} has no area telegraph");
                }
            }
        }

        [Test]
        public void SpellImpactsComeFromThePackBuilder()
        {
            foreach (var spell in LoadSpells().Spells)
                StringAssert.StartsWith(FeedbackAssetBuilder.VfxPrefabsFolder,
                    AssetDatabase.GetAssetPath(spell.ImpactVisual), $"{spell.name} impact is still a placeholder");
        }

        [Test]
        public void StatusZoneAndReactionVisualsExist()
        {
            var elements = LoadElements();
            foreach (var kind in new[] { StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned })
            {
                Assert.IsTrue(elements.TryGetStatus(kind, out var status), kind.ToString());
                Assert.IsNotNull(status.Visual, $"status {kind}");
            }
            for (byte zone = 1; zone <= 2; zone++)
            {
                Assert.IsTrue(elements.TryGetZone(zone, out var definition), $"zone {zone}");
                Assert.IsNotNull(definition.Visual, $"zone {zone}");
            }
            for (byte reaction = 1; reaction <= 6; reaction++)
            {
                Assert.IsTrue(elements.TryGetReaction(reaction, out var definition), $"reaction {reaction}");
                Assert.IsNotNull(definition.Visual, $"reaction {reaction}");
            }
        }

        [Test]
        public void NoReferencedMaterialUsesABuiltInShader()
        {
            foreach (var (label, prefab) in Present())
            {
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int slot = 0; slot < materials.Length; slot++)
                    {
                        var material = materials[slot];
                        // A particle renderer's second slot is the trail material; it is legitimately empty
                        // when the system has no trails.
                        if (material == null && slot == 1 && renderer is ParticleSystemRenderer &&
                            !renderer.GetComponent<ParticleSystem>().trails.enabled)
                            continue;
                        // Trail-only systems (render mode None) draw no particle quads, so slot 0 stays empty.
                        if (material == null && slot == 0 && renderer is ParticleSystemRenderer psr &&
                            psr.renderMode == ParticleSystemRenderMode.None)
                            continue;
                        Assert.IsNotNull(material, $"{label}: {renderer.name} has an empty material slot {slot}");
                        Assert.IsTrue(VfxPackImporter.IsUrpCompatible(material),
                            $"{label}: {renderer.name} uses '{material.shader.name}' ({material.name})");
                    }
                }
            }
        }

        [Test]
        public void OurPrefabsCarryNoThirdPartyScriptsOrLights()
        {
            foreach (var (label, prefab) in Present())
            {
                foreach (var transform in prefab.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject),
                        $"{label}: missing script on {transform.name}");
                foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var ns = behaviour.GetType().Namespace ?? "";
                    Assert.IsTrue(ns.StartsWith("BuyucuArena"), $"{label}: {behaviour.GetType().FullName} on {behaviour.name}");
                }
                Assert.IsEmpty(prefab.GetComponentsInChildren<Light>(true), $"{label}: realtime light in a spell effect");
                Assert.IsEmpty(prefab.GetComponentsInChildren<AudioSource>(true), $"{label}: audio in a spell effect");
            }
        }

        [Test]
        public void NoVisualDependsOnMagicArsenal()
        {
            foreach (var (label, prefab) in Present())
            {
                var path = AssetDatabase.GetAssetPath(prefab);
                var dependencies = AssetDatabase.GetDependencies(path, true);
                Assert.IsFalse(dependencies.Any(d => d.Contains("MagicArsenal")), $"{label} depends on Magic Arsenal assets");
            }
        }

        [Test]
        public void ImpactTimersStayShortEnoughForEightPlayers()
        {
            foreach (var spell in LoadSpells().Spells)
            {
                var timed = spell.ImpactVisual.GetComponent<TimedEffect>();
                if (timed == null) continue;
                Assert.LessOrEqual(timed.TotalSeconds, 5f, $"{spell.name} impact lingers too long");
            }
        }

        [Test]
        public void PackMaterialsAreConvertedToUrp()
        {
            if (!AssetDatabase.IsValidFolder(VfxPackImporter.PackRoot)) Assert.Ignore("No VFX packs imported.");
            var bad = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { VfxPackImporter.PackRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var shader = AssetDatabase.LoadAssetAtPath<Material>(path)?.shader;
                if (shader == null) continue;
                // Particle shaders from the built-in pipeline render pink in URP.
                if (shader.name.StartsWith("Particles/") || shader.name.StartsWith("Legacy Shaders/") || shader.name.StartsWith("Mobile/"))
                    bad.Add($"{path} -> {shader.name}");
            }
            Assert.IsEmpty(bad, "Run Buyucu Arena > Convert VFX Pack Materials:\n" + string.Join("\n", bad));
        }

        [TestCase("Universal Render Pipeline/Particles/Unlit", true)]
        [TestCase("Universal Render Pipeline/Unlit", true)]
        [TestCase("Cartoon FX/Remaster/Particle Ubershader", true)]
        [TestCase("Particles/Standard Unlit", false)]
        [TestCase("Legacy Shaders/Particles/Additive", false)]
        [TestCase("Standard", false)]
        [TestCase("Hidden/InternalErrorShader", false)]
        [TestCase("", false)]
        public void ShaderNameClassification(string shaderName, bool expected) =>
            Assert.AreEqual(expected, VfxPackImporter.IsUrpShaderName(shaderName));

        [Test]
        public void TimedEffectTotalIsPlayPlusFade()
        {
            var go = new GameObject("timed");
            try
            {
                var timed = go.AddComponent<TimedEffect>();
                Assert.AreEqual(timed.PlaySeconds + 0.5f, timed.TotalSeconds, 0.001f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

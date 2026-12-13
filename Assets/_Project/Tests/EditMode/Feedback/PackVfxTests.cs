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
                yield return ($"{n}.CastGround", spell.CastGroundVisual);
                yield return ($"{n}.Link", spell.LinkVisual);
                yield return ($"{n}.Fall", spell.FallVisual);
                yield return ($"{n}.Projectile", spell.ProjectileVisual);
                yield return ($"{n}.Impact", spell.ImpactVisual);
                yield return ($"{n}.Telegraph", spell.TelegraphVisual);
                yield return ($"{n}.Decor", spell.AreaDecorVisual);
            }
            var elements = LoadElements();
            foreach (var kind in new[] { StatusKind.Burning, StatusKind.Wet, StatusKind.Chilled, StatusKind.Frozen, StatusKind.Stunned })
                if (elements.TryGetStatus(kind, out var status)) yield return ($"Status.{kind}", status.Visual);
            for (byte zone = 1; zone <= 4; zone++)
                if (elements.TryGetZone(zone, out var definition)) yield return ($"Zone.{zone}", definition.Visual);
            foreach (var dash in AllDashes())
            {
                yield return ($"{dash.name}.Visual", dash.Visual);
                yield return ($"{dash.name}.LandVisual", dash.LandVisual);
            }
            for (byte reaction = 1; reaction <= 6; reaction++)
                if (elements.TryGetReaction(reaction, out var definition)) yield return ($"Reaction.{reaction}", definition.Visual);
        }

        private static IEnumerable<BuyucuArena.Movement.DashDefinition> AllDashes() =>
            AssetDatabase.FindAssets("t:DashDefinition", new[] { DashAssetBuilder.Folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<BuyucuArena.Movement.DashDefinition>(AssetDatabase.GUIDToAssetPath(g)));

        private static IEnumerable<(string label, GameObject prefab)> Present() =>
            AllVisuals().Where(v => v.prefab != null);

        private static readonly string[] LightSpells =
            { "FireBolt", "Spark", "IceLance", "IceShards", "Lightning", "WaterBead", "Pebble", "RubbleVolley" };

        private static readonly string[] FireSpells = { "FireBolt", "Spark", "Blast", "LavaPool", "Meteor" };
        private static readonly string[] WaterSpells = { "WaterBead", "Undertow", "Shallows", "FoamRing", "Tide" };
        private static readonly string[] EarthSpells = { "Pebble", "RockHammer", "FaultStrike", "RubbleVolley", "Collapse", "Quake" };

        [Test]
        public void EverySpellHasItsVisuals()
        {
            foreach (var spell in LoadSpells().Spells)
            {
                Assert.IsNotNull(spell.ImpactVisual, $"{spell.name} has no impact visual");
                Assert.IsNotNull(spell.CastVisual, $"{spell.name} has no caster cast visual");
                if (spell.Kind == SpellKind.Projectile)
                {
                    Assert.IsNotNull(spell.ProjectileVisual, $"{spell.name} has no projectile visual");
                }
                else
                {
                    Assert.IsNotNull(spell.TelegraphVisual, $"{spell.name} has no area telegraph");
                    Assert.IsNotNull(spell.LinkVisual, $"{spell.name} has no caster-to-target link");
                    Assert.IsNotNull(spell.LinkVisual.GetComponent<CastLink>(), $"{spell.name} link has no CastLink");
                }
                if (!LightSpells.Contains(spell.name))
                    Assert.IsNotNull(spell.CastGroundVisual, $"{spell.name} has no feet glow (medium and ultimate spells)");
            }
            foreach (var name in new[] { "Meteor", "GlacialAge" })
            {
                var spell = LoadSpells().Spells.First(x => x.name == name);
                Assert.IsNotNull(spell.FallVisual, $"{name} has no falling body");
                Assert.IsNotNull(spell.FallVisual.GetComponent<FallingBody>(), $"{name} fall has no FallingBody");
            }
        }

        private static string CastSignature(GameObject prefab) =>
            string.Join(";", prefab.GetComponentsInChildren<ParticleSystem>(true).Select(ps =>
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                var shape = ps.shape;
                // Shape only: layer names are unique per spell and would make any two casts "different".
                return $"{r.renderMode}|{r.alignment}|{(shape.enabled ? shape.shapeType.ToString() : "none")}|" +
                       $"{shape.angle:0.#}|{shape.rotation}|{ps.main.startDelay.constantMax:0.##}|{ps.emission.burstCount}";
            }).OrderBy(x => x));

        [Test]
        public void EveryCastVisualIsItsOwnPrefabWithItsOwnSignature()
        {
            var spells = LoadSpells().Spells.ToList();
            Assert.AreEqual(27, spells.Count, "expected the 27 spells");
            Assert.AreEqual(27, spells.Select(x => x.Id).Distinct().Count(), "spell ids must be unique");
            var paths = new Dictionary<string, string>();
            var signatures = new Dictionary<string, string>();
            foreach (var spell in spells)
            {
                string path = AssetDatabase.GetAssetPath(spell.CastVisual);
                Assert.IsFalse(paths.TryGetValue(path, out var otherPath), $"{spell.name} shares its cast prefab with {otherPath}");
                paths[path] = spell.name;
                Assert.GreaterOrEqual(spell.CastVisual.GetComponentsInChildren<ParticleSystem>(true).Length, 3,
                    $"{spell.name} cast signature is too thin");
                string signature = CastSignature(spell.CastVisual);
                Assert.IsFalse(signatures.TryGetValue(signature, out var other), $"{spell.name} cast looks the same as {other}");
                signatures[signature] = spell.name;
            }
            foreach (var name in FireSpells.Concat(WaterSpells).Concat(EarthSpells))
                Assert.IsTrue(paths.ContainsValue(name), $"{name} has no cast visual");
        }

        [Test]
        public void CastVisualsAreShortEnoughToStayReadable()
        {
            foreach (var spell in LoadSpells().Spells)
            {
                var pooled = spell.CastVisual.GetComponent<PooledEffect>();
                Assert.IsNotNull(pooled, $"{spell.name} cast visual is not pooled");
                Assert.LessOrEqual(pooled.Lifetime, 1.0f, $"{spell.name} cast visual lingers too long");
            }
        }

        [Test]
        public void ProjectilesHaveACoreAndATrail()
        {
            foreach (var spell in LoadSpells().Spells.Where(x => x.Kind == SpellKind.Projectile))
            {
                Assert.IsNotNull(spell.ProjectileVisual.GetComponentInChildren<TrailRenderer>(true), $"{spell.name} has no trail");
                Assert.GreaterOrEqual(spell.ProjectileVisual.GetComponentsInChildren<ParticleSystem>(true).Length, 2,
                    $"{spell.name} needs a core and a glow");
            }
        }

        [Test]
        public void NoLayerFellBackToTheFallbackMaterial()
        {
            var fallback = AssetDatabase.LoadAssetAtPath<Material>(VfxPrefabTools.FallbackMaterialPath);
            foreach (var (label, prefab) in Present())
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        Assert.AreNotSame(fallback, material, $"{label}: {renderer.name} lost its pack material and uses the fallback");
        }

        [Test]
        public void EveryRendererHasATextureUnlessItsShaderIsProcedural()
        {
            foreach (var (label, prefab) in Present())
            {
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is TrailRenderer || renderer is LineRenderer) continue; // vertex-coloured ribbons
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null) continue;
                        if (material.shader.name.Contains("Procedural")) continue;
                        // Cartoon FX ships a deliberately invisible material for systems that only draw trails.
                        if (material.name.EndsWith("hidden") && renderer.GetComponent<ParticleSystem>().trails.enabled) continue;
                        Texture main = null;
                        if (material.HasProperty("_BaseMap")) main = material.GetTexture("_BaseMap");
                        if (main == null && material.HasProperty("_MainTex")) main = material.GetTexture("_MainTex");
                        Assert.IsNotNull(main, $"{label}: {renderer.name} ({material.name}, {material.shader.name}) draws without a texture");
                    }
                }
            }
        }

        [Test]
        public void RubbleVolleyCastFansAtTheRealPelletSpread()
        {
            var spell = LoadSpells().Spells.First(x => x.name == "RubbleVolley");
            var yaws = spell.CastVisual.GetComponentsInChildren<ParticleSystem>(true)
                .Where(ps => ps.shape.enabled && ps.shape.shapeType == ParticleSystemShapeType.Cone &&
                             ps.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Mesh &&
                             ps.shape.angle < 3f)
                .Select(ps => Mathf.RoundToInt(ps.shape.rotation.y)).OrderBy(y => y).ToArray();
            Assert.AreEqual(new[] { -10, 0, 10 }, yaws, "cast pellets must match the 10 degree volley spread");
        }

        [Test]
        public void EarthDebrisIsOpaqueRock()
        {
            foreach (var name in EarthSpells)
            {
                var spell = LoadSpells().Spells.First(x => x.name == name);
                var meshSystems = spell.ImpactVisual.GetComponentsInChildren<ParticleSystemRenderer>(true)
                    .Where(r => r.renderMode == ParticleSystemRenderMode.Mesh && r.sharedMaterial != null && r.sharedMaterial.name == "RockChunk").ToList();
                Assert.IsNotEmpty(meshSystems, $"{name} impact has no rock debris");
                foreach (var r in meshSystems)
                    Assert.AreEqual(0f, r.sharedMaterial.GetFloat("_Surface"), $"{name}: rock debris must be opaque");
                if (spell.Kind == SpellKind.Projectile)
                    Assert.IsNotNull(spell.ProjectileVisual.GetComponentInChildren<MeshRenderer>(true), $"{name} projectile has no rock body");
            }
        }

        [Test]
        public void ShallowsZoneIsCalmWaterNotAHazardLook()
        {
            Assert.IsTrue(LoadElements().TryGetZone(3, out var zone));
            Assert.IsTrue(LoadElements().TryGetZone(1, out var lava));
            Assert.AreNotSame(lava.Visual, zone.Visual);
            Assert.IsNotNull(zone.Visual.GetComponent<PooledEffect>());
            foreach (var renderer in zone.Visual.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials.Where(m => m != null))
                    Assert.IsFalse(material.name.Contains("Ember") || material.name.Contains("Fire") || material.name.Contains("Tongue"),
                        $"Shallows uses a fire material: {material.name}");
            foreach (var system in zone.Visual.GetComponentsInChildren<ParticleSystem>(true))
                Assert.GreaterOrEqual(system.main.gravityModifier.constant, 0f, "Shallows must not rise like flames");
        }

        [Test]
        public void FireTrailZoneHasItsOwnSmallLightFreeLook()
        {
            var elements = LoadElements();
            Assert.IsTrue(elements.TryGetZone(4, out var trail), "zone 4 (Ateş İzi)");
            Assert.IsTrue(elements.TryGetZone(1, out var burning));
            Assert.IsNotNull(trail.Visual, "the fire trail needs its own visual");
            Assert.AreNotSame(burning.Visual, trail.Visual, "the fire trail must not reuse Yanan Zemin");
            Assert.IsNotNull(trail.Visual.GetComponent<PooledEffect>(), "zone visuals are pooled");
            Assert.IsEmpty(trail.Visual.GetComponentsInChildren<Light>(true), "no realtime light on a trail left every few steps");
            foreach (var system in trail.Visual.GetComponentsInChildren<ParticleSystem>(true))
                Assert.LessOrEqual(system.main.maxParticles, 80, $"{system.name} is too heavy for a trail dropped every few steps");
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
            for (byte zone = 1; zone <= 4; zone++)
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

        /// <summary>
        /// Unity ignores a velocity or force module whose axes use different curve modes and logs
        /// "Particle Velocity curves must all be in the same mode" for it every time it plays.
        /// </summary>
        [Test]
        public void VelocityAndForceAxesShareOneCurveMode()
        {
            var bad = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var v = ps.velocityOverLifetime;
                    if (v.enabled && (Mixed(v.x, v.y, v.z) || Mixed(v.orbitalX, v.orbitalY, v.orbitalZ)
                        || Mixed(v.orbitalOffsetX, v.orbitalOffsetY, v.orbitalOffsetZ)))
                        bad.Add($"{path} -> {ps.name} (velocity)");
                    var f = ps.forceOverLifetime;
                    if (f.enabled && Mixed(f.x, f.y, f.z)) bad.Add($"{path} -> {ps.name} (force)");
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        private static bool Mixed(ParticleSystem.MinMaxCurve x, ParticleSystem.MinMaxCurve y, ParticleSystem.MinMaxCurve z) =>
            x.mode != y.mode || y.mode != z.mode;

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

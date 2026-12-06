using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Particle materials textured with the Kenney Particle Pack (CC0). One sprite per material;
    /// round sprites get a random start rotation (see <see cref="CreateSystem"/>) so repeats do not look stamped.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        public const string KenneyMaterialPrefix = "Kenney";

        public struct KenneyMats
        {
            /// <summary>Billowing fire puff (additive).</summary>
            public Material Fire;
            /// <summary>Upright flame tongue (additive); keeps its orientation.</summary>
            public Material Tongue;
            /// <summary>Soft grey smoke (alpha blended).</summary>
            public Material Smoke;
            /// <summary>Smoke shape drawn additively: frost mist, steam glow.</summary>
            public Material Mist;
            /// <summary>Forked lightning sprite (additive).</summary>
            public Material Bolt;
            /// <summary>Four-point sparkle (additive): ice glints, snow, motes.</summary>
            public Material Glint;
            /// <summary>Curved wind swirl (additive).</summary>
            public Material Twirl;
        }

        public static readonly string[] KenneyMaterialPaths =
        {
            MaterialsFolder + "/KenneyFire.mat", MaterialsFolder + "/KenneyTongue.mat",
            MaterialsFolder + "/KenneySmoke.mat", MaterialsFolder + "/KenneyMist.mat",
            MaterialsFolder + "/KenneyBolt.mat", MaterialsFolder + "/KenneyGlint.mat",
            MaterialsFolder + "/KenneyTwirl.mat",
        };

        private static KenneyMats? _kenney;
        private static HashSet<Material> _uprightKenney;

        private static KenneyMats K => _kenney ??= BuildKenneyMaterials();

        private static KenneyMats BuildKenneyMaterials()
        {
            EnsureFolders();
            var mats = new KenneyMats
            {
                Fire = KenneyMaterial("KenneyFire", "fire_01", additive: true),
                Tongue = KenneyMaterial("KenneyTongue", "flame_05", additive: true, KenneyParticleImport.SharedMaxSize),
                Smoke = KenneyMaterial("KenneySmoke", "smoke_04", additive: false),
                Mist = KenneyMaterial("KenneyMist", "smoke_07", additive: true),
                Bolt = KenneyMaterial("KenneyBolt", "spark_01", additive: true),
                Glint = KenneyMaterial("KenneyGlint", "magic_05", additive: true, KenneyParticleImport.SharedMaxSize),
                Twirl = KenneyMaterial("KenneyTwirl", "twirl_01", additive: true),
            };
            _uprightKenney = new HashSet<Material> { mats.Tongue };
            return mats;
        }

        private static Material KenneyMaterial(string materialName, string sprite, bool additive,
            int maxSize = KenneyParticleImport.ParticleMaxSize)
        {
            var material = LoadOrCreateMaterial(MaterialsFolder + "/" + materialName + ".mat", ParticlesUnlitShader);
            SetupTransparent(material, additive, KenneyParticleImport.Load(sprite, maxSize), Color.white);
            return material;
        }

        /// <summary>Round Kenney sprites turn randomly; the upright flame tongue only wobbles.</summary>
        private static void ApplyKenneyRotation(ParticleSystem ps, Material material)
        {
            if (material == null) return;
            var main = ps.main;
            if (_kenney.HasValue && _uprightKenney.Contains(material))
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            else if (_kenney.HasValue && IsKenneyMaterial(material))
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        }

        private static bool IsKenneyMaterial(Material material)
        {
            var k = _kenney.Value;
            return material == k.Fire || material == k.Smoke || material == k.Mist
                || material == k.Bolt || material == k.Glint || material == k.Twirl;
        }
    }
}

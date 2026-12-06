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
        private const string KenneyTongueName = "KenneyTongue";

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

        private static KenneyMats K => _kenney ??= BuildKenneyMaterials();

        private static KenneyMats BuildKenneyMaterials()
        {
            EnsureFolders();
            KenneyParticleImport.EnsureImported();
            return new KenneyMats
            {
                Fire = KenneyMaterial("KenneyFire", "fire_01", additive: true),
                Tongue = KenneyMaterial("KenneyTongue", "flame_05", additive: true),
                Smoke = KenneyMaterial("KenneySmoke", "smoke_04", additive: false),
                Mist = KenneyMaterial("KenneyMist", "smoke_07", additive: true),
                Bolt = KenneyMaterial("KenneyBolt", "spark_01", additive: true),
                Glint = KenneyMaterial("KenneyGlint", "magic_05", additive: true),
                Twirl = KenneyMaterial("KenneyTwirl", "twirl_01", additive: true),
            };
        }

        private static Material KenneyMaterial(string materialName, string sprite, bool additive)
        {
            var material = LoadOrCreateMaterial(MaterialsFolder + "/" + materialName + ".mat", ParticlesUnlitShader);
            SetupTransparent(material, additive, KenneyParticleImport.Load(sprite), Color.white);
            return material;
        }

        /// <summary>Round Kenney sprites turn randomly; the flame tongue must stay upright.</summary>
        private static bool RotatesRandomly(Material material) =>
            material != null && material.name.StartsWith(KenneyMaterialPrefix, System.StringComparison.Ordinal)
            && material.name != KenneyTongueName;

        private static void ApplyKenneyRotation(ParticleSystem ps, Material material)
        {
            var main = ps.main;
            if (RotatesRandomly(material))
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            else if (material != null && material.name == KenneyTongueName)
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        }
    }
}

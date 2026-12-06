using System.Linq;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    public class KenneyVfxTests
    {
        private const string Prefabs = FeedbackAssetBuilder.EffectsFolder + "/Prefabs/";

        [Test]
        public void KenneyMaterialsExistAndUseParticlePackTextures()
        {
            foreach (var path in FeedbackAssetBuilder.KenneyMaterialPaths)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(material, $"Missing material {path}; run Build Feedback Assets");
                var texture = material.GetTexture("_BaseMap");
                Assert.IsNotNull(texture, $"{path} has no texture");
                StringAssert.StartsWith(KenneyParticleImport.Folder, AssetDatabase.GetAssetPath(texture));
            }
        }

        [Test]
        public void KenneyParticleTexturesAreImportedAsTransparentMasks()
        {
            foreach (var path in FeedbackAssetBuilder.KenneyMaterialPaths)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Material>(path).GetTexture("_BaseMap");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                Assert.LessOrEqual(importer.maxTextureSize, KenneyParticleImport.SharedMaxSize, path);
                Assert.IsTrue(importer.alphaIsTransparency, path);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode, path);
                Assert.IsTrue(importer.mipmapEnabled, path);
            }
        }

        [Test]
        public void FireBoltProjectileFlameUsesKenneyFire()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackAssetBuilder.FireBoltProjectilePath);
            var flame = prefab.transform.Find("Flame");
            Assert.IsNotNull(flame, "FireBoltProjectile has no 'Flame' child; rebuild the feedback assets");
            StringAssert.StartsWith(FeedbackAssetBuilder.KenneyMaterialPrefix,
                flame.GetComponent<ParticleSystemRenderer>().sharedMaterial.name);
        }

        [TestCase("BlastTelegraph")]
        [TestCase("MeteorTelegraph")]
        [TestCase("GlacialAgeTelegraph")]
        [TestCase("CycloneTelegraph")]
        public void GameplayTelegraphsKeepTheirProceduralMaterials(string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefabName + ".prefab");
            Assert.IsNotNull(prefab, prefabName);
            var meshes = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.IsNotEmpty(meshes, prefabName);
            Assert.IsFalse(meshes.Any(r => r.sharedMaterial.name.StartsWith(FeedbackAssetBuilder.KenneyMaterialPrefix)),
                $"{prefabName} ring/rune must stay procedural so the radius stays readable");
        }
    }
}

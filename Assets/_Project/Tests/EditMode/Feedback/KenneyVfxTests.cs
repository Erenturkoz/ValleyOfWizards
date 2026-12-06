using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Feedback
{
    public class KenneyVfxTests
    {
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
        public void KenneyTexturesAreImportedAsSmallTransparentMasks()
        {
            foreach (var path in FeedbackAssetBuilder.KenneyMaterialPaths)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Material>(path).GetTexture("_BaseMap");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                Assert.AreEqual(KenneyParticleImport.MaxSize, importer.maxTextureSize);
                Assert.IsTrue(importer.alphaIsTransparency);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
                Assert.IsTrue(importer.mipmapEnabled);
            }
        }

        [Test]
        public void FireBoltProjectileFlameUsesKenneyFire()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackAssetBuilder.FireBoltProjectilePath);
            var core = prefab.transform.Find("Flame").GetComponent<ParticleSystemRenderer>();
            StringAssert.StartsWith(FeedbackAssetBuilder.KenneyMaterialPrefix, core.sharedMaterial.name);
        }
    }
}

using System.Linq;
using BuyucuArena.Editor;
using BuyucuArena.UI;
using FishNet.Object;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuyucuArena.Tests.UI
{
    public class MainMenuVignetteTests
    {
        private GameObject _vignette;
        private Scene _scene;

        // Moved into a throwaway preview scene right after it is built, so nothing stays in (or keeps
        // dirtying) the scene that is open; the test runner's untitled scene cannot host an additive one.
        [OneTimeSetUp]
        public void Build()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _vignette = MainMenuVignetteBuilder.CreateVignette();
            SceneManager.MoveGameObjectToScene(_vignette, _scene);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void BuildsInsideItsOwnScene()
        {
            Assert.AreEqual(_scene, _vignette.scene);
        }

        [Test]
        public void PlacesThreeMagesWithTheThreeClassMaterials()
        {
            var mages = _vignette.transform.Find(MainMenuVignetteBuilder.MagesName);
            Assert.IsNotNull(mages);
            Assert.AreEqual(3, mages.childCount);
            for (int kit = 0; kit < 3; kit++)
            {
                var expected = AssetDatabase.LoadAssetAtPath<Material>(ClassTextureBuilder.ClassMaterialPath(kit));
                var mage = mages.GetChild(kit);
                var body = mage.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(r => r.name == MageVisualBuilder.BodyRendererName).ToArray();
                Assert.IsNotEmpty(body, $"Mage {kit} has no body renderer");
                Assert.That(body.All(r => r.sharedMaterials.All(m => m == expected)), $"Mage {kit} is not tinted with MageClass{kit}");
                Assert.IsNotNull(mage.GetComponentInChildren<Animator>().runtimeAnimatorController, $"Mage {kit} cannot idle");
                Assert.IsNotNull(mage.GetComponent<MenuIdleOffset>());
            }
        }

        [Test]
        public void HasNoNetworkedObjects()
        {
            Assert.IsEmpty(_vignette.GetComponentsInChildren<NetworkObject>(true));
            Assert.IsEmpty(_vignette.GetComponentsInChildren<NetworkBehaviour>(true));
        }

        [Test]
        public void StaysCheapOnLights()
        {
            var lights = MainMenuVignetteBuilder.PointLights(_vignette);
            Assert.That(lights.Count, Is.InRange(1, MainMenuVignetteBuilder.MaxPointLights));
            Assert.That(lights.All(l => l.shadows == LightShadows.None), "Vignette point lights must be shadowless");
        }

        [Test]
        public void EmbersRiseFromAFlatLayerAboveTheFloor()
        {
            var embers = _vignette.GetComponentsInChildren<ParticleSystem>(true).First(p => p.name == "Embers");
            var shape = embers.shape;
            // The box emits along local +Z; pitched -90 that is world up, so local Z must be the thin axis.
            Assert.AreEqual(-90f, shape.rotation.x, 0.01f);
            Assert.That(shape.scale.z, Is.LessThan(shape.scale.x).And.LessThan(shape.scale.y));
            Assert.That(embers.transform.position.y - shape.scale.z * 0.5f, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void ParticlesUseUnscaledTimeAndAdditiveKenneyMaterials()
        {
            var systems = _vignette.GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(systems.Length, Is.GreaterThanOrEqualTo(2));
            foreach (var ps in systems)
            {
                Assert.IsTrue(ps.main.useUnscaledTime, ps.name);
                var material = ps.GetComponent<ParticleSystemRenderer>().sharedMaterial;
                Assert.IsNotNull(material, ps.name);
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.One, material.GetFloat("_DstBlend"), ps.name);
                StringAssert.StartsWith("Assets/ThirdParty/Kenney/", AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")));
            }
        }

        [Test]
        public void MagesStandRightOfTheMenuColumn()
        {
            // The menu column + scrim cover roughly the left 40 % of a 16:9 screen.
            var camera = new GameObject("TestCamera").AddComponent<Camera>();
            try
            {
                camera.fieldOfView = MainMenuVignetteBuilder.CameraFieldOfView;
                camera.aspect = 16f / 9f;
                camera.transform.position = MainMenuVignetteBuilder.CameraPosition;
                camera.transform.rotation = Quaternion.LookRotation(
                    MainMenuVignetteBuilder.CameraTarget - MainMenuVignetteBuilder.CameraPosition, Vector3.up);
                foreach (Transform mage in _vignette.transform.Find(MainMenuVignetteBuilder.MagesName))
                {
                    var viewport = camera.WorldToViewportPoint(mage.position + Vector3.up);
                    Assert.That(viewport.x, Is.InRange(0.42f, 0.95f), $"{mage.name} at viewport x {viewport.x:F2}");
                    Assert.That(viewport.z, Is.GreaterThan(0f));
                }
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}

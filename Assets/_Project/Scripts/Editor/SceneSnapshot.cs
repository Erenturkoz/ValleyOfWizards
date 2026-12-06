using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Conductor tool: renders a few still images of Arena_Dev (and the Mage visual, if present)
    /// to Logs/snapshots so changes to art can be checked without opening the editor.
    /// Run in batch mode WITHOUT -nographics.
    /// </summary>
    public static class SceneSnapshot
    {
        const string OutFolder = "Logs/snapshots";
        const string MageVisualPath = "Assets/_Project/Characters/MageVisual.prefab";
        const string DummyPath = "Assets/_Project/Prefabs/TrainingDummy.prefab";

        public static void Capture()
        {
            Directory.CreateDirectory(OutFolder);
            EditorSceneManager.OpenScene(ArenaDevSceneBuilder.ScenePath, OpenSceneMode.Single);

            var mage = AssetDatabase.LoadAssetAtPath<GameObject>(MageVisualPath);
            if (mage != null)
            {
                var mats = new[]
                {
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Characters/Materials/MageClass0.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Characters/Materials/MageClass1.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Characters/Materials/MageClass2.mat"),
                };
                for (int i = 0; i < 3; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(mage);
                    go.transform.position = new Vector3(-1.5f + 1.5f * i, 0f, 0f);
                    go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    if (mats[i] != null)
                        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                            if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("MageClass"))
                                r.sharedMaterial = mats[i];
                    SampleIdle(go);
                }
            }

            var dummy = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPath);
            if (dummy != null)
            {
                for (int v = 0; v < 4; v++)
                {
                    var d = (GameObject)PrefabUtility.InstantiatePrefab(dummy);
                    d.transform.position = new Vector3(3.5f + 1.6f * v, 0f, 1f);
                    d.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
                    var model = d.transform.Find("Graphics/Model");
                    if (model != null)
                        for (int c = 0; c < model.childCount; c++)
                            model.GetChild(c).gameObject.SetActive(c == v);
                    SampleIdle(d);
                }
            }

            Shot("01_overview", new Vector3(0f, 55f, -48f), new Vector3(0f, 0f, 0f), 50f);
            Shot("02_player_view", new Vector3(0f, 3.2f, -9f), new Vector3(0f, 1.2f, 6f), 60f);
            Shot("03_characters", new Vector3(1f, 1.6f, -4.2f), new Vector3(1f, 1.0f, 0f), 45f);
            Shot("05_dummies", new Vector3(6f, 1.8f, -5f), new Vector3(6f, 1.0f, 1f), 50f);
            Shot("04_corner",new Vector3(25f, 6f, 25f), new Vector3(35f, 1f, 35f), 60f);
            Debug.Log("[SceneSnapshot] done → " + Path.GetFullPath(OutFolder));
        }

        static void SampleIdle(GameObject go)
        {
            var animator = go.GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name.EndsWith("Idle_A"))
                {
                    clip.SampleAnimation(animator.gameObject, 0.3f);
                    return;
                }
            }
        }

        static void Shot(string name, Vector3 from, Vector3 lookAt, float fov)
        {
            var camGo = new GameObject("SnapshotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = from;
            cam.transform.LookAt(lookAt);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutFolder, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }
    }
}

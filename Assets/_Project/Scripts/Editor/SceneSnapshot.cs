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
            if (mage != null) LobbyShot(mage);
            if (mage != null) PlayerCameraShots(mage);
            Shot("05_dummies", new Vector3(6f, 1.8f, -5f), new Vector3(6f, 1.0f, 1f), 50f);
            Shot("04_corner",new Vector3(25f, 6f, 25f), new Vector3(35f, 1f, 35f), 60f);
            PickupShots();
            VfxShots();
            DashShots();
            Debug.Log("[SceneSnapshot] done → " + Path.GetFullPath(OutFolder));
        }

        // Mirrors SpectatorCamera's static lobby overview (pivot (0,1,0), pitch 35°, distance 32, yaw 0, 60° FOV)
        // with 8 Mages on the LobbyShowcaseLayout arc.
        static void LobbyShot(GameObject mage)
        {
            var spawned = new System.Collections.Generic.List<GameObject>();
            var pivot = new Vector3(0f, 1f, 0f);
            var camRot = Quaternion.Euler(35f, BuyucuArena.Player.SpectatorCamera.LobbyOverviewYaw, 0f);
            var camPos = pivot - camRot * Vector3.forward * 32f;
            const int count = 8;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = BuyucuArena.UI.LobbyShowcaseLayout.WorldSlot(BuyucuArena.UI.LobbyShowcaseLayout.Anchor,
                    BuyucuArena.Player.SpectatorCamera.LobbyOverviewYaw, i, count,
                    BuyucuArena.UI.LobbyShowcaseLayout.Radius, BuyucuArena.UI.LobbyShowcaseLayout.StepDegrees);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(mage);
                go.transform.position = new Vector3(p.x, 0f, p.y);
                var toCam = camPos - go.transform.position; toCam.y = 0f;
                go.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
                SampleIdle(go);
                spawned.Add(go);
            }
            var camGo = new GameObject("LobbyCam");
            camGo.transform.SetPositionAndRotation(camPos, camRot);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            Render(cam, "06_lobby");
            Object.DestroyImmediate(camGo);
            foreach (var go in spawned) Object.DestroyImmediate(go);
        }

        // Mirrors PlayerCameraBinder + CinemachineThirdPersonFollow (CameraTarget 1.6 m, arm 0.3 m)
        // behind a running Mage, at the default and the closest zoom, plus a side view of the staff.
        static void PlayerCameraShots(GameObject mage)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(mage);
            go.transform.SetPositionAndRotation(new Vector3(-8f, 0f, -14f), Quaternion.identity);
            SampleClip(go, "Running_A", 0.25f);
            Vector3 target = go.transform.position + Vector3.up * 1.6f;
            PlayerCam("07_player_cam_default", target, BuyucuArena.Player.CameraZoomRules.DefaultDistance, 10f);
            PlayerCam("08_player_cam_close", target, BuyucuArena.Player.CameraZoomRules.MinDistance, 10f);
            Shot("09_staff_run_side", target + new Vector3(3.2f, 0.1f, 0.3f), target + new Vector3(0f, -0.1f, 0f), 45f);
            SampleClip(go, "Walking_A", 0.5f);
            Shot("10_staff_walk_front", target + new Vector3(1.2f, 0.4f, 3.2f), target + new Vector3(0f, -0.1f, 0f), 45f);
            Object.DestroyImmediate(go);
        }

        static void PlayerCam(string name, Vector3 target, float distance, float pitch)
        {
            var rot = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 hand = target + BuyucuArena.Player.CameraZoomRules.ShoulderOffset(distance) + Vector3.up * 0.3f;
            var camGo = new GameObject("PlayerCam");
            camGo.transform.SetPositionAndRotation(hand - rot * Vector3.forward * distance, rot);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            Render(cam, name);
            Object.DestroyImmediate(camGo);
        }

        const string EffectsFolder = "Assets/_Project/Effects/Prefabs/";

        // Effect prefabs simulated to a mid-life time on the arena floor, four per shot.
        static void VfxShots()
        {
            VfxGroup("11_vfx_fire", new (string, float)[]
            {
                ("FireBoltImpact", 0.2f), ("BlastExplosion", 0.3f),
                ("Elements/StatusBurning", 1.2f), ("Elements/ZoneFirestorm", 1.5f),
            });
            VfxGroup("12_vfx_lightning_ice", new (string, float)[]
            {
                ("LightningProjectile", 0.5f), ("LightningImpact", 0.1f),
                ("IceLanceImpact", 0.2f), ("Elements/ReactionElectrocute", 0.12f),
            });
            VfxGroup("13_vfx_steam_wind", new (string, float)[]
            {
                ("Elements/ReactionSteam", 0.5f), ("Elements/ZoneBurningGround", 1.5f),
                ("WindBlastBurst", 0.2f), ("FireBoltProjectile", 0.6f),
            });
        }

        // ---- class dashes: 20_dash_fire .. 24_dash_earth, 25_fire_trail (needs the Spell and Feedback builders to have run)

        const float DashZ = 17f;

        static void DashShots()
        {
            DashShot("20_dash_fire", "Fire", 0.4f);
            DashShot("21_dash_frost", "Frost", 0.5f);
            DashShot("22_dash_storm", "Storm", 0.12f);
            DashShot("23_dash_water", "Water", 0.45f);
            DashShot("24_dash_earth", "Earth", 0.4f);
            FireTrailShot("25_fire_trail");
        }

        static BuyucuArena.Movement.DashDefinition LoadDash(string name) =>
            AssetDatabase.LoadAssetAtPath<BuyucuArena.Movement.DashDefinition>($"{DashAssetBuilder.Folder}/{name}Dash.asset");

        // The runner heads +X past a side camera. Follow effects are moved and simulated in 1/30 s steps like the
        // real thing; blink effects are placed at both ends; the Earth dash lands with its slam.
        static void DashShot(string shot, string name, float seconds)
        {
            var dash = LoadDash(name);
            if (dash == null || dash.Visual == null) { Debug.LogWarning("[SceneSnapshot] no dash effect for " + name); return; }
            var spawned = new System.Collections.Generic.List<GameObject>();
            var heading = Quaternion.Euler(0f, 90f, 0f);
            var start = new Vector3(-3f, 0f, DashZ);
            bool blink = dash.Kind == BuyucuArena.Movement.DashKind.Blink;
            float speed = blink || dash.DurationSeconds <= 0f ? 0f : dash.Distance / dash.DurationSeconds;
            var end = start + Vector3.right * dash.Distance;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            spawned.Add(body);

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(dash.Visual);
            spawned.Add(visual);
            visual.transform.SetPositionAndRotation(start, heading);
            if (blink)
            {
                var line = visual.GetComponentInChildren<LineRenderer>(true);
                if (line != null) BuyucuArena.Feedback.DashVisuals.PlaceArc(line, dash.Distance, 7);
                body.transform.position = end + Vector3.up * 0.9f;
                SimulateSystems(visual, seconds);
                if (dash.LandVisual != null)
                {
                    var land = (GameObject)PrefabUtility.InstantiatePrefab(dash.LandVisual);
                    land.transform.SetPositionAndRotation(end, heading);
                    spawned.Add(land);
                    SimulateSystems(land, seconds);
                }
            }
            else
            {
                const float step = 1f / 30f;
                var systems = visual.GetComponentsInChildren<ParticleSystem>();
                foreach (var ps in systems) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                bool first = true;
                float follow = Mathf.Max(dash.DurationSeconds, step);
                for (float t = 0f; t < seconds; t += step)
                {
                    if (t < follow) visual.transform.position += Vector3.right * (speed * step);
                    foreach (var ps in systems) ps.Simulate(step, false, first, true);
                    first = false;
                }
                body.transform.position = visual.transform.position + Vector3.up * 0.9f;
                if (dash.LandVisual != null)
                {
                    var land = (GameObject)PrefabUtility.InstantiatePrefab(dash.LandVisual);
                    land.transform.SetPositionAndRotation(visual.transform.position, Quaternion.identity);
                    spawned.Add(land);
                    SimulateSystems(land, 0.45f);
                }
            }
            var mid = (start + end) * 0.5f;
            Shot(shot, mid + new Vector3(0f, 2.2f, -6f), mid + Vector3.up * 0.7f, 45f);
            foreach (var go in spawned) Object.DestroyImmediate(go);
        }

        // Three trail zones one trail spacing apart next to a Yanan Zemin, to judge the size difference.
        static void FireTrailShot(string shot)
        {
            var trail = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackAssetBuilder.VfxPrefabsFolder + "/Zone_FireTrail.prefab");
            var burning = AssetDatabase.LoadAssetAtPath<GameObject>(FeedbackAssetBuilder.VfxPrefabsFolder + "/Zone_BurningGround.prefab");
            if (trail == null) { Debug.LogWarning("[SceneSnapshot] no fire trail zone"); return; }
            var spawned = new System.Collections.Generic.List<GameObject>();
            float spacing = LoadDash("Fire") != null && LoadDash("Fire").TrailSpacing > 0f ? LoadDash("Fire").TrailSpacing : 0.8f;
            for (int i = 0; i < 4; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(trail);
                go.transform.position = new Vector3(-4f + i * spacing, 0f, DashZ);
                SimulateSystems(go, 0.6f + i * 0.2f);
                spawned.Add(go);
            }
            if (burning != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(burning);
                go.transform.position = new Vector3(1.5f, 0f, DashZ);
                go.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
                SimulateSystems(go, 1.2f);
                spawned.Add(go);
            }
            Shot(shot, new Vector3(-1f, 3.4f, DashZ - 5.5f), new Vector3(-1f, 0f, DashZ), 45f);
            foreach (var go in spawned) Object.DestroyImmediate(go);
        }

        static void SimulateSystems(GameObject go, float seconds)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Simulate(seconds, false, true, true);
            }
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Pause(false);
        }

        // Potions pick their model in Awake at run time, so the stills set the kind themselves.
        static void PickupShots()
        {
            foreach (var potion in Object.FindObjectsByType<BuyucuArena.Feedback.PotionVisual>(FindObjectsSortMode.None))
            {
                foreach (var health in BuyucuArena.Pickups.PickupLayout.HealthPoints)
                {
                    bool isHealth = (potion.transform.position - health).sqrMagnitude < 1f;
                    potion.SetKind(isHealth ? BuyucuArena.Pickups.PotionKind.Health : BuyucuArena.Pickups.PotionKind.Energy);
                    if (isHealth) break;
                }
                foreach (var ps in potion.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(1.5f, false, true, true);
            }
            Shot("14_potion_health", new Vector3(6f, 1.6f, 2.8f), new Vector3(6f, 0.5f, 6f), 45f);
            Shot("15_potion_energy", new Vector3(17f, 1.6f, -3.2f), new Vector3(17f, 0.5f, 0f), 45f);
            Shot("16_potions_far", new Vector3(0f, 4f, -22f), new Vector3(0f, 0.5f, 4f), 60f);
            Shot("17_crate_a", new Vector3(19.5f, 2f, 18f), new Vector3(16.7f, 0.6f, 15f), 45f);
            Shot("18_crate_b", new Vector3(-14.5f, 2f, -17f), new Vector3(-12f, 0.6f, -13.7f), 45f);
            Shot("19_crate_c", new Vector3(17.5f, 2f, -20f), new Vector3(15f, 0.6f, -16.7f), 45f);
        }

        static bool IsAirborne(string path) => path.Contains("Lightning") || path.Contains("FireBolt") || path.Contains("IceLance");

        static void VfxGroup(string name, (string Path, float Time)[] items)
        {
            var spawned = new System.Collections.Generic.List<GameObject>();
            const float z = 17f;
            for (int i = 0; i < items.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EffectsFolder + items[i].Path + ".prefab");
                if (prefab == null) { Debug.LogWarning("[SceneSnapshot] missing " + items[i].Path); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = new Vector3(-3.6f + i * 2.4f, IsAirborne(items[i].Path) ? 1.1f : 0f, z);
                if (items[i].Path.Contains("Zone")) go.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Simulate(items[i].Time, false, true, true);
                }
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Pause(false);
                spawned.Add(go);
            }
            Shot(name, new Vector3(0f, 3.6f, z - 5.5f), new Vector3(0f, 0.9f, z), 45f);
            foreach (var go in spawned) Object.DestroyImmediate(go);
        }

        static void SampleIdle(GameObject go) => SampleClip(go, "Idle_A", 0.3f);

        static void SampleClip(GameObject go, string suffix, float normalizedTime)
        {
            var animator = go.GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name.EndsWith(suffix))
                {
                    clip.SampleAnimation(animator.gameObject, clip.length * normalizedTime);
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
            Render(cam, name);
            Object.DestroyImmediate(camGo);
        }

        static void Render(Camera cam, string name)
        {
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
        }
    }
}

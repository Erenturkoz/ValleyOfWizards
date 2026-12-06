using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Assets
{
    public class DungeonDressingTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
            var leftover = GameObject.Find(DungeonDressing.RootName);
            if (leftover != null) Object.DestroyImmediate(leftover);
        }

        private Transform Cube(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            if (parent != null) cube.transform.SetParent(parent);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            if (parent == null) _created.Add(cube);
            return cube.transform;
        }

        private static List<(Vector3 center, Vector3 size)> Snapshot(params Transform[] roots)
        {
            var result = new List<(Vector3, Vector3)>();
            foreach (var root in roots)
            {
                foreach (var box in root.GetComponentsInChildren<BoxCollider>())
                {
                    var t = box.transform;
                    var scale = t.lossyScale;
                    result.Add((t.TransformPoint(box.center),
                        new Vector3(box.size.x * scale.x, box.size.y * scale.y, box.size.z * scale.z)));
                }
            }
            return result;
        }

        [Test]
        public void ObstacleCollidersUnchanged()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(7f, 1f, 7f);
            _created.Add(ground);

            var walls = new GameObject("Walls");
            _created.Add(walls);
            Cube("Wall_North", walls.transform, new Vector3(0f, 2f, 35.5f), new Vector3(72f, 4f, 1f));
            Cube("Wall_South", walls.transform, new Vector3(0f, 2f, -35.5f), new Vector3(72f, 4f, 1f));
            Cube("Wall_East", walls.transform, new Vector3(35.5f, 2f, 0f), new Vector3(1f, 4f, 72f));
            Cube("Wall_West", walls.transform, new Vector3(-35.5f, 2f, 0f), new Vector3(1f, 4f, 72f));

            var obstacles = new GameObject("Obstacles");
            _created.Add(obstacles);
            Cube("Obstacle", obstacles.transform, new Vector3(15f, 2f, 15f), new Vector3(2f, 4f, 2f));
            Cube("Obstacle", obstacles.transform, new Vector3(-12f, 1.75f, -12f), new Vector3(2f, 3.5f, 2f));
            Cube("Obstacle", obstacles.transform, new Vector3(10f, 0.6f, 0f), new Vector3(4f, 1.2f, 1.2f));
            Cube("Obstacle", obstacles.transform, new Vector3(-10f, 0.6f, 0f), new Vector3(1.2f, 1.2f, 4f));
            Cube("Obstacle", obstacles.transform, new Vector3(0f, 0.6f, 12f), new Vector3(4f, 1.2f, 1.2f));

            var before = Snapshot(walls.transform, obstacles.transform);
            DungeonDressing.Dress(ground.transform, walls.transform, obstacles.transform);
            var after = Snapshot(walls.transform, obstacles.transform);

            Assert.AreEqual(before.Count, after.Count);
            for (int i = 0; i < before.Count; i++)
            {
                Assert.That(Vector3.Distance(before[i].center, after[i].center), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(before[i].size, after[i].size), Is.LessThan(0.001f));
            }

            var root = GameObject.Find(DungeonDressing.RootName);
            Assert.NotNull(root, "Dress must create a dressing root.");
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length, "Dressing must not carry colliders.");
            Assert.That(root.GetComponentsInChildren<Light>(true).Count(l => l.type == LightType.Point), Is.LessThanOrEqualTo(6));
            foreach (var renderer in obstacles.GetComponentsInChildren<MeshRenderer>(true))
                Assert.IsFalse(renderer.enabled, "Old obstacle renderer must be disabled.");

            var dressedObstacles = root.transform.Find("Obstacles");
            Assert.NotNull(dressedObstacles);
            foreach (Transform obstacle in obstacles.transform)
            {
                var box = obstacle.GetComponent<BoxCollider>();
                var area = new Bounds(obstacle.position, obstacle.localScale);
                area.Expand(new Vector3(0.3f, 100f, 0.3f));
                bool any = false;
                var combined = new Bounds();
                foreach (var renderer in dressedObstacles.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!area.Contains(renderer.bounds.center)) continue;
                    if (!any) { combined = renderer.bounds; any = true; }
                    else combined.Encapsulate(renderer.bounds);
                }
                Assert.IsTrue(any, "Obstacle has no dressing.");
                float height = obstacle.localScale.y * box.size.y;
                Assert.That(combined.max.y, Is.EqualTo(height).Within(0.05f), obstacle.position.ToString());
                Assert.That(combined.min.y, Is.EqualTo(0f).Within(0.05f), obstacle.position.ToString());
            }

            Assert.That(root.GetComponentsInChildren<Light>(true).All(l => l.shadows == LightShadows.None));
        }
    }
}

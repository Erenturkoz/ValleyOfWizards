using System.Collections.Generic;
using BuyucuArena.Progression;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class TreeScreenMathTests
    {
        private static readonly Rect World = new Rect(-600f, -600f, 1200f, 1000f);
        private static readonly Rect Area = new Rect(300f, 20f, 1000f, 700f);

        // ---------- Fit, zoom, pan ----------

        [Test]
        public void Fit_ShowsTheWholeTreeCentredInTheArea()
        {
            var camera = TreeCanvasMath.Fit(World, Area);

            Assert.That(camera.Zoom, Is.EqualTo(0.7f).Within(1e-4f), "limited by the height: 700 / 1000");
            Vector2 min = TreeCanvasMath.ToScreen(camera, World.min);
            Vector2 max = TreeCanvasMath.ToScreen(camera, World.max);
            Assert.That(min.x, Is.GreaterThanOrEqualTo(Area.xMin - 0.01f));
            Assert.That(max.x, Is.LessThanOrEqualTo(Area.xMax + 0.01f));
            Assert.That(min.y, Is.GreaterThanOrEqualTo(Area.yMin - 0.01f));
            Assert.That(max.y, Is.LessThanOrEqualTo(Area.yMax + 0.01f));
            Assert.That(TreeCanvasMath.ToScreen(camera, World.center).x, Is.EqualTo(Area.center.x).Within(0.01f));
            Assert.That(TreeCanvasMath.ToScreen(camera, World.center).y, Is.EqualTo(Area.center.y).Within(0.01f));
        }

        [Test]
        public void Fit_OfTheRealTreeFitsAtTheLargestHudSize()
        {
            // 1920x1080 reference, HUD at 120 percent: the area above the spell bar, minus the side cards.
            float stageHeight = 1080f - HudScaleRules.BottomReserve(1.2f);
            var area = new Rect(SkillTreeView.SideInset, SkillTreeView.VerticalInset,
                1920f - 2f * SkillTreeView.SideInset, stageHeight - 2f * SkillTreeView.VerticalInset);
            var camera = TreeCanvasMath.Fit(TreeLayout.Bounds, area);

            Assert.That(camera.Zoom, Is.GreaterThan(0.5f), "nodes stay readable");
            Vector2 max = TreeCanvasMath.ToScreen(camera, TreeLayout.Bounds.max);
            Assert.That(max.y, Is.LessThanOrEqualTo(stageHeight));
            Assert.That(max.x, Is.LessThanOrEqualTo(1920f - SkillTreeView.SideInset + 0.01f));
        }

        [Test]
        public void ZoomIsBoundedByFitAndTheLargestZoom()
        {
            float fit = 0.5f;

            Assert.That(TreeCanvasMath.ClampZoom(0.1f, fit), Is.EqualTo(fit));
            Assert.That(TreeCanvasMath.ClampZoom(50f, fit), Is.EqualTo(TreeCanvasMath.MaxZoom(fit)));
            Assert.That(TreeCanvasMath.ClampZoom(1f, fit), Is.EqualTo(1f));
            Assert.That(TreeCanvasMath.MaxZoom(fit), Is.EqualTo(2f), "four times the fit");
            Assert.That(TreeCanvasMath.MaxZoom(0.1f), Is.EqualTo(TreeCanvasMath.MaxZoomFloor), "never below the floor");
            Assert.That(TreeCanvasMath.ClampZoom(float.NaN, fit), Is.EqualTo(fit));
        }

        [Test]
        public void ZoomAt_KeepsTheWorldPointUnderTheCursor()
        {
            float fit = TreeCanvasMath.FitZoom(World, Area);
            var camera = TreeCanvasMath.Fit(World, Area);
            var cursor = new Vector2(900f, 300f);
            Vector2 before = TreeCanvasMath.ToWorld(camera, cursor);

            var zoomed = TreeCanvasMath.ZoomAt(camera, cursor, 2f, World, Area, fit);

            Assert.That(zoomed.Zoom, Is.EqualTo(camera.Zoom * 2f).Within(1e-4f));
            Vector2 after = TreeCanvasMath.ToWorld(zoomed, cursor);
            Assert.That(after.x, Is.EqualTo(before.x).Within(0.05f));
            Assert.That(after.y, Is.EqualTo(before.y).Within(0.05f));
        }

        [Test]
        public void ZoomAt_CannotLeaveTheZoomRange()
        {
            float fit = TreeCanvasMath.FitZoom(World, Area);
            var camera = TreeCanvasMath.Fit(World, Area);

            var out1 = TreeCanvasMath.ZoomAt(camera, Area.center, 0.1f, World, Area, fit);
            Assert.That(out1.Zoom, Is.EqualTo(fit).Within(1e-5f), "no zooming out past the whole tree");
            var camera2 = camera;
            for (int i = 0; i < 40; i++) camera2 = TreeCanvasMath.ZoomAt(camera2, Area.center, 1.5f, World, Area, fit);
            Assert.That(camera2.Zoom, Is.EqualTo(TreeCanvasMath.MaxZoom(fit)).Within(1e-4f));
        }

        [Test]
        public void Pan_AtFitStaysCentredAndWhenZoomedStaysInside()
        {
            float fit = TreeCanvasMath.FitZoom(World, Area);
            var camera = TreeCanvasMath.Fit(World, Area);

            var pushed = TreeCanvasMath.PanBy(camera, new Vector2(5000f, -5000f), World, Area);
            Assert.That(pushed.Pan.x, Is.EqualTo(camera.Pan.x).Within(0.01f), "content narrower than the area: no sliding");
            Assert.That(Mathf.Abs(pushed.Pan.y - camera.Pan.y), Is.LessThanOrEqualTo(TreeCanvasMath.PanSlack + 0.01f),
                "content as tall as the area: only the slack");

            var zoomed = TreeCanvasMath.ZoomAt(camera, Area.center, 3f, World, Area, fit);
            var far = TreeCanvasMath.PanBy(zoomed, new Vector2(-99999f, -99999f), World, Area);
            Vector2 maxCorner = TreeCanvasMath.ToScreen(far, World.max);
            Assert.That(maxCorner.x, Is.GreaterThanOrEqualTo(Area.xMax - TreeCanvasMath.PanSlack - 0.01f));
            Assert.That(maxCorner.y, Is.GreaterThanOrEqualTo(Area.yMax - TreeCanvasMath.PanSlack - 0.01f));
            var other = TreeCanvasMath.PanBy(zoomed, new Vector2(99999f, 99999f), World, Area);
            Vector2 minCorner = TreeCanvasMath.ToScreen(other, World.min);
            Assert.That(minCorner.x, Is.LessThanOrEqualTo(Area.xMin + TreeCanvasMath.PanSlack + 0.01f));
            Assert.That(minCorner.y, Is.LessThanOrEqualTo(Area.yMin + TreeCanvasMath.PanSlack + 0.01f));
        }

        [Test]
        public void ScreenAndWorldConvertBackAndForth()
        {
            var camera = new TreeCamera(new Vector2(120f, -40f), 1.7f);
            var world = new Vector2(33f, -250f);

            Vector2 back = TreeCanvasMath.ToWorld(camera, TreeCanvasMath.ToScreen(camera, world));

            Assert.That(back.x, Is.EqualTo(world.x).Within(1e-3f));
            Assert.That(back.y, Is.EqualTo(world.y).Within(1e-3f));
        }

        [Test]
        public void Wheel_TowardsTheUserZoomsOut()
        {
            Assert.That(TreeCanvasMath.WheelFactor(-3f), Is.GreaterThan(1f), "scroll up zooms in");
            Assert.That(TreeCanvasMath.WheelFactor(3f), Is.LessThan(1f));
            Assert.That(TreeCanvasMath.WheelFactor(0f), Is.EqualTo(1f));
            Assert.That(TreeCanvasMath.WheelFactor(-3f), Is.EqualTo(TreeCanvasMath.WheelStep).Within(1e-5f));
        }

        [Test]
        public void NodeAt_FindsTheNearestCircleOrNothing()
        {
            var centres = new List<Vector2> { new Vector2(0f, 0f), new Vector2(30f, 0f), new Vector2(200f, 0f) };
            var radii = new List<float> { 20f, 20f, 30f };

            Assert.That(TreeCanvasMath.NodeAt(new Vector2(5f, 0f), centres, radii), Is.EqualTo(0));
            Assert.That(TreeCanvasMath.NodeAt(new Vector2(18f, 0f), centres, radii), Is.EqualTo(1), "closer to the second centre");
            Assert.That(TreeCanvasMath.NodeAt(new Vector2(220f, 10f), centres, radii), Is.EqualTo(2));
            Assert.That(TreeCanvasMath.NodeAt(new Vector2(100f, 0f), centres, radii), Is.EqualTo(-1));
        }

        // ---------- Layout ----------

        [Test]
        public void Layout_HasEveryNodeInsideTheBoundsAndNoOverlap()
        {
            var centres = TreeLayout.NodeCentres;
            Assert.That(centres.Count, Is.EqualTo(SkillTreeTopology.NodeCount));
            for (int i = 0; i < centres.Count; i++)
            {
                Assert.That(TreeLayout.Bounds.Contains(centres[i]), Is.True, "node " + i);
                Assert.That(centres[i].magnitude, Is.LessThanOrEqualTo(TreeLayout.Radius * 1.001f), "node " + i);
                for (int j = i + 1; j < centres.Count; j++)
                {
                    float gap = (centres[i] - centres[j]).magnitude;
                    float sizes = TreeLayout.VisualSize(SkillTreeTopology.KindOf((byte)i)) * 0.5f +
                        TreeLayout.VisualSize(SkillTreeTopology.KindOf((byte)j)) * 0.5f;
                    Assert.That(gap, Is.GreaterThan(sizes), "nodes " + i + " and " + j + " would touch");
                }
            }
        }

        [Test]
        public void Layout_LinksCoverEveryRootAndEveryEdge()
        {
            int roots = 0;
            for (int i = 0; i < SkillTreeTopology.NodeCount; i++)
                if (SkillTreeTopology.IsRoot((byte)i)) roots++;

            Assert.That(roots, Is.EqualTo(SkillTreeTopology.BranchCount));
            Assert.That(TreeLayout.Links.Count, Is.EqualTo(roots + SkillTreeTopology.Edges.Count));
            foreach (var link in TreeLayout.Links)
                if (link.A == TreeLayout.Centre) Assert.That(link.PointA, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Layout_BranchLabelsSitOutsideTheirBranchTips()
        {
            for (int b = 0; b < SkillTreeTopology.BranchCount; b++)
            {
                Vector2 label = TreeLayout.BranchLabelWorld(b);
                Assert.That(label.magnitude, Is.GreaterThan(TreeLayout.Radius), "branch " + b);
                Assert.That(TreeLayout.Bounds.Contains(label), Is.True);
            }
        }

        [Test]
        public void LinkKind_SeparatesTakenPathAndIdleLinks()
        {
            var rootLink = new TreeLink(TreeLayout.Centre, 0, Vector2.zero, Vector2.zero);
            var inner = new TreeLink(0, 1, Vector2.zero, Vector2.zero);
            var outer = new TreeLink(1, 2, Vector2.zero, Vector2.zero);

            ulong taken = 1UL << 0;
            Assert.That(TreeLayout.KindOf(rootLink, taken, 0), Is.EqualTo(TreeLinkKind.Taken), "centre counts as taken");
            Assert.That(TreeLayout.KindOf(rootLink, 0, 0), Is.EqualTo(TreeLinkKind.Idle));
            Assert.That(TreeLayout.KindOf(inner, taken, 0), Is.EqualTo(TreeLinkKind.Idle));
            Assert.That(TreeLayout.KindOf(inner, taken, 1UL << 1), Is.EqualTo(TreeLinkKind.Path));
            Assert.That(TreeLayout.KindOf(outer, taken, 1UL << 1), Is.EqualTo(TreeLinkKind.Idle), "the path stops before node 2");
            Assert.That(TreeLayout.KindOf(outer, taken, (1UL << 1) | (1UL << 2)), Is.EqualTo(TreeLinkKind.Path));
            Assert.That(TreeLayout.KindOf(inner, taken | (1UL << 1), 1UL << 2), Is.EqualTo(TreeLinkKind.Taken));
        }

        // ---------- Gesture ----------

        [Test]
        public void Gesture_SmallMovementIsAClick()
        {
            var gesture = new TreeGesture();
            gesture.Press(new Vector2(100f, 100f), 0);

            Assert.That(gesture.Move(new Vector2(103f, 102f), out _), Is.False);
            Assert.That(gesture.Release(out int button), Is.True);
            Assert.That(button, Is.Zero);
            Assert.That(gesture.Pressed, Is.False);
        }

        [Test]
        public void Gesture_ADragNeverEndsInAClick()
        {
            var gesture = new TreeGesture();
            gesture.Press(new Vector2(100f, 100f), 1);

            Assert.That(gesture.Move(new Vector2(130f, 100f), out Vector2 first), Is.True);
            Assert.That(first, Is.EqualTo(new Vector2(30f, 0f)), "the whole way since the press is applied at once");
            Assert.That(gesture.Move(new Vector2(131f, 110f), out Vector2 second), Is.True);
            Assert.That(second, Is.EqualTo(new Vector2(1f, 10f)));
            Assert.That(gesture.Move(new Vector2(100f, 100f), out _), Is.True, "coming back does not undo the drag");
            Assert.That(gesture.Release(out int button), Is.False);
            Assert.That(button, Is.EqualTo(1));
        }

        [Test]
        public void Gesture_MoveWithoutPressDoesNothing()
        {
            var gesture = new TreeGesture();

            Assert.That(gesture.Move(new Vector2(500f, 500f), out Vector2 delta), Is.False);
            Assert.That(delta, Is.EqualTo(Vector2.zero));
            Assert.That(gesture.Release(out _), Is.False);
        }

        // ---------- Bonus lines ----------

        [Test]
        public void BonusLines_ListOnlyWhatTheTreeGives()
        {
            Assert.That(TreeBonusLines.Build(1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0, 0, 0), Is.Empty);

            var lines = TreeBonusLines.Build(1.12f, 1.06f, 0.92f, 1.02f, 0.97f, 1.1f, 0.7f, 1.2f, 8, 10, 1);

            CollectionAssert.AreEqual(new[]
            {
                "Hasar +%12", "En fazla can +8", "En fazla enerji +10", "Bekleme süresi -%8", "Enerji dolumu +%6",
                "Hareket hızı +%2", "Dash bekleme süresi -%3", "Ek dash hakkı +1", "Verdiğin savurma +%10",
                "Aldığın savurma -%30 (sınır)", "Tepkime hasarı +%20"
            }, lines);
        }

        [Test]
        public void BonusLines_MarkTheCaps()
        {
            var lines = TreeBonusLines.Build(1.25f, 1f, 0.8f, 1f, 1f, 1f, 1f, 1f, 40, 40, 0);

            Assert.That(lines, Does.Contain("Hasar +%25 (sınır)"));
            Assert.That(lines, Does.Contain("En fazla can +40 (sınır)"));
            Assert.That(lines, Does.Contain("En fazla enerji +40 (sınır)"));
            Assert.That(lines, Does.Contain("Bekleme süresi -%20 (sınır)"));
            Assert.That(TreeBonusLines.Build(1.1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0, 0, 0)[0], Is.EqualTo("Hasar +%10"));
        }

        [Test]
        public void BonusLines_MarkEveryCapInBothDirections()
        {
            var up = TreeBonusLines.Build(1f, 1.3f, 1f, 1.1f, 0.75f, 1.3f, 0.7f, 1.3f, 0, 0, 1);
            Assert.That(up, Does.Contain("Enerji dolumu +%30 (sınır)"));
            Assert.That(up, Does.Contain("Hareket hızı +%10 (sınır)"));
            Assert.That(up, Does.Contain("Dash bekleme süresi -%25 (sınır)"));
            Assert.That(up, Does.Contain("Verdiğin savurma +%30 (sınır)"));
            Assert.That(up, Does.Contain("Aldığın savurma -%30 (sınır)"));
            Assert.That(up, Does.Contain("Tepkime hasarı +%30 (sınır)"));
            Assert.That(up, Does.Contain("Ek dash hakkı +1"), "only one exists, so no point can be wasted on it");

            var down = TreeBonusLines.Build(1f, 0.7f, 1f, 0.9f, 1f, 0.7f, 1f, 1f, 0, 0, 0);
            Assert.That(down, Does.Contain("Enerji dolumu -%30 (sınır)"));
            Assert.That(down, Does.Contain("Hareket hızı -%10 (sınır)"));
            Assert.That(down, Does.Contain("Verdiğin savurma -%30 (sınır)"));

            var below = TreeBonusLines.Build(1f, 1.29f, 1f, 1.09f, 0.76f, 1f, 1f, 1f, 0, 0, 0);
            foreach (var line in below) Assert.That(line, Does.Not.Contain("sınır"), line);
            Assert.That(TreeBonuses.CapReactionDamage, Is.EqualTo(30));
        }

        [Test]
        public void BonusConstants_MatchWhatTheStructEnforces()
        {
            var capped = new TreeBonuses(damage: 99, maxHealth: 99, maxEnergy: 99, energyRegen: 99, cooldown: 99, moveSpeed: 99,
                dashCooldown: 99, dashCharges: 9, knockback: 99, knockbackTaken: 99, reactionDamage: 99);
            var lines = TreeBonusLines.Build(capped);
            Assert.That(lines.Count, Is.EqualTo(11));
            foreach (var line in lines)
                Assert.That(line, line.StartsWith("Ek dash") ? Is.EqualTo("Ek dash hakkı +1") : (NUnit.Framework.Constraints.IResolveConstraint)Does.EndWith("(sınır)"), line);
        }

        // ---------- Wording, slider, tooltip, branch names ----------

        [TestCase(3, "Level 3'te")]
        [TestCase(7, "Level 7'de")]
        [TestCase(12, "Level 12'de")]
        [TestCase(15, "Level 15'te")]
        [TestCase(6, "Level 6'da")]
        [TestCase(20, "Level 20'de")]
        public void AtLevel_UsesTheRightTurkishSuffix(int level, string expected)
        {
            Assert.That(TreeText.AtLevel(level), Is.EqualTo(expected));
        }

        [Test]
        public void Nudge_MovesOneWholeStepAndStopsAtTheEnds()
        {
            Assert.That(HudScaleRules.Nudge(85, 1), Is.EqualTo(90));
            Assert.That(HudScaleRules.Nudge(85, -1), Is.EqualTo(80));
            Assert.That(HudScaleRules.Nudge(86, 1), Is.EqualTo(90), "an off-step value snaps first, then steps");
            Assert.That(HudScaleRules.Nudge(120, 1), Is.EqualTo(120));
            Assert.That(HudScaleRules.Nudge(60, -1), Is.EqualTo(60));
            Assert.That(HudScaleRules.Nudge(100, 0), Is.EqualTo(100));
        }

        [Test]
        public void BranchNames_StandClearOfEveryNodeAndLinkAtAnyZoom()
        {
            float top = float.MaxValue, bottom = float.MinValue;
            for (int i = 0; i < SkillTreeTopology.NodeCount; i++)
            {
                float half = TreeLayout.VisualSize(SkillTreeTopology.KindOf((byte)i)) * 0.5f;
                top = Mathf.Min(top, TreeLayout.NodeWorld((byte)i).y - half);
                bottom = Mathf.Max(bottom, TreeLayout.NodeWorld((byte)i).y + half);
            }
            foreach (var link in TreeLayout.Links)
            {
                top = Mathf.Min(top, Mathf.Min(link.PointA.y, link.PointB.y));
                bottom = Mathf.Max(bottom, Mathf.Max(link.PointA.y, link.PointB.y));
            }

            var rects = new List<Rect>();
            foreach (float zoom in new[] { 0.7f, 1f, 2f })
            {
                rects.Clear();
                // The longest names ("Gök Gürültüsü 0/16") are under 340 px wide and 40 px tall on screen.
                var size = new Vector2(340f, 40f) / zoom;
                for (int b = 0; b < SkillTreeTopology.BranchCount; b++)
                {
                    Vector2 centre = TreeLayout.BranchLabelWorld(b);
                    var rect = new Rect(centre - size * 0.5f, size);
                    if (b == 0) Assert.That(rect.yMax, Is.LessThan(top), "top name at zoom " + zoom);
                    else Assert.That(rect.yMin, Is.GreaterThan(bottom), "lower name " + b + " at zoom " + zoom);
                    foreach (var other in rects) Assert.That(rect.Overlaps(other), Is.False, "names overlap at zoom " + zoom);
                    rects.Add(rect);
                }
            }
        }

        [Test]
        public void Tooltip_PrefersTheSideAwayFromThePath()
        {
            var viewport = new Vector2(1000f, 700f);
            var size = new Vector2(440f, 200f);
            var anchor = new Vector2(200f, 150f);
            var withoutPath = TreeText.PlaceTooltip(anchor, viewport, size, null, 36f);
            Assert.That(withoutPath.xMin, Is.GreaterThan(anchor.x), "default: to the right and downwards");
            Assert.That(withoutPath.yMin, Is.LessThanOrEqualTo(anchor.y));

            var path = new List<Vector2> { new Vector2(400f, 250f), new Vector2(330f, 230f) };
            var placed = TreeText.PlaceTooltip(anchor, viewport, size, path, 36f);
            foreach (var point in path) Assert.That(placed.Contains(point), Is.False);
            Assert.That(placed.Contains(anchor), Is.False);
            Assert.That(placed.xMin, Is.GreaterThanOrEqualTo(8f));
            Assert.That(placed.xMax, Is.LessThanOrEqualTo(viewport.x - 8f + 0.01f));
            Assert.That(placed.yMax, Is.LessThanOrEqualTo(viewport.y - 8f + 0.01f));
        }
    }
}

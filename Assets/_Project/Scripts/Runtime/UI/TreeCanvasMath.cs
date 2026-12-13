using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Where the tree canvas sits in its viewport: screen = world * Zoom + Pan.</summary>
    public readonly struct TreeCamera
    {
        public readonly Vector2 Pan;
        public readonly float Zoom;

        public TreeCamera(Vector2 pan, float zoom)
        {
            Pan = pan;
            Zoom = zoom;
        }
    }

    /// <summary>
    /// Pan, zoom and picking maths of the skill tree screen as plain functions. "World" is the tree's own
    /// coordinate space (centre at 0,0, y down); "area" is the part of the viewport the tree should stay in.
    /// </summary>
    public static class TreeCanvasMath
    {
        /// <summary>Largest zoom is this many times the fit zoom (but at least <see cref="MaxZoomFloor"/>).</summary>
        public const float MaxZoomOverFit = 4f;
        public const float MaxZoomFloor = 1.6f;
        /// <summary>One wheel notch zooms by this factor.</summary>
        public const float WheelStep = 1.12f;
        /// <summary>How far past the area a content edge may be dragged, in screen pixels.</summary>
        public const float PanSlack = 48f;
        /// <summary>UI Toolkit reports about 3 units per wheel notch.</summary>
        public const float WheelUnitsPerNotch = 3f;

        public static float FitZoom(Rect world, Rect area)
        {
            if (world.width <= 0f || world.height <= 0f) return 1f;
            float zoom = Math.Min(area.width / world.width, area.height / world.height);
            return zoom > 0.001f ? zoom : 0.001f;
        }

        /// <summary>Whole tree visible, centred in the area.</summary>
        public static TreeCamera Fit(Rect world, Rect area)
        {
            float zoom = FitZoom(world, area);
            return new TreeCamera(area.center - world.center * zoom, zoom);
        }

        public static float MaxZoom(float fitZoom) => Math.Max(fitZoom * MaxZoomOverFit, Math.Max(MaxZoomFloor, fitZoom));

        public static float ClampZoom(float zoom, float fitZoom)
        {
            if (float.IsNaN(zoom)) return fitZoom;
            return Math.Max(fitZoom, Math.Min(MaxZoom(fitZoom), zoom));
        }

        /// <summary>
        /// Keeps the content covering the area: an edge may go at most <see cref="PanSlack"/> inside it.
        /// When the content is smaller than the area on an axis it is centred there.
        /// </summary>
        public static TreeCamera ClampPan(TreeCamera camera, Rect world, Rect area)
        {
            float x = ClampAxis(camera.Pan.x, camera.Zoom, world.xMin, world.xMax, area.xMin, area.xMax);
            float y = ClampAxis(camera.Pan.y, camera.Zoom, world.yMin, world.yMax, area.yMin, area.yMax);
            return new TreeCamera(new Vector2(x, y), camera.Zoom);
        }

        private static float ClampAxis(float pan, float zoom, float worldMin, float worldMax, float areaMin, float areaMax)
        {
            float lo = areaMax - PanSlack - worldMax * zoom;
            float hi = areaMin + PanSlack - worldMin * zoom;
            if (lo > hi) return (lo + hi) * 0.5f;
            return Math.Max(lo, Math.Min(hi, pan));
        }

        public static TreeCamera PanBy(TreeCamera camera, Vector2 delta, Rect world, Rect area) =>
            ClampPan(new TreeCamera(camera.Pan + delta, camera.Zoom), world, area);

        /// <summary>Zooms by <paramref name="factor"/> keeping the world point under <paramref name="cursor"/> where it is.</summary>
        public static TreeCamera ZoomAt(TreeCamera camera, Vector2 cursor, float factor, Rect world, Rect area, float fitZoom)
        {
            float zoom = ClampZoom(camera.Zoom * factor, fitZoom);
            Vector2 anchor = ToWorld(camera, cursor);
            return ClampPan(new TreeCamera(cursor - anchor * zoom, zoom), world, area);
        }

        /// <summary>Zoom factor for a wheel delta (UI Toolkit: positive y = wheel towards the user = zoom out).</summary>
        public static float WheelFactor(float wheelDeltaY) =>
            (float)Math.Pow(WheelStep, -wheelDeltaY / WheelUnitsPerNotch);

        public static Vector2 ToScreen(TreeCamera camera, Vector2 world) => world * camera.Zoom + camera.Pan;

        public static Vector2 ToWorld(TreeCamera camera, Vector2 screen) => (screen - camera.Pan) / camera.Zoom;

        /// <summary>Index of the nearest node whose circle holds the point, or -1.</summary>
        public static int NodeAt(Vector2 world, IReadOnlyList<Vector2> centres, IReadOnlyList<float> radii)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < centres.Count; i++)
            {
                float distance = (centres[i] - world).sqrMagnitude;
                float radius = radii[i];
                if (distance > radius * radius || distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }
    }
}

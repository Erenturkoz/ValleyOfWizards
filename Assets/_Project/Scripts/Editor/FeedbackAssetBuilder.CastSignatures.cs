using UnityEngine;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// One hand-built cast signature per spell (first 150 to 450 ms at the staff). The prefab's +Z is the
    /// aim direction, so cones and rings point where the spell goes. Fire is the most distinct set:
    /// lick, fan of pellets, collapsing ring, downward drip, rising pillar; frost and storm follow the
    /// same idea (crystal needle, shard fan, crack ring, snow swirl, ice spires; arc flicker, static
    /// crackle, pushed air rings, spiral, double spiral with thunder, rising mist). Every spell uses its own
    /// layer names and emitter shapes so no two casts share a silhouette, only a palette family.
    /// </summary>
    public static partial class FeedbackAssetBuilder
    {
        private static BuiltFx BuildCastSignature(SpellLook look)
        {
            var root = new GameObject("Cast_" + look.File);
            var p = look.Palette;
            switch (look.File)
            {
                case "FireBolt": FireLick(root.transform, p); break;
                case "Spark": SparkFan(root.transform, p); break;
                case "Blast": BlastCollapse(root.transform, p); break;
                case "LavaPool": LavaDrip(root.transform, p); break;
                case "Meteor": MeteorPillar(root.transform, p); break;
                case "IceLance": LanceNeedle(root.transform, p); break;
                case "IceShards": ShardFan(root.transform, p); break;
                case "Shatter": ShatterCrack(root.transform, p); break;
                case "Blizzard": SnowSwirl(root.transform, p); break;
                case "GlacialAge": IceSpires(root.transform, p); break;
                case "Lightning": ArcFlicker(root.transform, p); break;
                case "StaticRain": StaticCrackle(root.transform, p); break;
                case "WindBlast": AirPush(root.transform, p); break;
                case "Tornado": SpiralTwist(root.transform, p); break;
                case "Cyclone": ThunderGale(root.transform, p); break;
                case "RainCloud": MistRise(root.transform, p); break;
                case "WaterBead": BeadSpit(root.transform, p); break;
                case "Undertow": DrawIn(root.transform, p); break;
                case "Shallows": PuddleDrop(root.transform, p); break;
                case "FoamRing": FoamHalo(root.transform, p); break;
                case "Tide": TideSurge(root.transform, p); break;
                case "Pebble": PebbleFlick(root.transform, p); break;
                case "RockHammer": HammerSlam(root.transform, p); break;
                case "FaultStrike": FaultRip(root.transform, p); break;
                case "RubbleVolley": RubbleFan(root.transform, p); break;
                case "Collapse": CaveIn(root.transform, p); break;
                case "Quake": QuakeRupture(root.transform, p); break;
                default: AddBurst(root.transform, p, 1.15f, 0.2f, 16); break;
            }
            AddFrameFlash(root.transform, look);
            return new BuiltFx { Root = root, Mode = Playback.OneShot };
        }

        /// <summary>Short bright frame at about 40 ms, pushed ahead of the caster (or up for ground spells) so the body never hides it.</summary>
        private static void AddFrameFlash(Transform t, SpellLook look)
        {
            var p = look.Palette;
            float size = look.Tier == SpellTier.Ultimate ? 2.5f : look.Tier == SpellTier.Medium ? 1.8f : 1.3f;
            bool ground = look.File is "Blast" or "LavaPool" or "Meteor" or "Blizzard" or "GlacialAge" or "StaticRain" or "RainCloud" or "Tornado" or "Cyclone" or "Shatter"
                or "Undertow" or "Shallows" or "FoamRing" or "Tide" or "FaultStrike" or "Collapse" or "Quake";
            var at = ground ? new Vector3(0f, 0.5f, 0.8f) : new Vector3(0f, 0.05f, 0.9f);
            var flash = Part(t, "Frame_Flash", _rGlow, 0.03f, 1, 0.09f, 0.09f, 0f, 0f, size, size, Gradient2(p.Core, p.Mid, 1f, 0f), 0.7f, 1.1f);
            flash.transform.localPosition = at;
            var core = Part(t, "Frame_Core", _rCore, 0.03f, 1, 0.07f, 0.07f, 0f, 0f, size * 0.45f, size * 0.45f, Gradient2(p.Core, p.Core, 1f, 0f), 1f, 0.5f);
            core.transform.localPosition = at;
        }

        // ------------------------------------------------------------------ fire

        private static void FireLick(Transform t, Palette p)
        {
            var streak = Part(t, "Lick_Streak", _rGlow, 0f, 5, 0.12f, 0.18f, 16f, 22f, 0.16f, 0.26f, Hot(p), 1f, 0.4f);
            Cone(streak, 2f, 0.03f, Vector3.zero); StretchAlong(streak, 5f);
            var flame = Part(t, "Lick_Flame", K.Tongue, 0f, 6, 0.22f, 0.32f, 3f, 6f, 0.7f, 1.0f, Hot(p), 1f, 0.3f);
            Cone(flame, 14f, 0.08f, Vector3.zero);
            Part(t, "Lick_Core", _rCore, 0f, 1, 0.1f, 0.1f, 0f, 0f, 0.45f, 0.45f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        private static void SparkFan(Transform t, Palette p)
        {
            for (int i = -1; i <= 1; i++)
            {
                var pellet = Part(t, "Pellet_" + (i + 1), _rGlow, 0f, 2, 0.16f, 0.22f, 18f, 24f, 0.1f, 0.14f, Hot(p), 1f, 0.5f);
                Cone(pellet, 1.5f, 0.02f, new Vector3(0f, i * 10f, 0f)); StretchAlong(pellet, 6f); // matches the 10° volley spread
            }
            var crackle = Part(t, "Crackle", K.Glint, 0f, 8, 0.1f, 0.16f, 0.5f, 1.5f, 0.2f, 0.3f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.2f);
            SetSphereShape(crackle, 0.15f);
            Bursts(crackle, 8, 0f, 0.05f, 0.1f);
        }

        private static void BlastCollapse(Transform t, Palette p)
        {
            var ring = Part(t, "Gather_Ring", _rRing, 0f, 1, 0.22f, 0.22f, 0f, 0f, 3f, 3f, Gradient2(p.Mid, p.Core, 0.1f, 1f), 1f, 0.12f);
            FaceLocal(ring);
            var embers = Part(t, "Gather_Embers", _rGlow, 0f, 18, 0.2f, 0.22f, -5f, -4f, 0.08f, 0.14f, Hot(p), 0.6f, 1f);
            SetSphereShape(embers, 1.1f); StretchAlong(embers, 2f);
            Part(t, "Pop_Flash", _rGlow, 0.22f, 1, 0.14f, 0.14f, 0f, 0f, 2.6f, 2.6f, Gradient2(p.Mid, p.Edge, 0.9f, 0f), 0.4f, 1f);
            Part(t, "Pop_Core", _rCore, 0.22f, 1, 0.1f, 0.1f, 0f, 0f, 1.1f, 1.1f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            var shock = Part(t, "Pop_Shock", _rRing, 0.22f, 1, 0.2f, 0.2f, 0f, 0f, 3.6f, 3.6f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.2f, 1f);
            FaceLocal(shock);
            var sparks = Part(t, "Pop_Sparks", _rGlow, 0.22f, 24, 0.14f, 0.22f, 5f, 9f, 0.07f, 0.14f, Hot(p), 1f, 0.2f);
            SetSphereShape(sparks, 0.15f); StretchAlong(sparks, 1.5f);
        }

        private static void LavaDrip(Transform t, Palette p)
        {
            var lob = new Vector3(-30f, 0f, 0f);
            var beads = Part(t, "Drip_Beads", _rCore, 0f, 22, 0.45f, 0.6f, 4f, 7f, 0.12f, 0.2f, Gradient3(p.Core, p.Mid, p.Edge, 1f, 0.3f), 1f, 0.8f);
            Cone(beads, 55f, 0.15f, lob); StretchAlong(beads, 2.5f, 0.1f);
            var main = beads.main; main.gravityModifier = 2f;
            var smear = Part(t, "Drip_Smear", K.Fire, 0f, 6, 0.3f, 0.4f, 2f, 4f, 0.5f, 0.8f, Gradient3(p.Mid, p.Edge, p.Edge, 0.9f, 0f), 1f, 0.5f);
            Cone(smear, 55f, 0.1f, lob);
            Part(t, "Drip_Glow", _rGlow, 0f, 1, 0.16f, 0.16f, 0f, 0f, 1f, 1f, Gradient2(p.Mid, p.Edge, 0.8f, 0f), 0.6f, 1f);
            var splat = Part(t, "Splat_Ring", _rRing, 0.3f, 1, 0.3f, 0.3f, 0f, 0f, 1.9f, 1.9f, Gradient2(p.Mid, p.Edge, 0.9f, 0f), 0.2f, 1f);
            splat.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            splat.transform.localPosition = new Vector3(0f, -1.3f, 1.6f);
        }

        private static void MeteorPillar(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var pillar = Part(t, "Pillar_Flame", K.Tongue, 0f, 0, 0.3f, 0.45f, 6f, 9f, 0.8f, 1.1f, Hot(p), 1f, 0.3f);
            Cone(pillar, 4f, 0.18f, up); Stream(pillar, 70f, 0.25f, 40);
            var beam = Part(t, "Pillar_Beam", _rGlow, 0f, 6, 0.2f, 0.3f, 20f, 26f, 0.2f, 0.3f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(beam, 0f, 0.05f, up); StretchAlong(beam, 6f);
            var embers = Part(t, "Pillar_Embers", _rGlow, 0f, 24, 0.3f, 0.45f, 3f, 6f, 0.07f, 0.13f, Hot(p), 1f, 0.2f);
            Cone(embers, 20f, 0.2f, up);
            var sky = Part(t, "Sky_Glow", _rGlow, 0.05f, 1, 0.45f, 0.45f, 0f, 0f, 4.5f, 4.5f, Gradient2(p.Mid, p.Edge, 0.8f, 0f), 0.4f, 1f);
            sky.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            Part(t, "Hand_Flash", _rCore, 0f, 1, 0.14f, 0.14f, 0f, 0f, 0.9f, 0.9f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        // ------------------------------------------------------------------ frost

        private static void LanceNeedle(Transform t, Palette p)
        {
            var flash = Part(t, "Crystal_Flash", K.Glint, 0f, 1, 0.24f, 0.24f, 0f, 0f, 2.6f, 2.6f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.5f, 1.1f);
            var m = flash.main; m.startRotation = 0.785f;
            var needle = Part(t, "Lance_Needle", _rGlow, 0f, 5, 0.2f, 0.28f, 24f, 28f, 0.12f, 0.16f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(needle, 0.5f, 0.02f, Vector3.zero); StretchAlong(needle, 9f);
            var chill = Part(t, "Lance_Frost", K.Mist, 0f, 4, 0.3f, 0.42f, 3f, 5f, 0.5f, 0.8f, Gradient2(p.Mid, p.Core, 0.55f, 0f), 0.6f, 1.3f);
            Cone(chill, 17f, 0.04f, Vector3.zero);
            Part(t, "Lance_Core", _rCore, 0f, 1, 0.18f, 0.18f, 0f, 0f, 0.7f, 0.7f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
        }

        private static void ShardFan(Transform t, Palette p)
        {
            var fan = Part(t, "Shard_Fan", _rGlow, 0f, 14, 0.22f, 0.32f, 9f, 13f, 0.14f, 0.22f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.6f);
            Cone(fan, 28f, 0.05f, Vector3.zero); StretchAlong(fan, 3.5f);
            var glint = Part(t, "Shard_Glint", K.Glint, 0f, 7, 0.26f, 0.36f, 3f, 5f, 0.8f, 1.2f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            Cone(glint, 28f, 0.05f, Vector3.zero);
            Part(t, "Frost_Puff", K.Mist, 0f, 1, 0.32f, 0.32f, 0f, 0f, 1.5f, 1.5f, Gradient2(p.Mid, p.Core, 0.55f, 0f), 0.5f, 1f);
        }

        private static void ShatterCrack(Transform t, Palette p)
        {
            var ring = Part(t, "Crack_Ring", _rRing, 0f, 1, 0.2f, 0.2f, 0f, 0f, 2.2f, 2.2f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.2f, 1f);
            FaceLocal(ring);
            var lines = Part(t, "Crack_Lines", K.Bolt, 0f, 7, 0.18f, 0.22f, 3f, 4f, 0.7f, 1f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.6f, 1f);
            DiscEdge(lines, 0.1f); FaceLocal(lines);
            var shards = Part(t, "Crack_Shards", _rCore, 0f, 18, 0.12f, 0.2f, 5f, 9f, 0.06f, 0.12f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            SetSphereShape(shards, 0.12f); StretchAlong(shards, 2f);
            Part(t, "Crack_Flash", K.Glint, 0f, 1, 0.12f, 0.12f, 0f, 0f, 1.3f, 1.3f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.5f, 1f);
        }

        private static void SnowSwirl(Transform t, Palette p)
        {
            var flakes = Part(t, "Swirl_Flakes", K.Glint, 0f, 0, 0.45f, 0.6f, -1.5f, -1f, 0.2f, 0.32f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            DiscEdge(flakes, 1.0f); Orbit(flakes, 9f); Stream(flakes, 200f, 0.3f, 130);
            var mist = Part(t, "Swirl_Mist", K.Mist, 0f, 3, 0.5f, 0.5f, 0f, 0f, 1.6f, 1.6f, Gradient2(p.Mid, p.Core, 0.45f, 0f), 0.6f, 1.2f);
            Orbit(mist, 3f);
            Part(t, "Swirl_Glow", _rGlow, 0f, 1, 0.3f, 0.3f, 0f, 0f, 2.1f, 2.1f, Gradient2(p.Mid, p.Edge, 0.55f, 0f), 0.6f, 1f);
        }

        private static void IceSpires(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var spires = Part(t, "Spire_Shards", _rCore, 0f, 8, 0.3f, 0.4f, 7f, 11f, 0.14f, 0.2f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(spires, 10f, 0.25f, up); StretchAlong(spires, 4f);
            var frost = Part(t, "Spire_Frost", K.Mist, 0f, 0, 0.35f, 0.45f, 2f, 4f, 0.9f, 1.3f, Gradient2(p.Mid, p.Core, 0.45f, 0f), 0.6f, 1.2f);
            Cone(frost, 12f, 0.3f, up); Stream(frost, 50f, 0.25f, 30);
            var halo = Part(t, "Halo_Ring", _rRing, 0f, 1, 0.3f, 0.3f, 0f, 0f, 4f, 4f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.2f, 1f);
            halo.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            var glint = Part(t, "Sky_Glint", K.Glint, 0.05f, 1, 0.4f, 0.4f, 0f, 0f, 3f, 3f, Gradient2(p.Core, p.Mid, 1f, 0f), 0.4f, 1f);
            glint.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        }

        // ------------------------------------------------------------------ storm and wind

        private static void ArcFlicker(Transform t, Palette p)
        {
            var arc = Part(t, "Arc_Flicker", _rGlow, 0f, 6, 0.09f, 0.14f, 30f, 36f, 0.16f, 0.24f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.6f);
            Cone(arc, 1.5f, 0.02f, Vector3.zero); StretchAlong(arc, 7f);
            Bursts(arc, 6, 0f, 0.05f, 0.1f, 0.15f);
            var noise = arc.noise; noise.enabled = true; noise.strength = 3f; noise.frequency = 6f;
            var fork = Part(t, "Arc_Fork", K.Bolt, 0f, 1, 0.1f, 0.1f, 0f, 0f, 1.5f, 2.2f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.8f);
            Bursts(fork, 1, 0f, 0.06f, 0.12f);
            Part(t, "Arc_Flash", _rCore, 0f, 1, 0.16f, 0.16f, 0f, 0f, 1.1f, 1.1f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        private static void StaticCrackle(Transform t, Palette p)
        {
            var crackle = Part(t, "Static_Crackle", _rGlow, 0f, 9, 0.14f, 0.22f, 1.5f, 3f, 0.1f, 0.16f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
            SetSphereShape(crackle, 0.5f); StretchAlong(crackle, 5f);
            Bursts(crackle, 9, 0f, 0.05f, 0.1f, 0.15f, 0.2f);
            var motes = Part(t, "Static_Motes", K.Glint, 0f, 12, 0.5f, 0.7f, 1f, 2f, 0.35f, 0.5f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.3f);
            Cone(motes, 25f, 0.15f, new Vector3(-90f, 0f, 0f));
            var main = motes.main; main.gravityModifier = -0.2f;
            Part(t, "Static_Halo", _rGlow, 0f, 1, 0.3f, 0.3f, 0f, 0f, 2.4f, 2.4f, Gradient2(p.Mid, p.Edge, 0.5f, 0f), 0.6f, 1f);
        }

        private static void AirPush(Transform t, Palette p)
        {
            for (int i = 0; i < 2; i++)
            {
                var ring = Part(t, "Push_Ring_" + (char)('A' + i), _rRing, i * 0.07f, 1, 0.3f, 0.3f, 4f, 5f, 3.6f, 3.6f, Gradient2(p.Core, p.Mid, 0.9f, 0f), 0.3f, 1f);
                Cone(ring, 0f, 0.01f, Vector3.zero); FaceLocal(ring);
            }
            var streaks = Part(t, "Push_Streaks", _rGlow, 0f, 20, 0.22f, 0.3f, 10f, 16f, 0.08f, 0.12f, Gradient2(p.Core, p.Mid, 0.9f, 0f), 1f, 0.6f);
            Cone(streaks, 18f, 0.15f, Vector3.zero); StretchAlong(streaks, 5f);
        }

        private static void SpiralTwist(Transform t, Palette p)
        {
            var flakes = Part(t, "Spiral_Streaks", _rGlow, 0f, 0, 0.35f, 0.5f, 7f, 9f, 0.12f, 0.2f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(flakes, 0f, 0.3f, Vector3.zero); Orbit(flakes, 14f); StretchAlong(flakes, 2f); Stream(flakes, 260f, 0.3f, 130);
            var twirl = Part(t, "Spiral_Twirl", K.Twirl, 0f, 3, 0.4f, 0.4f, 3f, 3f, 1.5f, 1.5f, Gradient2(p.Mid, p.Edge, 0.85f, 0f), 1f, 0.3f);
            Cone(twirl, 0f, 0.01f, Vector3.zero);
            Part(t, "Spiral_Core", _rCore, 0f, 1, 0.18f, 0.18f, 0f, 0f, 0.9f, 0.9f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.4f);
        }

        private static void ThunderGale(Transform t, Palette p)
        {
            var storm = PaletteStorm;
            var inner = Part(t, "Gale_Inner", _rGlow, 0f, 0, 0.3f, 0.4f, 7f, 9f, 0.08f, 0.13f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.5f);
            Cone(inner, 0f, 0.35f, Vector3.zero); Orbit(inner, 12f); StretchAlong(inner, 2f); Stream(inner, 200f, 0.35f, 90);
            var outer = Part(t, "Gale_Outer", _rGlow, 0f, 0, 0.3f, 0.45f, 6f, 8f, 0.1f, 0.16f, Gradient2(p.Mid, p.Edge, 1f, 0f), 1f, 0.5f);
            Cone(outer, 0f, 0.75f, Vector3.zero); Orbit(outer, -9f); StretchAlong(outer, 2f); Stream(outer, 240f, 0.35f, 110);
            var bolt = Part(t, "Thunder_Flash", K.Bolt, 0f, 1, 0.07f, 0.07f, 0f, 0f, 2.6f, 3.2f, Gradient2(storm.Core, storm.Mid, 1f, 0f), 1f, 1.2f);
            Bursts(bolt, 1, 0f, 0.06f, 0.12f);
            Part(t, "Thunder_Glow", _rGlow, 0f, 1, 0.12f, 0.12f, 0f, 0f, 3.4f, 3.4f, Gradient2(storm.Mid, storm.Edge, 0.7f, 0f), 0.5f, 1f);
            var ring = Part(t, "Gale_Ring", _rRing, 0.05f, 1, 0.3f, 0.3f, 4f, 5f, 4f, 4f, Gradient2(p.Core, p.Mid, 0.9f, 0f), 0.3f, 1f);
            Cone(ring, 0f, 0.01f, Vector3.zero); FaceLocal(ring);
        }

        private static void MistRise(Transform t, Palette p)
        {
            var up = new Vector3(-90f, 0f, 0f);
            var mist = Part(t, "Mist_Rise", K.Mist, 0f, 0, 0.5f, 0.65f, 1.5f, 2.5f, 1.1f, 1.6f, Gradient2(p.Mid, p.Core, 0.5f, 0f), 0.6f, 1.4f);
            Cone(mist, 15f, 0.3f, up); Stream(mist, 60f, 0.25f, 30);
            var puff = Part(t, "Sky_Puff", K.Smoke, 0.05f, 2, 0.6f, 0.6f, 0f, 0f, 2f, 2f,
                Gradient2(new Color(0.55f, 0.62f, 0.72f), new Color(0.4f, 0.47f, 0.58f), 0.6f, 0f), 0.6f, 1.2f);
            puff.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var drizzle = Part(t, "Drizzle", _rGlow, 0.12f, 18, 0.5f, 0.65f, 2f, 3.5f, 0.08f, 0.12f, Gradient2(p.Core, p.Mid, 1f, 0f), 1f, 0.6f);
            Cone(drizzle, 30f, 0.2f, up); StretchAlong(drizzle, 2.5f, 0.1f);
            var main = drizzle.main; main.gravityModifier = 2.5f;
        }

        // ------------------------------------------------------------------ helpers

        private const float SizeBoost = 1.7f, CountBoost = 1.4f;

        private static int Boost(int count) => Mathf.CeilToInt(count * CountBoost);

        private static Gradient Hot(Palette p) => Gradient3(p.Core, p.Mid, p.Edge, 1f, 0f);

        /// <summary>One local-space burst layer; <paramref name="count"/> 0 leaves emission to <see cref="Stream"/>.</summary>
        private static ParticleSystem Part(Transform parent, string name, Material material, float delay, int count,
            float life0, float life1, float speed0, float speed1, float size0, float size1, Gradient color, float sizeFrom, float sizeTo)
        {
            var ps = CreateSystem(name, parent, material);
            var main = ps.main;
            ConfigureBurstMain(ref main, life0, life1, speed0, speed1, size0 * SizeBoost, size1 * SizeBoost);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.duration = 0.05f;
            main.startDelay = delay;
            main.startColor = new Color(1.5f, 1.5f, 1.5f, 1f);
            if (count > 0) SetBurst(ps, Boost(count));
            DisableShape(ps);
            SetColorOverLifetime(ps, color);
            SetSizeOverLifetime(ps, sizeFrom, sizeTo);
            return ps;
        }

        private static void Bursts(ParticleSystem ps, int count, params float[] times)
        {
            count = Boost(count);
            var list = new ParticleSystem.Burst[times.Length];
            for (int i = 0; i < times.Length; i++) list[i] = new ParticleSystem.Burst(times[i], (short)count);
            var emission = ps.emission;
            emission.SetBursts(list);
            var main = ps.main;
            main.maxParticles = count * times.Length;
            main.duration = Mathf.Max(main.duration, times[times.Length - 1] + 0.05f);
        }

        private static void Stream(ParticleSystem ps, float rate, float seconds, int max)
        {
            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new ParticleSystem.Burst[0]);
            emission.rateOverTime = rate * CountBoost;
            var main = ps.main;
            main.duration = seconds;
            main.maxParticles = Boost(max);
        }

        private static void Cone(ParticleSystem ps, float angle, float radius, Vector3 euler)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.rotation = euler;
        }

        /// <summary>Edge of a disc perpendicular to the aim; particles leave radially (negative speed collapses inward).</summary>
        private static void DiscEdge(ParticleSystem ps, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0f;
            shape.arc = 360f;
        }

        private static void StretchAlong(ParticleSystem ps, float length, float velocityScale = 0.05f)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = length;
            renderer.velocityScale = velocityScale;
        }

        /// <summary>Sprite lies in the plane perpendicular to the aim instead of facing the camera.</summary>
        private static void FaceLocal(ParticleSystem ps) =>
            ps.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;

        private static void Orbit(ParticleSystem ps, float radiansPerSecond)
        {
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.orbitalZ = radiansPerSecond;
        }
    }
}

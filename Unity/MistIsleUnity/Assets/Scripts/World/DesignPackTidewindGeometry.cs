using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackTidewindGeometry
    {
        internal const string Lookout = "M01_LOOKOUT";
        internal const string EncounterGrass = "M01_ENCOUNTER_GRASS";
        internal const string VineShortcut = "M01_VINE_SHORTCUT";
        internal const string MeadowTrailSign = "M01_MEADOW_TRAIL_SIGN";
        internal const string MeadowGrassSeed = "M01_MEADOW_GRASS_SEED";
        internal const string RockShortcut = "M01_ROCK_SHORTCUT";
        internal const string RockLedgeCrystal = "M01_ROCK_LEDGE_CRYSTAL";
        internal static readonly Rect BridgeDeck = new Rect(33f, 29f, 10f, 2f);
        internal static readonly Rect LookoutDeck = new Rect(57f, 41f, 8f, 6f);
        internal static readonly Vector2 LookoutWestStairJoin = new Vector2(59.68f, 38.27f);
        internal static readonly Vector2 LookoutEastStairJoin = new Vector2(62.29f, 38.27f);
        internal static readonly Rect LeewardWestShelf = new Rect(59f, 23f, 7f, 2f);
        internal static readonly Rect EastStairShelf = new Rect(71f, 23f, 5f, 2f);
        internal static readonly Rect ForkShelf = new Rect(47f, 32f, 4f, 3f);
        internal static readonly Rect MeadowWestShelf = new Rect(14f, 23f, 4f, 2f);
        internal static readonly Rect MeadowEastShelf = new Rect(22f, 23f, 4f, 2f);
        internal static readonly Rect MeadowReturnShelf = new Rect(27f, 25f, 5f, 3f);
        internal static readonly Vector2[] ForkToForest = {
            new Vector2(41.86f, 30.34f), new Vector2(41.62f, 32.35f), new Vector2(40.67f, 35.18f),
            new Vector2(39.70f, 38.00f), new Vector2(39.88f, 41.70f), new Vector2(40f, 45f),
            new Vector2(40f, 51f), new Vector2(40f, 53.35f)
        };
        internal static readonly Vector2[] ForkToRuins = {
            ForkToForest[0], new Vector2(43.03f, 29.65f), new Vector2(43.81f, 27.24f),
            new Vector2(47.18f, 26.85f), new Vector2(51f, 28f), new Vector2(56.70f, 29.32f),
            new Vector2(61f, 30f), new Vector2(70.40f, 28.90f), new Vector2(77f, 28f)
        };
        internal static readonly Vector2[] LookoutPath = {
            new Vector2(51, 28), new Vector2(57, 34), new Vector2(61, 38), new Vector2(61, 43)
        };
        private static readonly Vector2 EastBench = new Vector2(69f, 42f);
        private static readonly Vector2 EastTurn = new Vector2(76f, 42f);
        // World and chart share the walk from below the wooden lookout to the eastern main road.
        internal static readonly Vector2[] LookoutEastLoop = {
            new Vector2(61f, 36f), new Vector2(63.35f, 36.12f), new Vector2(66.4f, 38.05f),
            new Vector2(67.52f, 39.55f), new Vector2(68.16f, 41.60f), EastBench,
            new Vector2(72.65f, 42.14f), EastTurn, new Vector2(75.72f, 38.9f),
            new Vector2(74.18f, 35.65f), new Vector2(71.1f, 33.65f), new Vector2(70.3f, 29.05f)
        };

        internal static bool IsLookoutSketch(Vector2[] route)
            => route.Length == 4 && route[0] == LookoutPath[0] && route[1] == LookoutPath[2]
                && route[2] == EastBench && route[3] == EastTurn;

        internal static readonly Vector2[] MeadowBypass = {
            new Vector2(12,28), new Vector2(12,23), new Vector2(15,19), new Vector2(21,18), new Vector2(27,21),
            new Vector2(27,24), new Vector2(26.48f,24.38f), new Vector2(26.48f,25.55f),
            new Vector2(25.65f,26.1f), new Vector2(25.65f,29), new Vector2(28,34)
        };
        internal static readonly Vector2[] MeadowShortTrail = {
            new Vector2(20,28), new Vector2(20,24), new Vector2(20,18)
        };
        private static readonly Vector2[] MeadowNorthTrail = {
            new Vector2(20f, 27.65f), new Vector2(20.12f, 29.71f),
            new Vector2(19.83f, 31.04f), new Vector2(19.20f, 32f)
        };
        internal static readonly Vector2[] MeadowForagingTrail = {
            new Vector2(15,19), new Vector2(16,16.4f), new Vector2(18.6f,14.6f),
            new Vector2(22.2f,15.55f), new Vector2(23,18)
        };
        private static readonly Vector2[] MeadowBankTrail = {
            new Vector2(23,18), new Vector2(25.48f,17.95f), new Vector2(27.4f,17.5f), new Vector2(28.6f,17.5f)
        };
        internal static readonly Vector2[] RuinsFoothillRoute = {
            new Vector2(56,28), new Vector2(57,23), new Vector2(61,19), new Vector2(68,18),
            new Vector2(73,20), new Vector2(76.5f,23), new Vector2(76.5f,28)
        };
        internal static readonly Vector2[] RockStairTrail = {
            new Vector2(68.5f,28), new Vector2(68.5f,24), new Vector2(68,18)
        };

        private static readonly Vector2[] LeewardDewTrail = {
            DesignPackTidewindSupplies.Approach, new Vector2(60.16f, 19.55f), new Vector2(61.47f, 18.44f),
            DesignPackTidewindSupplies.DewPosition, new Vector2(63.60f, 16.88f), new Vector2(64.30f, 18.53f)
        };
        private static readonly Vector2[] LeewardSupplyTrail = {
            new Vector2(57f, 23f), new Vector2(57f, 20.25f), DesignPackTidewindSupplies.Approach
        };

        // Y, channel centre, half-width, from the lower pool to the headwater.
        private static readonly Vector3[] Channel = {
            new Vector3(0, 28.5f, 2.3f), new Vector3(10, 31.15f, 2.85f),
            new Vector3(17, 32.7f, 4f), new Vector3(23, 34f, 3.1f),
            new Vector3(29, 38f, 2.25f), new Vector3(31, 38f, 2.25f),
            new Vector3(39, 34.6f, 2.15f), new Vector3(46, 30.2f, 2.35f),
            new Vector3(51, 28.2f, 2.15f), new Vector3(56, 26.6f, 2.15f)
        };

        internal static readonly Vector2[][] Paths = {
            new[] { new Vector2(28,34), new Vector2(33,31), new Vector2(35,30), new Vector2(41,30), new Vector2(43,26) },
            MeadowBypass,
            MeadowShortTrail,
            MeadowForagingTrail,
            RuinsFoothillRoute,
            RockStairTrail
        };

        // Both shortcuts cut a direct gap through a shelf. The dry paths wrap
        // around the ends of those shelves even while both gaps are blocked.
        internal static readonly Rect[] Shelves = {
            new Rect(0,54,35,2), new Rect(45,54,35,2),
            new Rect(0,0,80,2), new Rect(0,2,2,22), new Rect(0,32,2,24),
            new Rect(78,2,2,22), new Rect(78,32,2,24),
            new Rect(4,23,6,2), MeadowWestShelf, MeadowEastShelf,
            LeewardWestShelf, EastStairShelf,
            new Rect(4,46,21,2), new Rect(4,51,20,2), new Rect(32,46,4,2),
            // The opening at x66–69 is the east lookout flight. Both shoulders remain solid.
            new Rect(52,39,7,2), new Rect(63,39,3,2), new Rect(69,39,1,2),
            MeadowReturnShelf, ForkShelf
        };

        internal static Vector2 Stream(float y)
        {
            for (int i = 1; i < Channel.Length; i++)
            {
                Vector3 a = Channel[i - 1], b = Channel[i];
                if (y > b.x) continue;
                float t = Mathf.InverseLerp(a.x, b.x, y);
                return Vector2.Lerp(new Vector2(a.y, a.z), new Vector2(b.y, b.z), t);
            }
            Vector3 end = Channel[Channel.Length - 1];
            return new Vector2(end.y, end.z);
        }

        internal static bool Water(Vector2 point)
        {
            Vector2 channel = Stream(point.y);
            return Mathf.Abs(point.x - channel.x) < channel.y;
        }

        internal static bool Ford(Vector2 point)
        {
            if (point.y < 13f || point.y >= 21f) return false;
            Vector2 channel = Stream(point.y);
            float fromCenter = Mathf.Abs(point.x - channel.x);
            return fromCenter < channel.y && fromCenter > channel.y - .95f;
        }

        internal static float MeadowTrail(Vector2 point, float surroundingTrail)
        {
            if (point.x > 17.8f && point.x < 21.45f && point.y > 26.4f && point.y < 32.22f)
            {
                float taper = Mathf.InverseLerp(32.22f, 31.55f, point.y);
                surroundingTrail = Mathf.Max(surroundingTrail, TrailWeight(point, MeadowNorthTrail, .62f, 1.13f) * taper);
            }

            float coverage = Mathf.InverseLerp(10.1f, 11.7f, point.x) * Mathf.InverseLerp(31f, 29.25f, point.x)
                * Mathf.InverseLerp(11.25f, 12.9f, point.y) * Mathf.InverseLerp(27.6f, 26f, point.y);
            if (coverage <= 0f) return surroundingTrail;
            if (Wall(point)) return Mathf.Lerp(surroundingTrail, 0f, coverage);

            float paths = Mathf.Max(TrailWeight(point, MeadowBypass, 1.12f, 1.77f),
                TrailWeight(point, MeadowShortTrail, .88f, 1.36f));
            float banks = Mathf.Max(TrailWeight(point, MeadowForagingTrail, .61f, 1.11f),
                TrailWeight(point, MeadowBankTrail, .60f, 1.15f));
            return Mathf.Lerp(surroundingTrail, Mathf.Max(paths, banks), coverage);
        }

        internal static float LeewardTrail(Vector2 point, float surroundingTrail)
        {
            float coverage = Mathf.InverseLerp(53.7f, 55.5f, point.x) * Mathf.InverseLerp(78.1f, 76.6f, point.x)
                * Mathf.InverseLerp(14.75f, 16.05f, point.y) * Mathf.InverseLerp(28.75f, 26.35f, point.y);
            if (coverage <= 0f) return surroundingTrail;
            if (Wall(point)) return Mathf.Lerp(surroundingTrail, 0f, coverage);

            float bypass = TrailWeight(point, RuinsFoothillRoute, .92f, 1.63f);
            float shortcut = TrailWeight(point, RockStairTrail, .74f, 1.34f);
            float supplies = TrailWeight(point, LeewardSupplyTrail, .64f, 1.12f);
            float dew = TrailWeight(point, LeewardDewTrail, .43f, .91f);
            return Mathf.Lerp(surroundingTrail, Mathf.Max(Mathf.Max(bypass, shortcut), Mathf.Max(supplies, dew)), coverage);
        }

        private static float TrailWeight(Vector2 point, Vector2[] route, float center, float edge)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 start = route[i - 1];
                Vector2 span = route[i] - start;
                float along = Mathf.Clamp01(Vector2.Dot(point - start, span) / span.sqrMagnitude);
                nearest = Mathf.Min(nearest, (point - start - span * along).sqrMagnitude);
            }
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(center, edge, Mathf.Sqrt(nearest)));
        }

        internal static bool Wall(Vector2 point)
        {
            foreach (Rect shelf in Shelves)
                if (shelf.Contains(point)) return true;
            return false;
        }
    }
}

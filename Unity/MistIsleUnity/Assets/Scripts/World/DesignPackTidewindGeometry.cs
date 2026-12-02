using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackTidewindGeometry
    {
        internal const string Lookout = "M01_LOOKOUT";
        internal const string EncounterGrass = "M01_ENCOUNTER_GRASS";
        internal const string VineShortcut = "M01_VINE_SHORTCUT";
        internal const string RockShortcut = "M01_ROCK_SHORTCUT";
        internal const string RockLedgeCrystal = "M01_ROCK_LEDGE_CRYSTAL";
        internal static readonly Rect BridgeDeck = new Rect(33f, 29f, 10f, 2f);
        internal static readonly Rect LookoutDeck = new Rect(57f, 41f, 8f, 6f);
        internal static readonly Vector2 LookoutWestStairJoin = new Vector2(59.68f, 38.27f);
        internal static readonly Vector2 LookoutEastStairJoin = new Vector2(62.29f, 38.27f);
        internal static readonly Rect EastStairShelf = new Rect(71f, 23f, 5f, 2f);
        internal static readonly Rect ForkShelf = new Rect(47f, 32f, 4f, 3f);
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
            new Vector2(27,24), new Vector2(25.65f,24), new Vector2(25.65f,29), new Vector2(28,34)
        };
        internal static readonly Vector2[] MeadowShortTrail = {
            new Vector2(20,28), new Vector2(20,24), new Vector2(20,18)
        };
        internal static readonly Vector2[] RuinsFoothillRoute = {
            new Vector2(56,28), new Vector2(57,23), new Vector2(61,19), new Vector2(68,18),
            new Vector2(73,20), new Vector2(76.5f,23), new Vector2(76.5f,28)
        };
        internal static readonly Vector2[] RockStairTrail = {
            new Vector2(68.5f,28), new Vector2(68.5f,24), new Vector2(68,18)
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
            new[] { new Vector2(15,19), new Vector2(16,16.4f), new Vector2(18.6f,14.6f), new Vector2(22.2f,15.55f), new Vector2(23,18) },
            RuinsFoothillRoute,
            RockStairTrail
        };

        // Both shortcuts cut a direct gap through a shelf. The dry paths wrap
        // around the ends of those shelves even while both gaps are blocked.
        internal static readonly Rect[] Shelves = {
            new Rect(0,54,35,2), new Rect(45,54,35,2),
            new Rect(0,0,80,2), new Rect(0,2,2,22), new Rect(0,32,2,24),
            new Rect(78,2,2,22), new Rect(78,32,2,24),
            new Rect(4,23,6,2), new Rect(14,23,4,2), new Rect(22,23,4,2),
            new Rect(59,23,7,2), EastStairShelf,
            new Rect(4,46,21,2), new Rect(4,51,20,2), new Rect(32,46,4,2),
            // The opening at x66–69 is the east lookout flight. Both shoulders remain solid.
            new Rect(52,39,7,2), new Rect(63,39,3,2), new Rect(69,39,1,2),
            new Rect(27,25,5,3), ForkShelf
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
            return Mathf.Abs(point.x - channel.x) > channel.y - .95f;
        }

        internal static bool Wall(Vector2 point)
        {
            foreach (Rect shelf in Shelves)
                if (shelf.Contains(point)) return true;
            return false;
        }
    }
}

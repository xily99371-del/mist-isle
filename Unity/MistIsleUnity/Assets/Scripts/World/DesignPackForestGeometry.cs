using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Local construction details that complete M02's supplied loop and waterfall access. Original JSON stays unchanged.</summary>
    public static class DesignPackForestGeometry
    {
        internal const string RootBridge = "M02_ROOT_BRIDGE";
        internal const string LookoutShortcutGate = "M02_LOOKOUT_SHORTCUT";
        internal const string SealGate = "M02_SEAL_GATE";
        internal const string ReturnGate = "M02_SANCTUARY_RETURN";
        internal const string Guardian = "glowglade-warden";
        internal const string EastSpringDew = "M02_EAST_SPRING_DEW";
        internal static readonly Rect EastSpringSpill = new Rect(85.05f, 24.28f, 2.25f, 3.39f);
        internal static readonly Vector2 EastSpringBasin = new Vector2(86.21f, 24.45f);
        internal static readonly Vector2 ArenaCenter = new Vector2(79f, 51f);
        internal const float ArenaSouthLandingY = 45.20f;
        internal static readonly Rect NorthThreshold = new Rect(77.96f, 61.5f, 6.08f, 1f);
        internal static readonly Rect SouthThreshold = new Rect(80.96f, 43.55f, 4.08f, .92f);
        internal static readonly Rect[] CourtWalls = {
            new Rect(70,44,2,21), new Rect(88,44,2,21),
            new Rect(72,61,6,2), new Rect(84,61,4,2),
            new Rect(72,43,9,2), new Rect(85,43,3,2)
        };
        internal static readonly Rect[] RimWalls = {
            new Rect(0,0,42,2), new Rect(54,0,42,2), new Rect(0,70,96,2),
            new Rect(0,2,2,68), new Rect(94,2,2,68)
        };
        public sealed class CliffProfile
        {
            public readonly Vector2[] Crest;
            public readonly float Depth;
            public CliffProfile(float depth, params Vector2[] crest) { Crest = crest; Depth = depth; }
        }
        public static readonly Rect WaterfallCurtain = new Rect(16.9f,53f,3.2f,8f);
        public static readonly CliffProfile[] CliffProfiles = {
            new CliffProfile(3.1f,new Vector2(11.5f,64.8f),new Vector2(14,65.7f),new Vector2(17,65.4f),new Vector2(19.4f,66.3f),new Vector2(23,65.9f),new Vector2(26.2f,66.5f),new Vector2(29.2f,65.5f)),
            new CliffProfile(4f,new Vector2(11.8f,60.5f),new Vector2(14.1f,61.2f),new Vector2(16.2f,60.4f)),
            new CliffProfile(2.9f,new Vector2(20.3f,61.6f),new Vector2(23,62),new Vector2(26.7f,62),new Vector2(29.2f,61.4f)),
            new CliffProfile(2.8f,new Vector2(11.5f,54.7f),new Vector2(14,55.2f),new Vector2(16.2f,54.6f))
        };
        // The supplied west branch ends at (19,45); connect it to the supplied (24,58) lookout.
        public static readonly Vector2[] LookoutAscent = {
            new Vector2(19,45), new Vector2(17,50), new Vector2(18,54),
            new Vector2(21,56), new Vector2(24,58)
        };
        internal static readonly Rect LookoutShortcutDeck = new Rect(30.48f, 54f, 4.39f, 2f);
        internal static readonly Vector2[] LookoutShortcut = {
            new Vector2(40.55f, 43.35f), new Vector2(39.45f, 47.15f), new Vector2(37.5f, 50.45f),
            new Vector2(36.4f, 53.25f), new Vector2(35.4f, 55f), new Vector2(30.15f, 55f),
            new Vector2(28.35f, 56.5f), new Vector2(26.75f, 57.1f), new Vector2(24f, 58f)
        };
        internal static readonly Vector2[] GroveStairFromSouth = {
            new Vector2(36f, 36f), new Vector2(36.65f, 34.3f), new Vector2(45.6f, 34.3f),
            new Vector2(47.1f, 36.8f), new Vector2(47f, 42f)
        };
        internal static readonly Vector2[] GroveStairToBridge = {
            new Vector2(47f, 42f), new Vector2(47.1f, 36.8f), new Vector2(53f, 36.8f), new Vector2(55.1f, 37f)
        };
        // Join the two east branch ends to the guardian court, completing the documented ring.
        public static readonly Vector2[] EastReturn = {
            new Vector2(80,27), new Vector2(86,33), new Vector2(83,42),
            new Vector2(83,ArenaSouthLandingY), new Vector2(79,ArenaSouthLandingY), ArenaCenter
        };
        internal static readonly Vector2[] NorthApproach = {
            new Vector2(59,48), new Vector2(68.5f,54), new Vector2(68.1f,62), new Vector2(73,66.1f),
            new Vector2(81,66), new Vector2(81,59), new Vector2(79,51)
        };
        internal static readonly Vector2[] ClearingPath = {
            new Vector2(17,34), new Vector2(13.7f,37.7f), new Vector2(12.4f,41.2f), new Vector2(16,44), new Vector2(19,45)
        };
        public static readonly Vector2[] BridgeApproach = {
            new Vector2(55.1f,37),new Vector2(60,37),new Vector2(65.2f,37),new Vector2(68,31)
        };
        public static readonly Vector2[] InteriorGroves = {
            new Vector2(10,33),new Vector2(11,57),new Vector2(34,58),new Vector2(37,62),
            new Vector2(54,62),new Vector2(64,61),new Vector2(71,65),new Vector2(85,61),
            new Vector2(86,49),new Vector2(73,38),new Vector2(74,15),new Vector2(54,15),
            new Vector2(35,12),new Vector2(12,12),new Vector2(14,28),new Vector2(39,53),
            new Vector2(51,57),new Vector2(69,24),new Vector2(10,44.5f),new Vector2(12,48),
            new Vector2(13,37),new Vector2(34,45),new Vector2(42,54),new Vector2(52,52),
            new Vector2(48,29),new Vector2(53,22),new Vector2(66,20),new Vector2(70,30),
            new Vector2(66,62),new Vector2(90,65),new Vector2(74,57),new Vector2(86,38),
            new Vector2(49,15),new Vector2(36,7),new Vector2(56,8),new Vector2(81,19)
        };

        public static bool InRootValley(Vector2 point)
        {
            if (point.y <= 24f || point.y >= 48f) return false;
            var (center, width) = RootValleySection(point.y);
            return Mathf.Abs(point.x - center) < width;
        }

        internal static (float Center, float HalfWidth) RootValleySection(float y)
        {
            float fromBridge = Mathf.Sign(y - 37f) * Mathf.Max(0f, Mathf.Abs(y - 37f) - 1.5f);
            float center = 60f + Mathf.Sin(fromBridge * .17f) * Mathf.Min(3.4f, Mathf.Abs(fromBridge) * .58f);
            float width = 3.5f * Mathf.SmoothStep(.29f, 1f, Mathf.Min((y - 24f) / 7f, (48f - y) / 8f));
            return (center, width);
        }

        internal static bool OnFixedWall(Vector2 point)
        {
            foreach (Rect rect in CourtWalls) if (rect.Contains(point)) return true;
            foreach (Rect rect in RimWalls) if (rect.Contains(point)) return true;
            return false;
        }

        public static bool OnLookoutAscent(Vector2 point, float halfWidth = 1.35f)
        {
            for (int i = 1; i < LookoutAscent.Length; i++)
                if (DistanceToSegment(point, LookoutAscent[i - 1], LookoutAscent[i]) < halfWidth) return true;
            return false;
        }

        public static bool OnLookoutFloor(Vector2 point)
            => ((point - new Vector2(24,58)) / new Vector2(3.8f,3f)).sqrMagnitude <= 1f;

        internal static bool InLookoutShortcutRavine(Vector2 point)
        {
            if (point.y < 46.2f || point.y > 62.1f) return false;
            float south = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(46.2f, 53.65f, point.y));
            float north = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(56.35f, 62.1f, point.y));
            float channel = Mathf.Lerp(25.55f, 32.57f, south) - 4.50f * north;
            float width = Mathf.Lerp(.95f, 1.72f, south) - .72f * north;
            return Mathf.Abs(point.x - channel) < width;
        }

        public static bool Water(Vector2 point)
        {
            if (OnLookoutFloor(point) || OnLookoutAscent(point)) return false;
            // Feed, cascade basin and winding stream belong to the same northwest water system.
            bool feed = new Rect(16f,61f,6f,9f).Contains(point);
            bool basin = ((point - new Vector2(19.3f,51.2f)) / new Vector2(6.1f,3.5f)).sqrMagnitude < 1f;
            bool stream = point.y > 26f && point.y < 56f
                && Mathf.Abs(point.x - (25f + Mathf.Sin(point.y * .2f) * 3f)) < 1.6f;
            // The lower/eastern crossing is the actual living-root gate, not a pond isolated from the valley.
            bool eastPool = ((point - EastSpringBasin) / new Vector2(4.12f, 2.25f)).sqrMagnitude < 1f;
            return feed || basin || stream || WaterfallCurtain.Contains(point) || InRootValley(point) || InLookoutShortcutRavine(point)
                || eastPool || EastSpringSpill.Contains(point);
        }

        public static bool RockFaceAt(Vector2 point)
        {
            if (OnLookoutFloor(point) || OnLookoutAscent(point)) return false;
            foreach (var profile in CliffProfiles)
                for (int i = 1; i < profile.Crest.Length; i++)
                {
                    Vector2 a = profile.Crest[i-1], b = profile.Crest[i];
                    var bottomA = a - Vector2.up * profile.Depth;
                    var bottomB = b - Vector2.up * profile.Depth;
                    if (Triangle(point,bottomA,bottomB,b) || Triangle(point,bottomA,b,a)) return true;
                }
            // Same lower arc as the circular overlook's visible supporting face.
            var local = point - new Vector2(24,58);
            if (local.x < -3.8f || local.x > 3.8f) return false;
            float crestY = -2.8f * Mathf.Sqrt(Mathf.Max(0f,1f-local.x*local.x/(3.8f*3.8f)));
            return local.y < crestY && local.y > crestY - 1.35f;
        }

        private static bool Triangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
        {
            float ab = Cross(b-a,point-a), bc = Cross(c-b,point-b), ca = Cross(a-c,point-c);
            return ab >= 0f && bc >= 0f && ca >= 0f || ab <= 0f && bc <= 0f && ca <= 0f;
        }
        private static float Cross(Vector2 a, Vector2 b) => a.x*b.y-a.y*b.x;

        private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            var delta = to - from;
            var nearest = from + delta * Mathf.Clamp01(Vector2.Dot(point - from,delta) / delta.sqrMagnitude);
            return Vector2.Distance(point,nearest);
        }
    }
}

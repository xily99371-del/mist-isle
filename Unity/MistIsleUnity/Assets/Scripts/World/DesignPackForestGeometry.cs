using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Local construction details that complete M02's supplied loop and waterfall access. Original JSON stays unchanged.</summary>
    public static class DesignPackForestGeometry
    {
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
        // Join the two east branch ends to the guardian court, completing the documented ring.
        public static readonly Vector2[] EastReturn = {
            new Vector2(80,27), new Vector2(86,33), new Vector2(85,42), new Vector2(79,51)
        };
        public static readonly Vector2[] BridgeApproach = {
            new Vector2(55.1f,37),new Vector2(60,37),new Vector2(65.2f,37),new Vector2(68,31)
        };
        public static readonly Vector2[] InteriorGroves = {
            new Vector2(10,33),new Vector2(11,57),new Vector2(34,58),new Vector2(37,62),
            new Vector2(54,62),new Vector2(64,61),new Vector2(71,65),new Vector2(85,61),
            new Vector2(86,49),new Vector2(73,38),new Vector2(74,15),new Vector2(54,15),
            new Vector2(35,12),new Vector2(12,12),new Vector2(14,28),new Vector2(39,53),
            new Vector2(51,57),new Vector2(69,24)
        };

        public static bool InRootValley(Vector2 point)
            => point.y > 27f && point.y < 46f && Mathf.Abs(point.x - 60f) < 3.5f;

        public static bool OnLookoutAscent(Vector2 point, float halfWidth = 1.35f)
        {
            for (int i = 1; i < LookoutAscent.Length; i++)
                if (DistanceToSegment(point, LookoutAscent[i - 1], LookoutAscent[i]) < halfWidth) return true;
            return false;
        }

        public static bool OnLookoutFloor(Vector2 point)
            => ((point - new Vector2(24,58)) / new Vector2(3.8f,3f)).sqrMagnitude <= 1f;

        public static bool Water(Vector2 point)
        {
            if (OnLookoutFloor(point) || OnLookoutAscent(point)) return false;
            // Feed, cascade basin and winding stream belong to the same northwest water system.
            bool feed = new Rect(16f,61f,6f,9f).Contains(point);
            bool basin = ((point - new Vector2(19.3f,51.2f)) / new Vector2(6.1f,3.5f)).sqrMagnitude < 1f;
            bool stream = point.y > 26f && point.y < 56f
                && Mathf.Abs(point.x - (25f + Mathf.Sin(point.y * .2f) * 3f)) < 1.6f;
            // The lower/eastern crossing is the actual living-root gate, not a pond isolated from the valley.
            return feed || basin || stream || WaterfallCurtain.Contains(point) || InRootValley(point);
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

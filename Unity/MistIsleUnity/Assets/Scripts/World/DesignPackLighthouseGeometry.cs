using System.Linq;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Cliff openings and extra paths needed to build M04 at its supplied anchors.</summary>
    internal static class DesignPackLighthouseGeometry
    {
        internal const string Gate = "M04_THREE_SEAL_GATE";
        internal const string Plaza = "M04_RESONANCE_PLAZA";
        internal const string SouthExit = "C04_03";
        internal const string SouthEntry = "M04_SOUTH_ENTRY";
        internal const string LandingCache = "M04_LANDING_CACHE";
        internal const string UpperCache = "M04_UPPER_CACHE";
        internal const string HalfwayCamp = "M04_CAMP";
        internal const string Threshold = "M04_FINAL_THRESHOLD";
        internal const string Shortcut = "M04_RETURN_STAIRS";
        internal const string EastLookout = "M04_EAST_LOOKOUT";
        internal static readonly Rect EastStairLegacyFootprints = Rect.MinMaxRect(47.5f, 34.8f, 53.40f, 37.78f);
        internal static readonly Vector2 EastStairInnerFoot = new Vector2(48f, 35.5f);
        internal static readonly Vector2 EastStairOuterFoot = new Vector2(53.6f, 37.15f);
        internal const string WestRelay = "M04_WEST_RELAY";
        internal const string WestRelayKind = "lighthouse-west-relay";
        internal static readonly Vector2 WestRelayMarker = new Vector2(23.45f, 38.1f);
        internal static readonly Rect GateOpening = new Rect(33, 48, 14, 2);
        internal static readonly Rect ShortcutOpening = new Rect(56, 48, 5, 2);
        internal static readonly Rect FinalOpening = new Rect(36, 57, 8, 1);
        internal static readonly Rect LowerAscentOpening = Rect.MinMaxRect(33f, 15f, 40f, 17f);
        internal const float LowerAscentCenter = 36.65f;
        internal static readonly Vector2 LowerAscentCrest = new Vector2(37.35f, 18.45f);
        internal static readonly Vector2 LowerAscentPlazaFork = new Vector2(32.65f, 20.55f);
        internal static readonly Vector2 HalfwayCampReturn = new Vector2(19.1f, 27.72f);
        internal static readonly Vector2[] SouthLandingTrail = {
            new Vector2(39, 3), new Vector2(39, 8.05f), new Vector2(39, 12),
            new Vector2(LowerAscentCenter, 14.03f), new Vector2(LowerAscentCenter, 17.7f),
            new Vector2(32f, 19.25f), new Vector2(29.62f, 21.9f)
        };
        internal static readonly Vector2[] HalfwayCampTrail = {
            SouthLandingTrail[5], SouthLandingTrail[6], new Vector2(26f, 22f), new Vector2(20.7f, 26.8f), HalfwayCampReturn,
            new Vector2(21.5f, 28.3f), new Vector2(22.1f, 32.15f), new Vector2(30.3f, 33.1f), new Vector2(39.2f, 33.65f)
        };
        internal static readonly Vector2 EastLowerJunction = new Vector2(38.85f, 21.6f);
        internal static readonly Vector2[] LowerPlazaTrail = {
            SouthLandingTrail[5], LowerAscentPlazaFork, new Vector2(34.25f, 23.62f), new Vector2(34.90f, 27.55f),
            new Vector2(36.60f, 31.25f), HalfwayCampTrail[^1]
        };
        internal static readonly Vector2[] GateAscent = {
            new Vector2(39, 33), new Vector2(40, 38), new Vector2(40, 47), new Vector2(40, 51), new Vector2(40, 55)
        };
        internal static readonly Vector2[] GateEastAscent = {
            EastStairOuterFoot, new Vector2(52.30f, 38.70f), new Vector2(50.55f, 39.40f), new Vector2(48.65f, 39.85f),
            new Vector2(48.10f, 42.75f), new Vector2(48.04f, 44.04f),
            new Vector2(46.20f, 44.55f), new Vector2(44.35f, 45.25f), new Vector2(42.45f, 46.10f), new Vector2(40f, 46.10f)
        };
        private static readonly Rect GateStairFootprints = Rect.MinMaxRect(36.55f, 43.30f, 48.40f, 47.78f);
        internal static readonly Vector2[] ResonancePillars = {
            new Vector2(36.82f, 36.15f), new Vector2(40f, 38.32f), new Vector2(43.18f, 36.15f)
        };
        internal static readonly Vector2[] GateApproach = {
            new Vector2(39.2f, 33.65f), new Vector2(38.55f, 35.0f), new Vector2(38.55f, 39.8f),
            new Vector2(40f, 41.55f), new Vector2(40f, 47.75f)
        };
        internal static readonly Vector2[] WestCloisterTrail = {
            new Vector2(39, 33), new Vector2(33, 34.5f), new Vector2(28.2f, 35.53f), new Vector2(24, 37),
            new Vector2(18.3f, 38.15f), new Vector2(18.3f, 43.54f), new Vector2(17.12f, 43.54f), new Vector2(17.12f, 44)
        };
        internal static readonly Rect WestCloisterWatchShelf = Rect.MinMaxRect(12.3f, 42f, 19.74f, 45.1f);
        internal static readonly Vector2[] ReturnTrail = {
            new Vector2(45, 55), new Vector2(53, 53.65f), new Vector2(58.5f, 51), new Vector2(58.5f, 46),
            new Vector2(57, 39), new Vector2(52, 34), new Vector2(52, 29), new Vector2(48, 23),
            new Vector2(43, 19), LowerAscentCrest, SouthLandingTrail[4], SouthLandingTrail[3], SouthLandingTrail[2]
        };

        private static readonly float[] coastY = { 0, 5, 10, 18, 25, 35, 47, 53, 59, 64 };
        private static readonly float[] westX = { 32.5f, 28, 21, 14, 11, 7, 8, 12, 19, 25 };
        private static readonly float[] eastX = { 47.5f, 52, 58, 61, 65, 72, 72, 68, 63, 57 };

        internal static Vector2[] DressTerrainRoute(Vector2[] route)
        {
            int cliff = System.Array.IndexOf(route, new Vector2(48f, 48f));
            if (cliff < 2 || route[cliff - 1] != new Vector2(48f, 39f)) return route;
            // The southern switchback and the northern approach follow the actual retaining-wall cuts.
            return SouthLandingTrail.Take(6).Concat(LowerPlazaTrail.Skip(1)).Concat(GateAscent).Concat(route.Skip(cliff + 1)).ToArray();
        }

        internal static bool TryRecoverGateStairFoot(Vector2 local, out Vector2 foot)
        {
            foot = default;
            if (!GateStairFootprints.Contains(local)) return false;

            foot = new Vector2(40f, Mathf.Clamp(local.y, 43.52f, 47.48f));
            float nearest = (local - foot).sqrMagnitude;
            for (int i = 1; i < GateEastAscent.Length; i++)
            {
                Vector2 start = GateEastAscent[i - 1];
                Vector2 along = GateEastAscent[i] - start;
                Vector2 candidate = start + Mathf.Clamp01(Vector2.Dot(local - start, along) / along.sqrMagnitude) * along;
                float distance = (local - candidate).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                foot = candidate;
            }
            return true;
        }

        internal static bool TryRecoverLowerStairFoot(Vector2 local, out Vector2 foot)
        {
            foot = default;
            if (Rect.MinMaxRect(28.4f, 17.36f, 34.2f, 22.16f).Contains(local))
            {
                foot = local.y >= 21.45f ? SouthLandingTrail[6]
                    : local.x < 31f || local.y < 19.65f ? SouthLandingTrail[5] : LowerAscentPlazaFork;
                return true;
            }
            if (!Rect.MinMaxRect(31.8f, 12.45f, 44.25f, 18.40f).Contains(local)) return false;

            if (local.x >= 40.68f || local.x < 32.62f)
                foot = new Vector2(local.x, local.y >= 16f ? 17.70f : 14.40f);
            else
                foot = new Vector2(LowerAscentCenter, Mathf.Clamp(local.y, 12.8f, 17.7f));
            return true;
        }

        internal static bool Water(Vector2 p)
        {
            if (p.x >= 33 && p.x < 47 && p.y < 4) return false;
            int leg = 1;
            while (leg < coastY.Length - 1 && p.y > coastY[leg]) leg++;
            float t = Mathf.InverseLerp(coastY[leg - 1], coastY[leg], p.y);
            float ripple = Mathf.Sin(p.y * .28f) * 1.35f + Mathf.Sin(p.y * .81f + 1f) * .74f;
            return p.x < Mathf.Lerp(westX[leg - 1], westX[leg], t) + ripple
                || p.x >= Mathf.Lerp(eastX[leg - 1], eastX[leg], t) - ripple;
        }

        internal static bool IsTierWall(Vector2 p)
        {
            if (p.y >= LowerAscentOpening.yMin && p.y < LowerAscentOpening.yMax) return !LowerAscentOpening.Contains(p);
            if (p.y >= 28 && p.y < 31)
                return (p.x < 15 || p.x >= 24) && (p.x < 31 || p.x >= 40) && (p.x < 49 || p.x >= 56);
            if (p.y >= 48 && p.y < 50) return !GateOpening.Contains(p) && !ShortcutOpening.Contains(p);
            if (p.y >= 57 && p.y < 58) return !FinalOpening.Contains(p);
            return false;
        }
    }
}

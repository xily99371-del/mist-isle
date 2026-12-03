using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Additional shoreline and crossing coordinates for the M03 blueprint.</summary>
    internal static class DesignPackRuinsGeometry
    {
        internal const string WaterGate = "M03_WATER_CHANNEL";
        internal const string ArrivalSurvey = "M03_WEST_ENTRY";
        internal const string ArrivalSnailSign = "M03_CRYSTAL_SNAIL_SIGN";
        internal const string Conduit = "M03_CONDUIT";
        internal const string NorthExit = "C03_04";
        internal const string NorthPassRecord = "M03_NORTH_EXIT";
        internal const float NorthExitGateY = 77.90f;
        internal const string ConduitArchiveTrial = "M03_CONDUIT_ARCHIVE_TEST";
        internal const string ConduitTideTrial = "M03_CONDUIT_TIDE_TEST";
        internal const string ConduitShards = "M03_CONDUIT_SHARDS";
        internal const string Ferry = "M03_FLOATING_PLATFORMS";
        internal const string EastLanding = "M03_FLOATING_PLATFORMS_EAST";
        internal const string CrystalHabitat = "M03_CRYSTAL_ENCOUNTER";
        internal const string CrystalResource = "M03_CRYSTAL_RESOURCE";
        internal const string TideHabitat = "M03_TIDE_ENCOUNTER";
        internal const string SluiceShells = "M03_SLUICE_SHELLS";
        internal const string BackwaterShells = "M03_TIDE_RESTORED_SHELLS";
        internal const string BackwaterCoral = "M03_BACKWATER_CORAL";
        internal static readonly RectInt BackwaterReefCells = new RectInt(65, 38, 4, 1);
        internal static readonly Rect BackwaterCliffFootprints = Rect.MinMaxRect(63.95f, 38.53f, 70.02f, 39.80f);
        internal static readonly Vector2 BackwaterSafeStair = new Vector2(67.35f, 39.68f);
        internal const string TwinSealCrossingGate = "M03_TWIN_SEAL_CROSSING";
        internal static readonly Vector2 ArrivalCompass = new Vector2(15f, 39.05f);
        internal static readonly Vector2 TempleForkStair = new Vector2(26.83f, 43.17f);
        internal static readonly Vector2 WestPier = new Vector2(48.55f, 43f);
        internal static readonly Vector2 EastPier = new Vector2(61.45f, 43f);
        // The piers above are dry interaction and save points. These berths carry the raft on canal water.
        internal static readonly Vector2 WestFerryBerth = new Vector2(52f, 42.45f);
        internal static readonly Vector2 EastFerryBerth = new Vector2(58f, 42.45f);
        internal static readonly Rect FerryWestQuay = Rect.MinMaxRect(46.5f, 41.5f, 50f, 44.5f);
        internal static readonly Rect FerryEastQuay = Rect.MinMaxRect(60f, 41.5f, 63.5f, 44.5f);
        internal static readonly Rect BackwaterLanding = Rect.MinMaxRect(62f, 40f, 66f, 42.5f);
        internal static readonly Vector2 TideCourt = new Vector2(66, 45);
        internal static readonly Vector2 TideTerrace = new Vector2(67.15f, 45.45f);
        internal static readonly Vector2 TideTerraceRadii = new Vector2(7.95f, 6.03f);
        internal static readonly Vector2 CrystalCourt = new Vector2(91, 56);
        internal static readonly Rect SluiceBed = new Rect(34, 52, 8, 4);
        internal static readonly Rect TideShallows = new Rect(24, 49, 2, 7);
        internal static readonly Rect CrystalSpan = new Rect(89, 45, 4, 7);
        internal static readonly Rect ArchiveEastRelayStair = new Rect(98.25f, 35.53f, 4.65f, 2.77f);
        internal static readonly Vector2[] ArchiveEastRelayWestCheek = {
            new Vector2(98.31f, 35.81f), new Vector2(98.78f, 36.64f),
            new Vector2(99.25f, 37.16f), new Vector2(99.49f, 38.19f)
        };
        internal static readonly Rect CrystalShoreCanopyGap = Rect.MinMaxRect(101.5f, 24.25f, 111f, 34.15f);
        internal static readonly Rect DressedSouthCausewayWater = Rect.MinMaxRect(42f, 19f, 73.75f, 34f);
        internal static readonly Rect DressedCentralCanalWater = Rect.MinMaxRect(39f, 34f, 63.5f, 48.5f);
        internal static readonly RectInt DressedTempleWestWater = new RectInt(14, 46, 13, 19);
        internal static readonly Rect DressedTideCourtWater = Rect.MinMaxRect(59.7f, 35f, 75.75f, 43.2f);
        internal static readonly Rect DressedArchiveEastWater = Rect.MinMaxRect(101f, 27f, 112f, 44.95f);
        internal static readonly Rect DressedCrystalCourtWater = Rect.MinMaxRect(82.5f, 48f, 109.75f, 65.5f);
        internal static readonly RectInt TwinSealCrossingTiles = new RectInt(71, 45, 15, 11);
        internal static readonly Vector2[] TwinSealCrossing = {
            new Vector2(70.60f, 46.80f), new Vector2(72f, 47.28f), new Vector2(75.3f, 48.83f),
            new Vector2(78.05f, 50.15f), new Vector2(81.18f, 51.54f), new Vector2(84.18f, 53f),
            new Vector2(85.65f, 53.16f), new Vector2(87.1f, 53.69f), new Vector2(91f, 54f)
        };

        // The layout establishes the landmark and route anchors. The plan leaves
        // water margins and platform endpoints to scene authoring.
        internal static readonly Vector2[] SouthCrossing = {
            new Vector2(34, 31), new Vector2(42, 30), new Vector2(48, 27),
            new Vector2(62, 27), new Vector2(71, 30), new Vector2(77, 36)
        };
        internal static readonly Vector2[] SouthArchiveWalk = {
            SouthCrossing[0], SouthCrossing[1], SouthCrossing[2], SouthCrossing[3],
            new Vector2(63, 27.35f), new Vector2(68.5f, 28.1f), new Vector2(68.5f, 30.7f),
            new Vector2(71, 31), SouthCrossing[^1]
        };
        internal static readonly Vector2[] WestPierPath = {
            new Vector2(45, 34), new Vector2(47, 38), WestPier, new Vector2(44, 47), new Vector2(41, 50), new Vector2(38, 51)
        };
        internal static readonly Vector2[] ArchivePath = {
            new Vector2(89, 32), new Vector2(99.5f, 34), new Vector2(102, 40), new Vector2(99, 43), new Vector2(91, 43.75f)
        };
        internal static readonly Vector2[] NorthPass = {
            new Vector2(40, 64), new Vector2(52, 66), new Vector2(56, 70), new Vector2(56, 77.3f)
        };
        internal static readonly Vector2[] ConduitRoute = {
            new Vector2(91, 34), new Vector2(99.15f, 35.25f), new Vector2(101.75f, 40),
            new Vector2(99.2f, 43.8f), new Vector2(91, 44), new Vector2(91, 55.3f)
        };

        internal static bool Water(Vector2 p, bool nearRoute)
        {
            // The river is physically deep at the ferry and in both machinery gaps.
            // Only the southern stone causeway connects the lower wings before either puzzle.
            if (SluiceBed.Contains(p) || CrystalSpan.Contains(p) || TideShallows.Contains(p)) return true;
            if (FerryWestQuay.Contains(p) || FerryEastQuay.Contains(p) || BackwaterLanding.Contains(p)) return false;
            if (Along(p, SouthCrossing, 1.75f) || Along(p, NorthPass, 2.25f)) return false;
            if (p.x >= 50f && p.x < 60f && p.y < 64f) return true;
            if (p.x >= 60f && p.x < 75f && p.y >= 39.5f && p.y < 52f
                && Ellipse(p, TideTerrace, TideTerraceRadii.x + .32f, TideTerraceRadii.y + .15f)) return false;
            if (p.x >= 79f && p.y >= 45f && p.y < 52f) return true;
            if (p.x >= 73f && p.x < 79f && p.y >= 39.5f && p.y < 52f) return true;
            if (p.y >= 52f && p.y < 70f && p.x >= 73f && p.x < 83f) return true;
            if (p.x >= 83f && p.y >= 52f && p.y < 72f)
                return !(Ellipse(p, CrystalCourt + new Vector2(4.8f, 1.5f), 13.2f, 8.7f) || nearRoute);
            // Keep the tide arena an island. It is not a back entrance from the lower causeway.
            if (p.x >= 60f && p.x < 79f && ((p.y >= 34f && p.y < 39.5f && p.x < 73.5f)
                || (p.y >= 52f && p.y < 65f))) return true;
            if (nearRoute || Along(p, WestPierPath, 2.15f) || Along(p, ArchivePath, 2.25f)) return false;
            return !(Ellipse(p, new Vector2(15, 39), 15, 9)
                || Ellipse(p, new Vector2(28, 35), 14, 10)
                || Ellipse(p, new Vector2(36, 56), 14.5f, 13.5f)
                || Ellipse(p, new Vector2(28, 64), 12, 10)
                || Ellipse(p, new Vector2(44, 20), 7.5f, 8)
                || Ellipse(p, TideCourt, 9, 6.5f)
                || Ellipse(p, new Vector2(92, 34.5f), 15.5f, 10.7f)
                || Ellipse(p, new Vector2(61, 72.5f), 16, 6.1f)
                || Ellipse(p, new Vector2(23, 76), 23, 5.7f)
                || Ellipse(p, new Vector2(89, 76), 20, 5.1f));
        }

        private static bool Ellipse(Vector2 p, Vector2 centre, float radiusX, float radiusY)
        {
            Vector2 d = p - centre;
            return d.x * d.x / (radiusX * radiusX) + d.y * d.y / (radiusY * radiusY) < 1f;
        }

        internal static bool HasAuthoredCanalFooting(int x, int y) =>
            (x >= 44 && x < 48 && y >= 47 && y < 50) || (x == 44 && y == 43) || (x == 45 && y == 40);

        internal static bool Along(Vector2 p, Vector2[] path, float radius)
        {
            for (int i = 1; i < path.Length; ++i)
            {
                Vector2 start = path[i - 1];
                Vector2 leg = path[i] - start;
                Vector2 nearest = start + leg * Mathf.Clamp01(Vector2.Dot(p - start, leg) / leg.sqrMagnitude);
                if ((p - nearest).sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        internal static bool TwinSealDeckCell(Vector2Int cell)
            => TwinSealCrossingTiles.Contains(cell) && Along((Vector2)cell + Vector2.one * .5f, TwinSealCrossing, 1.39f);
    }
}

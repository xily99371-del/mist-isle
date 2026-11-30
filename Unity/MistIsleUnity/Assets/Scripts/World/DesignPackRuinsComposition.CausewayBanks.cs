using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const int CausewayBankOrder = CourtOrder - 13;
        private const string WestBankCliff = "MapDesignAdditions/TidewindHeadwaterUpperWestV1";
        private const string EastBankCliff = "MapDesignAdditions/TidewindHeadwaterLowerEastV1";
        private const string WestBankRock = "MapDesignAdditions/TidewindHeadwaterLowerWestV1";
        private static readonly Color BankSlate = new Color(.85f, .89f, .98f);
        private static readonly Color LowerBankSlate = new Color(.76f, .84f, .95f);
        private static readonly Color CausewayContact = new Color(.14f, .23f, .35f, .50f);

        private static readonly Vector2[] CacheWalk = {
            new Vector2(42f, 30f), new Vector2(45.8f, 27f), new Vector2(44.5f, 24.5f), new Vector2(44f, 20.2f)
        };

        private void BuildSouthCausewayBanks()
        {
            var shade = new SurfaceMesh();
            // West ends of these layers sit over the wet side; the upper shoulders join the real peninsula lip.
            AddCausewayWestShelf(17.92f, new Vector2(3.64f, 3.61f), WestBankRock, LowerBankSlate, shade);
            AddCausewayWestShelf(20.53f, new Vector2(4.37f, 4.18f), WestBankCliff, BankSlate, shade);
            AddCausewayWestShelf(23.84f, new Vector2(4.06f, 3.88f), WestBankCliff, BankSlate, shade);
            AddCausewayWestShelf(26.51f, new Vector2(3.15f, 2.71f), WestBankRock, LowerBankSlate, shade);
            AddUnderbridgeWestShelf(17.38f, new Vector2(2.51f, 3.62f), WestBankRock, shade);
            AddUnderbridgeWestShelf(20.28f, new Vector2(2.86f, 3.85f), WestBankCliff, shade);
            AddUnderbridgeWestShelf(23.18f, new Vector2(2.53f, 3.47f), WestBankRock, shade);

            // Each cap starts from the actual dry tile above the lower channel so it rises with the shore.
            AddCausewayEastShelf(64.77f, new Vector2(2.71f, 2.33f), WestBankRock, LowerBankSlate, shade);
            AddCausewayEastShelf(67.22f, new Vector2(2.84f, 2.52f), EastBankCliff, BankSlate, shade);
            AddCausewayEastShelf(69.72f, new Vector2(3.54f, 2.77f), WestBankRock, BankSlate, shade);
            AddCausewayEastShelf(72.91f, new Vector2(3.62f, 2.69f), EastBankCliff, BankSlate, shade);
            AddCausewayEastShelf(75.44f, new Vector2(2.55f, 2.73f), EastBankCliff, LowerBankSlate, shade);
            Render(transform, "Contact of the south causeway banks with the channel", shade, contactShade, CausewayBankOrder - 1);

            PlaceCausewayPlant("Flower cover on the low west slope", "MapDesignAdditions/ForestMeadowFlowerBankV1",
                new Vector2(39.89f, 19.77f), new Vector2(2.71f, 1.10f));
            PlaceCausewayPlant("Small white flowers on the cache peninsula rim", "Environment/FlowerWhite",
                new Vector2(39.81f, 22.62f), new Vector2(.68f, .62f));
            PlaceCausewayPlant("Slate chips beside the west spur", "Environment/RockSmall",
                new Vector2(40.8f, 24.72f), new Vector2(.84f, .44f));
            PlaceCausewayPlant("Pale growth beyond the cache turnout", "MapDesignAdditions/ForestGlowFlowers",
                new Vector2(46.94f, 18.86f), new Vector2(.89f, .76f));

            PlaceCausewayPlant("Low flowers above the end of the water channel", "Environment/FlowerWhite",
                new Vector2(66.62f, 26.61f), new Vector2(.78f, .62f));
            PlaceCausewayPlant("Violet bank growth below the arch turnout", "MapDesignAdditions/ForestMeadowFlowerBankV1",
                new Vector2(70.93f, 28.91f), new Vector2(2.11f, .94f));
            PlaceCausewayPlant("Weathered chip on the archive bank", "Environment/RockSmall",
                new Vector2(73.75f, 31.37f), new Vector2(.83f, .44f));
            PlaceCausewayPlant("Archive bank flowers by the far rock spur", "Environment/FlowerBlue",
                new Vector2(75.35f, 32.56f), new Vector2(.74f, .67f));
        }

        private void AddCausewayWestShelf(float y, Vector2 size, string art, Color tint, SurfaceMesh shade)
        {
            int row = Mathf.FloorToInt(y);
            for (int x = 36; x < 41; x++)
            {
                if (Wet(x, row) || !Wet(x - 1, row)) continue;
                var area = new Rect(x - size.x * .81f, y - size.y * .57f, size.x, size.y);
                PlaceCausewayRock("Rock layers under the west cache peninsula", art, area, tint, shade);
                return;
            }
        }

        private void AddCausewayEastShelf(float x, Vector2 size, string art, Color tint, SurfaceMesh shade)
        {
            int column = Mathf.FloorToInt(x);
            for (int y = 24; y < 36; y++)
            {
                if (Wet(column, y) || !Wet(column, y - 1)) continue;
                var area = new Rect(x - size.x * .5f, y - size.y * .78f, size.x, size.y);
                PlaceCausewayRock("Rock layers under the eastern bridge approach", art, area, tint, shade);
                return;
            }
        }

        private void AddUnderbridgeWestShelf(float y, Vector2 size, string art, SurfaceMesh shade)
        {
            int row = Mathf.FloorToInt(y);
            for (int x = 46; x <= 50; x++)
            {
                if (!Wet(x, row) || Wet(x - 1, row)) continue;
                var area = new Rect(x - .68f, y - .56f * size.y, size.x, size.y);
                PlaceCausewayRock("Channel shelf below the west pier", art, area, LowerBankSlate, shade);
                return;
            }
        }

        private void PlaceCausewayRock(string name, string art, Rect area, Color tint, SurfaceMesh shade)
        {
            var stone = DesignPackWorldBuilder.PlaceArt(transform, name, art, area, spriteLit, CausewayBankOrder);
            stone.color = tint;
            shade.Disc(new Vector2(area.center.x, area.yMin + .20f), new Vector2(area.width * .56f, .47f), CausewayContact);
        }

        private void PlaceCausewayPlant(string name, string art, Vector2 foot, Vector2 size)
        {
            float halfWidth = size.x * .43f;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 point = foot + Vector2.right * (i * halfWidth);
                if (Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y)) ||
                    DesignPackRuinsGeometry.Along(point, DesignPackRuinsGeometry.SouthCrossing, 1.62f) ||
                    DesignPackRuinsGeometry.Along(point, CacheWalk, 1.54f)) return;
            }
            DesignPackWorldBuilder.PlaceArt(transform, name, art, new Rect(foot.x - size.x * .5f, foot.y, size.x, size.y),
                spriteLit, CourtOrder - 2);
        }
    }
}

using UnityEngine;

namespace MistIsle.World
{
    internal sealed partial class DesignPackForestSanctuary
    {
        private void BuildSanctuaryTerrain(Shader shader, Texture2D stone)
        {
            BuildSanctuaryRockShoulders();
            BuildSanctuaryStairLandings(shader, stone);
            var south = DesignPackForestGeometry.SouthThreshold;
            var shelf = Place("Mossy sanctuary terrace tied into the eastern ridge", "ForestSanctuarySouthTerraceV1",
                new Rect(70.45f, 40.33f, 17.96f, 5.67f), FloorOrder - 5);
            shelf.color = new Color(.93f, .99f, .93f);
            var stair = Place("Return stair laid into the mossy retaining shelf", "LighthouseAshlarStairV1",
                new Rect(south.center.x - 2.24f, 41.62f, 4.48f, 3.64f), FloorOrder + 1);
            stair.color = new Color(.89f, .94f, .87f);
        }

        private void BuildSanctuaryRockShoulders()
        {
            var wetSlate = new Color(.78f, .88f, .88f);
            var mossSlate = new Color(.86f, .94f, .87f);
            for (int i = 0; i < 4; ++i)
            {
                float y = 44.10f + i * 4.95f;
                string westArt = i % 2 == 0 ? "TidewindHeadwaterUpperEastV1" : "TidewindHeadwaterLowerEastV1";
                string eastArt = i % 2 == 0 ? "TidewindHeadwaterUpperWestV1" : "TidewindHeadwaterLowerWestV1";
                var west = Place("Rock course along the sanctuary's west wall", westArt,
                    new Rect(69.38f + (i % 2) * .21f, y, 3.35f, 6.44f), FloorOrder - 9 - i);
                west.color = wetSlate;
                var east = Place("Rooted rock course on the east side of the sanctuary", eastArt,
                    new Rect(86.97f - (i % 2) * .17f, y + .20f, 3.62f, 6.26f), FloorOrder - 9 - i);
                east.color = mossSlate;
            }

            Place("Wide rock foundations supporting the north seal arch", "ForestGroveTerraceV1",
                new Rect(70.67f, 59.17f, 7.45f, 4.94f), FloorOrder - 8).color = wetSlate;
            Place("Moss ledge to the east of the seal arch opening", "TidewindHeadwaterLowerWestV1",
                new Rect(83.96f, 60.14f, 5.26f, 4.22f), FloorOrder - 8).color = mossSlate;
            Place("Rock return where the south terrace meets the eastern woodland", "TidewindHeadwaterLowerEastV1",
                new Rect(85.14f, 40.62f, 4.57f, 4.71f), FloorOrder - 6).color = mossSlate;

            Prop(transform, "Undergrowth taking hold below the western cliff", ArtRoot + "ForestGlowFlowers", new Vector2(72.33f, 44.57f), .82f);
            Prop(transform, "Ferns under the eastern shoulder of the return stair", ArtRoot + "ForestShrub", new Vector2(85.68f, 42.18f), .96f);
            Prop(transform, "Tiny flowers at the foot of the return stair", "Environment/FlowerWhite", new Vector2(80.44f, 41.93f), .64f);
            Prop(transform, "Moss along the north seal stair rise", ArtRoot + "ForestGlowFlowers", new Vector2(83.81f, 60.74f), .94f);
        }

        private void BuildSanctuaryStairLandings(Shader shader, Texture2D stone)
        {
            var landing = new DesignPackSurfaceMesh();
            var flagstone = new Color(.87f, .93f, .76f, .94f);
            // The dais stair meets the shoulder path before the south flight turns down to its threshold.
            landing.Quad(new Vector2(77.35f, 43.97f), new Vector2(80.62f, 44.28f),
                new Vector2(81.55f, 46.56f), new Vector2(77.18f, 46.52f), flagstone);
            landing.Quad(new Vector2(79.35f, 44.40f), new Vector2(83.96f, 43.79f),
                new Vector2(85.28f, 45.59f), new Vector2(80.49f, 46.91f), flagstone);
            landing.Quad(new Vector2(80.45f, 40.01f), new Vector2(85.46f, 40.23f),
                new Vector2(85.22f, 42.76f), new Vector2(80.38f, 42.82f), flagstone);
            landing.Quad(new Vector2(78.17f, 58.56f), new Vector2(83.89f, 58.36f),
                new Vector2(84.23f, 62.08f), new Vector2(77.81f, 62.15f), flagstone);
            Draw(transform, "Weathered paths joining the two sanctuary stairs to the courtyard", landing,
                Material(shader, stone, 18, "Sanctuary flagstone with green weathered joints"), FloorOrder - 3);
        }
    }
}

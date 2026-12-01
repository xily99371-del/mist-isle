using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseMiddleTerrace
    {
        private const string Art = "MapDesignAdditions/";
        private const int PlazaOrder = -31000;
        private const int GateTerraceOrder = -30972;
        private static readonly Color PaleStone = new Color(.95f, .94f, .98f);
        private static readonly Color VeinedStone = new Color(.85f, .87f, .97f);
        private static readonly Color Slate = new Color(.80f, .85f, .95f);

        // These ranges replace only the rendered cliff faces. The ground and tier walls stay in the map geometry.
        internal static bool HasDressedCliffFace(int x, int y)
            => y == 28 && (x >= 25 && x < 49 || x >= 56 && x < 68) || y == 48 && x >= 26 && x < 54;

        internal static void Build(DesignPackLighthouseScene scene, Material spriteLit)
        {
            BuildLowerClimb(scene, spriteLit);
            BuildResonanceCourt(scene, spriteLit);
            BuildGateTerrace(scene, spriteLit);
        }

        private static void BuildLowerClimb(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var stage = scene.StageRoot;
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(35.05f, 27.05f), new Vector2(4.63f, .86f), new Color(.23f, .23f, .30f, .49f));
            shade.Disc(new Vector2(35.28f, 30.52f), new Vector2(4.27f, .95f), new Color(.22f, .26f, .34f, .38f));
            shade.Disc(new Vector2(52.09f, 27.51f), new Vector2(2.28f, .64f), new Color(.23f, .24f, .32f, .42f));
            scene.Draw(stage, "Shadows beneath the approaches to the middle terrace", shade, 13, PlazaOrder - 17);

            Place(stage, spriteLit, "Mossed west cliff shoulder above the halfway camp path", "CoastalSlateFaceV1",
                new Rect(24.36f, 27.74f, 7.76f, 4.20f), Slate, PlazaOrder - 13);
            Place(stage, spriteLit, "Mossed east cliff shoulder beneath the resonance court", "CoastalSlateFaceV1",
                new Rect(38.67f, 27.55f, 11.50f, 4.48f), Slate, PlazaOrder - 13).flipX = true;
            Place(stage, spriteLit, "Stone buttress joining the lower stair to the terrace", "TidewindHeadwaterLowerEastV1",
                new Rect(29.37f, 27.48f, 2.78f, 3.53f), VeinedStone, PlazaOrder - 12);

            Place(stage, spriteLit, "Turn landing at the top of the lower processional stair", "WayfinderPlinthV1",
                new Rect(33.55f, 28.96f, 6.80f, 2.04f), PaleStone, PlazaOrder - 9);
            Place(stage, spriteLit, "Lower processional stair to the resonance terrace", "LighthouseWestProcessionStairV1",
                new Rect(31.32f, 26.48f, 7.79f, 3.99f), PaleStone, PlazaOrder - 10);
            Place(stage, spriteLit, "Stair to the eastern branch beside the resonance terrace", "TidewindRuinedStoneStairV1",
                new Rect(49.72f, 26.86f, 4.69f, 4.68f), VeinedStone, PlazaOrder - 8);
        }

        private static void BuildResonanceCourt(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var stage = scene.StageRoot;
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(39.92f, 30.62f), new Vector2(8.88f, 1.34f), new Color(.21f, .23f, .32f, .51f));
            shade.Disc(new Vector2(48.54f, 36.2f), new Vector2(1.64f, 2.64f), new Color(.26f, .28f, .34f, .31f));
            scene.Draw(stage, "The resonant stone courses cast shade on the grass and trail", shade, 13, PlazaOrder - 5);

            var eastTrail = new DesignPackSurfaceMesh();
            var bendLow = new Vector2(51.22f, 36.34f);
            var bendHigh = new Vector2(51.08f, 37.91f);
            var oldStone = new Color(.88f, .90f, .93f);
            eastTrail.Quad(new Vector2(47.08f, 35.43f), bendLow, bendHigh, new Vector2(48.20f, 37.34f), oldStone);
            eastTrail.Quad(bendLow, new Vector2(54.33f, 36.54f), new Vector2(54.04f, 37.98f), bendHigh, oldStone);
            scene.Draw(stage, "Worn flags linking the east fork to the resonance court", eastTrail, 2, PlazaOrder - 4);

            Place(stage, spriteLit, "West promenade stone landing against the resonance rim", "TidewindCacheTerraceV1",
                new Rect(28.58f, 34.80f, 5.02f, 2.62f), VeinedStone, PlazaOrder - 2);
            Place(stage, spriteLit, "Dressed oval resonance terrace with a load-bearing foundation", "LighthouseResonanceTerraceV1",
                new Rect(30.68f, 29.94f, 18.64f, 12.18f), Color.white, PlazaOrder);
            Place(stage, spriteLit, "Short diagonal flight into the south resonance opening", "TidewindRuinedStoneStairV1",
                new Rect(36.11f, 29.26f, 5.48f, 3.03f), PaleStone, PlazaOrder + 1);
            // The broad north landing starts before the long gate flight so the return path has no visual gap.
            Place(stage, spriteLit, "North landing at the foot of the three-seal staircase", "TidewindCacheTerraceV1",
                new Rect(36.10f, 40.78f, 7.90f, 2.98f), PaleStone, PlazaOrder - 1);
        }

        private static void BuildGateTerrace(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var stage = scene.StageRoot;
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(40f, 43.17f), new Vector2(4.36f, 1.12f), new Color(.22f, .25f, .33f, .48f));
            shade.Disc(new Vector2(40f, 48.32f), new Vector2(7.55f, .92f), new Color(.18f, .22f, .30f, .58f));
            scene.Draw(stage, "Contact shade from the gate foundation and central flight", shade, 13, GateTerraceOrder - 4);

            Place(stage, spriteLit, "Rock shelf beneath the west gate gallery", "CoastalSlateFaceV1",
                new Rect(25.09f, 47.28f, 11.53f, 4.70f), Slate, GateTerraceOrder - 3);
            Place(stage, spriteLit, "Rock shelf beneath the east gate gallery", "CoastalSlateFaceV1",
                new Rect(43.37f, 47.16f, 11.34f, 4.54f), Slate, GateTerraceOrder - 3).flipX = true;
            Place(stage, spriteLit, "West abutment cut into the lighthouse cliff", "TidewindHeadwaterUpperWestV1",
                new Rect(30.83f, 46.87f, 4.97f, 5.24f), VeinedStone, GateTerraceOrder - 2);
            Place(stage, spriteLit, "East abutment cut into the lighthouse cliff", "TidewindHeadwaterUpperEastV1",
                new Rect(44.20f, 46.82f, 4.97f, 5.30f), VeinedStone, GateTerraceOrder - 2);
            Place(stage, spriteLit, "West lighthouse gate parapet on the cliff shoulder", "LighthouseEastParapetV1",
                new Rect(32.02f, 47.50f, 5.27f, 2.72f), PaleStone, GateTerraceOrder - 1);
            Place(stage, spriteLit, "East lighthouse gate parapet on the cliff shoulder", "LighthouseEastParapetV1",
                new Rect(42.71f, 47.49f, 5.27f, 2.72f), PaleStone, GateTerraceOrder - 1).flipX = true;

            Place(stage, spriteLit, "Main processional flight to the lighthouse seal gate", "NorthSealProcessionalStairsV1",
                new Rect(36.34f, 42.79f, 7.32f, 6.00f), PaleStone, GateTerraceOrder + 1);
            Place(stage, spriteLit, "Upper walking stair through the Three Seal arch", "TidewindRuinedStoneStairV1",
                new Rect(37.07f, 48.60f, 5.86f, 3.25f), VeinedStone, GateTerraceOrder);

            DesignPackLighthouseScene.PointLight(stage, "Ivory glow over the west gate footing", new Vector2(35.75f, 49.14f),
                new Color(1f, .83f, .58f), 4.25f, .24f);
            DesignPackLighthouseScene.PointLight(stage, "Ivory glow over the east gate footing", new Vector2(44.29f, 49.09f),
                new Color(1f, .84f, .60f), 4.15f, .23f);
        }

        private static SpriteRenderer Place(Transform stage, Material spriteLit, string name, string asset, Rect area, Color tint, int order)
        {
            var raised = DesignPackWorldBuilder.PlaceArt(stage, name, Art + asset, area, spriteLit, order);
            raised.color = tint;
            return raised;
        }
    }
}

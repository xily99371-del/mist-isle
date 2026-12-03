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
            shade.Disc(new Vector2(50.09f, 35.51f), new Vector2(3.04f, .67f), new Color(.26f, .28f, .34f, .38f));
            shade.Disc(new Vector2(52.44f, 36.20f), new Vector2(1.43f, .40f), new Color(.26f, .28f, .34f, .29f));
            scene.Draw(stage, "The resonant stone courses cast shade on the grass and trail", shade, 13, PlazaOrder - 5);

            var eastTrail = new DesignPackSurfaceMesh();
            eastTrail.Quad(new Vector2(52.11f, 35.96f), new Vector2(56.72f, 37.54f),
                new Vector2(56.22f, 39.00f), new Vector2(52.06f, 37.64f), new Color(.88f, .86f, .85f, .75f));
            scene.Draw(stage, "Worn flags fading into the lookout path", eastTrail, 18, PlazaOrder - 4);
            Place(stage, spriteLit, "Low ashlar footing beneath the east stair's outer landing", "TidewindCacheTerraceV1",
                new Rect(51.91f, 35.92f, 3.03f, 1.55f), VeinedStone, PlazaOrder - 3);

            var terrace = Place(stage, spriteLit, "Dressed oval resonance terrace with a load-bearing foundation", "LighthouseResonanceTerraceV1",
                new Rect(30.68f, 29.94f, 18.64f, 12.18f), Color.white, PlazaOrder);
            OpenSideRims(scene, terrace);
            BuildWestPlazaJoin(scene, spriteLit);
            BuildEastPlazaJoin(scene, spriteLit);
            Place(stage, spriteLit, "Short diagonal flight into the south resonance opening", "TidewindRuinedStoneStairV1",
                new Rect(36.11f, 29.26f, 5.48f, 3.03f), PaleStone, PlazaOrder + 1);
            // The broad north landing starts before the long gate flight so the return path has no visual gap.
            Place(stage, spriteLit, "North landing at the foot of the three-seal staircase", "TidewindCacheTerraceV1",
                new Rect(36.10f, 40.78f, 7.90f, 2.98f), PaleStone, PlazaOrder - 1);
        }

        private static void BuildWestPlazaJoin(DesignPackLighthouseScene scene, Material lit)
        {
            Place(scene.StageRoot, lit, "West stair from the cloister into the resonance court", "LighthouseResonanceWestJoinV1",
                new Rect(27.90f, 33.16f, 7.15f, 3.50f), Color.white, PlazaOrder + 1);

            // Follow the short stair instead of closing the whole west terrace. The lower
            // camp walk skirts the foot of the southern cheek on its way to the main steps.
            var angle = Quaternion.Euler(0f, 0f, -12f);
            var north = scene.Foundation("West resonance stair north cheek", new Vector2(31.62f, 35.92f),
                new Vector2(2.16f, .34f));
            north.transform.localRotation = angle;
            var south = scene.Foundation("West resonance stair south cheek", new Vector2(31.62f, 34.16f),
                new Vector2(2.16f, .34f));
            south.transform.localRotation = angle;
        }

        private static void BuildEastPlazaJoin(DesignPackLighthouseScene scene, Material lit)
        {
            Place(scene.StageRoot, lit, "East stair seated between the resonance court and lookout path",
                "LighthouseResonanceEastJoinV1", new Rect(46.40f, 34.38f, 7.60f, 3.48f), PaleStone, PlazaOrder + 1);
            scene.StoneRim("East resonance stair north stone rim", new Vector2(47.85f, 36.04f),
                new Vector2(49.45f, 36.50f), new Vector2(51.15f, 36.95f), new Vector2(52.55f, 37.39f));
            scene.StoneRim("East resonance stair south stone rim", new Vector2(48.53f, 34.98f),
                new Vector2(49.70f, 35.48f), new Vector2(51.52f, 36.03f), new Vector2(53.10f, 36.51f));
        }

        private static void OpenSideRims(DesignPackLighthouseScene scene, SpriteRenderer terrace)
        {
            // Cut the rendered sprite into registered slices so that the remaining limestone
            // keeps its original UVs, nearest filtering and 2D lighting.
            Sprite source = terrace.sprite;
            Transform original = terrace.transform;
            Vector3 origin = original.localPosition;
            Vector3 scale = original.localScale;
            float ppu = source.pixelsPerUnit;
            Rect pixels = source.rect;
            int PixelX(float x) => Mathf.RoundToInt(source.pivot.x + (x - origin.x) * ppu / scale.x);
            int PixelY(float y) => Mathf.RoundToInt(source.pivot.y + (y - origin.y) * ppu / scale.y);
            int splitX = PixelX(32.80f);
            int eastStart = PixelX(47.24f);
            int eastMiddle = PixelX(47.94f);
            int eastOuter = PixelX(48.64f);

            Part("Original court between the two side stairs", new Rect(splitX, 0, eastStart - splitX, pixels.height));
            Part("Original west rim south of the stair", new Rect(0, 0, splitX, PixelY(34f)));
            // Each cut finishes below the corresponding top of the sloped new rail.
            // The pieces overlap the stair art so the base tiles never show at the joint.
            NorthRim("west", 0, PixelX(31.44f), 35.90f);
            NorthRim("west", PixelX(31.44f), PixelX(32.15f), 35.73f);
            NorthRim("west", PixelX(32.15f), splitX, 35.46f);
            // Bite into the east face in the direction of the ascending trail. Both
            // remaining wall ends lap behind the low ashlar cheeks of the new stair.
            EastRim(eastStart, eastMiddle, 34.57f, 35.99f);
            EastRim(eastMiddle, eastOuter, 34.75f, 36.20f);
            EastRim(eastOuter, (int)pixels.width, 35.00f, 36.49f);
            terrace.enabled = false;

            void NorthRim(string side, int fromPixel, int toPixel, float endHeight)
            {
                int bottom = PixelY(endHeight);
                Part("Original " + side + " rim north of the stair",
                    new Rect(fromPixel, bottom, toPixel - fromPixel, pixels.height - bottom));
            }

            void EastRim(int fromPixel, int toPixel, float lowerJoin, float upperJoin)
            {
                Part("Original east retaining course below the stair", new Rect(fromPixel, 0, toPixel - fromPixel, PixelY(lowerJoin)));
                NorthRim("east", fromPixel, toPixel, upperJoin);
            }

            void Part(string name, Rect portion)
            {
                Rect textureRect = new Rect(pixels.position + portion.position, portion.size);
                var art = Sprite.Create(source.texture, textureRect, Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
                art.name = name;
                scene.TrackAsset(art);

                var child = new GameObject(name, typeof(SpriteRenderer));
                child.transform.SetParent(original, false);
                child.transform.localPosition = (portion.position - source.pivot) / ppu;
                var renderer = child.GetComponent<SpriteRenderer>();
                renderer.sprite = art;
                renderer.sharedMaterial = terrace.sharedMaterial;
                renderer.color = terrace.color;
                renderer.sortingLayerID = terrace.sortingLayerID;
                renderer.sortingOrder = terrace.sortingOrder;
            }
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

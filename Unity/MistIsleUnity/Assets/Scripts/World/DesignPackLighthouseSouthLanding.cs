using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseSouthLanding
    {
        private const string Art = "MapDesignAdditions/";
        private const int GroundOrder = -30986;
        private static readonly Color Limestone = new Color(.96f, .92f, 1f);
        private static readonly Color Slate = new Color(.77f, .84f, 1f);
        private static readonly Rect LowerStair = new Rect(32.39f, 12.67f, 8.51f, 5.6f);

        internal static bool HasDressedCliffFace(int x, int y)
            => y == 15 && (x >= 28 && x < 33 || x >= 40 && x < 46);

        internal static SpriteRenderer Build(DesignPackLighthouseScene scene, Material material)
        {
            Transform approach = new GameObject("M04 south landing and lower ascent").transform;
            approach.SetParent(scene.StageRoot, false);
            var bases = new DesignPackSurfaceMesh();
            var shadows = new DesignPackSurfaceMesh();
            foreach (float side in new[] { -1f, 1f })
            {
                float quay = 39f + side * 5.35f;
                float headland = 39f + side * 7.67f;
                Place("Rock shoulder under the landing rampart", "CoastalSlateFaceV1",
                    new Rect(headland - 3.78f, .15f, 7.56f, 4.2f), GroundOrder - 4, Slate).flipX = side > 0;
                Place("Dressed masonry at the landing wing", "TidewindCacheTerraceV1",
                    new Rect(quay - 2.47f, 4.17f, 4.94f, 2.5f), GroundOrder - 1, Limestone).flipX = side > 0;
                shadows.Disc(new Vector2(quay, 5.75f), new Vector2(2.64f, .56f), new Color(.16f, .14f, .26f, .62f));
                shadows.Disc(new Vector2(headland, 4.52f), new Vector2(2.43f, .66f), new Color(.17f, .18f, .31f, .50f));
                scene.Foundation(side < 0 ? "West landing gate wing" : "East landing gate wing",
                    new Vector2(39f + side * 4.75f, 6.10f), new Vector2(3.74f, .78f));

                float lampX = 39f + side * 3.64f;
                scene.SpriteProp("Old lantern at the approach", "Environment/Lantern", new Vector2(lampX, 4.6f), 1.54f);
                DesignPackLighthouseScene.PointLight(approach, "Lamp on the landing stone", new Vector2(lampX, 5.38f),
                    new Color(1f, .83f, .52f), 4.7f, .28f);
                scene.SpriteProp("Coastal lavender under the landing arch", Art + "ForestGlowFlowers",
                    new Vector2(quay, 4.48f), .99f);
                scene.SpriteProp("Ivy rooted on the landing wall", Art + "ForestShrub",
                    new Vector2(quay + side * 1.75f, 6.56f), .87f);
            }

            Place("Stone doorstep from the south causeway", "WayfinderPlinthV1",
                new Rect(36.24f, 2.12f, 5.52f, 3.96f), GroundOrder, Limestone);
            Place("First ascent towards the sea-watch turn", "LighthouseWestProcessionStairV1",
                new Rect(36.12f, 6.35f, 5.84f, 4.5f), GroundOrder + 2, Limestone);
            Place("Wide stone stair across the lower cliff wall", "NorthSealProcessionalStairsV1",
                LowerStair, GroundOrder + 9, Limestone);
            Place("Old patrol supply turnout", "TidewindCacheTerraceV1",
                new Rect(32.2f, 9.78f, 4.15f, 2.30f), GroundOrder + 1, Limestone);
            Place("Western basal rock locked into the lower stair", "LighthouseLowerCliffWestV1",
                new Rect(26.16f, 14.48f, 8.56f, 3.78f), GroundOrder + 5, new Color(.91f, .94f, 1f));
            Place("Eastern basal rock locked into the lower stair", "LighthouseLowerCliffEastV1",
                new Rect(38.68f, 14.50f, 9.02f, 3.66f), GroundOrder + 5, new Color(.91f, .94f, 1f));
            Place("Salt-worn flags linking the southern arch and the cliff stair", "LighthouseFirstAscentApronV1",
                new Rect(33.83f, 10.44f, 9.10f, 2.79f), GroundOrder, new Color(.95f, .94f, .99f));
            BuildLowerStairRims(scene);
            scene.SpriteProp("Purple flowers by the patrol chest", "Environment/BushPink", new Vector2(32.6f, 10.2f), 1.24f);
            scene.SpriteProp("Pale flowers at the lower ascent", "Environment/FlowerWhite", new Vector2(40.75f, 13.3f), 1.17f);
            shadows.Disc(new Vector2(36.58f, 12.52f), new Vector2(4.23f, .48f), new Color(.18f, .14f, .26f, .45f));
            shadows.Disc(new Vector2(31.13f, 14.46f), new Vector2(3.51f, .47f), new Color(.21f, .21f, .32f, .50f));
            shadows.Disc(new Vector2(43.86f, 14.41f), new Vector2(3.83f, .49f), new Color(.21f, .21f, .32f, .50f));
            // The top of the ship-side plinth and the lower treads share a run of laid flagstones.
            var joint = new Color(.88f, .83f, .95f, .93f);
            bases.Quad(new Vector2(36.5f, 5.10f), new Vector2(41.46f, 5.12f), new Vector2(41.86f, 6.84f),
                new Vector2(36.21f, 6.82f), joint);
            scene.Draw(approach, "Continuous dressed stone between the treads", bases, 2, GroundOrder - 2);
            scene.Draw(approach, "Shadows where the entry touches the shelves", shadows, 13, GroundOrder + 3);
            return Place("South landing passage arch", "LighthouseSouthLandingArchV1",
                new Rect(32.6f, 5.62f, 12.8f, 6.05f), -575, Color.white);

            SpriteRenderer Place(string name, string key, Rect rect, int order, Color tint)
            {
                var renderer = DesignPackWorldBuilder.PlaceArt(approach, name, Art + key, rect, material, order);
                renderer.color = tint;
                return renderer;
            }
        }

        private static void BuildLowerStairRims(DesignPackLighthouseScene scene)
        {
            scene.StoneRim("Lower ascent west stair rim", new Vector2(32.92f, 12.97f), new Vector2(33.0f, 13.57f),
                new Vector2(33.65f, 14.73f), new Vector2(34.16f, 15.86f), new Vector2(34.51f, 16.91f), new Vector2(34.76f, 18.03f));
            scene.StoneRim("Lower ascent east stair rim", new Vector2(40.40f, 12.97f), new Vector2(40.27f, 13.61f),
                new Vector2(39.58f, 14.80f), new Vector2(39.12f, 15.92f), new Vector2(38.82f, 16.93f), new Vector2(38.56f, 18.03f));
        }
    }
}

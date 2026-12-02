using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildCanalWestApproach()
        {
            Transform approach = Child(transform, "West ferry approach and runoff inlet");
            PlaceCanalApproachArt(approach, "Southern retaining wall following the canal edge", "RuinsCanalBankV1",
                new Rect(48.35f, 34.62f, 2.25f, 6.16f), CourtOrder - 10, new Color(.87f, .94f, 1f));
            PlaceCanalApproachArt(approach, "Northern ashlar wall backing the west quay", "RuinsCanalBankV1",
                new Rect(47.62f, 44.36f, 2.68f, 5.52f), CourtOrder - 10, new Color(.91f, .96f, 1f));
            PlaceCanalApproachArt(approach, "Low rocks supporting the landward end of the northern wall", "TidewindHeadwaterLowerWestV1",
                new Rect(46.87f, 46.32f, 2.42f, 2.67f), CourtOrder - 11, new Color(.78f, .83f, .92f));
            PlaceCanalApproachArt(approach, "Broken limestone buttress above the way to the west quay", "TidewindCacheTerraceV1",
                new Rect(43.98f, 47.22f, 4.31f, 2.82f), CourtOrder - 7, new Color(.81f, .85f, .94f));
            PlaceCanalApproachArt(approach, "Broken footing beside the west quay stairs", "CanalSlateCoralV1",
                new Rect(44.0f, 43.2f, 1.25f, .84f), CourtOrder - 7, new Color(.91f, .95f, 1f));
            PlaceCanalApproachArt(approach, "Eroded bank footing beside the lower curve", "CanalSlateCoralV1",
                new Rect(45.0f, 40.07f, 1.06f, .87f), CourtOrder - 7, new Color(.85f, .91f, .98f));

            BuildWestQuayWalk(approach);
            BuildWestRunoffInlet(approach);
        }

        private void BuildWestQuayWalk(Transform approach)
        {
            var paving = new SurfaceMesh();
            var wornLimestone = new Color(.88f, .93f, .99f);
            paving.Quad(new Vector2(43.82f, 34.42f), new Vector2(46.29f, 34.16f),
                new Vector2(48.58f, 39.73f), new Vector2(46.20f, 39.86f), wornLimestone);
            paving.Quad(new Vector2(45.82f, 38.22f), new Vector2(48.41f, 38.26f),
                new Vector2(49.18f, 43.41f), new Vector2(46.60f, 43.55f), wornLimestone);
            paving.Quad(new Vector2(45.57f, 42.94f), new Vector2(48.91f, 43.02f),
                new Vector2(47.19f, 47.42f), new Vector2(43.57f, 46.71f), wornLimestone);
            paving.Quad(new Vector2(43.22f, 45.62f), new Vector2(46.88f, 46.64f),
                new Vector2(44.77f, 49.63f), new Vector2(41.49f, 50.35f), wornLimestone);
            var flags = new Material(surfaces[2]) { name = "Tidal limestone weathered along the west quay walk" };
            flags.SetFloat("_Mode", 18f);
            owned.Add(flags);
            Render(approach, "Passage from the sluice and lower ruins into the ferry quay", paving, flags, CourtOrder - 9);

            PlaceCanalApproachArt(approach, "Low stairs emerging from the lower ferry approach", "CampHutStoneStairV1",
                new Rect(45.17f, 36.89f, 3.21f, 1.51f), CourtOrder - 7, new Color(.87f, .93f, .98f));
            PlaceCanalApproachArt(approach, "Stone landing between the north walk and the west quay", "TidewindCacheTerraceV1",
                new Rect(44.70f, 45.84f, 3.33f, 1.65f), CourtOrder - 5, new Color(.86f, .91f, .98f));
            PlaceCanalApproachArt(approach, "West quay entrance stair joined to the raised walk", "TidewindRuinedStoneStairV1",
                new Rect(45.22f, 43.97f, 2.61f, 2.19f), CourtOrder - 3, new Color(.89f, .93f, .98f));
            Foundation("West quay entrance stair left footing", new Vector2(45.52f, 44.48f), new Vector2(.36f, .46f));
            Foundation("West quay entrance stair right footing", new Vector2(47.53f, 44.48f), new Vector2(.36f, .46f));
        }

        private void BuildWestRunoffInlet(Transform approach)
        {
            var wetStone = new Color(.80f, .81f, .88f);
            PlaceCanalApproachArt(approach, "Rock shoulder below the runoff head", "TidewindHeadwaterLowerEastV1",
                new Rect(39.13f, 40.58f, 2.91f, 3.55f), CourtOrder - 10, wetStone);
            PlaceCanalApproachArt(approach, "Opposing rock shoulder retaining the ferry walkway", "TidewindHeadwaterLowerWestV1",
                new Rect(43.01f, 40.44f, 2.57f, 3.67f), CourtOrder - 10, wetStone);
            PlaceCanalApproachArt(approach, "Exposed limestone cap at the runoff head", "TidewindCacheTerraceV1",
                new Rect(40.12f, 42.56f, 4.50f, 2.27f), CourtOrder - 8, new Color(.89f, .93f, .99f));
            PlaceCanalApproachArt(approach, "Slate and small corals held by the lower inlet rocks", "CanalSlateCoralV1",
                new Rect(42.09f, 37.30f, 2.22f, .87f), CourtOrder - 10, new Color(.83f, .93f, 1f));
            PlaceCanalApproachArt(approach, "Seaweed at the edge of the inlet plunge pool", "CanalSeaweedCoralV1",
                new Rect(44.15f, 39.92f, 1.12f, .85f), CourtOrder - 8, new Color(.79f, .93f, .99f));

            var runoff = new SurfaceMesh();
            runoff.Rect(new Rect(41.72f, 41.30f, 1.35f, 2.47f), new Color(.68f, .91f, .99f, .91f));
            var fallingWater = new Material(surfaces[4]) { name = "Pixel curtain feeding the west runoff inlet" };
            fallingWater.SetFloat("_Mode", 16f);
            fallingWater.SetTexture("_Stone", Resources.Load<Texture2D>("Art/MapDesignAdditions/ForestWaterfallCurtainV1"));
            owned.Add(fallingWater);
            Render(approach, "Small cascade from the capped runoff head into the inlet", runoff, fallingWater, CourtOrder - 7);

            var pool = new SurfaceMesh();
            pool.Disc(new Vector2(42.49f, 41.06f), new Vector2(1.41f, .74f), new Color(.09f, .60f, .69f, .53f));
            pool.Disc(new Vector2(43.57f, 38.65f), new Vector2(1.03f, 1.77f), new Color(.08f, .43f, .54f, .42f));
            Render(approach, "Turquoise beneath the water at the runoff and inlet bend", pool, contactShade, CourtOrder - 18);
            var foam = new SurfaceMesh();
            foam.Rect(new Rect(41.40f, 40.43f, 2.57f, 1.04f), new Color(.79f, .95f, 1f, .80f));
            foam.Quad(new Vector2(42.32f, 37.29f), new Vector2(43.92f, 39.70f),
                new Vector2(44.39f, 39.42f), new Vector2(42.86f, 37.02f), new Color(.73f, .91f, .99f, .57f), .17f, .79f);
            Render(approach, "Broken water in the inlet and at the fall foot", foam,
                CreateRuinsFoam("West canal runoff foam"), CourtOrder - 14);
        }

        private void PlaceCanalApproachArt(Transform parent, string name, string asset, Rect area, int order, Color tint)
        {
            var sprite = DesignPackWorldBuilder.PlaceArt(parent, name, "MapDesignAdditions/" + asset, area, spriteLit, order);
            sprite.color = tint;
        }
    }
}

using System;
using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsNorthPass
    {
        private const int CliffOrder = -31012;
        private static readonly Color NorthSlate = new Color(.87f, .91f, .98f);
        private static readonly Color DistantSlate = new Color(.68f, .76f, .89f);
        private Shader northMasonry;
        private Texture2D northStone;

        private void BuildCascadeTerraces()
        {
            northMasonry = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            northStone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_026");
            var fallArt = Resources.Load<Texture2D>("Art/MapDesignAdditions/TidewindHeadwaterFallV1");
            if (northMasonry == null || northStone == null || fallArt == null)
                throw new InvalidOperationException("Missing north pass stone or water artwork.");

            Art("West ridge beyond the sea gate", "CoastalSlateFaceV1", new Rect(30.42f, 77.16f, 23.2f, 7.64f), CliffOrder - 6)
                .color = DistantSlate;
            var eastRidge = Art("East ridge beyond the sea gate", "CoastalSlateFaceV1",
                new Rect(58.45f, 77.22f, 24.9f, 7.9f), CliffOrder - 6);
            eastRidge.color = DistantSlate;
            eastRidge.flipX = true;
            Prop("Crown of the west ridge", "MapDesignAdditions/ForestFir", new Vector2(44.7f, 80.88f), 5.70f, CliffOrder - 4, DistantSlate);
            Prop("Crown above the ford side", "MapDesignAdditions/ForestOak", new Vector2(37.10f, 81.96f), 5.15f, CliffOrder - 5, DistantSlate);
            Prop("Crown of the east ridge", "MapDesignAdditions/ForestFir", new Vector2(69.75f, 81.28f), 5.93f, CliffOrder - 4, DistantSlate);
            Prop("East canopy beyond the cascade", "MapDesignAdditions/ForestAmberOak", new Vector2(77.23f, 81.31f), 5.30f, CliffOrder - 5, DistantSlate);

            Art("West continuous bedrock below the upper ridge", "CoastalSlateFaceV1",
                new Rect(29.98f, 70.38f, 20.66f, 7.8f), CliffOrder).color = NorthSlate;
            var eastBank = Art("East continuous bedrock below the upper ridge", "CoastalSlateFaceV1",
                new Rect(61.45f, 69.01f, 22.65f, 8.23f), CliffOrder);
            eastBank.color = NorthSlate;
            eastBank.flipX = true;

            Art("West stepped stone bank at the ascent", "TidewindHeadwaterUpperWestV1",
                new Rect(45.48f, 71.47f, 6.34f, 6.57f), CliffOrder + 3).color = NorthSlate;
            Art("East stepped stone bank at the ascent", "TidewindHeadwaterUpperEastV1",
                new Rect(60.13f, 71.35f, 6.35f, 6.47f), CliffOrder + 3).color = NorthSlate;

            var drops = new DesignPackSurfaceMesh();
            var spray = new DesignPackSurfaceMesh();
            AddNorthCascade(new Vector2(45.2f, 70.32f), 1.62f, 4.35f, drops, spray);
            AddNorthCascade(new Vector2(67.05f, 65.52f), 2.05f, 7.45f, drops, spray);
            AddNorthCascade(new Vector2(77.45f, 68.2f), 1.53f, 5.42f, drops, spray);
            Surface("Water slips from the north terraces into existing pools", drops, northMasonry, fallArt, 16, CliffOrder + 4);
            Surface("Feathered spray in the north stone basins", spray, northMasonry, northStone, 13, CliffOrder + 5);

            Art("West stone wall supporting the seal terrace", "LighthouseEastParapetV1",
                new Rect(45.96f, 75.22f, 5.67f, 2.94f), CliffOrder + 7).color = NorthSlate;
            var eastParapet = Art("East stone wall supporting the seal terrace", "LighthouseEastParapetV1",
                new Rect(60.34f, 75.08f, 5.57f, 2.87f), CliffOrder + 7);
            eastParapet.color = NorthSlate;
            eastParapet.flipX = true;
            Prop("Vegetation edging the west climbing terrace", "MapDesignAdditions/ForestGlowFlowers",
                new Vector2(49.28f, 73.41f), 1.10f, CliffOrder + 6, Color.white);
            Prop("Vegetation edging the east climbing terrace", "MapDesignAdditions/ForestShrub",
                new Vector2(61.67f, 73.03f), 1.64f, CliffOrder + 6, NorthSlate);
        }

        private void AddNorthCascade(Vector2 basin, float width, float fall, DesignPackSurfaceMesh drops, DesignPackSurfaceMesh spray)
        {
            if (!water.HasTile(Vector3Int.FloorToInt(basin))) return;

            Vector2 top = basin + new Vector2(.12f, fall);
            var tint = new Color(.79f, .92f, 1f, .91f);
            drops.Quad(basin + new Vector2(-width * .55f, -.53f), basin + new Vector2(width * .58f, -.53f),
                top + new Vector2(width * .38f, 0), top + new Vector2(-width * .38f, 0), tint);
            spray.Disc(basin + new Vector2(.01f, -.36f), new Vector2(width * .86f, .59f), new Color(.40f, .80f, .98f, .54f));
        }

        private void BuildNorthClimb(Transform solids)
        {
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(53.10f, 66.38f), new Vector2(3.65f, 1.15f), new Color(.20f, .21f, .30f, .55f));
            shade.Disc(new Vector2(55.94f, 69.18f), new Vector2(4.43f, 1.23f), new Color(.17f, .19f, .27f, .57f));
            shade.Disc(new Vector2(56f, 77.55f), new Vector2(6.26f, .84f), new Color(.22f, .22f, .31f, .52f));
            Surface("Soft contact where the north ascent rises from the flags", shade, northMasonry, northStone, 13, StairOrder - 4);

            Art("Worn stone landing where the route turns toward the gate", "TidewindCacheTerraceV1",
                new Rect(49.94f, 66.05f, 7.44f, 2.87f), StairOrder - 3).color = NorthSlate;
            Art("Climbing terrace under the lower north stairs", "WayfinderPlinthV1",
                new Rect(51.35f, 68.0f, 9.30f, 3.28f), StairOrder - 2).color = NorthSlate;
            Art("Long flight up to the seal gate", "NorthSealProcessionalStairsV1",
                new Rect(52.05f, 69.45f, 7.90f, 8.27f), StairOrder).color = new Color(.91f, .93f, 1f);
            // The western inspection landing connects the seal plaque to the gate above the stair.
            DesignPackWorldBuilder.Edge(solids, "North stair west cheek", new Vector2(53.45f, 69.50f),
                new Vector2(53.68f, 71.45f), new Vector2(54.01f, 73.55f), new Vector2(54.30f, 75.40f));
            DesignPackWorldBuilder.Edge(solids, "North stair east cheek", new Vector2(58.55f, 69.50f),
                new Vector2(58.32f, 71.45f), new Vector2(57.99f, 73.55f), new Vector2(57.67f, 75.59f),
                new Vector2(57.49f, 77.56f));

            BuildRearGatePassage();
        }

        private void BuildRearGatePassage()
        {
            Art("West bedrock wall beyond the north gateway", "TidewindHeadwaterUpperWestV1",
                new Rect(50.30f, 77.65f, 4.68f, 6.05f), CliffOrder + 1).color = new Color(.49f, .57f, .71f);
            Art("East bedrock wall beyond the north gateway", "TidewindHeadwaterUpperEastV1",
                new Rect(57.02f, 77.66f, 4.68f, 6.13f), CliffOrder + 1).color = new Color(.49f, .57f, .71f);
            Art("Darker stones at the far end of the north passage", "TidewindCacheTerraceV1",
                new Rect(53.3f, 80.37f, 5.4f, 1.51f), StairOrder - 2).color = new Color(.56f, .62f, .75f);

            // The far end of the flagstone floor tucks underneath the recessed arch.
            var sill = new DesignPackSurfaceMesh();
            sill.Quad(new Vector2(53.72f, 77.48f), new Vector2(58.28f, 77.48f),
                new Vector2(57.69f, 81.21f), new Vector2(54.31f, 81.21f), new Color(.62f, .66f, .78f));
            Surface("North threshold paving behind the shutter line", sill, northMasonry, northStone, 2, StairOrder - 1);
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(56f, 81.31f), new Vector2(2.44f, 2.28f), new Color(.10f, .15f, .24f, .43f));
            Surface("Recess shadow extending across the inner flagstones", shade, northMasonry, northStone, 13, StairOrder + 1);

            Art("Recessed stone arch beyond the main shutter", "LighthouseCloisterArchV1",
                new Rect(53.57f, 80.44f, 4.86f, 3.54f), StairOrder + 2).color = new Color(.51f, .61f, .74f);
        }
    }
}

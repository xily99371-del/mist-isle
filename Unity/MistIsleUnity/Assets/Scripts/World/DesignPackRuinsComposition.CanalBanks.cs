using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildEastCanalBanks()
        {
            var reflection = new SurfaceMesh();
            reflection.Disc(new Vector2(62.17f, 39.88f), new Vector2(2.70f, .93f), new Color(.07f, .35f, .43f, .56f));
            reflection.Disc(new Vector2(65.59f, 39.36f), new Vector2(1.70f, .69f), new Color(.08f, .43f, .47f, .48f));
            Render(transform, "Light refracted at the eastern backwater footings", reflection, contactShade, CourtOrder - 19);

            var shelf = DesignPackWorldBuilder.PlaceArt(transform, "Bonded limestone shelf from the east quay to the arena stair",
                "MapDesignAdditions/TidewindCacheTerraceV1", new Rect(59.95f, 39.61f, 7.15f, 2.86f), spriteLit, CourtOrder - 4);
            shelf.color = new Color(.86f, .94f, 1f);

            var chapelBank = DesignPackWorldBuilder.PlaceArt(transform, "Retaining bank beneath the tide court ramp",
                "MapDesignAdditions/RuinsCanalBankV1", new Rect(58.91f, 44.15f, 2.23f, 4.67f), spriteLit, CourtOrder - 7);
            chapelBank.flipX = true;
            chapelBank.color = new Color(.91f, .95f, 1f);
            var stair = DesignPackWorldBuilder.PlaceArt(transform, "East quay steps sunk into the backwater paving",
                "MapDesignAdditions/LighthouseAshlarStairV1", new Rect(61.62f, 41.18f, 2.19f, 1.43f), spriteLit, CourtOrder - 1);
            stair.color = new Color(.85f, .91f, .96f);
        }

        private void BuildCentralCanalWash()
        {
            var reflection = new SurfaceMesh();
            var foam = new SurfaceMesh();
            var waterColor = new Color(.10f, .59f, .68f, .40f);
            reflection.Disc(new Vector2(50.63f, 39.11f), new Vector2(1.45f, 2.81f), waterColor);
            reflection.Disc(new Vector2(50.68f, 45.87f), new Vector2(1.56f, 2.53f), waterColor);
            reflection.Disc(new Vector2(59.38f, 45.33f), new Vector2(1.42f, 2.78f), waterColor);
            reflection.Disc(new Vector2(61.43f, 39.85f), new Vector2(2.34f, 1.55f), waterColor);

            var wash = new Color(.72f, .93f, 1f, .65f);
            foam.Quad(new Vector2(50.73f, 35.10f), new Vector2(51.42f, 39.77f),
                new Vector2(50.50f, 40.06f), new Vector2(49.96f, 35.41f), wash, .21f, 1.02f);
            foam.Quad(new Vector2(51.40f, 44.28f), new Vector2(50.85f, 48.16f),
                new Vector2(49.99f, 48.10f), new Vector2(50.30f, 44.23f), wash, .59f, 1.24f);
            foam.Quad(new Vector2(59.45f, 48.25f), new Vector2(58.77f, 44.15f),
                new Vector2(59.61f, 43.98f), new Vector2(60.23f, 48.28f), wash, .34f, 1.18f);
            foam.Quad(new Vector2(60.62f, 39.42f), new Vector2(65.79f, 38.67f),
                new Vector2(66.18f, 39.32f), new Vector2(60.56f, 40.28f), wash, .78f, 1.42f);
            Render(transform, "Current redirected around the two quays", reflection, contactShade, CourtOrder - 18);
            Render(transform, "Waterline foam below the ferry moorings and shell shelf", foam,
                CreateRuinsFoam("Crests along the central ruins canal"), CourtOrder - 14);
        }
    }
}

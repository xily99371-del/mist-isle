using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildEastCanalBanks()
        {
            var bank = new SurfaceMesh();
            var coping = new SurfaceMesh();
            var reflection = new SurfaceMesh();
            var ledge = new SurfaceMesh();
            var crest = new[] {
                new Vector2(60.08f, 42.07f), new Vector2(60.36f, 41.48f),
                new Vector2(61.18f, 41.27f), new Vector2(62.25f, 40.67f),
                new Vector2(63.42f, 40.32f), new Vector2(64.60f, 40.20f),
                new Vector2(65.52f, 40.34f), new Vector2(66.32f, 40.62f)
            };
            for (int i = 1; i < crest.Length; ++i)
            {
                Vector2 left = crest[i - 1];
                Vector2 right = crest[i];
                Vector2 leftToe = left + new Vector2(-.20f, i < 4 ? -1.08f : -.74f);
                Vector2 rightToe = right + new Vector2(-.24f, i < 3 ? -1.08f : -.74f);
                bank.Quad(leftToe, rightToe, right, left, Color.Lerp(TideStone, Limestone, .43f) * .82f);
                coping.Quad(left, right, right + Vector2.up * .25f, left + Vector2.up * .25f, Limestone * .92f);
            }

            ledge.Quad(new Vector2(60.14f, 42.02f), new Vector2(62.57f, 40.58f),
                new Vector2(63.12f, 42.29f), new Vector2(60.68f, 43.21f), TideStone * .90f);
            ledge.Quad(new Vector2(62.06f, 40.71f), new Vector2(65.71f, 40.40f),
                new Vector2(66.36f, 41.99f), new Vector2(62.85f, 42.52f), Limestone * .88f);
            reflection.Disc(new Vector2(62.17f, 39.88f), new Vector2(2.70f, .93f), new Color(.07f, .35f, .43f, .56f));
            reflection.Disc(new Vector2(65.59f, 39.36f), new Vector2(1.70f, .69f), new Color(.08f, .43f, .47f, .48f));
            Render(transform, "Light refracted at the eastern backwater footings", reflection, contactShade, CourtOrder - 19);
            Render(transform, "Stone footing joining the east quay to the arena foundation", bank, 6, CourtOrder - 7);
            Render(transform, "Worn coping along the backwater drop", coping, 2, CourtOrder - 4);
            var weathered = new Material(surfaces[2]) { name = "Backwater paving worn into the limestone floor" };
            weathered.SetFloat("_Mode", 18f);
            owned.Add(weathered);
            Render(transform, "Dry backwater path from the ferry to the shell shelf", ledge, weathered, CourtOrder - 2);

            var chapelBank = DesignPackWorldBuilder.PlaceArt(transform, "Retaining bank beneath the tide court ramp",
                "MapDesignAdditions/RuinsCanalBankV1", new Rect(58.91f, 44.15f, 2.23f, 4.67f), spriteLit, CourtOrder - 7);
            chapelBank.flipX = true;
            chapelBank.color = new Color(.91f, .95f, 1f);
            var lowerBank = DesignPackWorldBuilder.PlaceArt(transform, "Masonry return around the east landing's lower shoulder",
                "MapDesignAdditions/RuinsCanalBankV1", new Rect(59.39f, 39.62f, 1.98f, 2.88f), spriteLit, CourtOrder - 6);
            lowerBank.flipX = true;
            lowerBank.color = new Color(.85f, .91f, .98f);

            var stair = DesignPackWorldBuilder.PlaceArt(transform, "East quay steps sunk into the backwater paving",
                "MapDesignAdditions/LighthouseAshlarStairV1", new Rect(61.62f, 41.08f, 2.19f, 1.43f), spriteLit, CourtOrder - 1);
            stair.color = new Color(.85f, .91f, .96f);
        }

        private void BuildTideCourtSteps(Vector2 foot)
        {
            var footing = new SurfaceMesh();
            footing.Disc(foot + Vector2.down * .24f, new Vector2(2.63f, .91f), new Color(.13f, .21f, .29f, .66f));
            Render(transform, "Ground shadow under the tidal court stairs", footing, contactShade, CourtOrder + 5);
            var staircase = DesignPackWorldBuilder.PlaceArt(transform, "Tidal court stair carrying the lower terrace onto the arena",
                "MapDesignAdditions/LighthouseAshlarStairV1", new Rect(foot.x - 1.91f, foot.y - .46f, 3.82f, 2.78f), spriteLit,
                CourtOrder + 7);
            staircase.color = new Color(.87f, .93f, .99f);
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

using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const string SluiceArt = "MapDesignAdditions/";
        private const float SluiceAbutmentWidth = 3.30f;
        private const float SluiceAbutmentHeight = SluiceAbutmentWidth * 807f / 937f;
        private static readonly Rect SluiceBedArt = new Rect(33.88f, 51.43f, 8.24f, 8.24f * 746f / 1596f);

        private void BuildWaterworks()
        {
            highWater = Child(transform, "Raised sluice water and closed weir").gameObject;
            lowBed = Child(transform, "Exposed walkable sluice bed").gameObject;
            BuildSluiceMasonry();
            BuildSluiceControls();
            BuildPaintedSluiceSpills();
            BuildSluiceDrain();
            sluiceLight = Light(transform, "Sluice indicator", new Vector2(38, 52.5f), new Color(.28f, .76f, 1f), 3f, .17f);
            SetSluiceOpen(false);
        }

        private void BuildSluiceMasonry()
        {
            var landingShade = new DesignPackSurfaceMesh();
            landingShade.Disc(new Vector2(32.79f, 52.39f), new Vector2(1.00f, .28f), new Color(.12f, .21f, .26f, .36f));
            landingShade.Disc(new Vector2(43.21f, 52.36f), new Vector2(1.00f, .28f), new Color(.12f, .21f, .26f, .36f));
            Render(transform, "Contact shadows under the sluice abutments", landingShade, contactShade, CourtOrder);

            PlaceSluiceAbutment("West sluice stone abutment", new Vector2(30.82f, 52.33f), false);
            PlaceSluiceAbutment("East sluice stone abutment", new Vector2(41.88f, 52.30f), true);
            PlaceSluiceArt("Three-bay dressed stone sluice headwall", "TideSluiceHeadwallV1",
                new Rect(31.8f, 54.72f, 12.4f, 6.18f), new Color(.93f, .97f, 1f), CourtOrder + 6);

            foreach (float x in new[] { 32.58f, 36.08f, 39.90f, 43.45f })
                DesignPackWorldBuilder.Box(transform, "Foundation-Load-bearing sluice pier", new Vector2(x, 55.80f), new Vector2(.98f, .50f));
            DesignPackWorldBuilder.Box(transform, "Foundation-Rear sluice embankment", new Vector2(38f, 56.85f), new Vector2(11.28f, .57f));
            DesignPackWorldBuilder.Box(transform, "Foundation-West basin retaining edge", new Vector2(33.59f, 53.86f), new Vector2(.56f, 2.36f));
            DesignPackWorldBuilder.Box(transform, "Foundation-East basin retaining edge", new Vector2(42.42f, 53.82f), new Vector2(.55f, 2.37f));

            Rect basin = DesignPackRuinsGeometry.SluiceBed;
            const float northFlagsStart = 54.76f;
            var northFlags = new DesignPackSurfaceMesh();
            northFlags.Rect(Rect.MinMaxRect(basin.xMin, northFlagsStart, basin.xMax, basin.yMax),
                new Color(.80f, .87f, .95f));
            Render(lowBed.transform, "Wet backing flags beneath the sluice recesses", northFlags, 2, CourtOrder);

            // The continuous stair sits in the dry state and meets the old flags beneath the piers.
            DesignPackWorldBuilder.PlaceArt(lowBed.transform, "Exposed shell bed and its connected stone stair",
                SluiceArt + "TideSluiceExposedBedV1", SluiceBedArt, spriteLit, CourtOrder + 1).color =
                new Color(.91f, .96f, 1f);
            DesignPackWorldBuilder.Edge(lowBed.transform, "Foundation-West sluice stair inner cheek",
                new Vector2(36.70f, 51.63f), new Vector2(36.79f, 51.98f), new Vector2(36.96f, 52.50f),
                new Vector2(37.13f, 52.86f), new Vector2(37.23f, 53.10f));
            DesignPackWorldBuilder.Edge(lowBed.transform, "Foundation-East sluice stair inner cheek",
                new Vector2(39.20f, 51.63f), new Vector2(39.17f, 51.98f), new Vector2(39.01f, 52.50f),
                new Vector2(38.89f, 52.86f), new Vector2(38.78f, 53.10f));
            TempleBorder("Stone at the temple side of the new weir", "Environment/RockLarge", new Vector2(31.2f, 55.38f), 1.04f);
            TempleBorder("Blue blooms fading into the temple apron", "Environment/FlowerBlue", new Vector2(30.66f, 55.45f), .70f);
            TempleBorder("Moss beside the eastern sluice buttress", SluiceArt + "ForestShrub", new Vector2(45.12f, 54.57f), 1.04f);
        }

        private void PlaceSluiceAbutment(string name, Vector2 corner, bool mirror)
        {
            // Recesses and the water curtains cover the foundation where it extends into each opening.
            var area = new Rect(corner.x, corner.y, SluiceAbutmentWidth, SluiceAbutmentHeight);
            var shoulder = DesignPackWorldBuilder.PlaceArt(transform, name, SluiceArt + "TideSluiceStoneAbutmentV1",
                area, spriteLit, CourtOrder + 2);
            shoulder.flipX = mirror;
            shoulder.color = new Color(.90f, .94f, .98f);
        }

        private void BuildSluiceControls()
        {
            PlaceSluiceArt("Main sluice operating stone at the stair foot", "TidewindCacheTerraceV1",
                new Rect(37.10f, 50.16f, 1.80f, 1.01f), new Color(.88f, .92f, .99f), CourtOrder + 7);
            PlaceSluiceArt("Brass dial inlaid into the central control", "IslandSealPlatform",
                new Rect(37.42f, 50.49f, 1.16f, .65f), new Color(.94f, .91f, .69f), CourtOrder + 8);
            PlaceSluiceValve("West discharge test valve", new Vector2(35.1f, 50.78f), new Color(.72f, .88f, .98f), false);
            PlaceSluiceValve("East reservoir test valve", new Vector2(40.9f, 50.78f), new Color(.91f, .83f, .75f), true);
        }

        private void PlaceSluiceValve(string name, Vector2 foot, Color tint, bool mirror)
        {
            PlaceSluiceArt(name + " stone mounting", "TidewindCacheTerraceV1",
                new Rect(foot.x - .65f, foot.y - .36f, 1.30f, .73f), tint, CourtOrder + 7);
            var valve = DesignPackWorldBuilder.PlaceArt(transform, name, SluiceArt + "FerryMooringPierV1",
                new Rect(foot.x - .43f, foot.y + .04f, .86f, 1.96f), spriteLit, Mathf.RoundToInt(-(transform.position.y + foot.y) * 100f));
            valve.color = tint;
            valve.flipX = mirror;
            DesignPackWorldBuilder.Box(transform, "Foundation-" + name, foot + Vector2.up * .33f, new Vector2(.73f, .38f));
        }

        private void PlaceSluiceArt(string name, string asset, Rect bounds, Color tint, int order)
            => DesignPackWorldBuilder.PlaceArt(transform, name, SluiceArt + asset, bounds, spriteLit, order).color = tint;
    }
}

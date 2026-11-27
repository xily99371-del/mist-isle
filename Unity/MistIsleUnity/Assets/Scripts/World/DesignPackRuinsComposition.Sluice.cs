using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const string SluiceArt = "MapDesignAdditions/";
        private static readonly Color SoakedStone = new Color(.59f, .70f, .79f);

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
            var bankFace = new DesignPackSurfaceMesh();
            var bankCap = new DesignPackSurfaceMesh();
            AddSluiceBank(bankFace, bankCap, 34f, -1f);
            AddSluiceBank(bankFace, bankCap, 42f, 1f);
            Render(transform, "Slate faces holding the basin's dry banks", bankFace, 6, CourtOrder + 3);
            Render(transform, "Pale stone caps on the two retaining banks", bankCap, 2, CourtOrder + 4);

            var landingShade = new DesignPackSurfaceMesh();
            landingShade.Disc(new Vector2(33.10f, 52.27f), new Vector2(1.07f, 1.42f), new Color(.12f, .21f, .26f, .47f));
            landingShade.Disc(new Vector2(42.95f, 52.31f), new Vector2(1.11f, 1.41f), new Color(.12f, .21f, .26f, .47f));
            landingShade.Disc(new Vector2(34.01f, 56.14f), new Vector2(2.42f, .74f), new Color(.15f, .22f, .29f, .61f));
            landingShade.Disc(new Vector2(42.03f, 56.11f), new Vector2(2.37f, .76f), new Color(.15f, .22f, .29f, .61f));
            Render(transform, "Contact shadows where the weir meets the old paving", landingShade, contactShade, CourtOrder + 5);

            PlaceSluiceArt("West abutment ties the weir into the temple flags", "TidewindCacheTerraceV1",
                new Rect(31.24f, 54.47f, 3.37f, 1.56f), Limestone, CourtOrder + 4);
            PlaceSluiceArt("East abutment raises the old inspection walk", "TidewindCacheTerraceV1",
                new Rect(41.64f, 54.51f, 3.26f, 1.49f), Limestone, CourtOrder + 4);
            PlaceSluiceArt("West stepped stone at the basin entrance", "TidewindHeadwaterLowerEastV1",
                new Rect(32.57f, 51.47f, 1.53f, 2.29f), SoakedStone, CourtOrder + 6);
            PlaceSluiceArt("East stepped stone at the basin entrance", "TidewindHeadwaterLowerWestV1",
                new Rect(41.89f, 51.43f, 1.43f, 2.34f), SoakedStone, CourtOrder + 6);
            PlaceSluiceArt("Three-bay dressed stone sluice headwall", "TideSluiceHeadwallV1",
                new Rect(31.8f, 54.72f, 12.4f, 6.18f), new Color(.93f, .97f, 1f), CourtOrder + 6);

            foreach (float x in new[] { 32.58f, 36.08f, 39.90f, 43.45f })
                DesignPackWorldBuilder.Box(transform, "Foundation-Load-bearing sluice pier", new Vector2(x, 55.80f), new Vector2(.98f, .50f));
            DesignPackWorldBuilder.Box(transform, "Foundation-Rear sluice embankment", new Vector2(38f, 56.85f), new Vector2(11.28f, .57f));
            DesignPackWorldBuilder.Box(transform, "Foundation-West basin retaining edge", new Vector2(33.59f, 53.86f), new Vector2(.56f, 2.36f));
            DesignPackWorldBuilder.Box(transform, "Foundation-East basin retaining edge", new Vector2(42.42f, 53.82f), new Vector2(.55f, 2.37f));

            var bed = new DesignPackSurfaceMesh();
            bed.Rect(DesignPackRuinsGeometry.SluiceBed, new Color(.77f, .87f, .96f));
            Render(lowBed.transform, "Wet stone courses exposed across the drain bed", bed, 2, CourtOrder);
            var sill = new DesignPackSurfaceMesh();
            var sillTint = new Color(.82f, .89f, .96f, .49f);
            sill.Quad(new Vector2(33.94f, 54.57f), new Vector2(38.06f, 54.53f),
                new Vector2(38.06f, 54.80f), new Vector2(33.96f, 54.82f), sillTint);
            sill.Quad(new Vector2(38.06f, 54.53f), new Vector2(42.02f, 54.60f),
                new Vector2(42.02f, 54.87f), new Vector2(38.06f, 54.80f), sillTint);
            Render(lowBed.transform, "Water-worn stone sill below the sluice piers", sill, 2, CourtOrder + 2);
            DesignPackWorldBuilder.PlaceArt(lowBed.transform, "Open steps down to the sluice shell bed", SluiceArt + "TidewindRuinedStoneStairV1",
                new Rect(36.25f, 51.67f, 3.5f, 1.98f), spriteLit, CourtOrder + 7).color = new Color(.83f, .92f, .99f);
            TempleBorder("Stone at the temple side of the new weir", "Environment/RockLarge", new Vector2(31.2f, 55.38f), 1.04f);
            TempleBorder("Blue blooms fading into the temple apron", "Environment/FlowerBlue", new Vector2(30.66f, 55.45f), .70f);
            TempleBorder("Moss beside the eastern sluice buttress", SluiceArt + "ForestShrub", new Vector2(45.12f, 54.57f), 1.04f);
        }

        private static void AddSluiceBank(DesignPackSurfaceMesh face, DesignPackSurfaceMesh cap, float x, float side)
        {
            Vector2 foot = new Vector2(x - side * .29f, 52.02f);
            Vector2 bank = new Vector2(x + side * .39f, 52.21f);
            Vector2 top = new Vector2(x + side * .37f, 55.98f);
            Vector2 head = new Vector2(x - side * .34f, 55.64f);
            face.Quad(foot, bank, top, head, SoakedStone);
            cap.Quad(bank, bank + Vector2.right * side * .78f,
                new Vector2(x + side * 1.13f, 56.19f), top, Limestone);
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

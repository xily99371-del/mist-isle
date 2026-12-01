using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildCrystalCourt()
        {
            var court = Child(transform, "Crystal Seal court, dressed landings and mineral escarpment");
            BuildCrystalCourtLandings(court);
            BuildCrystalCourtCliffs(court);

            CrystalCourtStone(court, "Serpent mosaic, limestone stadium and central stair", "RuinsCrystalCourtV1",
                new Rect(83.35f, 51.91f, 14.55f, 8.58f), CourtOrder - 1, new Color(.90f, .92f, 1f));
        }

        private void BuildCrystalCourtLandings(Transform court)
        {
            // This permanent sill sits above the north bearing. The actual span below it
            // is still built and enabled by the archive conduit.
            CrystalCourtStone(court, "North bridgehead bonded into the serpent stair", "TidewindCacheTerraceV1",
                new Rect(88.54f, 51.45f, 4.97f, 1.57f), CourtOrder - 3, new Color(.85f, .85f, 1f));

            var flags = new SurfaceMesh();
            var tint = new Color(.85f, .83f, .97f);
            flags.Quad(new Vector2(85.64f, 52.61f), new Vector2(88.15f, 52.56f),
                new Vector2(89.96f, 54.79f), new Vector2(84.93f, 54.62f), tint);
            flags.Quad(new Vector2(84.93f, 54.60f), new Vector2(89.96f, 54.72f),
                new Vector2(89.15f, 56.18f), new Vector2(84.21f, 56.29f), tint);
            flags.Quad(new Vector2(93.09f, 52.39f), new Vector2(96.48f, 52.57f),
                new Vector2(100.03f, 54.03f), new Vector2(95.17f, 55.88f), new Color(.78f, .78f, .96f));
            flags.Quad(new Vector2(95.17f, 55.31f), new Vector2(99.66f, 53.83f),
                new Vector2(102.44f, 56.97f), new Vector2(97.28f, 57.86f), tint);
            flags.Quad(new Vector2(97.28f, 57.86f), new Vector2(102.44f, 56.94f),
                new Vector2(102.34f, 61.18f), new Vector2(98.72f, 61.87f), new Color(.73f, .75f, .91f));
            var dressed = new Material(surfaces[2]) { name = "Weathered paving for the two open Crystal Seal landings" };
            dressed.SetFloat("_Mode", 18f);
            owned.Add(dressed);
            Render(court, "Open western bridge landing and east crystal harvest apron", flags, dressed, CourtOrder - 5);
        }

        private void BuildCrystalCourtCliffs(Transform court)
        {
            var wetStone = new Color(.74f, .82f, .96f);
            CrystalCourtStone(court, "Stone toe connecting the west rim to the shore", "TidewindHeadwaterLowerEastV1",
                new Rect(82.71f, 49.73f, 3.78f, 4.66f), CourtOrder - 9, wetStone);
            CrystalCourtStone(court, "Layered west foot under the open bridge landing", "TidewindHeadwaterUpperWestV1",
                new Rect(84.89f, 48.96f, 5.32f, 4.80f), CourtOrder - 8, wetStone);
            CrystalCourtStone(court, "Blue slate under the east ledge", "TidewindHeadwaterUpperEastV1",
                new Rect(93.21f, 48.78f, 5.58f, 4.47f), CourtOrder - 8, wetStone);
            CrystalCourtStone(court, "Mineral seams in the eastern bearing cliff", "RuinsCrystalCourtCliffsV1",
                new Rect(96.00f, 48.36f, 13.37f, 6.46f), CourtOrder - 6, new Color(.80f, .86f, 1f));
            CrystalCourtStone(court, "Mineral escarpment behind the Crystal Seal vault", "RuinsCrystalCourtCliffsV1",
                new Rect(86.56f, 62.35f, 20.25f, 7.04f), CourtOrder - 6, new Color(.73f, .78f, .95f));

            var shades = new SurfaceMesh();
            var contact = new Color(.15f, .15f, .27f, .55f);
            shades.Disc(new Vector2(91.1f, 51.87f), new Vector2(3.32f, .46f), contact);
            shades.Disc(new Vector2(97.05f, 52.16f), new Vector2(3.38f, .66f), contact);
            shades.Disc(new Vector2(98.1f, 62.86f), new Vector2(7.43f, .81f), contact);
            shades.Disc(new Vector2(104.77f, 57.98f), new Vector2(3.39f, .71f), contact);
            Render(court, "Ambient contact along the Crystal Seal footings", shades, contactShade, CourtOrder - 9);

            // Footings follow the visible rock toes and leave the entire behind-vault aisle open.
            Foundation("West base of the mineral escarpment", new Vector2(91.66f, 63.04f), new Vector2(6.38f, .64f));
            Foundation("Central base of the mineral escarpment", new Vector2(97.57f, 63.28f), new Vector2(6.05f, .67f));
            Foundation("East base of the mineral escarpment", new Vector2(103.29f, 63.62f), new Vector2(5.68f, .79f));
            Foundation("Tall mineral shoulder on the east shore", new Vector2(106.73f, 53.55f), new Vector2(1.15f, .78f));
            CrystalCourtStone(court, "Eastern wall footing where the apron meets natural crystal", "TidewindHeadwaterLowerWestV1",
                new Rect(102.85f, 57.34f, 4.55f, 3.27f), CourtOrder - 4, new Color(.75f, .77f, .95f));
            SpriteProp(court, "Quartz emerging from the eastern footing", "MapDesignAdditions/CrystalClusterV1",
                new Vector2(104.45f, 58.22f), 2.02f);
            Foundation("Rock foot at the east apron", new Vector2(104.9f, 57.96f), new Vector2(2.49f, .76f));

            var wash = new SurfaceMesh();
            var waterline = new Color(.65f, .84f, 1f, .68f);
            wash.Quad(new Vector2(82.69f, 49.87f), new Vector2(85.64f, 48.35f),
                new Vector2(85.64f, 49.23f), new Vector2(82.69f, 50.64f), waterline, .40f, 1.17f);
            wash.Quad(new Vector2(95.55f, 48.47f), new Vector2(99.79f, 47.94f),
                new Vector2(99.56f, 48.66f), new Vector2(95.44f, 49.18f), waterline, .13f, 1.18f);
            wash.Quad(new Vector2(100.39f, 47.86f), new Vector2(108.91f, 48.77f),
                new Vector2(108.91f, 49.34f), new Vector2(100.19f, 48.53f), waterline, .25f, 1.84f);
            Render(court, "Water washing the mineral cliff toes", wash,
                CreateRuinsFoam("Broken surf below the Crystal Seal court"), CourtOrder - 10);
        }

        private SpriteRenderer CrystalCourtStone(Transform parent, string name, string asset, Rect area, int order, Color tint)
        {
            var sprite = DesignPackWorldBuilder.PlaceArt(parent, name, "MapDesignAdditions/" + asset, area, spriteLit, order);
            sprite.color = tint;
            return sprite;
        }
    }
}

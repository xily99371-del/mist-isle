using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildArrivalForecourt()
        {
            var centre = DesignPackRuinsGeometry.ArrivalCompass;
            var porch = new SurfaceMesh();
            var walls = new SurfaceMesh();
            var decks = new SurfaceMesh();
            var coping = new SurfaceMesh();
            var chipShade = new SurfaceMesh();
            var mosaic = new SurfaceMesh();
            var dustyStone = new Color(.74f, .78f, .80f);
            var seaLimestone = Color.Lerp(Limestone, TideStone, .23f);

            // The round court shares its paving with the west landing and the two outgoing arms.
            porch.Quad(new Vector2(5.15f, 38.4f), new Vector2(11.48f, 37.85f),
                new Vector2(11.58f, 41.5f), new Vector2(5.4f, 41.49f), dustyStone);
            porch.Quad(new Vector2(19.2f, 37.05f), new Vector2(23.53f, 34.62f),
                new Vector2(25.9f, 36.15f), new Vector2(19.78f, 40.14f), dustyStone);
            porch.Quad(new Vector2(18.45f, 40.47f), new Vector2(22.48f, 40.73f),
                new Vector2(25.43f, 43.55f), new Vector2(21.13f, 43.03f), seaLimestone);
            porch.Quad(new Vector2(21.4f, 42.68f), new Vector2(25.36f, 43.21f),
                new Vector2(29.5f, 47.33f), new Vector2(26.39f, 47.16f), dustyStone);

            var outerRing = new Vector2(5.67f, 3.83f);
            var upperRing = new Vector2(4.99f, 3.33f);
            var upperCentre = centre + Vector2.up * .29f;
            ArcFace(walls, centre, outerRing, .93f, new Color(.78f, .85f, .91f));
            decks.Disc(centre, outerRing, dustyStone);
            ArcFace(coping, upperCentre, upperRing, .27f, new Color(.77f, .80f, .86f));
            mosaic.Disc(upperCentre, upperRing, seaLimestone);
            chipShade.Disc(centre + Vector2.down * 3.48f, new Vector2(4.96f, 1.78f),
                new Color(.13f, .18f, .23f, .45f));
            chipShade.Disc(new Vector2(8.35f, 41.2f), new Vector2(3.52f, .91f),
                new Color(.13f, .15f, .21f, .49f));

            Render(transform, "Arrival landing and dressed fork paving", porch, 2, CourtOrder - 11);
            Render(transform, "Arrival architecture set on weathered stone", chipShade, contactShade, CourtOrder - 9);
            Render(transform, "Compass terrace exposed rock plinth", walls, 6, CourtOrder - 8);
            Render(transform, "Compass terrace lower stone deck", decks, 2, CourtOrder - 7);
            Render(transform, "Compass terrace upper stone lip", coping, 2, CourtOrder - 6);
            var compassMaterial = new Material(surfaces[3]) { name = "Weathered inlay from the original compass art" };
            compassMaterial.SetFloat("_UseCompassStone", 1f);
            compassMaterial.SetTexture("_CompassStone", Resources.Load<Texture2D>("Art/MapDesignAdditions/IslandSealPlatform"));
            owned.Add(compassMaterial);
            Render(transform, "Compass inlay laid flush into the upper paving", mosaic, compassMaterial, CourtOrder - 5);

            // The retaining lip is solid at the cheeks. The centred south stair and west approach stay open.
            Foundation("Compass west retaining cheek", new Vector2(12.02f, 36.16f), new Vector2(2.45f, .34f));
            Foundation("Compass east retaining cheek", new Vector2(17.94f, 36.13f), new Vector2(2.45f, .34f));
            AddSteps(transform, new Vector2(15f, 34.83f), 3.21f, 2.32f, seaLimestone);
            AddSteps(transform, DesignPackRuinsGeometry.TempleForkStair, 3.1f, 2.5f, seaLimestone);

            AddArch("West arrival ruin arch", new Vector2(8.22f, 41.21f), 5.74f);
            Pillar(transform, "North fork west pier", new Vector2(24.62f, 44.02f), 1.01f, 5.33f, Limestone, true);
            Pillar(transform, "North fork east pier", new Vector2(29.37f, 44.6f), 1.12f, 5.67f, Limestone, true);
            ForecourtBorder("Ivy beside the welcome arch", "MapDesignAdditions/ForestShrub", new Vector2(5.86f, 41.69f), 1.48f);
            ForecourtBorder("Weathered ashlar at the west ramp", "Environment/RockLarge", new Vector2(10.66f, 38.06f), 1.08f);
            ForecourtBorder("White flowers around the west ramp", "Environment/FlowerWhite", new Vector2(10.14f, 37.63f), .72f);
            ForecourtBorder("Ashlar around the compass terrace", "Environment/RockLarge", new Vector2(19.35f, 35.53f), 1.24f);
            ForecourtBorder("Blue flowers below the compass stair", "Environment/FlowerBlue", new Vector2(13.22f, 34.8f), .85f);
            ForecourtBorder("Flower bed at the beginning of the causeway", "MapDesignAdditions/ForestGlowFlowers", new Vector2(22.65f, 36.98f), 1.15f);
            ForecourtBorder("North bank canopy above the compass", "MapDesignAdditions/ForestOak", new Vector2(13.17f, 43.18f), 4.32f);
            ForecourtBorder("Grass bridging the north approach masonry", "MapDesignAdditions/ForestShrub", new Vector2(25.18f, 44.86f), 1.01f);
            ForecourtBorder("Flowers at the temple fork pier", "Environment/FlowerBlue", new Vector2(29.95f, 44.26f), .72f);
            SpriteProp(transform, "West landing patrol lantern", "Environment/Lantern", new Vector2(6.68f, 38.07f), 1.69f);
            SpriteProp(transform, "Lamp for the northern stair", "Environment/Lantern", new Vector2(25.08f, 43.31f), 1.61f);
            Light(transform, "Sunlight at the ruins fork", new Vector2(24.92f, 44.64f), new Color(.71f, .87f, 1f), 4.3f, .17f);
        }

        private void ForecourtBorder(string name, string asset, Vector2 foot, float height)
        {
            if (!Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y)))
                SpriteProp(transform, name, asset, foot, height);
        }
    }
}

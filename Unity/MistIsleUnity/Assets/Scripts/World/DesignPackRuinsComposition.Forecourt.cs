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
            var chipShade = new SurfaceMesh();
            var westStone = new Color(.89f, .92f, .97f);
            var northStone = new Color(.85f, .92f, 1f);
            var southStone = new Color(.95f, .92f, .90f);

            // The paving fades into the same limestone as the low routes, including inside their bends.
            porch.Quad(new Vector2(2.7f, 38.38f), new Vector2(12f, 37.42f),
                new Vector2(12.05f, 41.54f), new Vector2(2.7f, 41.85f), westStone);
            porch.Quad(new Vector2(5.85f, 39.69f), new Vector2(10.48f, 39.52f),
                new Vector2(11.32f, 43.51f), new Vector2(5.18f, 43.35f), westStone);
            porch.Quad(new Vector2(17.44f, 36.52f), new Vector2(23.15f, 33.97f),
                new Vector2(25.57f, 36.53f), new Vector2(19.67f, 40.47f), southStone);
            porch.Quad(new Vector2(21.12f, 34.92f), new Vector2(29.35f, 32.68f),
                new Vector2(29.68f, 35.43f), new Vector2(22.22f, 38.12f), southStone);
            porch.Quad(new Vector2(17.89f, 39.43f), new Vector2(24.20f, 40.27f),
                new Vector2(26.15f, 44.85f), new Vector2(19.35f, 43.16f), northStone);
            porch.Quad(new Vector2(23.08f, 41.46f), new Vector2(28.67f, 42.21f),
                new Vector2(30.03f, 47.95f), new Vector2(24.84f, 47.36f), northStone);
            var approach = new Material(surfaces[2]) { name = "Weathered limestone along the arrival paths" };
            approach.SetFloat("_Mode", 18f);
            owned.Add(approach);
            Render(transform, "Compacted limestone from the landing to both branch paths", porch, approach, CourtOrder - 11);

            chipShade.Disc(centre + Vector2.down * 3.62f, new Vector2(5.77f, 1.16f),
                new Color(.15f, .18f, .27f, .52f));
            chipShade.Disc(new Vector2(8.22f, 41.14f), new Vector2(3.23f, .93f),
                new Color(.17f, .21f, .27f, .49f));
            Render(transform, "Contact at the compass court and the old gateway", chipShade, contactShade, CourtOrder - 9);

            DesignPackWorldBuilder.PlaceArt(transform, "Courtyard inlay and bonded compass stonework",
                "MapDesignAdditions/RuinsArrivalCompassV1", new Rect(centre.x - 6.35f, centre.y - 4.19f, 12.7f, 8.1f),
                spriteLit, CourtOrder - 5);

            // The retaining lip is solid at the cheeks. The centred south stair and west approach stay open.
            Foundation("Compass west retaining cheek", new Vector2(12.02f, 36.16f), new Vector2(2.45f, .34f));
            Foundation("Compass east retaining cheek", new Vector2(17.94f, 36.13f), new Vector2(2.45f, .34f));
            ArrivalStair("Southern compass stair resting under the terrace lip", new Rect(13.1f, 34.15f, 3.8f, 2.32f), CourtOrder - 6);
            Vector2 northFoot = DesignPackRuinsGeometry.TempleForkStair;
            ArrivalStair("Dressed limestone stair to the temple fork", new Rect(northFoot.x - 1.82f, northFoot.y - .22f, 3.64f, 2.75f), CourtOrder + 2);

            BuildOpenRuinsArch("West arrival ruin arch", new Vector2(8.22f, 41.21f), 5.74f);
            Pillar(transform, "North fork west pier", new Vector2(24.62f, 44.02f), 1.01f, 5.33f, Limestone, true);
            Pillar(transform, "North fork east pier", new Vector2(29.37f, 44.6f), 1.12f, 5.67f, Limestone, true);
            ArrivalBranchMarker("Wave marker below the north stair", "MapDesignAdditions/ShellBankV1",
                new Vector2(24.63f, 43.45f), new Color(.70f, .88f, 1f), .81f);
            ArrivalBranchMarker("Quartz marker at the lower road to the south bridge", "MapDesignAdditions/CrystalClusterV1",
                new Vector2(21.44f, 35.09f), new Color(.91f, .77f, 1f), 1.20f);
            ForecourtBorder("Ivy beside the welcome arch", "MapDesignAdditions/ForestShrub", new Vector2(5.86f, 41.69f), 1.48f);
            ForecourtBorder("Weathered ashlar at the west ramp", "Environment/RockLarge", new Vector2(10.66f, 38.06f), 1.08f);
            ForecourtBorder("White flowers around the west ramp", "Environment/FlowerWhite", new Vector2(10.14f, 37.63f), .72f);
            ForecourtBorder("Ashlar around the compass terrace", "Environment/RockLarge", new Vector2(19.35f, 34.71f), 1.24f);
            ForecourtBorder("Blue flowers below the compass stair", "Environment/FlowerBlue", new Vector2(12.65f, 34.45f), .85f);
            ForecourtBorder("Flower bed at the beginning of the causeway", "MapDesignAdditions/ForestGlowFlowers", new Vector2(22.65f, 36.98f), 1.15f);
            ForecourtBorder("North bank canopy above the compass", "MapDesignAdditions/ForestOak", new Vector2(13.17f, 43.18f), 4.32f);
            ForecourtBorder("Grass bridging the north approach masonry", "MapDesignAdditions/ForestShrub", new Vector2(25.18f, 44.86f), 1.01f);
            ForecourtBorder("Flowers at the temple fork pier", "Environment/FlowerBlue", new Vector2(29.95f, 44.26f), .72f);
            SpriteProp(transform, "West landing patrol lantern", "Environment/Lantern", new Vector2(6.68f, 38.07f), 1.69f);
            SpriteProp(transform, "Lamp for the northern stair", "Environment/Lantern", new Vector2(25.08f, 43.31f), 1.61f);
            Light(transform, "Sunlight at the ruins fork", new Vector2(24.92f, 44.64f), new Color(.71f, .87f, 1f), 4.3f, .17f);
        }

        private void BuildOpenRuinsArch(string name, Vector2 foot, float height)
        {
            var original = Resources.Load<Sprite>("Art/MapDesignAdditions/StoneArch");
            float width = height * original.bounds.size.x / original.bounds.size.y;
            var vault = DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/LighthouseCloisterArchV1",
                new Rect(foot.x - width * .5f, foot.y, width, height), spriteLit,
                Mathf.RoundToInt(-(transform.position.y + foot.y + .14f) * 100f));
            vault.color = new Color(.94f, .94f, .99f);
            // The aperture uses the same solid pillar feet as the previous arch.
            foreach (float side in new[] { -.34f, .34f })
                Foundation(name + " pillar foot", foot + new Vector2(width * side, .45f), new Vector2(width * .21f, .63f));
        }

        private void ArrivalStair(string name, Rect area, int order)
        {
            var step = DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/LighthouseAshlarStairV1",
                area, spriteLit, order);
            step.color = new Color(.94f, .96f, 1f);
        }

        private void ArrivalBranchMarker(string name, string inlay, Vector2 foot, Color tint, float height)
        {
            var baseStone = SpriteProp(transform, name + " dressed stone base", "MapDesignAdditions/WayfinderPlinthV1", foot, .79f);
            baseStone.color = new Color(.88f, .88f, .94f);
            var crest = SpriteProp(transform, name, inlay, foot + Vector2.up * .45f, height);
            crest.color = tint;
            crest.sortingOrder = baseStone.sortingOrder + 1;
            Light(transform, name + " reflection", foot + Vector2.up * .80f, tint, 2.17f, .19f);
        }

        private void ForecourtBorder(string name, string asset, Vector2 foot, float height)
        {
            if (!Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y)))
                SpriteProp(transform, name, asset, foot, height);
        }
    }
}

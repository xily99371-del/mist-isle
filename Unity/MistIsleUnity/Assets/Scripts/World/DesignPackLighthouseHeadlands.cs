using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Seaward rock faces and the three main waterfall basins shown on the lighthouse blueprint.</summary>
    internal static class DesignPackLighthouseHeadlands
    {
        private const int FirstRow = 4;
        private const int LastRow = 61;
        private const int RockOrder = -31012;

        private static readonly Color DeepSlate = new Color(.66f, .76f, .92f);
        private static readonly Color CrestSlate = new Color(.88f, .93f, 1f);
        private static readonly Color SeaGlass = new Color(.29f, .76f, .91f, .56f);
        private static readonly Color Churn = new Color(.76f, .97f, 1f, .69f);

        internal static void Build(DesignPackLighthouseScene scene)
        {
            var undercuts = new DesignPackSurfaceMesh();
            var faces = new DesignPackSurfaceMesh();
            var reefs = new DesignPackSurfaceMesh();
            var west = BuildRockLine(scene, -1, undercuts, faces, reefs);
            var east = BuildRockLine(scene, 1, undercuts, faces, reefs);
            var stage = scene.StageRoot;
            scene.Draw(stage, "Blue slate beneath both headlands", undercuts, 6, RockOrder);
            scene.Draw(stage, "Continuous western and eastern rock faces", faces, 6, RockOrder + 1);
            scene.Draw(stage, "Fractured reefs below the cliff ledges", reefs, 6, RockOrder + 2);

            var falls = new DesignPackSurfaceMesh();
            var basins = new DesignPackSurfaceMesh();
            var spray = new DesignPackSurfaceMesh();
            AddFalls(scene, west[42 - FirstRow], -1, 7.25f, 2.25f, falls, basins, spray);
            AddFalls(scene, east[34 - FirstRow], 1, 7.75f, 2.5f, falls, basins, spray);
            AddFalls(scene, east[52 - FirstRow], 1, 5.65f, 1.8f, falls, basins, spray);
            scene.Draw(stage, "Bright water at the foot of the falls", basins, 13, RockOrder + 3);
            scene.Draw(stage, "Three headland waterfalls", falls, 4, RockOrder + 4);
            scene.Draw(stage, "Waterfall spray and breaking waves", spray, 7, RockOrder + 5);

            PlantCrests(scene, west, -1, new[] { 16, 24, 32, 41, 46, 55 });
            PlantCrests(scene, east, 1, new[] { 15, 23, 31, 36, 41, 50, 55 });
        }

        private static Vector2[] BuildRockLine(DesignPackLighthouseScene scene, int side,
            DesignPackSurfaceMesh undercuts, DesignPackSurfaceMesh faces, DesignPackSurfaceMesh reefs)
        {
            var crests = new Vector2[LastRow - FirstRow + 1];
            var toes = new Vector2[crests.Length];
            var benches = new Vector2[crests.Length];
            for (int row = FirstRow; row <= LastRow; row++)
            {
                int index = row - FirstRow;
                float bank = CoastAtRow(scene, side, row);
                float adjacent = CoastAtRow(scene, side, row - 1);
                // Let the rim follow the actual Tilemap shore. Only soften the wet side of its steps.
                float rim = Seaward(side, bank, Mathf.Lerp(bank, adjacent, .34f));
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FirstRow, 18f, row));
                float height = 1.75f + lift * (3.05f + Mathf.Sin(row * .213f) * .82f);
                float spread = 1.4f + lift * (2.35f + Mathf.Sin(row * .177f + side) * .95f);
                float y = row + .42f;
                crests[index] = new Vector2(rim - side * .24f, y);
                toes[index] = RockPoint(scene, side, rim, y - height, spread);
                benches[index] = RockPoint(scene, side, rim, y - height * .72f, spread * .52f);
            }

            for (int index = 1; index < crests.Length; index++)
            {
                var tipA = toes[index - 1];
                var tipB = toes[index];
                var ridgeA = crests[index - 1];
                var ridgeB = crests[index];
                float course = Mathf.Sin(index * .58f + side) * .1f;
                var slate = Color.Lerp(DeepSlate, CrestSlate, .48f + course);
                undercuts.Quad(tipA + Vector2.down * .34f, tipB + Vector2.down * .34f, ridgeB, ridgeA, DeepSlate);
                faces.Quad(tipA, tipB, ridgeB, ridgeA, slate);

                // Two broad shelves read through the main face without suggesting an extra walkable coast.
                float row = FirstRow + index;
                float lower = side < 0 ? 24f : 22f;
                float upper = side < 0 ? 35.5f : 32.5f;
                if (row >= lower && row <= upper || row >= 44.5f && row <= 53.5f)
                    reefs.Quad(tipA, tipB, benches[index], benches[index - 1],
                        Color.Lerp(DeepSlate, CrestSlate, .2f + course));
            }
            return crests;
        }

        private static Vector2 RockPoint(DesignPackLighthouseScene scene, int side, float rim, float y, float spread)
        {
            float bank = CoastAtRow(scene, side, Mathf.FloorToInt(y));
            float x = Seaward(side, rim, bank) + side * spread;
            return new Vector2(Mathf.Clamp(x, .4f, 79.6f), Mathf.Max(.35f, y));
        }

        private static float Seaward(int side, float a, float b) => side < 0 ? Mathf.Min(a, b) : Mathf.Max(a, b);

        private static int CoastAtRow(DesignPackLighthouseScene scene, int side, int y)
        {
            for (int step = 0; step < 80; step++)
            {
                int x = side < 0 ? step : 79 - step;
                if (!scene.Wet(x, y)) return side < 0 ? x : x + 1;
            }
            return side < 0 ? 0 : 80;
        }

        private static void AddFalls(DesignPackLighthouseScene scene, Vector2 crest, int side, float drop, float width,
            DesignPackSurfaceMesh falls, DesignPackSurfaceMesh basins, DesignPackSurfaceMesh spray)
        {
            float impactY = crest.y - drop;
            float shore = CoastAtRow(scene, side, Mathf.FloorToInt(impactY));
            float x = Seaward(side, crest.x + side * 1.46f, shore + side * (width * .72f));
            var impact = new Vector2(x, impactY);
            if (!scene.Wet(Mathf.FloorToInt(impact.x), Mathf.FloorToInt(impact.y))) return;

            var spout = crest + new Vector2(side * .64f, .16f);
            var bend = Vector2.Lerp(impact, spout, .78f);
            falls.Quad(bend + new Vector2(-width * .41f, -.08f),
                bend + new Vector2(width * .40f, -.08f),
                spout + new Vector2(width * .36f, .17f),
                spout + new Vector2(-width * .33f, 0f), Color.white);
            falls.Quad(impact + new Vector2(-width * .58f, -.57f),
                impact + new Vector2(width * .58f, -.57f),
                bend + new Vector2(width * .40f, .09f),
                bend + new Vector2(-width * .41f, .09f), Color.white);

            basins.Disc(impact + Vector2.down * .27f, new Vector2(width * 1.19f, .88f), SeaGlass);
            basins.Disc(impact - new Vector2(0, .18f), new Vector2(width * .64f, .39f), Churn);
            for (int wave = 0; wave < 3; wave++)
            {
                float length = width * (.47f + wave * .15f);
                var centre = impact + new Vector2(side * (.61f + wave * .2f), -.21f - wave * .35f);
                spray.Quad(centre + new Vector2(-length, 0), centre + new Vector2(length, -.23f),
                    centre + new Vector2(length * .81f, -.06f), centre + new Vector2(-length * .83f, .19f), Churn);
            }
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Light reflected from the plunge basin",
                impact, new Color(.47f, .84f, 1f), 4.3f, .22f);
        }

        private static void PlantCrests(DesignPackLighthouseScene scene, Vector2[] crests, int side, int[] rows)
        {
            foreach (int row in rows)
            {
                Vector2 root = crests[row - FirstRow] + new Vector2(-side * 1.26f, .08f);
                if (scene.Wet(Mathf.FloorToInt(root.x), Mathf.FloorToInt(root.y))) continue;
                scene.SpriteProp("Wind-shaped heather at the rock rim", "Environment/BushPink", root, 1.47f);
                Vector2 flowers = root + new Vector2(-side * .91f, -.09f);
                scene.SpriteProp("Pale flowers between the cliff stones", "Environment/FlowerWhite", flowers, .91f);
                Vector2 thrift = root + new Vector2(-side * 1.04f, .68f);
                scene.SpriteProp("Coastal thrift along the high ledge", "MapDesignAdditions/ForestGlowFlowers", thrift, .76f);
            }
        }
    }
}

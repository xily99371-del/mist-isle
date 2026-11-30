using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Seaward rock faces and the three main waterfall basins shown on the lighthouse blueprint.</summary>
    internal static class DesignPackLighthouseHeadlands
    {
        private const int FirstRow = 4;
        private const int LastRow = 61;
        private const int RockOrder = -31012;
        private const int WaterfallOrder = -30992;

        private static readonly int[] WestMassRows = { 7, 13, 19, 25, 31, 37, 43, 49, 55, 61 };
        private static readonly int[] EastMassRows = { 7, 13, 19, 25, 31, 36, 42, 48, 54, 60 };
        private static readonly int[] WestLedgeRows = { 13, 24, 38, 49, 56 };
        private static readonly int[] EastLedgeRows = { 15, 26, 40, 51, 58 };
        private static readonly Color DeepSlate = new Color(.59f, .68f, .80f);
        private static readonly Color CrestSlate = new Color(.88f, .93f, 1f);
        private static readonly Color SeaGlass = new Color(.29f, .76f, .91f, .56f);
        private static readonly Color Churn = new Color(.76f, .97f, 1f, .69f);

        internal static (Vector2[] West, Vector2[] East, Vector2[] Plunges) Build(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var bedding = new DesignPackSurfaceMesh();
            var west = TraceRockLine(scene, -1, WestLedgeRows, bedding);
            var east = TraceRockLine(scene, 1, EastLedgeRows, bedding);
            var stage = scene.StageRoot;
            scene.Draw(stage, "Deep slate joining the outcrops at the waterline", bedding, 6, RockOrder);
            BuildButtresses(stage, spriteLit, west.Crests, west.Toes, -1, WestMassRows, WestLedgeRows);
            BuildButtresses(stage, spriteLit, east.Crests, east.Toes, 1, EastMassRows, EastLedgeRows);

            var falls = new DesignPackSurfaceMesh();
            var basins = new DesignPackSurfaceMesh();
            var drops = new[]
            {
                AddFalls(scene, spriteLit, west.Crests[42 - FirstRow], west.Toes, -1, 8.48f, 2.43f, 1.08f, falls, basins),
                AddFalls(scene, spriteLit, east.Crests[34 - FirstRow], east.Toes, 1, 7.75f, 2.78f, .28f, falls, basins),
                AddFalls(scene, spriteLit, east.Crests[52 - FirstRow], east.Toes, 1, 5.65f, 2.13f, .28f, falls, basins)
            };
            scene.Draw(stage, "Bright water at the foot of the falls", basins, 13, WaterfallOrder - 1);
            scene.Draw(stage, "Three painted headland waterfalls with moving current", falls, 16, WaterfallOrder);

            PlantCrests(scene, west.Crests, -1, new[] { 16, 24, 32, 41, 46, 55 });
            PlantCrests(scene, east.Crests, 1, new[] { 15, 23, 31, 36, 41, 50, 55 });
            return (west.Toes, east.Toes, drops);
        }

        private static (Vector2[] Crests, Vector2[] Toes) TraceRockLine(DesignPackLighthouseScene scene, int side,
            int[] ledgeRows, DesignPackSurfaceMesh bedding)
        {
            var crests = new Vector2[LastRow - FirstRow + 1];
            var toes = new Vector2[crests.Length];
            for (int row = FirstRow; row <= LastRow; row++)
            {
                int index = row - FirstRow;
                float bank = CoastAtRow(scene, side, row);
                float adjacent = CoastAtRow(scene, side, row - 1);
                float beyond = CoastAtRow(scene, side, row + 1);
                float rim = Seaward(side, bank, (bank * 2f + adjacent + beyond) * .25f);
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FirstRow, 18f, row));
                float height = 1.70f + lift * (3.58f + Mathf.Sin(row * .206f) * .58f);
                float spread = 1.12f + lift * (1.85f + Mathf.Sin(row * .187f + side) * .61f);
                foreach (int ledge in ledgeRows)
                    spread += (1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(row - ledge) / 3.6f)) * .75f;
                crests[index] = new Vector2(rim - side * .24f, row + .42f);
                toes[index] = RockPoint(scene, side, rim, row + .42f - height, spread);
            }

            for (int index = 1; index < crests.Length; index++)
            {
                var toeA = toes[index - 1] + new Vector2(-side * .44f, .19f);
                var toeB = toes[index] + new Vector2(-side * .44f, .19f);
                bedding.Quad(toeA, toeB, crests[index], crests[index - 1], DeepSlate);
            }
            return (crests, toes);
        }

        private static void BuildButtresses(Transform stage, Material lit, Vector2[] crests, Vector2[] toes,
            int side, int[] massRows, int[] ledgeRows)
        {
            foreach (int row in ledgeRows)
            {
                Vector2 foot = toes[row - FirstRow];
                float height = 2.83f + Mathf.InverseLerp(12f, 45f, row) * 1.03f;
                float width = height * 1.03f;
                var area = new Rect(foot.x - width * .5f - side * .59f, foot.y - .23f, width, height);
                var ledge = DesignPackWorldBuilder.PlaceArt(stage, "Wave-cut ledge at the foot of the headland",
                    side < 0 ? "MapDesignAdditions/TidewindHeadwaterLowerWestV1" : "MapDesignAdditions/TidewindHeadwaterLowerEastV1",
                    area, lit, RockOrder + 1);
                ledge.color = Color.Lerp(DeepSlate, CrestSlate, .53f);
            }

            for (int index = 0; index < massRows.Length; index++)
            {
                int row = massRows[index];
                Vector2 crest = crests[row - FirstRow];
                Vector2 toe = toes[row - FirstRow];
                bool broad = index % 3 != 1;
                float height = crest.y - toe.y + 3.03f + Mathf.Sin(row * .74f) * .45f;
                float width = height * (broad ? .98f : .67f);
                bool flip = broad == (side > 0);
                float crownAnchor = broad ? .69f : .30f;
                float toeAnchor = broad ? .39f : .62f;
                float crownLeft = crest.x - width * (flip ? 1f - crownAnchor : crownAnchor);
                float toeLeft = toe.x - width * (flip ? 1f - toeAnchor : toeAnchor);
                float left = Mathf.Lerp(crownLeft, toeLeft, .53f);
                var area = new Rect(left, toe.y - .49f, width, height);
                var mass = DesignPackWorldBuilder.PlaceArt(stage, "Upright columnar rock rooted into the headland",
                    broad ? "MapDesignAdditions/TidewindHeadwaterUpperWestV1" : "MapDesignAdditions/TidewindHeadwaterUpperEastV1",
                    area, lit, RockOrder + 12 - index);
                mass.flipX = flip;
                mass.color = Color.Lerp(DeepSlate, CrestSlate, .78f + Mathf.Sin(row * .48f) * .12f);
            }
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

        private static Vector2 AddFalls(DesignPackLighthouseScene scene, Material lit, Vector2 crest, Vector2[] feet, int side,
            float drop, float width, float basinClearance, DesignPackSurfaceMesh falls, DesignPackSurfaceMesh basins)
        {
            float impactY = crest.y - drop;
            float toe = DesignPackLighthouseSea.FootAt(feet, impactY);
            float x = Seaward(side, crest.x + side * 1.46f, toe + side * (width * .77f + basinClearance));
            var impact = new Vector2(x, impactY);

            var spout = new Vector2(impact.x - side * .29f, crest.y + .14f);
            float supportWidth = Mathf.Max(5.05f, Mathf.Abs(crest.x - spout.x) + 2.86f);
            var chute = DesignPackWorldBuilder.PlaceArt(scene.StageRoot, "Sea-cut rock carrying a waterfall spout",
                side < 0 ? "MapDesignAdditions/TidewindHeadwaterUpperWestV1" : "MapDesignAdditions/TidewindHeadwaterUpperEastV1",
                new Rect(spout.x - supportWidth * (.5f + side * .32f), impact.y + .31f, supportWidth, drop + 1.02f),
                lit, WaterfallOrder - 2);
            chute.color = Color.Lerp(DeepSlate, CrestSlate, .83f);
            falls.Quad(impact + new Vector2(-width * .62f, -.64f),
                impact + new Vector2(width * .62f, -.64f),
                spout + new Vector2(width * .36f, .17f),
                spout + new Vector2(-width * .33f, 0f), Color.white);

            basins.Disc(impact + Vector2.down * .27f, new Vector2(width * 1.19f, .88f), SeaGlass);
            basins.Disc(impact - new Vector2(0, .18f), new Vector2(width * .64f, .39f), Churn);
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Light reflected from the plunge basin",
                impact, new Color(.47f, .84f, 1f), 4.3f, .22f);
            return impact;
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

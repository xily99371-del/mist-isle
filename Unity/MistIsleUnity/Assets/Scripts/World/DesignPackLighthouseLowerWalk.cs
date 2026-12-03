using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseLowerWalk
    {
        private const string Art = "MapDesignAdditions/";
        private const int PathOrder = -30989;
        private const int PavingOrder = -31027;
        private static readonly Color Flags = new Color(.95f, .91f, .88f, .94f);
        private static readonly Color Stone = new Color(.85f, .83f, .93f);
        private static readonly Rect Switchback = new Rect(28.26f, 16.97f, 11.23f, 5.16f);
        private static readonly Rect PlazaForkCutout = Rect.MinMaxRect(32.18f, 19.60f, 33.98f, 21.22f);

        internal static void Build(DesignPackLighthouseScene scene, Material material)
        {
            var trail = DesignPackLighthouseGeometry.SouthLandingTrail;
            var camp = DesignPackLighthouseGeometry.HalfwayCampTrail;
            var paving = new DesignPackSurfaceMesh();

            // The turn sits above the real opening of the first transverse cliff.
            Pave(paving, trail[4], trail[5], 2.45f, 1.88f);
            Pave(paving, camp[0], camp[1], 1.88f, 1.58f);
            Pave(paving, camp[1], camp[2], 1.58f, 1.41f);
            Pave(paving, camp[2], camp[3], 1.41f, 1.28f);
            Pave(paving, camp[3], camp[4], 1.28f, 1.46f);

            // Leave a wider, gently curving connection to the original direct ascent.
            var main = DesignPackLighthouseGeometry.LowerPlazaTrail;
            for (int index = 1; index < main.Length; index++)
                Pave(paving, main[index - 1], main[index], 1.62f, index > 2 ? 2.05f : 1.68f);
            Pave(paving, main[2], DesignPackLighthouseGeometry.EastLowerJunction, 1.35f, 1.46f);
            // The lower path runs under the stair treads and the plaza's front masonry.
            scene.Draw(scene.StageRoot, "Salt-worn paving from the stair turn to the halfway camp and upper road", paving, 18, PavingOrder);

            BuildSwitchback(scene, material);
            Place(scene, material, "Rock carrying the outer corner of the turn", "TidewindHeadwaterLowerWestV1",
                new Rect(27.14f, 15.37f, 5.55f, 3.21f), PathOrder - 1, Stone);
            Place(scene, material, "Slate bearing below the camp trail", "TidewindHeadwaterLowerEastV1",
                new Rect(20.95f, 23.67f, 3.71f, 2.39f), PathOrder - 1, Stone);

            foreach (Vector2 foot in new[] { new Vector2(29.08f, 23.56f), new Vector2(23.83f, 25.45f), new Vector2(17.0f, 27.0f) })
            {
                scene.SpriteProp("Halfway camp approach lantern", "Environment/Lantern", foot, 1.40f);
                scene.Foundation("Halfway camp approach lantern foot", foot + Vector2.up * .12f, new Vector2(.42f, .32f));
                DesignPackLighthouseScene.PointLight(scene.StageRoot, "Warm marker beside the camp lane",
                    foot + Vector2.up * .79f, new Color(1f, .79f, .48f), 3.92f, .30f);
            }

            foreach (Vector2 point in new[] { new Vector2(31.36f, 22.74f),
                new Vector2(26.56f, 23.99f), new Vector2(22.40f, 24.21f), new Vector2(17.16f, 25.11f) })
            {
                var flowers = scene.SpriteProp("Wind-pruned flowers at the edge of the camp path",
                    Art + "ForestMeadowFlowerBankV1", point, 1.05f);
                flowers.color = new Color(.92f, .94f, .99f);
            }
        }

        private static void BuildSwitchback(DesignPackLighthouseScene scene, Material material)
        {
            var stone = DesignPackWorldBuilder.PlaceArt(scene.StageRoot, "Stone elbow bonded to the top of the south stair",
                Art + "LighthouseLowerSwitchbackV1", Switchback, material, PathOrder + 2);
            stone.color = new Color(.92f, .91f, .97f);

            // Keep the original landing and stone edges around the old north fork. Only its blocked mouth is recut.
            Vector2 scale = stone.sprite.rect.size / Switchback.size;
            Vector2 cutMin = (PlazaForkCutout.min - Switchback.min) * scale;
            Vector2 cutMax = (PlazaForkCutout.max - Switchback.min) * scale;
            cutMin = new Vector2(Mathf.Round(cutMin.x), Mathf.Round(cutMin.y));
            cutMax = new Vector2(Mathf.Round(cutMax.x), Mathf.Round(cutMax.y));
            Vector2 total = stone.sprite.rect.size;
            scene.KeepSpriteSection(stone, "Western arc of the original landing", Rect.MinMaxRect(0, 0, cutMin.x, total.y));
            scene.KeepSpriteSection(stone, "Eastern bend of the original landing", Rect.MinMaxRect(cutMax.x, 0, total.x, total.y));
            scene.KeepSpriteSection(stone, "Original flagstones south of the fork", Rect.MinMaxRect(cutMin.x, 0, cutMax.x, cutMin.y));
            scene.KeepSpriteSection(stone, "Original stones north of the fork", Rect.MinMaxRect(cutMin.x, cutMax.y, cutMax.x, total.y));
            stone.enabled = false;

            Place(scene, material, "Flagstone throat climbing from the switchback to the plaza lane", "LighthouseLowerPlazaForkV1",
                new Rect(31.52f, 19.47f, 2.71f, 2.04f), PathOrder + 1, new Color(.96f, .94f, .98f));

            scene.StoneRim("Lower switchback rim west of the plaza fork", new Vector2(30.78f, 21.94f),
                new Vector2(31.43f, 21.46f), new Vector2(31.93f, 20.98f));
            scene.StoneRim("Lower switchback rim east of the plaza fork", new Vector2(33.99f, 19.85f),
                new Vector2(34.80f, 19.68f), new Vector2(35.63f, 19.67f));
            scene.StoneRim("Lower switchback seaward stone lip", new Vector2(28.56f, 21.94f), new Vector2(29.06f, 21.50f),
                new Vector2(29.55f, 20.99f), new Vector2(29.84f, 20.56f), new Vector2(29.75f, 20.03f),
                new Vector2(29.49f, 19.42f), new Vector2(29.67f, 18.80f), new Vector2(30.21f, 18.13f),
                new Vector2(31.17f, 17.64f), new Vector2(32.12f, 17.42f), new Vector2(34.04f, 17.45f));
        }

        private static void Pave(DesignPackSurfaceMesh paving, Vector2 from, Vector2 to, float halfWidthFrom, float halfWidthTo)
        {
            Vector2 forward = (to - from).normalized;
            Vector2 rim = Vector2.Perpendicular(forward);
            from -= forward * .38f;
            to += forward * .38f;
            paving.Quad(from - rim * halfWidthFrom, from + rim * halfWidthFrom,
                to + rim * halfWidthTo, to - rim * halfWidthTo, Flags);
        }

        private static void Place(DesignPackLighthouseScene scene, Material material, string label, string key,
            Rect area, int order, Color tint)
            => DesignPackWorldBuilder.PlaceArt(scene.StageRoot, label, Art + key, area, material, order).color = tint;
    }
}

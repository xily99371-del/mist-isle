using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackForestCanopyPath
    {
        private const string Art = "MapDesignAdditions/";
        private const int Walls = -30962;
        private const int Steps = -29916;

        internal static void Attach(Transform root, CoastalWorldLayout layout, Material lit)
        {
            var host = new GameObject("Grove ravine path to the waterfall overlook").transform;
            host.SetParent(root, false);

            PlaceBank(host, lit, "Northwest slate holding the high trail", "TidewindHeadwaterUpperEastV1",
                new Rect(27.89f, 55.83f, 3.50f, 3.69f), new Vector2(29.52f, 57.88f), new Vector2(1.70f, .54f), true);
            PlaceBank(host, lit, "Northeast rock shoulder above the root crossing", "TidewindHeadwaterUpperWestV1",
                new Rect(33.87f, 55.69f, 3.91f, 4.12f), new Vector2(35.05f, 57.48f), new Vector2(1.72f, .62f), true);
            PlaceBank(host, lit, "West ravine foot above the confluence", "TidewindHeadwaterLowerWestV1",
                new Rect(27.70f, 50.72f, 3.71f, 3.27f), new Vector2(29.22f, 52.78f), new Vector2(1.77f, .55f), false);
            PlaceBank(host, lit, "East ravine foot below the grove ascent", "TidewindHeadwaterLowerEastV1",
                new Rect(33.30f, 50.41f, 3.72f, 3.41f), new Vector2(34.67f, 52.52f), new Vector2(1.74f, .60f), false);

            Place(host, lit, "Weathered stairs toward the grove bank", "TidewindRuinedStoneStairV1",
                new Rect(34.87f, 52.60f, 3.20f, 2.69f), Steps, new Color(.86f, .95f, .92f), true);
            Place(host, lit, "High stone steps toward the overlooking platform", "TidewindRuinedStoneStairV1",
                new Rect(27.79f, 55.22f, 3.11f, 2.02f), Steps, new Color(.83f, .93f, .92f), true);

            Plant(host, lit, "Moss growing low on the northwest footing", "ForestShrub", new Vector2(28.06f, 58.03f), .82f);
            Plant(host, lit, "Pale flowers where the ascent starts", "ForestMeadowFlowerBankV1", new Vector2(37.09f, 51.76f), .78f);
            Plant(host, lit, "Blue flowers by the rooted eastern bank", "ForestGlowFlowers", new Vector2(35.89f, 55.80f), .66f);
            Plant(host, lit, "Ferns under the west steps", "ForestShrub", new Vector2(28.74f, 54.34f), .97f);
            Plant(host, lit, "Root tendrils setting into the eastern slate", "ForestStump", new Vector2(34.86f, 55.57f), .73f);
            Plant(host, lit, "Shaded flowers between the court and ravine", "ForestGlowFlowers", new Vector2(38.13f, 48.28f), .86f);
            Plant(host, lit, "Low slate joining the path shoulder", "ForestShrub", new Vector2(37.42f, 49.35f), 1.13f);

            Rect gap = DesignPackForestGeometry.LookoutShortcutDeck;
            const string id = DesignPackForestGeometry.LookoutShortcutGate;
            var barrier = DesignPackWorldBuilder.Box(host, "FieldBarrier-" + id, gap.center, gap.size);
            var crossing = new GameObject("Restored canopy roots across the lookout ravine");
            crossing.transform.SetParent(host, false);
            Place(crossing.transform, lit, "Walkable woven root deck above the ravine", "RootBridgeV1",
                new Rect(29.65f, 53.45f, 6.02f, 2.84f), Steps + 1, new Color(.82f, .92f, .77f), true);
            DesignPackLighthouseScene.PointLight(crossing.transform, "Dappled light on the restored roots", gap.center,
                new Color(.73f, 1f, .68f), 3.85f, .16f);

            layout.AddLandmark(id, (Vector2)root.position + gap.center);
            crossing.SetActive(false);
            layout.RegisterField(id, barrier.gameObject, null, crossing);
        }

        private static void PlaceBank(Transform parent, Material lit, string name, string key,
            Rect area, Vector2 footing, Vector2 size, bool flip)
        {
            Place(parent, lit, name, key, area, Walls, new Color(.81f, .94f, .88f), flip);
            DesignPackWorldBuilder.Box(parent, "Foundation-" + name, footing, size);
        }

        private static void Place(Transform parent, Material lit, string name, string key, Rect area, int order,
            Color tint, bool flip = false)
        {
            SpriteRenderer piece = DesignPackWorldBuilder.PlaceArt(parent, name, Art + key, area, lit, order);
            piece.color = tint;
            piece.flipX = flip;
        }

        private static void Plant(Transform parent, Material lit, string name, string key, Vector2 foot, float height)
            => DesignPackWorldBuilder.Prop(parent, name, Resources.Load<Sprite>("Art/" + Art + key), foot, height, lit);
    }
}

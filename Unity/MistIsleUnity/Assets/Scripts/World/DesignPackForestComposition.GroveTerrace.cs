using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackForestComposition
    {
        private void BuildGroveTerrace()
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            DesignPackWorldBuilder.PlaceArt(transform, "Root-bound slate terrace beneath the ancient grove",
                "MapDesignAdditions/ForestGroveTerraceV1", new Rect(37.85f, 36.98f, 18.45f, 4.98f), lit, -31008);
            var steps = DesignPackWorldBuilder.PlaceArt(transform, "Ancient grove stair with a clear central passage",
                "MapDesignAdditions/TidewindRuinedStoneStairV1", new Rect(44.27f, 37.08f, 5.42f, 4.82f), lit, -31006);
            steps.color = new Color(.91f, .97f, .90f);

            AddGroveLedge("West grove terrace", new Vector2(39.18f, 38.02f), new Vector2(41.6f, 37.88f),
                new Vector2(45.50f, 38.12f), new Vector2(46.07f, 40.32f),
                new Vector2(41.76f, 40.77f), new Vector2(38.92f, 40.52f), new Vector2(38.68f, 39.1f));
            AddGroveLedge("East grove terrace", new Vector2(48.71f, 37.98f), new Vector2(52.78f, 37.98f),
                new Vector2(54.5f, 38.54f), new Vector2(55.32f, 40.82f),
                new Vector2(52.24f, 40.60f), new Vector2(49.05f, 40.28f));

            foreach (var (name, sprite, point, height) in new[]
            {
                ("Fern at the west root shelf", "MapDesignAdditions/ForestShrub", new Vector2(39.07f, 41.52f), 1.04f),
                ("Pale blooms at the left tread", "Environment/FlowerWhite", new Vector2(44.98f, 37.51f), .64f),
                ("Pale blooms at the right tread", "Environment/FlowerBlue", new Vector2(49.7f, 37.57f), .72f),
                ("Lower moss at the east cliff", "MapDesignAdditions/ForestGlowFlowers", new Vector2(53.2f, 37.27f), .85f),
                ("Ferns wrapping the east root shelf", "MapDesignAdditions/ForestShrub", new Vector2(55.14f, 41.45f), .94f),
                ("Small grove edge stone", "Environment/RockSmall", new Vector2(55.79f, 38.9f), .62f)
            })
                DesignPackWorldBuilder.Prop(transform, name, RequiredSprite(sprite), point, height, lit);
        }

        private void AddGroveLedge(string name, params Vector2[] outline)
        {
            var ledge = new GameObject("Foundation-" + name, typeof(PolygonCollider2D));
            ledge.transform.SetParent(collision.transform, false);
            ledge.GetComponent<PolygonCollider2D>().SetPath(0, outline);
        }
    }
}

using UnityEngine;

namespace MistIsle.World
{
    internal sealed partial class DesignPackTidewindScene
    {
        private const int ForkPaving = 18;

        private void BuildBridgeFork()
        {
            var paving = new Material(surfaces[2]) { name = "Weathered limestone merging into both bridge trails" };
            paving.SetFloat("_Mode", ForkPaving);
            owned.Add(paving);
            surfaces.Add(ForkPaving, paving);

            var pavingPatches = new DesignPackSurfaceMesh();
            pavingPatches.Quad(new Vector2(41.12f, 28.86f), new Vector2(43.82f, 28.71f),
                new Vector2(44.10f, 30.91f), new Vector2(41.23f, 31.26f), new Color(.94f, .89f, .77f, .83f));
            // A cool stone path follows the real dry bank, north of the wood bridge.
            AddForkPath(pavingPatches, DesignPackTidewindGeometry.ForkToForest, 5, 1.22f, new Color(.89f, .99f, .89f, .79f));
            // A warmer worn track skirts the foot of the current waystone before connecting to the east road.
            AddForkPath(pavingPatches, DesignPackTidewindGeometry.ForkToRuins, 6, 1.47f, new Color(.98f, .91f, .81f, .72f));
            Draw("Stone-worn wet-bank trail and ruin road from the timber bridge", pavingPatches, ForkPaving, TerrainOrder + 145);

            var shelf = DesignPackWorldBuilder.PlaceArt(transform, "Weathered fork shelf keyed into the east-bank rock",
                "MapDesignAdditions/TidewindForkShelfV1", new Rect(46.19f, 31.41f, 6.54f, 4.22f),
                spriteLit, TerrainOrder + 151);
            shelf.color = new Color(.94f, .98f, .94f);

            var foot = new Vector2(43.72f, 31.62f);
            Place("Fork sign toward the north forest and east ruins", "MapDesignAdditions/TidewindForkSignV1", foot, 2.7f);
            Collider("Bridge fork signpost", foot + new Vector2(0f, .20f), new Vector2(.56f, .39f));
            Place("Low verge fern at the forest turn", "MapDesignAdditions/ForestShrub", new Vector2(42.85f, 34.82f), .95f);
            Place("Pale flowers tracing the upper bank", "Environment/FlowerWhite", new Vector2(41.69f, 36.31f), .69f);
            Place("Weathered stone at the east road bend", "Environment/RockSmall", new Vector2(52.91f, 29.51f), .69f);
        }

        private static void AddForkPath(DesignPackSurfaceMesh patches, Vector2[] path, int count,
            float halfWidth, Color tint)
        {
            for (int i = 1; i < count; ++i)
            {
                Vector2 direction = (path[i] - path[i - 1]).normalized;
                Vector2 width = new Vector2(direction.y, -direction.x) * halfWidth;
                Vector2 from = path[i - 1] - direction * .42f;
                Vector2 to = path[i] + direction * .42f;
                patches.Quad(DryBank(from - width), DryBank(from + width),
                    DryBank(to + width), DryBank(to - width), tint);
            }
        }

        private static Vector2 DryBank(Vector2 point)
        {
            Vector2 stream = DesignPackTidewindGeometry.Stream(point.y);
            point.x = Mathf.Max(point.x, stream.x + stream.y + .13f);
            return point;
        }
    }
}

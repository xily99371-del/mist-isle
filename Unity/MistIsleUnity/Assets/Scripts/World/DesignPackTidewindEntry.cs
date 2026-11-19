using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Soft meadow shoulders on the first west-entry walk to the M01 creek bridge.</summary>
    internal static class DesignPackTidewindEntry
    {
        private static readonly Vector2[] MainTrail = {
            new Vector2(0,28), new Vector2(12,28), new Vector2(19,32), new Vector2(28,34),
            new Vector2(33,31), new Vector2(35,30)
        };
        private static readonly Vector2[] FlowerBanks = {
            new Vector2(4.2f,30.6f), new Vector2(8.9f,30.9f), new Vector2(13.4f,31.4f),
            new Vector2(17.4f,33.7f), new Vector2(22f,35.9f), new Vector2(26.3f,36.7f),
            new Vector2(30.2f,34.9f), new Vector2(4.5f,25.8f), new Vector2(8.4f,25.6f),
            new Vector2(13.9f,27f), new Vector2(17.9f,28.4f), new Vector2(22.4f,30f),
            new Vector2(26.4f,31.2f), new Vector2(30.6f,29.2f)
        };
        private static readonly string[] OriginalArt = {
            "BushPink", "BushWhite", "FlowerBlue", "RockSmall"
        };

        internal static float VisibleTrail(Vector2 point, float original)
        {
            // Alter the dirt/grass visual mask only. The tilemaps, route clearance,
            // water mask, encounters and original collision remain authoritative.
            float region = (1 - Smooth(33f, 36.5f, point.x))
                * Smooth(21.8f, 24f, point.y) * (1 - Smooth(38.2f, 40.5f, point.y));
            if (region <= 0) return original;
            return Mathf.Lerp(original, Mathf.Min(original, NarrowTrail(point)), region);
        }

        private static float NarrowTrail(Vector2 point)
        {
            float distance = Distance(point, MainTrail);
            // Preserve the visible southern patrol loops and shortcut approaches, while
            // avoiding their former wide, overlapping ribbons around the main crossing.
            for (int route = 0; route < 4; ++route)
                distance = Mathf.Min(distance, Distance(point, DesignPackTidewindGeometry.Paths[route]));
            float shoulder = 1.03f + Mathf.Sin(point.x * .71f + point.y * .27f) * .13f
                + Mathf.Sin(point.x * 1.41f - point.y * .23f) * .07f;
            float trail = 1 - Smooth(shoulder, shoulder + .52f, distance);
            float entrance = ((point - new Vector2(3.4f, 28f)) / new Vector2(3.7f, 1.75f)).magnitude;
            float bridge = ((point - new Vector2(32.5f, 31.15f)) / new Vector2(2.1f, 1.63f)).magnitude;
            return Mathf.Max(trail, Mathf.Max(1 - Smooth(.78f, 1.11f, entrance), 1 - Smooth(.79f, 1.12f, bridge)));
        }

        internal static void Build(Transform mapRoot, DesignPackMap map, Material lit)
        {
            const string name = "Tidewind west-entry wildflower shoulders";
            if (mapRoot.Find(name) != null) return;
            var host = new GameObject(name).transform;
            host.SetParent(mapRoot, false);
            var water = mapRoot.Find("Water").GetComponent<Tilemap>();
            var collision = mapRoot.Find("Collision").GetComponent<Tilemap>();
            var sprites = new Sprite[OriginalArt.Length];
            for (int i = 0; i < sprites.Length; ++i)
                sprites[i] = Resources.Load<Sprite>("Art/Environment/" + OriginalArt[i]);
            var random = new System.Random(41019);

            for (int bank = 0; bank < FlowerBanks.Length; ++bank)
            {
                int count = bank % 3 == 0 ? 9 : 7;
                for (int plant = 0; plant < count; ++plant)
                {
                    float angle = plant * 2.39996f + bank * .47f;
                    float spread = Mathf.Sqrt((plant + .4f) / count);
                    var point = FlowerBanks[bank] + new Vector2(Mathf.Cos(angle) * 1.64f * spread,
                        Mathf.Sin(angle) * .78f * spread);
                    point += new Vector2((float)random.NextDouble() * .25f - .125f,
                        (float)random.NextDouble() * .17f - .085f);
                    if (!SafeShoulder(point, map, water, collision)) continue;
                    int art = plant == 0 && bank % 3 != 1 ? 3 : (bank + plant) % 3;
                    if (sprites[art] == null) continue;
                    float height = art == 3 ? .56f : art == 2 ? .53f : .74f;
                    height *= .88f + (float)random.NextDouble() * .24f;
                    var item = DesignPackWorldBuilder.Prop(host,
                        "Original " + OriginalArt[art] + " on west trail shoulder", sprites[art], point, height, lit);
                    // Low original sprites allow the player's feet and branch entrances
                    // to stay legible; these meadow beds introduce no solid colliders.
                    item.GetComponent<SpriteRenderer>().flipX = (bank + plant) % 2 == 1;
                }
            }
        }

        private static bool SafeShoulder(Vector2 point, DesignPackMap map, Tilemap water, Tilemap collision)
        {
            if (NarrowTrail(point) > .16f || DesignPackTidewindGeometry.Water(point)) return false;
            var cell = Vector3Int.FloorToInt(point);
            if (water.HasTile(cell) || collision.HasTile(cell)) return false;
            Rect bridge = DesignPackTidewindGeometry.BridgeDeck;
            if (new Rect(bridge.xMin - 1f, bridge.yMin - .9f, bridge.width + 2f, bridge.height + 1.8f).Contains(point))
                return false;
            foreach (var node in map.Nodes)
                if (Vector2.SqrMagnitude(node.ApproachPosition - map.Origin - point) < 2.89f) return false;
            return true;
        }

        private static float Distance(Vector2 point, Vector2[] route)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < route.Length; ++i)
            {
                Vector2 a = route[i - 1], delta = route[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, delta) / Mathf.Max(.001f, delta.sqrMagnitude));
                nearest = Mathf.Min(nearest, Vector2.Distance(point, a + delta * t));
            }
            return nearest;
        }

        private static float Smooth(float from, float to, float value)
            => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));
    }
}

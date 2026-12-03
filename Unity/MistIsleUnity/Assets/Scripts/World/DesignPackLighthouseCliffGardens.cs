using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseCliffGardens
    {
        private const string FlowerBank = "MapDesignAdditions/ForestMeadowFlowerBankV1";
        private const string WestShelf = "MapDesignAdditions/TidewindHeadwaterLowerWestV1";
        private const string EastShelf = "MapDesignAdditions/TidewindHeadwaterLowerEastV1";
        private const int UnderplantOrder = -30972;
        private static readonly Color FlowerTint = new Color(.96f, .96f, 1f);
        private static readonly Color StoneTint = new Color(.92f, .95f, 1f);
        private static readonly Color SoilShade = new Color(.22f, .24f, .32f, .26f);

        private static readonly (Vector2 Foot, float Height, bool East)[] CliffShelves = {
            (new Vector2(28.5f, 13.67f), 2.21f, false),
            (new Vector2(47.8f, 13.88f), 2.43f, true),
            (new Vector2(18.2f, 27.34f), 1.94f, false),
            (new Vector2(44.3f, 27.76f), 2.6f, true),
            (new Vector2(61.37f, 27.61f), 2.46f, true),
            (new Vector2(26.85f, 46.66f), 2.38f, false),
            (new Vector2(51.17f, 46.54f), 2.33f, true),
            (new Vector2(64.78f, 47.53f), 1.95f, true),
            (new Vector2(26.25f, 55.35f), 2.01f, false),
            (new Vector2(55.15f, 56.42f), 2.3f, true)
        };

        private static readonly (Vector2 Foot, float Height, bool Flip)[] FlowerBanks = {
            (new Vector2(32.15f, 8.48f), 1.21f, true),
            (new Vector2(44.90f, 9.11f), 1.20f, false),
            (new Vector2(24.82f, 16.93f), 1.72f, false),
            (new Vector2(51.65f, 17.78f), 1.66f, true),
            (new Vector2(54.97f, 20.21f), 1.41f, false),
            (new Vector2(17.18f, 21.81f), 1.56f, true),
            (new Vector2(30.74f, 24.81f), 1.48f, false),
            (new Vector2(58.12f, 25.44f), 1.51f, true),
            (new Vector2(29.22f, 31.15f), 1.53f, true),
            (new Vector2(44.93f, 31.68f), 1.47f, false),
            (new Vector2(62.72f, 31.78f), 1.75f, false),
            (new Vector2(16.42f, 33.02f), 1.46f, true),
            (new Vector2(27.18f, 40.72f), 1.56f, true),
            (new Vector2(30.58f, 41.98f), 1.54f, false),
            (new Vector2(53.87f, 43.11f), 1.29f, true),
            (new Vector2(10.99f, 44.38f), 1.31f, false),
            (new Vector2(24.91f, 49.89f), 1.69f, false),
            (new Vector2(51.40f, 49.78f), 1.61f, true),
            (new Vector2(17.90f, 53.00f), 1.61f, true),
            (new Vector2(62.51f, 53.24f), 1.42f, false),
            (new Vector2(26.11f, 58.70f), 1.36f, true),
            (new Vector2(54.68f, 59.35f), 1.52f, false)
        };

        internal static void Build(DesignPackLighthouseScene scene)
        {
            var map = DesignPackCatalog.GetMap("M04");
            var roads = new List<Vector2[]>(map.Routes.Select(DesignPackLighthouseGeometry.DressTerrainRoute)) {
                DesignPackLighthouseGeometry.SouthLandingTrail,
                DesignPackLighthouseGeometry.HalfwayCampTrail,
                DesignPackLighthouseGeometry.LowerPlazaTrail,
                DesignPackLighthouseGeometry.GateAscent,
                DesignPackLighthouseGeometry.GateApproach,
                DesignPackLighthouseGeometry.GateEastAscent,
                DesignPackLighthouseGeometry.WestCloisterTrail,
                DesignPackLighthouseGeometry.ReturnTrail
            };
            var shade = new DesignPackSurfaceMesh();
            foreach (var shelf in CliffShelves)
            {
                string art = shelf.East ? EastShelf : WestShelf;
                if (!Place(scene, map, roads, "Stepped bedrock below the planted slopes", art, shelf.Foot,
                    shelf.Height, UnderplantOrder + 1, StoneTint, false)) continue;
                shade.Disc(shelf.Foot + Vector2.up * .17f, new Vector2(shelf.Height * .64f, .47f), SoilShade);
            }

            foreach (var bank in FlowerBanks)
            {
                if (!Place(scene, map, roads, "Salt-tolerant lupines and pale flowers on the cliff lawn", FlowerBank,
                    bank.Foot, bank.Height, UnderplantOrder + 2, FlowerTint, bank.Flip)) continue;
                shade.Disc(bank.Foot + Vector2.up * .16f, new Vector2(bank.Height * 1.10f, .33f), SoilShade);

                var edge = bank.Foot + new Vector2(bank.Flip ? -.72f : .76f, -.33f) * bank.Height;
                Place(scene, map, roads, "Small flowers spilling out of a planted rock pocket", "Environment/FlowerWhite",
                    edge, bank.Height * .54f, UnderplantOrder + 3, Color.white, !bank.Flip);
            }

            scene.Draw(scene.StageRoot, "Contact shade beneath the clifftop beds", shade, 13, UnderplantOrder);
        }

        private static bool Place(DesignPackLighthouseScene scene, DesignPackMap map, List<Vector2[]> roads,
            string name, string art, Vector2 foot, float height, int order, Color tint, bool flip)
        {
            var sprite = Resources.Load<Sprite>("Art/" + art);
            if (sprite == null) throw new System.InvalidOperationException("Missing cliff garden sprite: " + art);
            float halfWidth = .46f * height * sprite.bounds.size.x / sprite.bounds.size.y;
            // Check the outer toes and the raised back edge before covering any traversable ground.
            if (!Clear(scene, map, roads, foot) ||
                !Clear(scene, map, roads, foot + Vector2.left * halfWidth) ||
                !Clear(scene, map, roads, foot + Vector2.right * halfWidth) ||
                !Clear(scene, map, roads, foot + Vector2.up * (height * .63f))) return false;

            var renderer = scene.SpriteProp(name, art, foot, height);
            renderer.sortingOrder = order;
            renderer.color = tint;
            renderer.flipX = flip;
            return true;
        }

        private static bool Clear(DesignPackLighthouseScene scene, DesignPackMap map, List<Vector2[]> roads, Vector2 point)
        {
            const float pathBufferSquared = 1.78f * 1.78f;
            const float nodeBufferSquared = 2.16f * 2.16f;
            if (scene.Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y))) return false;
            Vector2 world = map.Origin + point;
            foreach (var node in map.Nodes)
                if ((node.Position - world).sqrMagnitude < nodeBufferSquared ||
                    (node.ApproachPosition - world).sqrMagnitude < nodeBufferSquared) return false;

            foreach (var road in roads)
                for (int i = 1; i < road.Length; i++)
                {
                    Vector2 start = road[i - 1];
                    Vector2 run = road[i] - start;
                    float t = Mathf.Clamp01(Vector2.Dot(point - start, run) / Mathf.Max(.001f, run.sqrMagnitude));
                    if ((start + run * t - point).sqrMagnitude < pathBufferSquared) return false;
                }

            return true;
        }
    }
}

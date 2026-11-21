using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackTwinSealCauseway
    {
        private const string Art = "MapDesignAdditions/";
        private const int DeckOrder = -29914;

        internal static void Attach(Transform root, CoastalWorldLayout layout, Material lit)
        {
            var host = new GameObject("Sea wall and raised causeway between the two Seal courts").transform;
            host.SetParent(root, false);
            AddBank(host, lit, "Tide court", new Rect(68.64f, 45.77f, 2.74f, 1.63f),
                new Vector2(69.15f, 48.12f), new Color(.74f, .88f, .95f));
            AddBank(host, lit, "Crystal court", new Rect(85.77f, 52.44f, 3.21f, 1.60f),
                new Vector2(88.31f, 52.28f), new Color(.86f, .81f, .96f));

            var bridge = new GameObject("Raised Twin Seal causeway");
            bridge.transform.SetParent(host, false);
            DesignPackWorldBuilder.PlaceArt(bridge.transform, "Dressed masonry causeway on four sea piers",
                Art + "TwinSealCausewayV1", new Rect(70.45f, 40.84f, 16.25f, 14.78f), lit, DeckOrder);
            DesignPackLighthouseScene.PointLight(bridge.transform, "Restored Tide Seal on the western abutment",
                new Vector2(70.2f, 47.23f), new Color(.48f, .84f, 1f), 3.1f, .19f);
            DesignPackLighthouseScene.PointLight(bridge.transform, "Restored Crystal Seal on the eastern abutment",
                new Vector2(86.72f, 54.25f), new Color(.71f, .53f, 1f), 3.25f, .18f);

            const string id = DesignPackRuinsGeometry.TwinSealCrossingGate;
            var closed = new GameObject("FieldBarrier-" + id);
            closed.transform.SetParent(host, false);
            FillClosedChannel(closed.transform);
            bridge.SetActive(false);
            layout.RegisterField(id, closed, null, bridge);
            layout.AddLandmark(id, (Vector2)root.position + new Vector2(78.05f, 50.15f));
        }

        private static void AddBank(Transform host, Material lit, string name,
            Rect landing, Vector2 marker, Color tint)
        {
            var stone = DesignPackWorldBuilder.PlaceArt(host, name + " recessed landing", Art + "TidewindCacheTerraceV1",
                landing, lit, DeckOrder - 1);
            stone.color = tint;
            var sign = DesignPackWorldBuilder.PlaceArt(host, name + " monumental causeway pier", Art + "FerryMooringPierV1",
                new Rect(marker.x - .60f, marker.y, 1.20f, 3.4f), lit, Mathf.RoundToInt(-(host.position.y + marker.y) * 100f));
            sign.color = tint;
            DesignPackWorldBuilder.Box(host, "Foundation-" + name + " causeway pier", marker + Vector2.up * .22f,
                new Vector2(.88f, .43f));
        }

        private static void FillClosedChannel(Transform parent)
        {
            // Keep the channel wet and close the solid tilemap's gap while the causeway is still sealed.
            RectInt cells = DesignPackRuinsGeometry.TwinSealCrossingTiles;
            for (int x = cells.xMin; x < cells.xMax; x++)
            {
                int bottom = cells.yMax;
                int top = cells.yMin;
                for (int y = cells.yMin; y < cells.yMax; y++)
                {
                    if (!DesignPackRuinsGeometry.TwinSealDeckCell(new Vector2Int(x, y))) continue;
                    bottom = Mathf.Min(bottom, y);
                    top = y + 1;
                }
                if (bottom < top)
                    DesignPackWorldBuilder.Box(parent, "Closed channel below the raised deck", new Vector2(x + .5f, (bottom + top) * .5f),
                        new Vector2(1f, top - bottom));
            }
        }
    }
}

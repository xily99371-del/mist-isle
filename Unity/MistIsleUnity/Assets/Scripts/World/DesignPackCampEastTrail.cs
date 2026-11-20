using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackCampEastTrail
    {
        private static readonly Vector2 GateFoot = new Vector2(59.20f, 22.95f);
        private const float GateWidth = 4.68f;
        private const float GateHeight = 3.86f;

        internal static void Attach(Transform map, Material spriteMaterial)
        {
            Transform collision = map.Find("Collision");
            var gate = new GameObject("Camp east trail threshold").transform;
            gate.SetParent(map, false);
            DesignPackWorldBuilder.PlaceArt(gate, "Blue pennant waygate",
                "MapDesignAdditions/CampEastTrailGateV1",
                new Rect(GateFoot.x - GateWidth * .5f, GateFoot.y, GateWidth, GateHeight),
                spriteMaterial, Mathf.RoundToInt(-(GateFoot.y + map.position.y) * 100f));

            // The two post feet are solid. Both the opening and the eastbound guide lane stay clear.
            var westFoot = GateFoot + new Vector2(-1.74f, .23f);
            var eastFoot = GateFoot + new Vector2(1.63f, .24f);
            DesignPackWorldBuilder.Box(collision, "East trail waygate west foot", westFoot, new Vector2(.47f, .36f));
            DesignPackWorldBuilder.Box(collision, "East trail waygate east foot", eastFoot, new Vector2(.48f, .36f));

            var exit = DesignPackCatalog.GetExit("camp-0", "coast-0");
            var sign = map.Find("Triggers/" + exit.Id + "_Signpost");
            if (sign != null)
            {
                sign.localPosition += new Vector3(-5.5f, .45f, 0f);
                var renderer = sign.GetComponent<SpriteRenderer>();
                renderer.sortingOrder = Mathf.RoundToInt(-sign.position.y * 100f);
            }
            var lamp = new Vector2(57.45f, 26.75f);
            Place(gate, spriteMaterial, "Lamp marking the east trail", "Environment/Lantern", lamp, 1.72f);
            DesignPackLighthouseScene.PointLight(gate, "Warm light of the east trail",
                lamp + Vector2.up * 1.15f, new Color(1f, .79f, .52f), 2.85f, .22f);
            Place(gate, spriteMaterial, "Low flowers beside the east trail", "Environment/FlowerWhite",
                eastFoot + new Vector2(.59f, -.13f), .66f);
            Place(gate, spriteMaterial, "Blue flowers beside the east trail", "Environment/FlowerBlue",
                westFoot + new Vector2(-.63f, -.21f), .76f);
        }

        private static void Place(Transform parent, Material material, string name, string key, Vector2 foot, float height)
            => DesignPackWorldBuilder.Prop(parent, name, Resources.Load<Sprite>("Art/" + key), foot, height, material);
    }
}

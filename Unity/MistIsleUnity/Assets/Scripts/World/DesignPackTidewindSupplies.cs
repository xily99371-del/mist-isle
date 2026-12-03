using System;
using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackTidewindSupplies
    {
        internal const string Kind = "tidewind-supplies";
        internal const string Station = "M01_LEEWARD_SUPPLY_POST";
        internal const string DewSite = "M01_LEEWARD_DEW";
        internal const float TriggerRadius = .52f;
        internal static readonly Vector2 Approach = new Vector2(58.55f, 20.25f);
        internal static readonly Vector2 DewPosition = new Vector2(62.45f, 16.45f);
        internal static readonly Vector2[] ApproachRoute = {
            new Vector2(51f, 28f), new Vector2(56f, 28f), new Vector2(57f, 23f),
            new Vector2(57f, 20.25f), Approach
        };

        internal static void Attach(Transform mapRoot, CoastalWorldLayout world, Material lit, Action<string, string> interact)
        {
            Transform props = mapRoot.Find("PropsBack");
            Place(props, "巡路补给木牌", "Environment/Signpost", new Vector2(58.19f, 21.30f), 1.22f, lit);
            Vector2 crate = new Vector2(58.84f, 21.68f);
            Place(props, "巡路样本箱", "Environment/Crate", crate, .86f, lit);
            var foot = DesignPackWorldBuilder.Box(mapRoot.Find("Collision"), "Foundation-巡路样本箱",
                crate + Vector2.up * .17f, new Vector2(.57f, .43f));
            var station = DesignPackWorldBuilder.Interaction(mapRoot.Find("Triggers"), world, Kind, Station,
                "查看背风坡巡路补给牌", Approach, TriggerRadius, interact);
            station.RegisterInteractionBody(foot);
        }

        private static void Place(Transform props, string title, string resource, Vector2 point, float height, Material lit)
        {
            var sprite = Resources.Load<Sprite>("Art/" + resource);
            if (sprite == null) throw new InvalidOperationException("Missing Tidewind supply art: " + resource);
            DesignPackWorldBuilder.Prop(props, title, sprite, point, height, lit);
        }
    }
}

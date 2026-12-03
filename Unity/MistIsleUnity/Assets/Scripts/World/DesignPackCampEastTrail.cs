using System;
using UnityEngine;

namespace MistIsle.World
{
    internal sealed class DesignPackCampEastTrail : MonoBehaviour
    {
        private static readonly Vector2 NearFoot = new Vector2(58.27f, 22.55f);
        private static readonly Vector2 FarFoot = new Vector2(59.72f, 26.10f);
        private static readonly Rect NearPostArt = new Rect(57.697118f, 22.37f, 1.090144f, 3.86f);
        private static readonly Rect FarPostArt = new Rect(59.322105f, 25.92f, .862967f, 3.24f);
        private static readonly Rect BannerBeamArt = new Rect(57.987396f, 25.102395f, 2.351947f, 3.594931f);
        private const float BannerBeamAngle = 5.647681f;
        private static readonly Vector2[] EastLane = {
            new Vector2(45.90f, 24.35f), new Vector2(48.25f, 24.52f), new Vector2(52.10f, 24.18f),
            new Vector2(56.25f, 24.20f), new Vector2(60.40f, 24.10f), new Vector2(64.20f, 24.15f)
        };
        private static readonly Vector2[] YardTurn = {
            new Vector2(52.65f, 28.75f), new Vector2(53.99f, 27.41f),
            new Vector2(54.80f, 25.60f), new Vector2(56.25f, 24.20f)
        };
        private SpriteRenderer nearPost;
        private Transform traveler;
        private Func<bool> canFade;

        internal static void Attach(Transform map, Material spriteMaterial)
        {
            var gate = new GameObject("Camp east trail threshold").AddComponent<DesignPackCampEastTrail>();
            gate.transform.SetParent(map, false);
            gate.Build(map, spriteMaterial);
        }

        private void Build(Transform map, Material spriteMaterial)
        {
            int SortAt(float y) => Mathf.RoundToInt(-(y + map.position.y) * 100f);
            DesignPackWorldBuilder.PlaceArt(transform, "East gate far post", "MapDesignAdditions/CampEastTrailFarPostV1",
                FarPostArt, spriteMaterial, SortAt(FarFoot.y));
            // Rotate through both rope crossings and sort the beam at the threshold midpoint.
            var banner = DesignPackWorldBuilder.PlaceArt(transform, "East gate blue banner beam", "MapDesignAdditions/CampEastTrailBannerBeamV1",
                BannerBeamArt, spriteMaterial, SortAt((NearFoot.y + FarFoot.y) * .5f));
            banner.transform.localRotation = Quaternion.Euler(0f, 0f, BannerBeamAngle);
            nearPost = DesignPackWorldBuilder.PlaceArt(transform, "East gate near post", "MapDesignAdditions/CampEastTrailNearPostV1",
                NearPostArt, spriteMaterial, SortAt(NearFoot.y));

            Transform collision = map.Find("Collision");
            DesignPackWorldBuilder.Box(collision, "Foundation-East trail waygate near foot", NearFoot, new Vector2(.47f, .36f));
            DesignPackWorldBuilder.Box(collision, "Foundation-East trail waygate far foot", FarFoot, new Vector2(.48f, .36f));

            var exit = DesignPackCatalog.GetExit("camp-0", "coast-0");
            var sign = map.Find("Triggers/" + exit.Id + "_Signpost");
            if (sign != null)
            {
                sign.localPosition += new Vector3(-5.5f, .45f, 0f);
                var renderer = sign.GetComponent<SpriteRenderer>();
                renderer.sortingOrder = Mathf.RoundToInt(-sign.position.y * 100f);
            }
            var lamp = new Vector2(57.45f, 26.75f);
            Place(transform, spriteMaterial, "Lamp marking the east trail", "Environment/Lantern", lamp, 1.72f);
            DesignPackLighthouseScene.PointLight(transform, "Warm light of the east trail",
                lamp + Vector2.up * 1.15f, new Color(1f, .79f, .52f), 2.85f, .22f);
            Place(transform, spriteMaterial, "Low flowers beside the east trail", "Environment/FlowerWhite",
                FarFoot + new Vector2(.59f, -.13f), .66f);
            Place(transform, spriteMaterial, "Blue flowers beside the east trail", "Environment/FlowerBlue",
                NearFoot + new Vector2(-.63f, -.21f), .76f);
        }

        internal void WatchTraveler(Transform player, Func<bool> isExploringCamp)
        {
            traveler = player;
            canFade = isExploringCamp;
        }

        private void LateUpdate()
        {
            if (nearPost == null) return;
            float alpha = 1f;
            if (traveler != null && canFade?.Invoke() == true)
            {
                Vector2 feet = transform.InverseTransformPoint(traveler.position);
                float overlap = Mathf.InverseLerp(.84f, .32f, Mathf.Abs(feet.x - NearFoot.x));
                float behind = Mathf.InverseLerp(22.89f, 23.35f, feet.y) * Mathf.InverseLerp(26.45f, 25.38f, feet.y);
                alpha = Mathf.Lerp(1f, .30f, overlap * behind);
            }
            Color color = nearPost.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            nearPost.color = color;
        }

        internal static float SandWeight(Vector2 point, float oldWeight)
        {
            float coverage = Mathf.InverseLerp(45.25f, 48.1f, point.x)
                * Mathf.InverseLerp(21.2f, 22.8f, point.y) * Mathf.InverseLerp(29f, 27.2f, point.y);
            if (coverage <= 0f) return oldWeight;
            float road = PathCover(point, EastLane, 1.02f, 1.72f);
            float yard = PathCover(point, YardTurn, .69f, 1.14f);
            return Mathf.Lerp(oldWeight, Mathf.Max(road, yard), coverage);
        }

        private static float PathCover(Vector2 point, Vector2[] route, float center, float edge)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < route.Length; i++)
            {
                Vector2 from = route[i - 1];
                Vector2 span = route[i] - from;
                float along = Mathf.Clamp01(Vector2.Dot(point - from, span) / span.sqrMagnitude);
                nearest = Mathf.Min(nearest, (point - from - span * along).sqrMagnitude);
            }
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(center, edge, Mathf.Sqrt(nearest)));
        }

        private static void Place(Transform parent, Material material, string name, string key, Vector2 foot, float height)
            => DesignPackWorldBuilder.Prop(parent, name, Resources.Load<Sprite>("Art/" + key), foot, height, material);
    }
}

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    internal sealed class WorldWaypointMarker : MonoBehaviour
    {
        private static readonly Color Amber = new Color(1f, .7f, .31f);
        private static readonly Color Aqua = new Color(.3f, .94f, 1f);
        private static readonly Color DormantCrystal = new Color(.51f, .53f, .55f);
        private const float PulseDuration = .85f;

        private SpriteRenderer crystal;
        private Light2D wardLight;
        private Color lightColor;
        private float phase;
        private float pulseStart = float.NegativeInfinity;

        internal string WaypointId { get; private set; }

        internal static WorldWaypointMarker Attach(Transform mapRoot, WorldWaypoint waypoint, Material spriteMaterial)
        {
            var host = new GameObject(waypoint.Id + " marker");
            host.transform.SetParent(mapRoot, false);
            host.transform.localPosition = waypoint.LocalPosition;
            var marker = host.AddComponent<WorldWaypointMarker>();
            marker.WaypointId = waypoint.Id;
            marker.Build(waypoint.RegionIndex, spriteMaterial);
            marker.SetRegistered(false);
            return marker;
        }

        private void Build(int region, Material material)
        {
            // Sort every part from the same footing so the traveler occludes the entire marker.
            int order = Mathf.RoundToInt(-transform.position.y * 100f);
            Place("Inlaid seal footing", "MapDesignAdditions/IslandSealPlatform", new Vector2(0f, -.37f), 1.66f, order, material);
            Vector2 crystalFoot = new Vector2(0f, .38f);
            switch (region)
            {
                case 0:
                case 1:
                    bool eastBank = region == 1;
                    float side = eastBank ? 1f : -1f;
                    var timber = Place("Trail lantern", "Environment/Lantern", new Vector2(side * .29f, .51f), 2.14f, order + 1, material);
                    if (timber != null) timber.flipX = eastBank;
                    crystalFoot.x = -side * .29f;
                    break;
                case 2:
                    Place("Weathered grove arch", "MapDesignAdditions/StoneArch", new Vector2(0f, .42f), 1.93f, order + 1, material);
                    break;
                case 3:
                    Place("Tidal stone column", "MapDesignAdditions/IslandStoneColumnV1", new Vector2(-.34f, .49f), 2.72f, order + 1, material);
                    crystalFoot.x = .24f;
                    break;
                case 4:
                    Place("Lighthouse trail arch", "MapDesignAdditions/LighthouseCloisterArchV1", new Vector2(0f, .46f), 2.48f, order + 1, material);
                    break;
            }

            crystal = Place("Ward crystal", "MapDesignAdditions/CrystalClusterV1", crystalFoot, .93f, order + 2, material);
            lightColor = region < 2 ? Amber : Aqua;
            wardLight = DesignPackLighthouseScene.PointLight(transform, "Registered ward light", crystalFoot + Vector2.up * .48f,
                lightColor, 2.42f, .4f);
            phase = region * .94f;
        }

        private SpriteRenderer Place(string name, string key, Vector2 foot, float height, int order, Material material)
        {
            Sprite sprite = Resources.Load<Sprite>("Art/" + key);
            var art = DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, material);
            if (art == null) return null;
            var renderer = art.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        internal void SetRegistered(bool registered, bool pulse = false)
        {
            if (!registered) pulseStart = float.NegativeInfinity;
            else if (pulse) pulseStart = Time.unscaledTime;
            wardLight.enabled = registered;
            if (crystal != null)
                crystal.color = registered ? Color.Lerp(Color.white, lightColor, .23f) : DormantCrystal;
            enabled = registered;
            if (registered) UpdateLight();
        }

        private void Update() => UpdateLight();

        private void UpdateLight()
        {
            float time = Time.unscaledTime;
            float pulse = 1f - Mathf.Clamp01((time - pulseStart) / PulseDuration);
            float breath = Mathf.Sin(time * 1.8f + phase) * .034f;
            wardLight.intensity = .40f + breath + .28f * pulse * pulse;
            wardLight.pointLightOuterRadius = 2.42f + .35f * pulse;
        }
    }
}

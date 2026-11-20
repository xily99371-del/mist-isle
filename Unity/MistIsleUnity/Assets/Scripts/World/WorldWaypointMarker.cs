using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    internal sealed class WorldWaypointMarker : MonoBehaviour
    {
        private static readonly Color DormantCrystal = new Color(.51f, .53f, .55f);
        private const string Art = "MapDesignAdditions/";
        private const string MonumentArt = Art + "WayfinderMonumentV1";
        private const string TerraceArt = Art + "WayfinderPlinthV1";
        private const float MonumentFoot = .09f;
        private const int GroundOrder = -29828;
        private const float PulseDuration = .85f;

        private SpriteRenderer crystal;
        private Light2D wardLight;
        private Color lightColor;
        private float glowRadius;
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
            var style = region switch
            {
                0 => (Height: 4.48f, Width: 4.30f, Stone: new Color(.96f, .89f, .76f), Light: new Color(1f, .69f, .32f)),
                1 => (Height: 4.92f, Width: 5.06f, Stone: new Color(.86f, .91f, .83f), Light: new Color(.65f, .93f, .83f)),
                2 => (Height: 5.35f, Width: 5.23f, Stone: new Color(.79f, .87f, .69f), Light: new Color(.66f, 1f, .47f)),
                3 => (Height: 4.63f, Width: 3.90f, Stone: new Color(.78f, .86f, .96f), Light: new Color(.32f, .82f, 1f)),
                _ => (Height: 4.65f, Width: 3.84f, Stone: new Color(.90f, .86f, .97f), Light: new Color(.76f, .73f, 1f))
            };

            // The traveler stands on the walkable terrace. The tall monument sorts from its original solid foot.
            float depth = style.Width / 2.42f;
            var terrace = new Rect(-style.Width * .5f, .45f - depth, style.Width, depth);
            var steps = DesignPackWorldBuilder.PlaceArt(transform, "Terraced footing with a clear arrival stair", TerraceArt,
                terrace, material, GroundOrder);
            steps.color = style.Stone;

            int order = Mathf.RoundToInt(-transform.position.y * 100f);
            var tower = Place("Wayfinder stonework", MonumentArt, new Vector2(0f, MonumentFoot), style.Height, order, material);
            if (tower != null) tower.color = style.Stone;
            // The ward crystal sits inside the narrow alcove painted in the monument art.
            var alcove = new Rect(style.Height * -.039f, MonumentFoot + style.Height * .598f, style.Height * .070f, style.Height * .118f);
            crystal = DesignPackWorldBuilder.PlaceArt(transform, "Ward crystal", Art + "CrystalClusterV1",
                alcove, material, order + 1);
            lightColor = style.Light;
            glowRadius = 3.7f + (style.Height - 4.48f) * .48f;
            wardLight = DesignPackLighthouseScene.PointLight(transform, "Registered ward light", alcove.center,
                lightColor, glowRadius, .46f);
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
                crystal.color = registered ? Color.Lerp(Color.white, lightColor, .33f) : DormantCrystal;
            enabled = registered;
            if (registered) UpdateLight();
        }

        private void Update() => UpdateLight();

        private void UpdateLight()
        {
            float time = Time.unscaledTime;
            float pulse = 1f - Mathf.Clamp01((time - pulseStart) / PulseDuration);
            float breath = Mathf.Sin(time * 1.8f + phase) * .034f;
            wardLight.intensity = .46f + breath + .32f * pulse * pulse;
            wardLight.pointLightOuterRadius = glowRadius + .49f * pulse;
        }
    }
}

using MistIsle.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    /// <summary>The existing harvest visual owns its light, so collection and saved cooldowns toggle both.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackForestSporeCluster : MonoBehaviour
    {
        public const string ResourceId = "M02_LOOKOUT_SPORES";
        public const string SpriteKey = "MapDesignAdditions/ForestSporeClusterV1";
        public const float VisibleHeight = .82f;
        private const float GlowIntensity = .14f;
        private Light2D glow;

        internal static void Attach(GameObject visual, Vector2 worldFoot)
        {
            if (visual == null || visual.GetComponent<DesignPackForestSporeCluster>() != null) return;
            var cluster = visual.AddComponent<DesignPackForestSporeCluster>();
            cluster.Configure(worldFoot);
        }

        private void Configure(Vector2 worldFoot)
        {
            var renderer = GetComponent<SpriteRenderer>();
            Rect visible = ActorVisualSizing.GetVisibleLocalBounds(renderer.sprite);
            float scale = VisibleHeight / Mathf.Max(.01f, visible.height);
            transform.localScale = Vector3.one * scale;
            transform.position = new Vector3(worldFoot.x - visible.center.x * scale,
                worldFoot.y - visible.yMin * scale, transform.position.z);

            var lamp = new GameObject("Spore cap cyan light", typeof(Light2D));
            lamp.transform.SetParent(transform, false);
            // The high-resolution sprite is scaled down. Keep the light's radii in world units.
            lamp.transform.localScale = Vector3.one / Mathf.Max(.0001f, transform.lossyScale.x);
            lamp.transform.position = new Vector3(worldFoot.x, worldFoot.y + .46f, transform.position.z);
            glow = lamp.GetComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.pointLightInnerRadius = .12f;
            glow.pointLightOuterRadius = 1.55f;
            glow.color = new Color(.40f, .83f, 1f);
            glow.intensity = GlowIntensity;
        }

        private void OnEnable()
        {
            if (glow != null) { glow.enabled = true; glow.intensity = GlowIntensity; }
        }

        private void Update()
        {
            if (glow != null) glow.intensity = GlowIntensity + Mathf.Sin(Time.time * 1.4f) * .012f;
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    [ExecuteAlways]
    internal sealed class DesignPackForestReturnReveal : MonoBehaviour
    {
        internal static readonly Vector2 StairsFocus = new Vector2(83f, 43.10f);
        internal static readonly Vector2 TrailFocus = new Vector2(85.9f, 36.50f);
        internal static readonly Vector2 SpringFocus = new Vector2(81.15f, 26.80f);
        private static readonly Color UnlitGlass = new Color(.58f, .65f, .66f);
        private const float Lead = .38f;
        private const float RetreatSeconds = 1.18f;
        private const float LampFade = .30f;
        private const float EndSeconds = 2.48f;

        private SpriteRenderer retreatingRoots;
        private (SpriteRenderer fixture, Light2D light, float strength, float lightsAt)[] lanterns;
        private Material retreatMaterial;
        private float startedAt;
        private bool playing;

        internal void Configure(SpriteRenderer roots,
            (SpriteRenderer fixture, Light2D light, float strength, float lightsAt)[] trailLanterns)
        {
            retreatingRoots = roots;
            lanterns = trailLanterns;
            retreatingRoots.gameObject.SetActive(false);
            ApplyLanterns(isActiveAndEnabled ? EndSeconds : 0f);
        }

        internal void Play()
        {
            if (!isActiveAndEnabled || playing) return;
            if (retreatMaterial == null)
                retreatMaterial = DesignPackRootBridgeReveal.CreateGrowthMaterial(retreatingRoots.sprite, "Forest roots releasing the stair");
            if (retreatMaterial == null) return;
            retreatMaterial.SetFloat(DesignPackRootBridgeReveal.GrowthId, 1f);
            retreatingRoots.sharedMaterial = retreatMaterial;
            retreatingRoots.gameObject.SetActive(true);
            startedAt = Time.unscaledTime;
            playing = true;
            ApplyLanterns(0f);
        }

        private void Update()
        {
            if (!playing) return;
            float elapsed = Time.unscaledTime - startedAt;
            if (elapsed >= EndSeconds) { Finish(); return; }
            float retreat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - Lead) / RetreatSeconds));
            retreatMaterial.SetFloat(DesignPackRootBridgeReveal.GrowthId, 1f - retreat);
            if (retreat >= 1f) retreatingRoots.gameObject.SetActive(false);
            ApplyLanterns(elapsed);
        }

        private void ApplyLanterns(float elapsed)
        {
            foreach (var (fixture, light, strength, lightsAt) in lanterns)
            {
                if (fixture == null || light == null) continue;
                float flame = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - lightsAt) / LampFade));
                fixture.color = Color.Lerp(UnlitGlass, Color.white, flame);
                light.enabled = flame > 0f;
                light.intensity = strength * flame;
            }
        }

        internal void Finish()
        {
            if (!playing) return;
            playing = false;
            if (retreatingRoots != null) retreatingRoots.gameObject.SetActive(false);
            ApplyLanterns(isActiveAndEnabled ? EndSeconds : 0f);
        }

        private void OnEnable()
        {
            if (lanterns != null) ApplyLanterns(EndSeconds);
        }

        private void OnDisable()
        {
            if (playing) Finish();
            else if (lanterns != null) ApplyLanterns(0f);
        }

        private void OnDestroy()
        {
            if (retreatMaterial == null) return;
            if (Application.isPlaying) Destroy(retreatMaterial);
            else DestroyImmediate(retreatMaterial);
        }
    }
}

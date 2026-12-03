using UnityEngine;

namespace MistIsle.World
{
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class DesignPackRootBridgeReveal : MonoBehaviour
    {
        private const float CameraLead = .38f;
        private const float GrowthDuration = 1.30f;
        internal static readonly int GrowthId = Shader.PropertyToID("_BridgeGrowth");
        private static readonly int FrameId = Shader.PropertyToID("_BridgeFrame");

        private SpriteRenderer bridge;
        private Material ordinaryMaterial;
        private Material growingMaterial;
        private float startedAt;
        private bool playing;

        internal Vector2 Center => bridge.bounds.center;

        private void Awake() => bridge = GetComponent<SpriteRenderer>();

        internal void Play()
        {
            if (playing) return;
            if (growingMaterial == null) growingMaterial = CreateGrowthMaterial(bridge.sprite, "First growth of the root bridge");
            if (growingMaterial == null) return;

            ordinaryMaterial = bridge.sharedMaterial;
            growingMaterial.SetFloat(GrowthId, 0f);
            bridge.sharedMaterial = growingMaterial;
            startedAt = Time.unscaledTime;
            playing = true;
        }

        internal static Material CreateGrowthMaterial(Sprite sprite, string name)
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RootBridgeGrowth");
            if (shader == null) return null;
            var material = new Material(shader) { name = name };
            Rect frame = sprite.rect;
            var texture = sprite.texture;
            material.SetVector(FrameId, new Vector4(frame.x / texture.width, frame.y / texture.height,
                texture.width / frame.width, texture.height / frame.height));
            return material;
        }

        private void Update()
        {
            if (!playing) return;
            float progress = (Time.unscaledTime - startedAt - CameraLead) / GrowthDuration;
            if (progress >= 1f) Finish();
            else growingMaterial.SetFloat(GrowthId, Mathf.SmoothStep(0f, 1f, progress));
        }

        internal void Finish()
        {
            if (!playing) return;
            bridge.sharedMaterial = ordinaryMaterial;
            ordinaryMaterial = null;
            playing = false;
        }

        private void OnDisable() => Finish();

        private void OnDestroy()
        {
            if (growingMaterial == null) return;
            if (Application.isPlaying) Destroy(growingMaterial);
            else DestroyImmediate(growingMaterial);
        }
    }
}

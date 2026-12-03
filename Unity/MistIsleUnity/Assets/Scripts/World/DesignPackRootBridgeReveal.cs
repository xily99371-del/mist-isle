using UnityEngine;

namespace MistIsle.World
{
    [RequireComponent(typeof(SpriteRenderer))]
    internal sealed class DesignPackRootBridgeReveal : MonoBehaviour
    {
        private const float CameraLead = .38f;
        private const float GrowthDuration = 1.30f;
        private static readonly int GrowthId = Shader.PropertyToID("_BridgeGrowth");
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
            if (growingMaterial == null)
            {
                var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RootBridgeGrowth");
                if (shader == null) return;
                growingMaterial = new Material(shader) { name = "First growth of the root bridge" };
                Rect frame = bridge.sprite.rect;
                var texture = bridge.sprite.texture;
                growingMaterial.SetVector(FrameId, new Vector4(frame.x / texture.width, frame.y / texture.height,
                    texture.width / frame.width, texture.height / frame.height));
            }

            ordinaryMaterial = bridge.sharedMaterial;
            growingMaterial.SetFloat(GrowthId, 0f);
            bridge.sharedMaterial = growingMaterial;
            startedAt = Time.unscaledTime;
            playing = true;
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

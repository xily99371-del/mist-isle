using System.Collections.Generic;
using MistIsle.Player;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>One unlit stone hearth and a genuine silhouette-changing fire loop; lighting remains atmosphere-owned.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackCampfireFlame : MonoBehaviour
    {
        public const string HearthKey = "MapDesignAdditions/CampfireHearthV1";
        public const string FrameKeyPrefix = "MapDesignAdditions/CampfireFlameV1_";
        public const float HearthVisibleWidth = 2.65f;
        public const float ReferenceFlameHeight = 1.75f;
        public const float FramesPerSecond = 7.5f;
        private static readonly int[] Loop = { 0, 1, 2, 1 };
        private readonly Sprite[] frames = new Sprite[3];
        private readonly Vector3[] framePositions = new Vector3[3];
        private float elapsed;
        private Material flameMaterial;
        public SpriteRenderer HearthRenderer { get; private set; }
        public SpriteRenderer FlameRenderer { get; private set; }
        public int FrameIndex { get; private set; }
        public IReadOnlyList<Sprite> Frames => frames;

        internal static GameObject TryCreate(Transform parent, string name, Vector2 localFoot, Material material)
        {
            var hearth = Resources.Load<Sprite>("Art/" + HearthKey);
            var loaded = new Sprite[3];
            for (int i = 0; i < loaded.Length; i++)
                loaded[i] = Resources.Load<Sprite>("Art/" + FrameKeyPrefix + i.ToString("00"));
            // Keep the complete original hearth as the visual fallback during incomplete imports.
            if (hearth == null || loaded[0] == null || loaded[1] == null || loaded[2] == null) return null;

            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.transform.localPosition = localFoot;
            var fire = host.AddComponent<DesignPackCampfireFlame>();
            fire.Configure(hearth, loaded, material);
            return host;
        }

        private void Configure(Sprite hearth, Sprite[] loaded, Material material)
        {
            int order = Mathf.RoundToInt(-transform.position.y * 100f);
            HearthRenderer = Renderer("Unlit stone ring and logs", hearth, material, order);
            Rect stoneBounds = ActorVisualSizing.GetVisibleLocalBounds(hearth);
            float stoneScale = HearthVisibleWidth / Mathf.Max(.01f, stoneBounds.width);
            HearthRenderer.transform.localScale = Vector3.one * stoneScale;
            HearthRenderer.transform.localPosition = new Vector3(-stoneBounds.center.x, -stoneBounds.yMin) * stoneScale;

            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/AtmosphereFX");
            if (shader != null)
                flameMaterial = new Material(shader) { name = "Campfire flame color; atmosphere supplies its only light" };
            FlameRenderer = Renderer("Animated flame tongues", loaded[0], flameMaterial != null ? flameMaterial : material, order + 1);
            Rect reference = ActorVisualSizing.GetVisibleLocalBounds(loaded[0]);
            // All frames share one scale. Their authored height changes remain visible rather than being normalized away.
            float flameScale = ReferenceFlameHeight / Mathf.Max(.01f, reference.height);
            FlameRenderer.transform.localScale = Vector3.one * flameScale;
            for (int i = 0; i < loaded.Length; i++)
            {
                frames[i] = loaded[i];
                Rect visible = ActorVisualSizing.GetVisibleLocalBounds(loaded[i]);
                // Lock the real alpha base to the same log bed despite different transparent margins.
                framePositions[i] = new Vector3(-visible.center.x * flameScale, .48f - visible.yMin * flameScale, 0f);
            }
            SetFrame(0);
        }

        private SpriteRenderer Renderer(string name, Sprite sprite, Material material, int order)
        {
            var child = new GameObject(name, typeof(SpriteRenderer));
            child.transform.SetParent(transform, false);
            var renderer = child.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (material != null) renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void Update()
        {
            if (FlameRenderer == null) return;
            elapsed = Mathf.Repeat(elapsed + Time.deltaTime, Loop.Length / FramesPerSecond);
            SetFrame(Loop[Mathf.FloorToInt(elapsed * FramesPerSecond) % Loop.Length]);
        }

        private void SetFrame(int index)
        {
            FrameIndex = index;
            FlameRenderer.sprite = frames[index];
            FlameRenderer.transform.localPosition = framePositions[index];
        }

        private void OnDestroy()
        {
            if (flameMaterial == null) return;
            if (Application.isPlaying) Destroy(flameMaterial); else DestroyImmediate(flameMaterial);
        }
    }
}

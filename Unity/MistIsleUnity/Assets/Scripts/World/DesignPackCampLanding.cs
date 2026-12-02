using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Timber landing and tidal shelves around the surveyed M00 spawn.</summary>
    internal sealed class DesignPackCampLanding : MonoBehaviour
    {
        internal static readonly Rect Pier = new Rect(8, 4, 7, 3);
        internal static readonly Rect Finger = new Rect(12, 3, 3, 1);
        internal static readonly Rect Neck = new Rect(9, 7, 3, 2);
        internal static readonly Rect Ramp = new Rect(10, 9, 4, 2);

        internal static class Deck
        {
            internal static bool Contains(Vector2 point)
                => Pier.Contains(point) || Finger.Contains(point) || Neck.Contains(point) || Ramp.Contains(point);
        }

        internal static float WaterDepth(Vector2 point) => ShoreHeight(point.x) - point.y;
        internal static bool IsWater(Vector2 point) => WaterDepth(point) > 0f;

        internal static bool IsWadingCell(Vector2 center)
        {
            bool westernShelf = center.x > 15f && center.x < 21f;
            bool shellShelves = center.x > 50f && center.x < 59f && (center.x < 54f || center.x > 56f);
            float depth = WaterDepth(center);
            return (westernShelf || shellShelves) && !Deck.Contains(center) && depth > 0f && depth <= 1.25f;
        }

        private static float ShoreHeight(float x)
        {
            float shelf = 8f + Mathf.Sin(x * .12f) * 1.6f;
            // Sandy pockets recessed into the stone bank. The shell POI stays on the dry shelf at (55,7).
            shelf += Mathf.Max(0f, 1f - Mathf.Abs(x - 18.5f) / 5f) * 1.65f;
            return Mathf.Lerp(shelf, 5.75f, Mathf.SmoothStep(0f, 1f, (x - 48f) / 6f));
        }

        private readonly List<Object> owned = new List<Object>();

        internal static void Attach(Transform parent, Material material)
        {
            var dock = new GameObject("South landing and tidal berth").AddComponent<DesignPackCampLanding>();
            dock.transform.SetParent(parent, false);
            dock.Build(material);
        }

        private void Build(Material material)
        {
            DesignPackWorldBuilder.PlaceArt(transform, "M00_SPAWN_DOCK_Art", "MapDesignAdditions/CampWharfJoinV1",
                new Rect(8.98f, 6.93f, 5.38f, 4.31f), material, -31487);
            DesignPackWorldBuilder.Edge(transform, "West narrow wharf rail",
                new Vector2(9.06f, 7.1f), new Vector2(9.14f, 8.88f));
            DesignPackWorldBuilder.Edge(transform, "East narrow wharf rail",
                new Vector2(11.94f, 7.1f), new Vector2(11.82f, 8.86f));
            DesignPackWorldBuilder.Edge(transform, "West upper landing rail",
                new Vector2(9.42f, 9.1f), new Vector2(9.68f, 10.75f));
            DesignPackWorldBuilder.Edge(transform, "East upper landing rail",
                new Vector2(14.13f, 9.08f), new Vector2(14.03f, 10.75f));

            var originalDock = Resources.Load<Sprite>("Art/MapDesignAdditions/Dock");
            Rect source = originalDock.rect;
            // Reuse the original pile from the wharf sprite for the seaward supports.
            var pile = Sprite.Create(originalDock.texture, new Rect(source.x + 86, source.y + 2, 18, 80),
                new Vector2(.5f, 0f), originalDock.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            owned.Add(pile);
            BuildTimber();
            foreach (var foot in new[]
            {
                new Vector2(8.15f, 2.92f), new Vector2(9.95f, 3.02f), new Vector2(11.72f, 3.02f),
                new Vector2(12.12f, 2.03f), new Vector2(14.78f, 2.03f), new Vector2(14.82f, 5.56f),
                new Vector2(8.18f, 5.88f), new Vector2(10.12f, 8.02f), new Vector2(13.82f, 8.55f)
            })
            {
                var support = DesignPackWorldBuilder.Prop(transform, "Timber pile beneath the jetty", pile, foot, 1.46f, material);
                support.GetComponent<SpriteRenderer>().sortingOrder = -31515;
            }

            var rail = new Vector2(13.45f, 6.82f);
            Place("Eastern berth rail", "FenceTimber", rail, .83f, material);
            DesignPackWorldBuilder.Box(transform, "Berth rail contact", rail + Vector2.up * .12f, new Vector2(2.3f, .18f));

            Place("Lantern pointing to sea", "Lantern", new Vector2(14.6f, 3.32f), 1.1f, material);
            Place("Harbour berth sign", "Signpost", new Vector2(8.42f, 6.38f), 1.15f, material);
            Place("Arrival skiff", "HarborBoat", new Vector2(16.16f, 2.68f), 3.2f, material).sortingOrder = -31488;
            var barrel = new Vector2(15.03f, 11.08f);
            Place("Landing freight barrel", "Barrel", barrel, .82f, material);
            DesignPackWorldBuilder.Box(transform, "Foundation-Landing freight barrel", barrel + Vector2.up * .18f,
                new Vector2(.46f, .35f));
        }

        private void BuildTimber()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/CoastalComposition");
            var timber = Resources.Load<Sprite>("Art/DesignPack/Tiles/Coastal/Tile_032").texture;
            RenderTimber("Seaward timber crossing", new[] { Pier }, 8, -31500, shader, timber);
            RenderTimber("Seaward finger deck", new[] { Finger }, 9, -31500, shader, timber);
            RenderTimber("Shadowed exposed dock fascia", new[]
            {
                new Rect(8f, 3.67f, 7f, .33f), new Rect(12f, 2.67f, 3f, .33f)
            }, 10, -31502, shader, timber);
        }

        private void RenderTimber(string name, Rect[] sections, int mode, int order, Shader shader, Texture timber)
        {
            var surface = new DesignPackSurfaceMesh();
            foreach (var section in sections) surface.Rect(section, Color.white);
            var mesh = surface.Create(name);
            var material = new Material(shader) { name = name };
            material.SetTexture("_RockTex", timber);
            material.SetFloat("_SurfaceMode", mode);
            owned.Add(mesh);
            owned.Add(material);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private SpriteRenderer Place(string name, string key, Vector2 foot, float height, Material material)
        {
            var sprite = Resources.Load<Sprite>("Art/Environment/" + key);
            return DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, material).GetComponent<SpriteRenderer>();
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
            {
                if (Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
            }
        }
    }
}

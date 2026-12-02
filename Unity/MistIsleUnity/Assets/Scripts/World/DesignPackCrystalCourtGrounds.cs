using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Rock terraces and archival masonry on the east bank of M03.</summary>
    [DisallowMultipleComponent]
    internal sealed class DesignPackCrystalCourtGrounds : MonoBehaviour
    {
        private const string HostName = "Crystal archive canal and east bluff";
        private const string Art = "MapDesignAdditions/";
        private static readonly Color Slate = new Color(.78f, .82f, .99f);
        private readonly List<Object> owned = new List<Object>();
        private Material spriteLit;
        private Tilemap water;
        private Shader masonry;

        internal static void Attach(Transform mapRoot, Material spriteLit)
        {
            if (mapRoot.Find(HostName) != null) return;
            var host = new GameObject(HostName);
            host.transform.SetParent(mapRoot, false);
            var east = host.AddComponent<DesignPackCrystalCourtGrounds>();
            east.spriteLit = spriteLit;
            east.water = mapRoot.Find("Water").GetComponent<Tilemap>();
            east.masonry = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            east.Build();
        }

        private void Build()
        {
            var shade = new DesignPackSurfaceMesh();
            BuildEastBluff(shade);
            BuildArchiveLanding(shade);
            Surface(transform, "Contact shadows along the east bank", shade, 13, -30964);
        }

        private void BuildEastBluff(DesignPackSurfaceMesh shade)
        {
            // Both cliff feet project from the court shore into existing water. Their mossed crowns tuck under dry ground.
            var bankFace = Cliff("Long violet slate escarpment east of the court", new Rect(96.88f, 48.73f, 7.66f, 4.1f),
                new Vector2(100.3f, 51.4f), new Vector2(100.3f, 52.64f), -30963);
            var angledFace = Cliff("Retreating east buttress", new Rect(102.78f, 49.82f, 5.85f, 4.86f),
                new Vector2(106.22f, 51.72f), new Vector2(106.22f, 54.45f), -30962);
            if (angledFace != null) angledFace.flipX = true;
            if (bankFace != null)
                shade.Disc(new Vector2(100.92f, 49.3f), new Vector2(4.95f, .9f), new Color(.12f, .10f, .29f, .56f));
            if (angledFace != null)
                shade.Disc(new Vector2(105.52f, 50.67f), new Vector2(3.8f, .85f), new Color(.13f, .15f, .33f, .48f));

            if (bankFace != null && IsWet(new Vector2(102.1f, 49.58f)))
            {
                var fall = new DesignPackSurfaceMesh();
                fall.Quad(new Vector2(101.45f, 49.11f), new Vector2(102.85f, 49.11f),
                    new Vector2(102.42f, 52.35f), new Vector2(101.72f, 52.35f), new Color(.72f, .81f, 1f, .89f));
                Surface(transform, "Thin spill from the crystal-bearing rocks", fall, 4, -30960);
                var spray = new DesignPackSurfaceMesh();
                spray.Disc(new Vector2(102.16f, 49.12f), new Vector2(1.28f, .57f), new Color(.41f, .81f, .98f, .55f));
                Surface(transform, "Foam beneath the east quarry cascade", spray, 13, -30961);
            }

            Plant("Quartz rooted in the lower east ledge", Art + "CrystalClusterV1", new Vector2(100.45f, 52.94f), 1.92f);
            Plant("Small quartz vein at the edge of the bluff", Art + "CrystalClusterV1", new Vector2(104.73f, 54.58f), 1.21f);
            Plant("Low moss between the ledges", Art + "ForestShrub", new Vector2(103.88f, 53.48f), .86f);
        }

        private void BuildArchiveLanding(DesignPackSurfaceMesh shade)
        {
            // Set the inner edges under the centre landing and keep both outer crowns away from the main stair.
            var stone = new Color(.86f, .84f, .96f);
            ArtProp(transform, "West archive bridgehead masonry", "ArchiveBridgeheadWestV1",
                new Rect(86.40f, 42.89f, 2.72f, 1.92f), stone, -30959);
            ArtProp(transform, "East archive bridgehead masonry", "ArchiveBridgeheadEastV1",
                new Rect(92.99f, 42.82f, 2.80f, 1.99f), stone, -30959);
            shade.Disc(new Vector2(87.68f, 43.13f), new Vector2(1.50f, .51f), new Color(.18f, .13f, .33f, .49f));
            shade.Disc(new Vector2(94.48f, 43.10f), new Vector2(1.55f, .53f), new Color(.18f, .13f, .33f, .49f));
            DesignPackWorldBuilder.Box(transform, "West outer bridgehead coping", new Vector2(87.31f, 44.39f), new Vector2(.92f, .32f));
            DesignPackWorldBuilder.Box(transform, "East outer bridgehead coping", new Vector2(95.07f, 44.39f), new Vector2(.98f, .32f));
            Plant("Archive bank moisture-loving flowers", "Environment/FlowerWhite", new Vector2(95.61f, 44.36f), .52f);
        }

        private SpriteRenderer Cliff(string name, Rect area, Vector2 toe, Vector2 crest, int order)
            => IsWet(toe) && !IsWet(crest) ? ArtProp(transform, name, "CoastalSlateFaceV1", area, Slate, order) : null;

        private bool IsWet(Vector2 point) => water.HasTile(water.WorldToCell(transform.TransformPoint(point)));

        private SpriteRenderer ArtProp(Transform parent, string name, string asset, Rect area, Color tint, int order)
        {
            var renderer = DesignPackWorldBuilder.PlaceArt(parent, name, Art + asset, area, spriteLit, order);
            renderer.color = tint;
            return renderer;
        }

        private void Plant(string name, string asset, Vector2 foot, float height)
        {
            if (IsWet(foot)) return;
            var sprite = Resources.Load<Sprite>("Art/" + asset);
            DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, spriteLit);
        }

        private void Surface(Transform parent, string name, DesignPackSurfaceMesh surface, int mode, int order)
        {
            var material = new Material(masonry) { name = name };
            material.SetFloat("_Mode", mode);
            material.SetTexture("_Stone", Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_026"));
            var mesh = surface.Create(name);
            owned.Add(material);
            owned.Add(mesh);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(parent, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sortingOrder = order;
            renderer.sharedMaterial = material;
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}

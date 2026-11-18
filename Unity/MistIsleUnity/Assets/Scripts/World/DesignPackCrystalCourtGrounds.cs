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
        private static readonly Color WornStone = new Color(.89f, .85f, .98f);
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
            east.Build(mapRoot.GetComponentInChildren<DesignPackRuinsComposition>());
        }

        private void Build(DesignPackRuinsComposition ruins)
        {
            var shade = new DesignPackSurfaceMesh();
            BuildEastBluff(shade);
            BuildArchiveLanding(shade);
            Surface(transform, "Contact shadows along the east bank", shade, 13, -30964);
            var span = ruins?.transform.Find("Powered crystal bridge");
            if (span != null) BuildPoweredSpan(span);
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
            // These two permanent stone shoulders end outside the 89..93 crossing aperture.
            var west = ArtProp(transform, "West archive bridgehead masonry", "CoastalSlateFaceV1",
                new Rect(86.65f, 43.55f, 2.32f, 1.56f), Slate, -30959);
            west.flipX = true;
            ArtProp(transform, "East archive bridgehead masonry", "CoastalSlateFaceV1",
                new Rect(93.03f, 43.55f, 2.48f, 1.65f), Slate, -30959);
            shade.Disc(new Vector2(87.81f, 44.31f), new Vector2(1.42f, .59f), new Color(.18f, .13f, .33f, .55f));
            shade.Disc(new Vector2(94.27f, 44.35f), new Vector2(1.49f, .61f), new Color(.18f, .13f, .33f, .55f));
            Plant("Quartz under the west archive buttress", Art + "CrystalClusterV1", new Vector2(87.65f, 44.04f), 1.22f);
            Plant("Quartz under the east archive buttress", Art + "CrystalClusterV1", new Vector2(94.31f, 44.08f), 1.42f);
            Plant("Archive bank moisture-loving flowers", "Environment/FlowerWhite", new Vector2(95.38f, 44.12f), .63f);

            var path = new DesignPackSurfaceMesh();
            path.Quad(new Vector2(89.86f, 31.63f), new Vector2(92.18f, 31.63f), new Vector2(92.03f, 33.68f),
                new Vector2(90f, 33.58f), new Color(.73f, .72f, .84f));
            Surface(transform, "Worn ashlar at the conduit control", path, 2, -30957);
        }

        private void BuildPoweredSpan(Transform span)
        {
            foreach (Transform child in span)
                if (child.name == "Weathered ruins stairs") child.GetComponent<SpriteRenderer>().enabled = false;

            // Leave a level central span between the two landings instead of a pair of identical full-width stairs.
            ArtProp(span, "Lower approach to the risen conduit bridge", "CampHutStoneStairV1",
                new Rect(89.11f, 45.05f, 3.78f, 1.88f), WornStone, -30947);
            ArtProp(span, "Upper approach to the crystal court", "CampHutStoneStairV1",
                new Rect(89.11f, 50.12f, 3.78f, 1.88f), WornStone, -30947);
            var banks = new DesignPackSurfaceMesh();
            banks.Rect(new Rect(89.10f, 46.41f, .17f, 4.08f), new Color(.69f, .60f, .91f));
            banks.Rect(new Rect(92.75f, 46.41f, .16f, 4.08f), new Color(.69f, .60f, .91f));
            Surface(span, "Deep-set curbs along the level bridge deck", banks, 2, -30947);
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

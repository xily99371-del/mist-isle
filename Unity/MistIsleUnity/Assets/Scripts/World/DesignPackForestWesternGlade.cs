using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Stonework and seasonal growth along the existing west clearing and waterfall path.</summary>
    [DisallowMultipleComponent]
    internal sealed class DesignPackForestWesternGlade : MonoBehaviour
    {
        private const string HostName = "Western glade terrace and overlook";
        private const string Art = "MapDesignAdditions/";
        private static readonly Vector2 Entry = new Vector2(12.58f, 41.28f);
        private static readonly Vector2 Nursery = new Vector2(15.73f, 46.91f);
        private readonly List<Object> owned = new List<Object>();
        private Material spriteLit;
        private Transform solids;
        private GameObject regrowth;

        internal static void Attach(Transform mapRoot, Material spriteLit)
        {
            if (mapRoot.Find(HostName) != null) return;
            var host = new GameObject(HostName);
            host.transform.SetParent(mapRoot, false);
            var clearing = host.AddComponent<DesignPackForestWesternGlade>();
            clearing.spriteLit = spriteLit;
            clearing.solids = mapRoot.Find("Collision");
            clearing.Build(mapRoot);
        }

        private void Build(Transform mapRoot)
        {
            var contacts = new DesignPackSurfaceMesh();
            BuildClearing(contacts);
            BuildLookout(mapRoot, contacts);
            DrawContactShadows(contacts);
            BuildRegrowth();
        }

        private void BuildClearing(DesignPackSurfaceMesh contacts)
        {
            // The stair is open from the south. Its upper slab continues under the cache at (14.4, 45.5).
            Place("Root-bound stone under the seed keeper's terrace", "CoastalSlateFaceV1",
                new Rect(12.4f, 44.33f, 4.18f, 1.19f), -29928, new Color(.7f, .78f, .65f));
            var landing = new DesignPackSurfaceMesh();
            var left = new Vector2(13.52f, 45.24f);
            var middle = new Vector2(14.78f, 45.22f);
            var right = new Vector2(15.76f, 45.38f);
            var backMid = new Vector2(14.89f, 46.16f);
            landing.Quad(left, middle, backMid, new Vector2(13.55f, 45.88f), new Color(.78f, .80f, .64f));
            landing.Quad(middle, right, new Vector2(15.89f, 45.92f), backMid, new Color(.74f, .78f, .62f));
            DrawMasonry("Weathered landing beneath the nursery cache", landing, 2, -29927,
                Resources.Load<Texture2D>("Art/DesignPack/Tiles/Forest/Tile_026"));
            Place("Seed keeper's mossy terrace", "CampHutStoneStairV1",
                new Rect(12.62f, 43.78f, 3.57f, 1.68f), -29926, new Color(.86f, .92f, .77f));
            Shade(contacts, new Vector2(14.38f, 44.16f), new Vector2(2.37f, .82f), .48f);

            if (Prop(transform, "Half-buried nursery arch", Art + "WestGladeBrokenArchV1", Entry, 3.14f) != null)
            {
                // Only the two separate piers are solid. The leafy lintel is overhead.
                ArchPier(contacts, "West nursery arch pier", new Vector2(11.34f, 41.48f));
                ArchPier(contacts, "East nursery arch pier", new Vector2(13.79f, 41.48f));
                BuildArchBanks(contacts);
            }
            if (Prop(transform, "Nursery's original seed bed", Art + "WestGladeSeedBedV1", Nursery, 1.19f) != null)
            {
                Shade(contacts, Nursery + Vector2.up * .16f, new Vector2(1.53f, .54f), .47f);
                Foot("Stone rim of the old nursery bed", Nursery + Vector2.up * .43f, new Vector2(2.32f, .59f));
            }

            // Rock and trunks make an enclosed side room while leaving the cache, the record and the ascent distinct.
            Prop(transform, "Sloping stone under the nursery oak", "Environment/RockLarge", new Vector2(11.13f, 43.12f), 1.32f);
            Prop(transform, "Rubble at the nursery steps", "Environment/RockSmall", new Vector2(12.32f, 43.78f), .79f);
            Prop(transform, "Mossy joint in the terrace shoulder", "Environment/RockSmall", new Vector2(16.25f, 45.43f), .74f);
            Prop(transform, "Mossed bed retaining stone", "Environment/RockLarge", new Vector2(13.57f, 46.87f), .83f);
            Foot("Nursery terrace shoulder", new Vector2(16.29f, 45.63f), new Vector2(.48f, .35f));

            Tree(contacts, "Amber woodland above the west trail", "ForestAmberOak", new Vector2(16.87f, 37.37f), 4.48f);
            Tree(contacts, "Nursery east bank fir", "ForestFir", new Vector2(20.46f, 40.77f), 4.62f);
            Tree(contacts, "Overlapping nursery bank oak", "ForestOak", new Vector2(22.56f, 42.02f), 5.17f);
            Prop(transform, "Green shade below the west stump", Art + "ForestShrub", new Vector2(10.68f, 42.39f), 1.26f);
            Prop(transform, "Fern bed around the fir", Art + "ForestShrub", new Vector2(19.67f, 40.50f), 1.22f);
            Prop(transform, "East woodland root bank", Art + "ForestStump", new Vector2(22.43f, 41.36f), 1.02f);
            Prop(transform, "Lilac ground cover at the stream edge", Art + "ForestMeadowFlowerBankV1", new Vector2(21.40f, 43.82f), .92f);
            Prop(transform, "Fallen stone at the south fork", "Environment/RockSmall", new Vector2(15.94f, 37.52f), .71f);
            Prop(transform, "White bloom on the clearing margin", "Environment/FlowerWhite", new Vector2(18.55f, 41.75f), .74f);
        }

        private void BuildArchBanks(DesignPackSurfaceMesh contacts)
        {
            // Slate ends below the arch plinths, with the roots of the surrounding woods above it.
            var west = new Rect(8.74f, 41.32f, 2.73f, .82f);
            var east = new Rect(13.78f, 41.18f, 3.75f, .86f);
            Place("Nursery arch's west root bank", "CoastalSlateFaceV1", west, FootOrder(west.yMin), new Color(.75f, .82f, .66f));
            Place("Nursery arch's east root bank", "CoastalSlateFaceV1", east, FootOrder(east.yMin), new Color(.78f, .84f, .69f));
            Shade(contacts, new Vector2(10.08f, 41.35f), new Vector2(1.53f, .47f), .46f);
            Shade(contacts, new Vector2(15.47f, 41.25f), new Vector2(2.06f, .49f), .46f);

            Prop(transform, "Low ferns rooted in the west bank", Art + "ForestShrub", new Vector2(9.43f, 41.18f), .88f);
            Prop(transform, "Split rock buried at the west pier", "Environment/RockSmall", new Vector2(10.59f, 41.14f), .65f);
            Prop(transform, "Woodland roots over the east slate", Art + "ForestStump", new Vector2(16.77f, 41.27f), .76f);
            Prop(transform, "Flowers in the joints of the east bank", Art + "ForestMeadowFlowerBankV1", new Vector2(15.19f, 40.98f), .72f);
            Prop(transform, "Fern at the sheltered end of the slate", Art + "ForestShrub", new Vector2(17.60f, 41.08f), .82f);
        }

        private void BuildLookout(Transform mapRoot, DesignPackSurfaceMesh contacts)
        {
            var composition = mapRoot.GetComponentInChildren<DesignPackForestComposition>();
            var platform = composition?.transform.Find("Round stone waterfall overlook")?.GetComponent<SpriteRenderer>();
            // The steps reach the terrace, while the terrace's existing rim covers their last treads.
            if (platform != null) platform.sortingOrder = -29888;

            var breast = DesignPackWorldBuilder.PlaceArt(transform, "Slate supporting the overlook's east rim", Art + "CoastalSlateFaceV1",
                new Rect(23.84f, 54.10f, 3.08f, 1.27f), spriteLit, -29926);
            breast.color = new Color(.78f, .86f, .94f);
            contacts.Disc(new Vector2(25.28f, 54.18f), new Vector2(1.72f, .69f), new Color(.12f, .21f, .24f, .49f));
            contacts.Disc(new Vector2(27.72f, 55.53f), new Vector2(.82f, .51f), new Color(.11f, .22f, .22f, .34f));

            Prop(transform, "Loose stone below the overlook", "Environment/RockSmall", new Vector2(27.6f, 55.46f), .76f);
            Prop(transform, "Moist shelf ground cover", Art + "ForestShrub", new Vector2(28.1f, 56.34f), 1.08f);
            Prop(transform, "Moss on the lower trail shoulder", "Environment/RockSmall", new Vector2(19.85f, 47.02f), .73f);
            Prop(transform, "White flower on the lower trail shoulder", "Environment/FlowerWhite", new Vector2(20.1f, 47.32f), .58f);
        }

        private void BuildRegrowth()
        {
            regrowth = new GameObject("West glade in bloom after the Forest Seal");
            regrowth.transform.SetParent(transform, false);
            var plants = regrowth.transform;
            BloomInBed(plants, "First gold shoots inside the restored bed", "ForestGlowFlowers", new Vector2(-.55f, .53f), .82f);
            BloomInBed(plants, "Flowering herbs inside the restored bed", "ForestMeadowFlowerBankV1", new Vector2(.26f, .50f), .76f);
            Prop(plants, "Young nursery leaves by the ledge", Art + "ForestShrub", new Vector2(13.29f, 46.36f), .9f);
            Prop(plants, "Nursery gold bloom below the stair", Art + "ForestGlowFlowers", new Vector2(12.38f, 44.29f), .75f);
            Prop(plants, "White flowers along the dry branch", "Environment/FlowerWhite", new Vector2(17.08f, 42.93f), .78f);
            Prop(plants, "Gold flowers at the water-edge alder", Art + "ForestGlowFlowers", new Vector2(21.51f, 44.25f), .82f);
            Prop(plants, "Violet bloom above the spray", "Environment/BushPink", new Vector2(22.12f, 59.37f), .96f);
            Prop(plants, "Gold bloom on the outer rim", Art + "ForestGlowFlowers", new Vector2(26.38f, 59.66f), .86f);
            Prop(plants, "White bloom on the slate shoulder", "Environment/FlowerWhite", new Vector2(27.36f, 56.32f), .80f);
            Prop(plants, "Leaves below the plunge pool", Art + "ForestGlowFlowers", new Vector2(21.10f, 47.40f), .76f);
            DesignPackLighthouseScene.PointLight(plants, "Warm light in the recovered nursery", Nursery,
                new Color(.84f, 1f, .68f), 3.8f, .24f);
            ApplyForestRecovery(false);
        }

        private void Tree(DesignPackSurfaceMesh contacts, string name, string asset, Vector2 point, float height)
        {
            if (Prop(transform, name, Art + asset, point, height) == null) return;
            Foot(name, point + Vector2.up * .23f, new Vector2(.86f, .52f));
            Shade(contacts, point, new Vector2(1.18f, .53f), .44f);
        }

        private void ArchPier(DesignPackSurfaceMesh contacts, string name, Vector2 point)
        {
            Foot(name, point, new Vector2(.87f, .43f));
            Shade(contacts, point + Vector2.down * .08f, new Vector2(.65f, .34f), .44f);
        }

        private void BloomInBed(Transform parent, string name, string asset, Vector2 offset, float height)
        {
            var bloom = Prop(parent, name, Art + asset, Nursery + offset, height);
            if (bloom != null)
                bloom.GetComponent<SpriteRenderer>().sortingOrder = FootOrder(Nursery.y) + 1;
        }

        private int FootOrder(float y) => Mathf.RoundToInt(-(transform.position.y + y) * 100f);

        private void Foot(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(solids, "Foundation-" + name, point, size);

        private void Place(string name, string asset, Rect area, int order, Color tint)
            => DesignPackWorldBuilder.PlaceArt(transform, name, Art + asset, area, spriteLit, order).color = tint;

        private static void Shade(DesignPackSurfaceMesh contacts, Vector2 foot, Vector2 size, float alpha)
            => contacts.Disc(foot, size, new Color(.16f, .22f, .13f, alpha));

        private GameObject Prop(Transform parent, string name, string asset, Vector2 foot, float height)
        {
            if (DesignPackForestGeometry.Water(foot)) return null;
            var sprite = Resources.Load<Sprite>("Art/" + asset);
            return DesignPackWorldBuilder.Prop(parent, name, sprite, foot, height, spriteLit);
        }

        private void DrawContactShadows(DesignPackSurfaceMesh surface)
            => DrawMasonry("West glade soft contact shadows", surface, 13, -30955);

        private void DrawMasonry(string name, DesignPackSurfaceMesh surface, int mode, int order, Texture2D stone = null)
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            if (shader == null) return;
            var material = new Material(shader) { name = name };
            material.SetFloat("_Mode", mode);
            if (stone != null) material.SetTexture("_Stone", stone);
            var mesh = surface.Create(material.name);
            owned.Add(material);
            owned.Add(mesh);
            var host = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        internal void ApplyForestRecovery(bool restored)
        {
            if (regrowth != null) regrowth.SetActive(restored);
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}

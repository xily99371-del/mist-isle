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
            clearing.Build();
        }

        private void Build()
        {
            var contacts = new DesignPackSurfaceMesh();
            BuildClearing(contacts);
            BuildLookout(contacts);
            DrawContactShadows(contacts);
            BuildRegrowth();
        }

        private void BuildClearing(DesignPackSurfaceMesh contacts)
        {
            // The landing rises from the arch path to the existing cache and seed bed.
            Place("Root-bound nursery terrace and cache landing", "ForestHiddenNurseryTerraceV1",
                new Rect(11.12f, 44.45f, 6.55f, 3.491f), -29928, Color.white);
            Place("Seed keeper's mossy terrace", "CampHutStoneStairV1",
                new Rect(12.62f, 43.78f, 3.57f, 1.68f), -29926, new Color(.86f, .92f, .77f));
            BuildNurseryStairEdges();
            Shade(contacts, new Vector2(14.40f, 43.86f), new Vector2(1.77f, .35f), .38f);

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
            Prop(transform, "Mossed bed retaining stone", "Environment/RockLarge", new Vector2(13.57f, 46.87f), .83f);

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

        private void BuildNurseryStairEdges()
        {
            // Follow the painted cheeks, below the cache's western reading foot. There is
            // no edge across the lower tread or over the landing at the top of the steps.
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery stair west cheek",
                new Vector2(12.94f, 43.92f), new Vector2(13.02f, 44.31f),
                new Vector2(13.04f, 44.84f), new Vector2(13.08f, 45.17f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery stair east cheek",
                new Vector2(15.58f, 44.12f), new Vector2(15.56f, 44.31f),
                new Vector2(15.52f, 44.72f), new Vector2(15.49f, 45.17f));
            // The eastern woodland branch stays outside the shoulder on its way to (19, 45).
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery terrace west shoulder",
                new Vector2(11.76f, 44.62f), new Vector2(12.42f, 44.58f), new Vector2(13.03f, 44.58f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery terrace east shoulder",
                new Vector2(15.52f, 44.72f), new Vector2(16.42f, 44.79f), new Vector2(16.93f, 45.03f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery terrace west rim",
                new Vector2(11.76f, 44.62f), new Vector2(11.40f, 44.87f), new Vector2(11.34f, 45.81f),
                new Vector2(11.71f, 46.51f), new Vector2(12.32f, 47.06f), new Vector2(13.58f, 47.35f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery terrace east rim",
                new Vector2(16.93f, 45.03f), new Vector2(17.05f, 45.58f), new Vector2(17.40f, 46.22f),
                new Vector2(17.54f, 46.55f), new Vector2(17.36f, 47.16f), new Vector2(16.84f, 47.49f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Nursery terrace back rim",
                new Vector2(13.58f, 47.35f), new Vector2(14.40f, 47.59f), new Vector2(15.48f, 47.42f),
                new Vector2(16.15f, 47.64f), new Vector2(16.84f, 47.49f));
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

        private void BuildLookout(DesignPackSurfaceMesh contacts)
        {
            Place("Root-bound rock carrying the waterfall overlook", "ForestGroveTerraceV1",
                new Rect(20.84f, 51.37f, 7.87f, 3.94f), -29924, new Color(.83f, .91f, .93f));
            Place("Lower slate shoulder running into the ravine", "TidewindHeadwaterLowerEastV1",
                new Rect(25.57f, 51.13f, 3.19f, 3.23f), -29923, new Color(.79f, .89f, .92f));
            Place("Raised eastern joining slab below the grove steps", "TidewindCacheTerraceV1",
                new Rect(26.52f, 55.73f, 3.07f, 1.49f), -29917, new Color(.88f, .95f, .95f));
            Place("Stone viewing terrace braced against the waterfall cliff", "ForestWaterfallOverlookV1",
                new Rect(18.70f, 53.92f, 9.60f, 6.42f), -29888, new Color(.95f, .98f, 1f));

            var flights = new DesignPackSurfaceMesh();
            AddLookoutFlight(flights, new Vector2(17.47f, 50.10f), new Vector2(17.59f, 53.52f), 3.19f);
            AddLookoutFlight(flights, new Vector2(17.82f, 53.04f), new Vector2(19.08f, 54.83f), 3.03f);
            DrawMasonry("Fitted stone flights climbing the west hillside", flights, 14, -29890,
                Resources.Load<Texture2D>("Art/" + Art + "TidewindRuinedStoneStairV1"));
            // Trace the stone cheeks of the lower flight, leaving the turn onto the upper treads open.
            DesignPackWorldBuilder.Edge(solids, "Foundation-Waterfall climb west stair cheek",
                new Vector2(16.55f, 50.46f), new Vector2(16.73f, 51.55f), new Vector2(16.94f, 52.88f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Waterfall climb east stair cheek",
                new Vector2(18.49f, 50.46f), new Vector2(18.61f, 51.55f), new Vector2(18.64f, 52.88f));

            Foot("Lookout retaining foot", new Vector2(24.89f, 53.42f), new Vector2(4.42f, .50f));
            Foot("West lookout rail pier", new Vector2(20.65f, 57.96f), new Vector2(.54f, .33f));
            Foot("East lookout rail pier", new Vector2(27.88f, 58.02f), new Vector2(.54f, .36f));
            LookoutRail(new Vector2(22.37f, 59.18f), new Vector2(24.63f, 59.40f));
            LookoutRail(new Vector2(24.63f, 59.40f), new Vector2(27.06f, 59.12f));

            Shade(contacts, new Vector2(24.29f, 51.62f), new Vector2(4.04f, .90f), .52f);
            Shade(contacts, new Vector2(18.12f, 51.21f), new Vector2(1.53f, .78f), .45f);
            Shade(contacts, new Vector2(28.24f, 55.68f), new Vector2(1.09f, .61f), .39f);
            Prop(transform, "Lichen on the lookout's lower rock foot", "Environment/RockSmall", new Vector2(27.45f, 52.03f), .70f);
            Prop(transform, "Blue flowers at the eastern lookout joining slab", Art + "ForestGlowFlowers", new Vector2(28.26f, 55.59f), .69f);
            Prop(transform, "Damp ferns beneath the eastern shoulder", Art + "ForestShrub", new Vector2(27.08f, 54.47f), .95f);
            Prop(transform, "Flowers along the low bank of the climb", Art + "ForestMeadowFlowerBankV1", new Vector2(15.84f, 49.71f), .81f);
            Prop(transform, "Moss on the lower trail shoulder", "Environment/RockSmall", new Vector2(19.85f, 47.02f), .73f);
            Prop(transform, "White flower on the lower trail shoulder", "Environment/FlowerWhite", new Vector2(20.1f, 47.32f), .58f);
        }

        private static void AddLookoutFlight(DesignPackSurfaceMesh flights, Vector2 foot, Vector2 top, float width)
        {
            // The art's stair lane leans right as it rises. Shear its plan to follow the walkable bank.
            Vector2 lower = foot + Vector2.right * (width * .10f);
            Vector2 upper = top - Vector2.right * (width * .09f);
            Vector2 halfSpan = Vector2.right * (width * .5f);
            flights.Quad(lower - halfSpan, lower + halfSpan, upper + halfSpan, upper - halfSpan, Color.white);
        }

        private void LookoutRail(Vector2 from, Vector2 to)
        {
            Vector2 span = to - from;
            var rail = DesignPackWorldBuilder.Box(solids, "Foundation-Lookout north stone rail", (to + from) * .5f,
                new Vector2(span.magnitude + .12f, .22f));
            rail.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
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

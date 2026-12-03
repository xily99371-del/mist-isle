using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed partial class DesignPackForestSanctuary : MonoBehaviour
    {
        private const int FloorOrder = -29910;
        private const string ArtRoot = "MapDesignAdditions/";
        private static readonly Color ForestGold = new Color(1f, .86f, .48f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material ward;
        private Material spriteLit;
        private Transform solids;

        internal static void Attach(Transform root, CoastalWorldLayout layout)
        {
            var host = new GameObject("Glowglade guardian sanctuary and hidden glade");
            host.transform.SetParent(root, false);
            host.AddComponent<DesignPackForestSanctuary>().Build(root, layout);
        }

        internal static string TreeKey(Vector2 point)
        {
            int variant = Mathf.FloorToInt(point.x * 17f + point.y * 11f) % 14;
            if (variant == 0 || variant == 9) return ArtRoot + "ForestAmberOak";
            if (variant == 1) return ArtRoot + "ForestRoseOak";
            if (variant < 6) return ArtRoot + "ForestFir";
            return ArtRoot + "ForestOak";
        }

        private void Build(Transform root, CoastalWorldLayout layout)
        {
            solids = root.Find("Collision");
            spriteLit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            if (shader == null) throw new InvalidOperationException("Missing forest court masonry shader.");
            var stone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/Forest/Tile_026");
            ward = Material(shader, stone, 11, "Living forest seal");
            BuildGlades();
            BuildSanctuaryTerrain(shader, stone);
            BuildCourt();
            BuildSealGate(layout);
            BuildReturn(layout);
        }

        private void BuildGlades()
        {
            Prop(transform, "Old nursery stump", ArtRoot + "ForestStump", new Vector2(12.5f, 46.5f), 1.3f);
            Prop(transform, "Hidden clearing rose canopy", ArtRoot + "ForestRoseOak", new Vector2(11.1f, 47.4f), 5.1f);
            Foot("Nursery tree", new Vector2(11.1f, 47.71f), new Vector2(.9f, .58f));
            PointLight(transform, "Warm light in the hidden nursery", new Vector2(15.4f, 44.8f), new Color(.95f, .81f, .57f), 4.5f, .24f);
            Prop(transform, "Waterfall spore bank", ArtRoot + "ForestShrub", new Vector2(25.7f, 60.6f), 1f);
            PointLight(transform, "Light through the waterfall mist", new Vector2(19.7f, 54.4f), new Color(.55f, .84f, 1f), 5.5f, .25f);

            Place("Ancient tree moss switch", "IslandSealPlatform", new Rect(45.83f, 41.23f, 2.34f, 1.54f), FloorOrder + 3);
        }

        private void BuildCourt()
        {
            Vector2 center = DesignPackForestGeometry.ArenaCenter;
            Place("Carved Forest Seal sanctuary", "ForestGuardianDaisV1", new Rect(center.x - 6.22f, 44.85f, 12.44f, 10.9f), FloorOrder);
            BuildCourtEdges();
            foreach (float degrees in new[] { 27f, 61f, 119f, 153f, 199f, 239f, 307f, 341f })
            {
                float angle = degrees * Mathf.Deg2Rad;
                var point = center + new Vector2(Mathf.Cos(angle) * 5.45f, Mathf.Sin(angle) * 3.94f);
                Place("Sanctuary's sculpted pillar", "IslandStoneColumnV1",
                    new Rect(point.x - .49f, point.y, .98f, degrees < 180f ? 2.98f : 2.22f), Mathf.RoundToInt(-point.y * 100f));
                Foot("Court post", point + Vector2.up * .25f, new Vector2(.75f, .5f));
            }
            PointLight(transform, "Leaf light in the guardian court", center + Vector2.up * 1.16f, new Color(.77f, 1f, .65f), 8.1f, .2f);
            AddFlowerPatch("Young plants around the court", center, 7.25f, 4.8f, 14);
        }

        private void BuildCourtEdges()
        {
            // Follow the upper face of each retaining shoulder and turn up onto the stair cheeks.
            // The ground at their feet stays open between the dais stair and the eastern return flight.
            DesignPackWorldBuilder.Edge(solids, "West guardian dais retaining edge",
                new Vector2(73.56f, 50.85f), new Vector2(73.72f, 49.63f), new Vector2(74.19f, 48.38f),
                new Vector2(75.08f, 47.33f), new Vector2(76.20f, 46.34f), new Vector2(77.23f, 45.81f),
                new Vector2(77.45f, 46.85f), new Vector2(77.76f, 47.97f));
            DesignPackWorldBuilder.Edge(solids, "East guardian dais retaining edge",
                new Vector2(84.56f, 50.84f), new Vector2(84.33f, 49.37f), new Vector2(83.89f, 48.35f),
                new Vector2(82.77f, 47.30f), new Vector2(81.90f, 46.29f), new Vector2(80.81f, 45.81f),
                new Vector2(80.61f, 46.85f), new Vector2(80.26f, 47.97f));
        }

        private void BuildSealGate(CoastalWorldLayout layout)
        {
            Rect rect = DesignPackForestGeometry.NorthThreshold;
            Vector2 point = new Vector2(rect.center.x, 61.45f);
            float archHeight = Arch("Forest seal gate stone frame", "ForestSealGateV1", point, 8.55f);
            var stairs = Place("Forest seal threshold stairs", "LighthouseAshlarStairV1",
                new Rect(rect.center.x - 2.525f, rect.yMin - 1.63f, 5.05f, 3.46f), FloorOrder + 1);
            stairs.color = new Color(.91f, .95f, .88f);
            var barrier = DesignPackWorldBuilder.Box(transform, "FieldBarrier-" + DesignPackForestGeometry.SealGate, rect.center, rect.size);
            var leaves = new DesignPackSurfaceMesh();
            var portal = new Rect(-2.17f, -.46f, 4.34f, Mathf.Min(archHeight * .73f, 5.1f));
            leaves.Rect(portal, Color.white);
            Draw(barrier.transform, "Closed forest seal", leaves, ward, FloorOrder + 18);
            var guide = Child(transform, "Forest gate responding roots");
            PointLight(guide, "Open forest gate", rect.center, new Color(.67f, 1f, .58f), 5.8f, .34f);
            guide.gameObject.SetActive(false);
            layout.RegisterField(DesignPackForestGeometry.SealGate, barrier.gameObject, null, guide.gameObject);
        }

        private void BuildReturn(CoastalWorldLayout layout)
        {
            Rect rect = DesignPackForestGeometry.SouthThreshold;
            var barrier = DesignPackWorldBuilder.Box(transform, "FieldBarrier-" + DesignPackForestGeometry.ReturnGate, rect.center, rect.size);
            var rootOpening = new Rect(rect.xMin - .17f, rect.yMin + .32f, rect.width + .34f, 1.53f);
            int rootsOrder = Mathf.RoundToInt(-(transform.position.y + rootOpening.yMin) * 100f);
            var closed = Place("Closed roots across the forest return stair", "ForestReturnRootGateV1", rootOpening, rootsOrder);
            closed.transform.SetParent(barrier.transform, true);
            var retreat = Place("Retreating roots at the forest return stair", "ForestReturnRootGateV1", rootOpening, rootsOrder);
            var guide = Child(transform, "Reopened loop to ancient tree");
            Prop(guide, "New gold flowers on return path", ArtRoot + "ForestGlowFlowers", new Vector2(81.7f, 43.24f), .88f);
            Prop(guide, "Young flowers at the east turn out of the arena", ArtRoot + "ForestGlowFlowers",
                new Vector2(83.78f, 45.86f), .68f);
            const string pier = "MapDesignAdditions/ForestSouthLanternPierV1";
            const string patrol = "Environment/Lantern";
            var lanterns = new[]
            {
                Lantern("Return stair west lantern", pier, new Vector2(80.55f, 43.72f), 2.32f, 1.75f, .34f, 1.22f),
                Lantern("Return stair east lantern", pier, new Vector2(85.45f, 43.72f), 2.32f, 1.75f, .34f, 1.32f),
                Lantern("Eastern court patrol lantern", patrol, new Vector2(84.14f, 46.72f), 1.58f, .98f, .22f, 1.48f),
                Lantern("Lower landing patrol lantern", patrol, new Vector2(84.8f, 39.9f), 1.58f, .98f, .22f, 1.79f),
                Lantern("Spring turn patrol lantern", patrol, new Vector2(87.5f, 34.45f), 1.58f, .98f, .22f, 2.10f)
            };
            guide.gameObject.SetActive(false);
            guide.gameObject.AddComponent<DesignPackForestReturnReveal>().Configure(retreat, lanterns);
            layout.RegisterField(DesignPackForestGeometry.ReturnGate, barrier.gameObject, null, guide.gameObject);

            (SpriteRenderer fixture, Light2D light, float strength, float lightsAt) Lantern(
                string name, string art, Vector2 foot, float height, float glassHeight, float strength, float lightsAt)
            {
                var fixture = Prop(transform, name, art, foot, height);
                var light = PointLight(transform, name + " light", foot + Vector2.up * glassHeight, ForestGold, 4.1f, strength);
                return (fixture, light, strength, lightsAt);
            }
        }

        private float Arch(string name, string asset, Vector2 point, float width)
        {
            var sprite = Resources.Load<Sprite>("Art/" + ArtRoot + asset);
            if (sprite == null) throw new InvalidOperationException("Missing forest arch " + asset);
            float height = width * sprite.bounds.size.y / sprite.bounds.size.x;
            DesignPackWorldBuilder.Prop(transform, name, sprite, point, height, spriteLit);
            foreach (float side in new[] { -.366f, .366f })
                Foot(name + " pedestal", point + new Vector2(side * width, .43f), new Vector2(width * .19f, .73f));
            return height;
        }

        private void AddFlowerPatch(string name, Vector2 center, float rx, float ry, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.39996f;
                float radius = .68f + (i % 4) * .1f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry) * radius;
                if (point.y < 48f && Mathf.Abs(point.x - center.x) < 1.7f)
                    point.x = center.x - 2.23f;
                string sprite = i % 4 == 1 ? "Environment/FlowerBlue" : i % 4 == 3 ? "Environment/BushPink" : ArtRoot + "ForestGlowFlowers";
                Prop(transform, name, sprite, point, .65f + (i % 5) * .105f);
            }
        }

        private void Foot(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(solids, "Foundation-" + name, point, size);

        private SpriteRenderer Prop(Transform parent, string name, string asset, Vector2 point, float height)
        {
            var sprite = Resources.Load<Sprite>("Art/" + asset);
            if (sprite == null) throw new InvalidOperationException("Missing forest sprite " + asset);
            return DesignPackWorldBuilder.Prop(parent, name, sprite, point, height, spriteLit).GetComponent<SpriteRenderer>();
        }

        private SpriteRenderer Place(string name, string key, Rect footprint, int order)
            => DesignPackWorldBuilder.PlaceArt(transform, name, ArtRoot + key, footprint, spriteLit, order);

        private Material Material(Shader shader, Texture2D stone, int mode, string name)
        {
            var material = new Material(shader) { name = name };
            material.SetTexture("_Stone", stone);
            material.SetFloat("_Mode", mode);
            owned.Add(material);
            return material;
        }

        private void Draw(Transform parent, string name, DesignPackSurfaceMesh shapes, Material material, int order)
        {
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(parent, false);
            var mesh = shapes.Create(name);
            owned.Add(mesh);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private static Light2D PointLight(Transform parent, string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = Child(parent, name);
            host.localPosition = point;
            var light = host.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
            return light;
        }

        private static Transform Child(Transform parent, string name)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            return host;
        }

        private void OnDestroy()
        {
            foreach (var value in owned)
                if (Application.isPlaying) Destroy(value);
                else DestroyImmediate(value);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackForestSanctuary : MonoBehaviour
    {
        private const int FloorOrder = -29910;
        private const string ArtRoot = "MapDesignAdditions/";
        private static readonly Color MossStone = new Color(.86f, .98f, .76f);
        private static readonly Color SilverStone = new Color(.93f, .98f, .88f);
        private static readonly Color ForestGold = new Color(1f, .86f, .48f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material paving;
        private Material inlay;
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
            paving = Material(shader, stone, 2, "Forest court paving");
            inlay = Material(shader, stone, 3, "Forest seal inlay");
            ward = Material(shader, stone, 11, "Living forest seal");
            BuildEntry();
            BuildGlades();
            BuildCourt();
            BuildSealGate(layout);
            BuildReturn(layout);
        }

        private void BuildEntry()
        {
            var path = new DesignPackSurfaceMesh();
            Steps(path, 47f, 2.25f, 4.8f, 5.5f, 7);
            Draw(transform, "Southern stone approach", path, paving, FloorOrder);
            Arch("South entrance arch", "LighthouseCloisterArchV1", new Vector2(47f, 4.75f), 7.5f);
            PointLight(transform, "Moss stair light", new Vector2(47f, 5.5f), ForestGold, 4.1f, .17f);
        }

        private void BuildGlades()
        {
            AddFlowerPatch("Firefly meadow flowers", new Vector2(21f, 20.2f), 7.5f, 4.2f, 23);
            PointLight(transform, "Golden light over the firefly meadow", new Vector2(22f, 20.4f), ForestGold, 8.1f, .15f);
            AddFlowerPatch("Hidden clearing nursery", new Vector2(15.6f, 44.5f), 3.4f, 2.9f, 17);
            Prop(transform, "Old nursery stump", ArtRoot + "ForestStump", new Vector2(12.5f, 46.5f), 1.3f);
            Prop(transform, "Hidden clearing rose canopy", ArtRoot + "ForestRoseOak", new Vector2(11.1f, 47.4f), 5.1f);
            Foot("Nursery tree", new Vector2(11.1f, 47.71f), new Vector2(.9f, .58f));
            Prop(transform, "Clearing edge", ArtRoot + "ForestShrub", new Vector2(18.4f, 44.1f), 1.3f);
            PointLight(transform, "Warm light in the hidden nursery", new Vector2(15.4f, 44.8f), new Color(.95f, .81f, .57f), 4.5f, .24f);
            Prop(transform, "Waterfall spore bank", ArtRoot + "ForestShrub", new Vector2(25.7f, 60.6f), 1f);
            PointLight(transform, "Light through the waterfall mist", new Vector2(19.7f, 54.4f), new Color(.55f, .84f, 1f), 5.5f, .25f);

            var switchStone = new DesignPackSurfaceMesh();
            switchStone.Disc(new Vector2(47f, 42f), new Vector2(1.17f, .77f), MossStone);
            Draw(transform, "Ancient tree moss switch", switchStone, inlay, FloorOrder + 3);
        }

        private void BuildCourt()
        {
            Vector2 center = DesignPackForestGeometry.ArenaCenter;
            var baseStone = new DesignPackSurfaceMesh();
            baseStone.Disc(center + Vector2.down * .34f, new Vector2(6.22f, 4.69f), new Color(.63f, .74f, .61f));
            baseStone.Disc(center, new Vector2(6.12f, 4.55f), SilverStone);
            Steps(baseStone, 79f, 44.9f, 47.05f, 4.6f, 7);
            Draw(transform, "Raised guardian court and entry steps", baseStone, paving, FloorOrder);
            var circles = new DesignPackSurfaceMesh();
            circles.Disc(center + Vector2.up * .09f, new Vector2(5.72f, 4.13f), MossStone);
            Draw(transform, "Carved guardian court mosaic", circles, inlay, FloorOrder + 1);
            var posts = new DesignPackSurfaceMesh();
            foreach (float degrees in new[] { 27f, 61f, 119f, 153f, 199f, 239f, 307f, 341f })
            {
                float angle = degrees * Mathf.Deg2Rad;
                var point = center + new Vector2(Mathf.Cos(angle) * 5.45f, Mathf.Sin(angle) * 3.94f);
                AddPost(posts, point);
                Foot("Court post", point + Vector2.up * .25f, new Vector2(.75f, .5f));
            }
            Draw(transform, "Guardian ring stone posts", posts, paving, -5162);
            PointLight(transform, "Leaf light in the guardian court", center + Vector2.up * 1.16f, new Color(.77f, 1f, .65f), 8.1f, .2f);
            AddFlowerPatch("Young plants around the court", center, 7.25f, 4.8f, 14);
        }

        private void BuildSealGate(CoastalWorldLayout layout)
        {
            Rect rect = DesignPackForestGeometry.NorthThreshold;
            Vector2 point = new Vector2(rect.center.x, 61.45f);
            float archHeight = Arch("Forest seal gate stone frame", "ForestSealGateV1", point, 8.55f);
            var stairs = new DesignPackSurfaceMesh();
            Steps(stairs, rect.center.x, rect.yMin - 1.3f, rect.yMax + 1.76f, 5.05f, 11);
            Draw(transform, "Forest seal threshold stairs", stairs, paving, FloorOrder);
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
            Prop(barrier.transform, "Thick sleeping forest roots", "Environment/Log", new Vector2(0f, -.44f), 1.65f);
            Prop(barrier.transform, "Forest gate brambles", ArtRoot + "ForestShrub", new Vector2(-1.28f, -.11f), 1.66f);
            Prop(barrier.transform, "Forest gate leaf mass", ArtRoot + "ForestShrub", new Vector2(1.1f, -.21f), 1.52f);
            var path = new DesignPackSurfaceMesh();
            Steps(path, rect.center.x, 42.5f, 45.75f, 3.65f, 9);
            Draw(transform, "Sanctuary return stair", path, paving, FloorOrder);
            var guide = Child(transform, "Reopened loop to ancient tree");
            Prop(guide, "New gold flowers on return path", ArtRoot + "ForestGlowFlowers", new Vector2(81.7f, 43.24f), .88f);
            PointLight(guide, "Forest seal return stair light", rect.center, ForestGold, 4.1f, .22f);
            guide.gameObject.SetActive(false);
            layout.RegisterField(DesignPackForestGeometry.ReturnGate, barrier.gameObject, null, guide.gameObject);
        }

        private float Arch(string name, string asset, Vector2 point, float width)
        {
            var sprite = Resources.Load<Sprite>("Art/" + ArtRoot + asset);
            if (sprite == null) throw new InvalidOperationException("Missing forest arch " + asset);
            float height = width * sprite.bounds.size.y / sprite.bounds.size.x;
            var obj = DesignPackWorldBuilder.Prop(transform, name, sprite, point, height, spriteLit);
            obj.GetComponent<SpriteRenderer>().sortingOrder = FloorOrder + 21;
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
                string sprite = i % 4 == 1 ? "Environment/FlowerBlue" : i % 4 == 3 ? "Environment/BushPink" : ArtRoot + "ForestGlowFlowers";
                Prop(transform, name, sprite, point, .65f + (i % 5) * .105f);
            }
        }

        private static void Steps(DesignPackSurfaceMesh mesh, float x, float start, float end, float width, int count)
        {
            float depth = (end - start) / count;
            for (int i = 0; i < count; i++)
            {
                float y = start + i * depth;
                mesh.Rect(new Rect(x - width * .5f, y, width, depth - .025f),
                    Color.Lerp(MossStone, SilverStone, (i % 3) * .4f));
                mesh.Rect(new Rect(x - width * .5f, y, width, .065f), new Color(.48f, .54f, .43f));
            }
        }

        private static void AddPost(DesignPackSurfaceMesh mesh, Vector2 point)
        {
            mesh.Rect(new Rect(point.x - .46f, point.y, .92f, .38f), MossStone);
            mesh.Rect(new Rect(point.x - .3f, point.y + .29f, .6f, 1.66f), SilverStone);
            mesh.Rect(new Rect(point.x + .12f, point.y + .29f, .18f, 1.63f), new Color(.62f, .72f, .63f));
            mesh.Rect(new Rect(point.x - .38f, point.y + 1.91f, .76f, .24f), MossStone);
            mesh.Disc(point + Vector2.up * 2.16f, new Vector2(.26f, .25f), ForestGold);
        }

        private void Foot(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(solids, "Foundation-" + name, point, size);

        private void Prop(Transform parent, string name, string asset, Vector2 point, float height)
        {
            var sprite = Resources.Load<Sprite>("Art/" + asset);
            if (sprite == null) throw new InvalidOperationException("Missing forest sprite " + asset);
            DesignPackWorldBuilder.Prop(parent, name, sprite, point, height, spriteLit);
        }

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

        private static void PointLight(Transform parent, string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = Child(parent, name);
            host.localPosition = point;
            var light = host.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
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

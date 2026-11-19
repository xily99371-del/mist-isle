using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Three mounted seal stones on the original M04 socket locations.</summary>
    internal static class DesignPackLighthouseResonance
    {
        private const int FloorOrder = -31000;
        private static readonly Color Limestone = new Color(.96f, .92f, .86f);
        private static readonly Color Dormant = new Color(.41f, .47f, .53f);
        private static readonly string[] Elements = { "Forest", "Tide", "Crystal" };
        private static readonly Vector2[] Sockets = {
            new Vector2(36.82f, 36.15f), new Vector2(40, 38.32f), new Vector2(43.18f, 36.15f)
        };

        internal static GameObject[] Build(DesignPackLighthouseScene scene, Material lit,
            List<UnityEngine.Object> owned, Color[] sealColors)
        {
            var column = Required("IslandStoneColumnV1");
            var door = Required("ThreeSealGateLeafV1");
            var forest = Required("ForestSealGateV1");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/ResonanceCarving");
            if (shader == null) throw new InvalidOperationException("Missing resonance carving shader");
            var stone = ArtMaterial(column, shader, "Original ritual column stone", 0, false, 0, owned);
            var crests = new[] {
                new Slice(forest, new Rect(.434f, .050f, .132f, .132f)),
                new Slice(door, new Rect(.326f, .396f, .352f, .1215f)),
                new Slice(door, new Rect(.326f, .539f, .352f, .1215f))
            };
            // The bottom authored cut-stone course overlaps the foot; the shaft and
            // capital also overlap. No generic disc is suspended below the stone foot.
            var plinth = new Slice(column, new Rect(0, .939f, 1, .061f));
            var foot = new Slice(column, new Rect(0, .853f, 1, .113f));
            var shaft = new Slice(column, new Rect(0, .209f, 1, .657f));
            var capital = new Slice(column, new Rect(0, 0, 1, .228f));

            BuildInlaidKnot(scene, crests[1], shader, owned);
            var active = new GameObject[3];
            for (int i = 0; i < active.Length; ++i)
            {
                Vector2 p = Sockets[i];
                int order = Mathf.RoundToInt(-(p.y + .13f) * 100);
                BuildContact(scene, p, i);
                DesignPackWorldBuilder.Box(scene.StageRoot, Elements[i] + " resonance pillar foot collision",
                    p + Vector2.up * .22f, new Vector2(1.23f, .61f));
                var mount = Child(scene.StageRoot, Elements[i] + " resonance pillar");
                Part(mount, "Trimmed authored stone plinth", plinth, p - Vector2.up * .22f,
                    new Vector2(2.04f, .43f), stone, order, Limestone, false, owned);
                Part(mount, "Weathered authored stone foot", foot, p + Vector2.up * .03f,
                    new Vector2(1.83f, .73f), stone, order + 1, Limestone, false, owned);
                Part(mount, "Fluted stone supporting the seal", shaft, p + Vector2.up * .66f,
                    new Vector2(1.15f, 1.42f), stone, order + 2, Limestone, false, owned);
                Part(mount, "Vine-wrapped carved capital", capital, p + Vector2.up * 1.94f,
                    new Vector2(1.30f, .86f), stone, order + 3, Limestone, false, owned);

                Vector2 crestFoot = p + Vector2.up * 2.52f;
                var dormant = ArtMaterial(crests[i].Source, shader, Elements[i] + " dormant carved stone", 1, true, 0, owned);
                Part(mount, Elements[i] + " dormant mounted seal", crests[i], crestFoot,
                    new Vector2(1.32f, 1.32f), dormant, order + 4, Dormant, true, owned);
                // Names and direct parent remain the SetInsertedSeals/save/test contract.
                var placed = Child(scene.StageRoot, "Placed seal " + i);
                var awakened = ArtMaterial(crests[i].Source, shader, Elements[i] + " awakened mineral carving", 1, true, .24f, owned);
                Part(placed, Elements[i] + " inserted seal carving", crests[i], crestFoot,
                    new Vector2(1.32f, 1.32f), awakened, order + 5, sealColors[i], true, owned);
                Part(placed, Elements[i] + " restored plinth inlay", crests[i], p + Vector2.up * .38f,
                    new Vector2(.49f, .49f), awakened, order + 6, sealColors[i], true, owned);
                DesignPackLighthouseScene.PointLight(placed, "Placed seal light", crestFoot + Vector2.up * .66f,
                    sealColors[i], 2.75f, .72f);
                DesignPackLighthouseScene.PointLight(placed, Elements[i] + " light on its stone footing",
                    p + Vector2.up * .56f, sealColors[i], 1.75f, .29f);
                active[i] = placed.gameObject;
            }
            return active;
        }

        private static void BuildContact(DesignPackLighthouseScene scene, Vector2 p, int index)
        {
            var contact = new DesignPackSurfaceMesh();
            contact.Disc(p + new Vector2(.06f, -.21f), new Vector2(1.14f, .43f), new Color(.13f, .15f, .22f, .29f));
            scene.Draw(scene.StageRoot, "Ground contact beneath resonance pillar " + index, contact, 13, FloorOrder + 2);
        }

        private static void BuildInlaidKnot(DesignPackLighthouseScene scene, Slice knot, Shader shader,
            List<UnityEngine.Object> owned)
        {
            var material = ArtMaterial(knot.Source, shader, "Weathered knot set into the plaza paving", 0, true, 0, owned);
            material.SetFloat("_PavingBlend", 1);
            var centre = new Vector2(40, 35.55f);
            var host = Child(scene.StageRoot, "Authored interwoven three-seal floor mosaic");
            Part(host, "Original three-current relief inset in limestone", knot, centre - Vector2.up * 1.39f,
                new Vector2(4.95f, 2.78f), material, FloorOrder + 3, Color.white, true, owned);
        }

        private static Material ArtMaterial(Sprite source, Shader shader, string name, float recolor,
            bool round, float emission, List<UnityEngine.Object> owned)
        {
            var material = new Material(shader) { name = name };
            material.SetTexture("_Stone", source.texture);
            material.SetFloat("_Recolor", recolor);
            material.SetFloat("_Circular", round ? 1 : 0);
            material.SetFloat("_Emission", emission);
            owned.Add(material);
            return material;
        }

        private static void Part(Transform parent, string name, Slice source, Vector2 foot, Vector2 size,
            Material material, int order, Color tint, bool round, List<UnityEngine.Object> owned)
        {
            // Explicit triangles and source UVs avoid runtime Sprite.OverrideGeometry.
            var host = Child(parent, name);
            host.localPosition = foot;
            var mesh = source.Mesh(name, size, tint, round);
            owned.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private readonly struct Slice
        {
            internal readonly Sprite Source;
            private readonly Rect topLeft;
            internal Slice(Sprite source, Rect bounds) { Source = source; topLeft = bounds; }

            internal Mesh Mesh(string name, Vector2 size, Color tint, bool round)
            {
                const int segments = 80;
                int count = round ? segments + 1 : 4;
                var vertices = new Vector3[count];
                var uv = new Vector2[count];
                var local = new Vector2[count];
                var colors = new Color[count];
                Rect atlas = Source.rect;
                var textureSize = new Vector2(Source.texture.width, Source.texture.height);
                var pixels = new Rect(atlas.xMin + topLeft.x * atlas.width,
                    atlas.yMax - (topLeft.y + topLeft.height) * atlas.height,
                    topLeft.width * atlas.width, topLeft.height * atlas.height);
                void Vertex(int index, Vector2 coordinate, Vector2 sample)
                {
                    vertices[index] = new Vector3((coordinate.x - .5f) * size.x, coordinate.y * size.y);
                    uv[index] = new Vector2((pixels.xMin + sample.x * pixels.width) / textureSize.x,
                        (pixels.yMin + sample.y * pixels.height) / textureSize.y);
                    local[index] = coordinate;
                    colors[index] = tint;
                }
                int[] triangles;
                if (round)
                {
                    Vertex(0, Vector2.one * .5f, Vector2.one * .5f);
                    triangles = new int[segments * 3];
                    for (int i = 0; i < segments; ++i)
                    {
                        float angle = i * Mathf.PI * 2 / segments;
                        var radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        Vertex(i + 1, Vector2.one * .5f + radial * .5f, Vector2.one * .5f + radial * .485f);
                        triangles[i * 3] = 0;
                        triangles[i * 3 + 1] = i + 1;
                        triangles[i * 3 + 2] = (i + 1) % segments + 1;
                    }
                }
                else
                {
                    Vertex(0, Vector2.zero, Vector2.zero);
                    Vertex(1, Vector2.right, Vector2.right);
                    Vertex(2, Vector2.one, Vector2.one);
                    Vertex(3, Vector2.up, Vector2.up);
                    triangles = new[] { 0, 1, 2, 0, 2, 3 };
                }
                var mesh = new Mesh { name = name, vertices = vertices, uv = uv, uv2 = local, colors = colors, triangles = triangles };
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Sprite Required(string key)
            => Resources.Load<Sprite>("Art/MapDesignAdditions/" + key)
                ?? throw new InvalidOperationException("Missing authored resonance art: " + key);

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
    }
}

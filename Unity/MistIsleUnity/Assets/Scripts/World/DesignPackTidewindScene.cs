using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    internal sealed class DesignPackTidewindScene : MonoBehaviour
    {
        private const int TerrainOrder = -31999;
        private const int FloorOrder = -29900;
        private static readonly Color Stone = new Color(.91f, .97f, 1f);
        private static readonly Color Timber = new Color(.73f, .47f, .25f);
        private static readonly Color DarkTimber = new Color(.44f, .28f, .17f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Dictionary<int, Material> surfaces = new Dictionary<int, Material>();
        private readonly System.Random detail = new System.Random(1097);
        private DesignPackMap map;
        private bool[] trailCells;
        private Material spriteLit;
        private Transform solids;

        internal static void Attach(Transform root)
        {
            var host = new GameObject("Tidewind stream, terraces and lookout");
            host.transform.SetParent(root, false);
            host.AddComponent<DesignPackTidewindScene>().Build(root);
        }

        private void Build(Transform root)
        {
            map = DesignPackCatalog.GetMap("M01");
            solids = root.Find("Collision");
            spriteLit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var ground = root.Find("Ground").GetComponent<Tilemap>();
            var water = root.Find("Water").GetComponent<Tilemap>();
            var tileBounds = new BoundsInt(0, 0, 0, map.Width, map.Height, 1);
            var groundCells = ground.GetTilesBlock(tileBounds);
            trailCells = new bool[groundCells.Length];
            for (int i = 0; i < groundCells.Length; i++)
            {
                string tile = groundCells[i]?.name;
                trailCells[i] = tile != null && (tile.EndsWith("_012", StringComparison.Ordinal) || tile.EndsWith("_013", StringComparison.Ordinal));
            }
            var mask = BuildMask();
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            var stone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/Coastal/Tile_049");
            foreach (int mode in new[] { 0, 4, 5, 6, 10 })
            {
                var material = new Material(shader) { name = "Tidewind surface " + mode };
                material.SetFloat("_Mode", mode);
                material.SetFloat("_Meadow", 1f);
                material.SetVector("_MapExtent", new Vector4(map.Width, map.Height, 0, 0));
                material.SetTexture("_Stone", stone);
                material.SetTexture("_Shoreline", mask);
                owned.Add(material);
                surfaces.Add(mode, material);
            }
            var groundMesh = new DesignPackSurfaceMesh();
            groundMesh.Rect(new Rect(0, 0, map.Width, map.Height), Color.white);
            Draw("Meadow and soil paths", groundMesh, 0, TerrainOrder);
            Draw("Flowing creek and wadeable margins", groundMesh, 5, TerrainOrder + 100);
            water.GetComponent<TilemapRenderer>().enabled = false;
            ground.GetComponent<TilemapRenderer>().enabled = false;

            BuildRockFaces();
            BuildTimberCrossing();
            BuildLookout();
            BuildGates();
            BuildVegetation();
        }

        private Texture2D BuildMask()
        {
            const int samples = 4;
            int width = map.Width * samples, height = map.Height * samples;
            var data = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float localY = (y + .5f) / samples;
                Vector2 stream = DesignPackTidewindGeometry.Stream(localY);
                for (int x = 0; x < width; x++)
                {
                    float localX = (x + .5f) / samples;
                    float bank = stream.y - Mathf.Abs(localX - stream.x)
                        + Mathf.Sin(localY * 1.37f) * .15f + Mathf.Sin(localY * 2.38f + localX) * .092f;
                    float depth = Mathf.Clamp01(bank * .65f);
                    var point = new Vector2(localX, localY);
                    if (DesignPackTidewindGeometry.Ford(point)) depth *= .45f;
                    float edge = Mathf.InverseLerp(-.36f, .56f, bank);
                    float straddleX = localX - .5f, straddleY = localY - .5f;
                    int firstX = Mathf.FloorToInt(straddleX), firstY = Mathf.FloorToInt(straddleY);
                    float t = straddleX - firstX;
                    float trail = Mathf.Lerp(
                        Mathf.Lerp(TrailAt(firstX, firstY), TrailAt(firstX + 1, firstY), t),
                        Mathf.Lerp(TrailAt(firstX, firstY + 1), TrailAt(firstX + 1, firstY + 1), t), straddleY - firstY);
                    data[y * width + x] = new Color32((byte)(depth * 255), (byte)(trail * 255), (byte)(edge * 255), 255);
                }
            }
            var mask = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = "Tidewind terrain and creek mask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            mask.SetPixels32(data);
            mask.Apply(false, true);
            owned.Add(mask);
            return mask;
        }

        private float TrailAt(int x, int y) => IsTrail(x, y) ? 1f : 0f;

        private bool IsTrail(int x, int y)
            => x >= 0 && y >= 0 && x < map.Width && y < map.Height && trailCells[y * map.Width + x];

        private void BuildRockFaces()
        {
            var rocks = new DesignPackSurfaceMesh();
            foreach (Rect shelf in DesignPackTidewindGeometry.Shelves)
            {
                if (shelf.height > 3f)
                {
                    // The flank is continuous up to the west and east trail mouths.
                    rocks.Rect(new Rect(shelf.xMin, shelf.yMin, shelf.width, shelf.height), Stone);
                    continue;
                }
                float crest = shelf.yMin >= 46f ? 3.55f : shelf.yMin >= 39f ? 2.8f : 2.12f;
                AddFace(rocks, shelf.xMin, shelf.xMax, shelf.yMin - .14f, crest);
            }
            Draw("Continuous mossy ledges", rocks, 6, TerrainOrder + 126);

            var falls = new DesignPackSurfaceMesh();
            AddWaterfall(falls, 51.8f, 48.8f, 3.55f);
            AddWaterfall(falls, 46.8f, 43.6f, 3.9f);
            Draw("Two headwater cascades", falls, 4, TerrainOrder + 127);
        }

        private static void AddFace(DesignPackSurfaceMesh mesh, float start, float end, float y, float height)
        {
            Vector2 Foot(float x) => new Vector2(x, y + Mathf.Sin(x * .6f + y) * .25f);
            Vector2 Crest(float x)
            {
                float edge = Mathf.Min(start == 0f ? 1f : Mathf.InverseLerp(start, start + 1.65f, x),
                    end == 80f ? 1f : Mathf.InverseLerp(end, end - 1.65f, x));
                return new Vector2(x, y + height * Mathf.Lerp(.52f, 1f, edge)
                    + Mathf.Sin(x * .73f + y) * .36f + Mathf.Sin(x * 1.7f) * .16f);
            }
            for (float left = start; left < end;)
            {
                float right = Mathf.Min(end, left + 1.45f + .22f * Mathf.Sin(left + y));
                mesh.Quad(Foot(left), Foot(right), Crest(right), Crest(left), Stone);
                left = right;
            }
        }

        private static void AddWaterfall(DesignPackSurfaceMesh mesh, float crest, float foot, float width)
        {
            float highX = DesignPackTidewindGeometry.Stream(crest).x;
            float lowX = DesignPackTidewindGeometry.Stream(foot).x;
            mesh.Quad(new Vector2(lowX - width * .5f, foot), new Vector2(lowX + width * .5f, foot),
                new Vector2(highX + width * .48f, crest), new Vector2(highX - width * .48f, crest), Color.white);
        }

        private void BuildTimberCrossing()
        {
            Sprite bridge = Sprite("MapDesignAdditions/TidewindFootbridgeV1");
            float height = 9.8f * bridge.bounds.size.y / bridge.bounds.size.x;
            var renderer = DesignPackWorldBuilder.Prop(transform, "M01_BRIDGE_Art", bridge,
                new Vector2(38, 28.35f), height, spriteLit).GetComponent<SpriteRenderer>();
            renderer.sortingOrder = FloorOrder;
            Place("Bridge route sign", "Environment/Signpost", new Vector2(34.3f, 31.6f), 1.5f);
            Place("Camp trail board", "Environment/Signpost", new Vector2(7f, 26.5f), 1.5f);
        }

        private void BuildLookout()
        {
            Rect deck = DesignPackTidewindGeometry.LookoutDeck;
            var wood = new DesignPackSurfaceMesh();
            for (int row = 0; row < 10; row++)
            {
                float y = deck.yMin + row * .6f;
                float chamfer = row == 0 || row == 9 ? .22f : 0;
                wood.Rect(new Rect(deck.xMin + chamfer, y, deck.width - chamfer * 2, .6f), DarkTimber);
                wood.Rect(new Rect(deck.xMin + chamfer, y + .06f, deck.width - chamfer * 2, .54f),
                    Color.Lerp(Timber, DarkTimber, .27f * (row % 3) / 2f));
            }
            wood.Rect(new Rect(57.2f, 40.61f, 2.17f, .43f), DarkTimber);
            wood.Rect(new Rect(62.63f, 40.61f, 2.17f, .43f), DarkTimber);
            Color riser = new Color(.48f, .49f, .49f), tread = new Color(.7f, .69f, .62f);
            for (int step = 0; step < 8; step++)
            {
                float y = deck.yMin - 2.8f + step * .35f;
                float width = 3.75f - step * .13f;
                wood.Rect(new Rect(deck.center.x - width * .5f, y, width, .35f), riser);
                wood.Rect(new Rect(deck.center.x - width * .5f, y + .08f, width, .27f), tread);
            }
            Draw("M01_LOOKOUT_Art", wood, 10, FloorOrder);
            var buriedStairs = new DesignPackSurfaceMesh();
            for (int step = 0; step < 5; step++)
                buriedStairs.Rect(new Rect(66.25f, 23.3f + step * .28f, 4.5f, .23f), tread);
            Draw("Patrol route stone steps", buriedStairs, 10, FloorOrder);

            var rails = new DesignPackSurfaceMesh();
            Rail(rails, new Vector2(57.1f, 46.65f), new Vector2(64.9f, 46.65f));
            Rail(rails, new Vector2(57.1f, 41.12f), new Vector2(59.4f, 41.12f));
            Rail(rails, new Vector2(62.6f, 41.12f), new Vector2(64.9f, 41.12f));
            Rail(rails, new Vector2(57.1f, 41.12f), new Vector2(57.1f, 46.65f));
            Rail(rails, new Vector2(64.9f, 41.12f), new Vector2(64.9f, 46.65f));
            Draw("Lookout carpentry and real rail footprints", rails, 10, -4080);

            Place("Lookout brass telescope", "MapDesignAdditions/TidewindLookoutScopeV1", new Vector2(61.3f, 44.2f), 2.4f);
            Collider("Lookout tripod", new Vector2(61.3f, 44.43f), new Vector2(1.02f, .46f));
            Place("Lookout supply basket", "Environment/Barrel", new Vector2(64.2f, 42.1f), 1.04f);
            Collider("Lookout supply basket", new Vector2(64.2f, 42.35f), new Vector2(.66f, .46f));
        }

        private void Rail(DesignPackSurfaceMesh mesh, Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            bool horizontal = delta.x != 0f;
            Vector2 side = horizontal ? Vector2.up : Vector2.right;
            Collider("Lookout rail", (start + end) * .5f, delta + side * .19f);
            float length = delta.magnitude;
            int posts = Mathf.CeilToInt(length / 1.55f);
            for (int i = 0; i <= posts; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, (float)i / posts);
                mesh.Rect(new Rect(point.x - .115f, point.y, .23f, .83f), DarkTimber);
                mesh.Rect(new Rect(point.x - .14f, point.y + .76f, .28f, .1f), Timber);
            }
            Vector2 cleat = side * .085f;
            Vector2 top = Vector2.up * .63f;
            mesh.Quad(start - cleat + top, end - cleat + top, end + cleat + top, start + cleat + top, Timber);
        }

        private void BuildGates()
        {
            Arch("Glowglade forest gate", "MapDesignAdditions/LighthouseCloisterArchV1", new Vector2(40, 50.7f), 4.65f);
            Arch("East ruins arch", "MapDesignAdditions/StoneArch", new Vector2(74, 29.7f), 3.65f);
            Arch("Meadow cache ruins", "MapDesignAdditions/StoneArch", new Vector2(70.7f, 16.2f), 3.2f);
            Place("Forest gate lantern west", "Environment/Lantern", new Vector2(37.2f, 51.5f), 1.52f);
            Place("Forest gate lantern east", "Environment/Lantern", new Vector2(42.8f, 51.5f), 1.52f);
            var light = new GameObject("Lookout warm reflected light").AddComponent<Light2D>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(61, 44.35f);
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1, .83f, .56f);
            light.pointLightOuterRadius = 5.4f;
            light.intensity = .16f;
        }

        private void Arch(string name, string key, Vector2 point, float height)
        {
            var renderer = Place(name, key, point, height);
            renderer.sortingOrder = FloorOrder + 3;
            float width = renderer.bounds.size.x;
            foreach (float side in new[] { -.38f, .38f })
                Collider(name + " footing", point + new Vector2(width * side, .38f), new Vector2(width * .18f, .65f));
        }

        private void BuildVegetation()
        {
            for (int y = 4; y < 55; y += 3)
                for (int x = 3; x < 79; x += 3)
                {
                    var point = new Vector2(x + Jitter(.92f), y + Jitter(.83f));
                    if (DesignPackTidewindGeometry.Water(point) || IsLandmarkClearance(point) || IsTrail(x, y) ||
                        IsTrail(x, y + 1) || IsTrail(x, y - 1)) continue;
                    bool grove = point.x < 8f || point.x > 73f || point.y > 48f || point.y < 6f ||
                        InGrove(point, new Vector2(15f, 41f), new Vector2(10f, 8f)) ||
                        InGrove(point, new Vector2(53f, 46f), new Vector2(9f, 5f)) ||
                        InGrove(point, new Vector2(50f, 16f), new Vector2(8.5f, 6f));
                    if (grove && detail.NextDouble() < .58)
                    {
                        float height = 4.35f + Jitter(1.14f);
                        var tree = Place("Tidewind grove", "Environment/Tree", point, height);
                        tree.color = Color.Lerp(new Color(.73f, .89f, .82f), new Color(1f, 1f, .83f), (float)detail.NextDouble());
                        DesignPackWorldBuilder.Box(solids, "CoastalTreeTrunk", point + Vector2.up * .3f, new Vector2(.78f, .55f));
                    }
                    else if (detail.NextDouble() < .37)
                    {
                        string flower = detail.NextDouble() > .67 ? "FlowerBlue" : detail.NextDouble() > .5 ? "FlowerWhite" : "BushPink";
                        Place("Flower meadow cluster", "Environment/" + flower, point, .84f + Jitter(.24f));
                    }
                }
            var grass = new DesignPackSurfaceMesh();
            for (int i = 0; i < 95; i++)
            {
                float y = 6.1f + (float)detail.NextDouble() * 45f;
                Vector2 stream = DesignPackTidewindGeometry.Stream(y);
                float side = i % 2 == 0 ? -1 : 1;
                var point = new Vector2(stream.x + side * (stream.y + .25f + Jitter(.6f)), y);
                if (point.y > 27.5f && point.y < 33.5f || IsLandmarkClearance(point)) continue;
                GrassTuft(grass, point, .66f + Jitter(.21f));
            }
            for (int i = 0; i < 26; i++)
            {
                var point = new Vector2(28.5f + Jitter(4.5f), 40.4f + Jitter(3.5f));
                if (!DesignPackTidewindGeometry.Water(point)) GrassTuft(grass, point, .53f + Jitter(.15f));
            }
            Draw("Reeds and encounter grass", grass, 10, FloorOrder - 8);
            BuildMeadowClusters();
        }

        private void BuildMeadowClusters()
        {
            Vector2[] gardens = {
                new Vector2(10,32), new Vector2(13,25), new Vector2(14,15), new Vector2(21,15),
                new Vector2(24,20), new Vector2(25,37), new Vector2(35,43), new Vector2(34,50),
                new Vector2(44,36), new Vector2(46,23), new Vector2(52,32), new Vector2(55,39),
                new Vector2(67,41), new Vector2(65,35), new Vector2(69,23), new Vector2(66,16)
            };
            for (int group = 0; group < gardens.Length; group++)
                for (int i = 0; i < 5; i++)
                {
                    Vector2 point = gardens[group] + new Vector2(Jitter(1.18f), Jitter(.79f));
                    if (DesignPackTidewindGeometry.Water(point) || IsLandmarkClearance(point)) continue;
                    string asset = i == 0 ? "RockSmall" : (group + i) % 3 == 0 ? "BushPink" : i % 2 == 0 ? "FlowerWhite" : "FlowerBlue";
                    Place("Cliff and trail wildflowers", "Environment/" + asset, point, .55f + Jitter(.16f));
                }
        }

        private void GrassTuft(DesignPackSurfaceMesh mesh, Vector2 point, float size)
        {
            for (int blade = 0; blade < 7; blade++)
            {
                var foot = point + new Vector2(Jitter(size * .29f), Jitter(.12f));
                Vector2 stem = new Vector2(Jitter(size * .62f), size + Jitter(size * .36f));
                Color leaf = Color.Lerp(new Color(.35f, .53f, .19f), new Color(.74f, .77f, .38f), (float)detail.NextDouble());
                mesh.Quad(foot - Vector2.right * .035f, foot + Vector2.right * .055f, foot + stem,
                    foot + stem * .46f - Vector2.right * .065f, leaf);
            }
        }

        private bool IsLandmarkClearance(Vector2 point)
        {
            foreach (var node in map.Nodes)
                if (Vector2.SqrMagnitude(node.ApproachPosition - map.Origin - point) < 5.29f) return true;
            if (Vector2.SqrMagnitude(point - new Vector2(74, 31.35f)) < 13.69f ||
                Vector2.SqrMagnitude(point - new Vector2(40, 51.2f)) < 11.56f) return true;
            Rect deck = DesignPackTidewindGeometry.LookoutDeck;
            return new Rect(deck.xMin - 1f, deck.yMin - 3f, deck.width + 2f, deck.height + 1f).Contains(point);
        }

        private static bool InGrove(Vector2 point, Vector2 center, Vector2 radii)
        {
            Vector2 delta = point - center;
            return Mathf.Pow(delta.x / radii.x, 2f) + Mathf.Pow(delta.y / radii.y, 2f) < 1f;
        }

        internal static void DecorateShortcut(Transform barrier, float width, bool vine, Material material)
        {
            string asset = vine ? "Environment/BushWhite" : "Environment/RockLarge";
            Sprite sprite = Sprite(asset);
            int count = vine ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                float offset = Mathf.Lerp(-width * .38f, width * .38f, i / (float)(count - 1));
                DesignPackWorldBuilder.Prop(barrier, vine ? "Tangled runners" : "Fallen masonry", sprite,
                    new Vector2(offset, -.39f), (vine ? 1.25f : 1.62f) + i % 2 * .22f, material);
            }
        }

        private float Jitter(float amount) => ((float)detail.NextDouble() * 2f - 1f) * amount;

        private static Sprite Sprite(string key)
            => Resources.Load<Sprite>("Art/" + key) ?? throw new InvalidOperationException("Missing Tidewind sprite: " + key);

        private SpriteRenderer Place(string name, string key, Vector2 point, float height)
            => DesignPackWorldBuilder.Prop(transform, name, Sprite(key), point, height, spriteLit).GetComponent<SpriteRenderer>();

        private void Collider(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(solids, "Foundation-" + name, point, size);

        private void Draw(string name, DesignPackSurfaceMesh form, int mode, int order)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(transform, false);
            var mesh = form.Create(name);
            owned.Add(mesh);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = surfaces[mode];
            renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}

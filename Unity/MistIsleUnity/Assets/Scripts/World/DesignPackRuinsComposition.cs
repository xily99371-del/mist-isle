using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    public sealed class DesignPackRuinsComposition : MonoBehaviour
    {
        private const int CourtOrder = -30950;
        private static readonly Color Limestone = new Color(.89f, .92f, 1f);
        private static readonly Color TideStone = new Color(.71f, .91f, 1f);
        private static readonly Color CrystalStone = new Color(.86f, .77f, 1f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material[] surfaces;
        private Material spriteLit;
        private Tilemap water;
        private TilemapRenderer waterTiles;
        private Texture2D shoreline;
        private Transform solids;
        private GameObject highWater;
        private GameObject lowBed;
        private GameObject poweredBridge;
        private GameObject tideRecovery;
        private GameObject crystalRecovery;
        private Light2D sluiceLight;

        public bool TideRecovered => tideRecovery.activeSelf;
        public bool CrystalRecovered => crystalRecovery.activeSelf;

        internal static void Attach(Transform mapRoot)
        {
            var host = new GameObject("Tidal ruins masonry and waterworks");
            host.transform.SetParent(mapRoot, false);
            var scenery = host.AddComponent<DesignPackRuinsComposition>();
            scenery.water = mapRoot.Find("Water").GetComponent<Tilemap>();
            scenery.solids = mapRoot.Find("Collision");
            scenery.Build();
        }

        private void Build()
        {
            spriteLit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            Shader shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            var stone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_026");
            if (shader == null || stone == null) throw new InvalidOperationException("M03 requires its masonry shader and stone tile.");
            var map = DesignPackCatalog.GetMap("M03");
            shoreline = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false, true)
                { name = "M03 actual terrain water masks", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            owned.Add(shoreline);
            UpdateShorelineTexture();
            surfaces = new Material[6];
            for (int mode = 0; mode < surfaces.Length; mode++)
            {
                var material = new Material(shader) { name = "Ruins masonry pass " + mode };
                material.SetFloat("_Mode", mode);
                material.SetTexture("_Stone", stone);
                material.SetTexture("_Shoreline", shoreline);
                surfaces[mode] = material;
                owned.Add(material);
            }

            var ground = new SurfaceMesh();
            ground.Rect(new Rect(0, 0, 112, 80), Limestone);
            Render(transform, "Continuous limestone and weathered banks", ground, 0, -31999);
            var canal = new SurfaceMesh();
            canal.Rect(new Rect(0, 0, 112, 80), Color.white);
            Render(transform, "Continuous flowing canal and pools", canal, 5, -31900);
            waterTiles = water.GetComponent<TilemapRenderer>();
            waterTiles.enabled = false;
            BuildBankFaces();
            BuildCourts();
            BuildLandmarks();
            BuildWaterworks();
            BuildConduitBridge();
            BuildRecovery();
        }

        private void UpdateShorelineTexture()
        {
            int width = shoreline.width, height = shoreline.height;
            var tiles = water.GetTilesBlock(new BoundsInt(0, 0, 0, width, height, 1));
            var pixels = new Color32[tiles.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    int wetNeighbours = 0;
                    if (x > 0 && tiles[i - 1] != null) wetNeighbours++;
                    if (x + 1 < width && tiles[i + 1] != null) wetNeighbours++;
                    if (y > 0 && tiles[i - width] != null) wetNeighbours++;
                    if (y + 1 < height && tiles[i + width] != null) wetNeighbours++;
                    pixels[i] = new Color32((byte)(wetNeighbours * 63), 0, tiles[i] != null ? (byte)255 : (byte)0, 255);
                }
            shoreline.SetPixels32(pixels);
            shoreline.Apply(false);
        }

        private bool Wet(int x, int y) => water.HasTile(new Vector3Int(x, y, 0));

        private void BuildBankFaces()
        {
            var banks = new SurfaceMesh();
            var lips = new SurfaceMesh();
            var falls = new SurfaceMesh();
            for (int y = 2; y < 79; y++)
                for (int x = 1; x < 111; x++)
                {
                    if (!HasFace(x, y)) continue;
                    int start = x;
                    while (x + 1 < 111 && x - start < 5 && HasFace(x + 1, y)) x++;
                    float depth = 1.03f + Mathf.Abs(Mathf.Sin(start * .43f + y * .31f)) * 1.2f;
                    float bend = .14f * Mathf.Sin(start * .38f);
                    Color color = start > 80 ? CrystalStone : Limestone;
                    banks.Quad(new Vector2(start, y - depth), new Vector2(x + 1, y - depth + bend),
                        new Vector2(x + 1, y + .1f), new Vector2(start, y + .1f), color);
                    lips.Rect(new Rect(start, y - .02f, x + 1 - start, .27f), new Color(.72f, .78f, .66f));

                    if (x - start < 2 || (start + y * 7) % 13 != 0 || y > 71) continue;
                    float centre = (start + x + 1) * .5f;
                    falls.Rect(new Rect(centre - .72f, y - depth - .48f, 1.44f, depth + .5f), Color.white);
                }
            Render(transform, "Continuous stone faces at actual wet banks", banks, 1, -31891);
            Render(transform, "Mossed bank coping", lips, 2, -31890);
            Render(transform, "Water falling through broken masonry", falls, 4, -31889);
        }

        private bool HasFace(int x, int y)
        {
            var wetNeighbour = new Vector2(x + .5f, y - .5f);
            return !Wet(x, y) && Wet(x, y - 1) && !DesignPackRuinsGeometry.SluiceBed.Contains(wetNeighbour);
        }

        private void BuildCourts()
        {
            AddCourt("Arrival compass mosaic", new Vector2(15, 39), new Vector2(5.3f, 4.2f), Limestone);
            AddCourt("Tide temple forecourt", new Vector2(27.6f, 56.55f), new Vector2(5.9f, 4.7f), TideStone);
            AddCourt("Tide Seal arena", DesignPackRuinsGeometry.TideCourt, new Vector2(6.05f, 4.85f), TideStone);
            AddCourt("Crystal Seal arena", DesignPackRuinsGeometry.CrystalCourt, new Vector2(6.2f, 3.85f), CrystalStone);
            var paving = new SurfaceMesh();
            paving.Rect(new Rect(47.2f, 25.45f, 15.6f, 3.1f), Limestone);
            paving.Rect(new Rect(46.9f, 41.55f, 3.1f, 2.9f), TideStone);
            paving.Rect(new Rect(60f, 41.55f, 3.3f, 2.9f), TideStone);
            paving.Rect(new Rect(54.45f, 70.9f, 3.1f, 6.6f), Limestone);
            Render(transform, "South causeway and ferry landings", paving, 2, CourtOrder - 5);

            var steps = new SurfaceMesh();
            AddSteps(steps, new Vector2(28.5f, 50f), 2.6f, 5, TideStone);
            AddSteps(steps, new Vector2(91, 42.45f), 3.6f, 6, CrystalStone);
            AddSteps(steps, new Vector2(56, 72), 3.05f, 10, Limestone);
            Render(transform, "Walkable cut-stone stairs", steps, 2, CourtOrder + 1);
        }

        private void AddCourt(string name, Vector2 centre, Vector2 radii, Color tint)
        {
            var mesh = new SurfaceMesh();
            mesh.Disc(centre, radii, tint);
            Render(transform, name, mesh, 3, CourtOrder);
        }

        private static void AddSteps(SurfaceMesh target, Vector2 start, float width, int count, Color tint)
        {
            for (int step = 0; step < count; step++)
            {
                float y = start.y + step * .36f;
                target.Rect(new Rect(start.x - width * .5f, y, width, .36f), tint * .95f);
                target.Rect(new Rect(start.x - width * .5f, y, width, .08f), new Color(.39f, .43f, .53f));
            }
        }

        private void BuildLandmarks()
        {
            var templeFoot = new Vector2(28.5f, 60.4f);
            float templeWidth = SpriteProp(transform, "M03_TIDE_TEMPLE_Art", "MapDesignAdditions/TideTempleColonnadeV1", templeFoot, 6.8f).bounds.size.x;
            foreach (float part in new[] { -.453f, -.315f, -.167f, .177f, .325f, .453f })
                Foundation("Tide temple pillar foot", templeFoot + new Vector2(part * templeWidth, .55f), new Vector2(1.35f, .72f));
            Foundation("Closed tide temple rear wall", templeFoot + Vector2.up * .78f, new Vector2(templeWidth * .29f, .92f));

            var archiveFoot = new Vector2(91, 38.25f);
            float archiveWidth = SpriteProp(transform, "M03_CRYSTAL_ARCHIVE_Art", "MapDesignAdditions/CrystalArchiveFacadeV1", archiveFoot, 6.9f).bounds.size.x;
            Foundation("Archive masonry foundation", archiveFoot + Vector2.up * .63f, new Vector2(archiveWidth * .94f, 1.15f));
            AddArch("West arrival ruin arch", new Vector2(8, 39.8f), 4.05f);
            AddArch("North lighthouse road arch", new Vector2(56, 77.15f), 4.15f);
            AddArch("Broken causeway arch", new Vector2(68.5f, 29.1f), 3.35f);
            AddArch("Crystal court arch", new Vector2(91, 60.5f), 4.4f);
            foreach (var point in new[] { new Vector2(10, 35), new Vector2(18, 43), new Vector2(23, 49), new Vector2(32, 50),
                new Vector2(45, 42), new Vector2(62.5f, 41.25f), new Vector2(68.7f, 48.5f), new Vector2(72.5f, 43.5f),
                new Vector2(82.7f, 35.4f), new Vector2(100.7f, 36.5f), new Vector2(87.1f, 57.5f), new Vector2(96.3f, 54.8f),
                new Vector2(50.4f, 68.15f), new Vector2(58.5f, 73.7f) })
            {
                if (Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y))) continue;
                Pillar(transform, "Weathered pillar", point, .57f, 2.4f + .8f * Mathf.Abs(Mathf.Sin(point.x)), point.x > 80 ? CrystalStone : Limestone, true);
            }
            foreach (var point in new[] { new Vector2(13, 34), new Vector2(11, 43), new Vector2(20, 35), new Vector2(21, 62),
                new Vector2(35, 64), new Vector2(44, 56.9f), new Vector2(36, 32), new Vector2(44, 24), new Vector2(68, 28),
                new Vector2(63, 46.9f), new Vector2(69, 42), new Vector2(73, 48), new Vector2(80, 31), new Vector2(84, 42),
                new Vector2(101, 32), new Vector2(105, 37), new Vector2(85.5f, 54), new Vector2(97, 57), new Vector2(101, 61) })
            {
                string asset = point.x > 77f ? "MapDesignAdditions/CrystalClusterV1" : "Environment/FlowerBlue";
                SpriteProp(transform, "Bank detail", asset, point, point.x > 77f ? 1.55f : .9f);
            }
            Light(transform, "Temple reflected daylight", templeFoot + new Vector2(0, 2.2f), new Color(.4f, .84f, 1), 6.8f, .21f);
            Light(transform, "Archive shelf light", archiveFoot + new Vector2(0, 2.4f), new Color(.74f, .54f, 1), 7.6f, .21f);
        }

        private void BuildWaterworks()
        {
            highWater = Child(transform, "Raised sluice water and closed weir").gameObject;
            lowBed = Child(transform, "Exposed walkable sluice bed").gameObject;
            var curtain = new SurfaceMesh();
            curtain.Rect(new Rect(34, 52.03f, 8, 3.9f), Color.white);
            Render(highWater.transform, "Sluice spill curtain", curtain, 4, -31885);
            var grating = new SurfaceMesh();
            for (int i = 0; i < 8; i++)
                grating.Rect(new Rect(34.25f + i, 55.8f, .15f, 1.25f), new Color(.54f, .62f, .73f));
            grating.Rect(new Rect(34, 56.56f, 8, .32f), Limestone);
            Render(highWater.transform, "Eight stone sluice teeth", grating, 2, CourtOrder);
            var exposed = new SurfaceMesh();
            exposed.Rect(DesignPackRuinsGeometry.SluiceBed, TideStone);
            AddSteps(exposed, new Vector2(38, 52.05f), 7.4f, 4, Limestone);
            Render(lowBed.transform, "Unearthed cross-channel steps", exposed, 2, CourtOrder + 1);
            Pillar(transform, "Western water gate pier", new Vector2(33.85f, 56.1f), .57f, 2.8f, Limestone, true);
            Pillar(transform, "Eastern water gate pier", new Vector2(42.25f, 56.1f), .57f, 2.8f, Limestone, true);
            Pillar(transform, "Water level switch", new Vector2(38, 51.5f), .54f, 1.25f, TideStone, false);
            sluiceLight = Light(transform, "Sluice indicator", new Vector2(38, 52.5f), new Color(.28f, .76f, 1f), 3f, .17f);
            foreach (var point in new[] { DesignPackRuinsGeometry.WestPier, DesignPackRuinsGeometry.EastPier })
            {
                Pillar(transform, "Ferry mooring stone", point + new Vector2(0, 1.2f), .55f, 1.5f, TideStone, true);
                Light(transform, "Mooring light", point + new Vector2(0, 1.4f), new Color(.54f, .85f, 1), 2.25f, .19f);
            }
            SetSluiceOpen(false);

            // Half-submerged masonry outside the ferry lane makes the deep canal
            // read as a flooded ruin rather than a clear gap in the artwork.
            foreach (var point in new[] { new Vector2(51.7f, 39.1f), new Vector2(53.45f, 46.95f), new Vector2(57.6f, 47.5f),
                new Vector2(58.8f, 40.05f), new Vector2(77.75f, 43.45f), new Vector2(97.15f, 47.65f) })
            {
                if (!Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y))) continue;
                Pillar(transform, "Waterlogged pier remnant", point, .78f, 1.05f, TideStone, false);
            }
        }

        private void BuildConduitBridge()
        {
            poweredBridge = Child(transform, "Powered crystal bridge").gameObject;
            var deck = new SurfaceMesh();
            deck.Rect(DesignPackRuinsGeometry.CrystalSpan, CrystalStone);
            AddSteps(deck, new Vector2(91, 45.03f), 3.82f, 19, CrystalStone);
            Render(poweredBridge.transform, "Raised crystal causeway", deck, 2, CourtOrder + 1);
            var edge = new SurfaceMesh();
            edge.Rect(new Rect(89, 45, .22f, 7), new Color(.68f, .57f, .94f));
            edge.Rect(new Rect(92.78f, 45, .22f, 7), new Color(.68f, .57f, .94f));
            Render(poweredBridge.transform, "Power traces along both rails", edge, 2, CourtOrder + 2);
            foreach (var point in new[] { new Vector2(89.25f, 45.5f), new Vector2(92.75f, 45.5f), new Vector2(89.25f, 51.6f), new Vector2(92.75f, 51.6f) })
                SpriteProp(poweredBridge.transform, "Charged bridge crystal", "MapDesignAdditions/CrystalClusterV1", point, 1.34f);
            Pillar(transform, "Conduit control pedestal", new Vector2(91, 34), .64f, 1.55f, CrystalStone, false);
            SpriteProp(transform, "Conduit core crystal", "MapDesignAdditions/CrystalClusterV1", new Vector2(91, 35), 1.16f);
            SetConduitPowered(false);
        }

        private void BuildRecovery()
        {
            tideRecovery = Child(transform, "Tide Seal restored shallow habitat").gameObject;
            crystalRecovery = Child(transform, "Crystal Seal restored archive relay").gameObject;
            foreach (var point in new[] { new Vector2(62.8f, 42f), new Vector2(64.9f, 41.1f), new Vector2(68.4f, 41.5f) })
            {
                SpriteProp(tideRecovery.transform, "Returned shallow-water shells", "MapDesignAdditions/ShellBankV1", point, .65f);
                Light(tideRecovery.transform, "Tide Seal pool glimmer", point, new Color(.34f, .89f, 1f), 2.9f, .29f);
            }
            foreach (var point in new[] { new Vector2(86.4f, 54.75f), new Vector2(96.3f, 55.45f), new Vector2(89.5f, 59.1f), new Vector2(101, 42) })
            {
                SpriteProp(crystalRecovery.transform, "Relit archive prism", "MapDesignAdditions/CrystalClusterV1", point, 1.45f);
                Light(crystalRecovery.transform, "Crystal Seal relay light", point + Vector2.up, new Color(.72f, .44f, 1), 3.75f, .42f);
            }
            ApplyGuardianRecovery(false, false);
        }

        internal void SetSluiceOpen(bool open)
        {
            UpdateShorelineTexture();
            highWater.SetActive(!open);
            lowBed.SetActive(open);
            sluiceLight.intensity = open ? .5f : .17f;
        }

        internal void SetConduitPowered(bool powered) => poweredBridge.SetActive(powered);

        internal void ApplyGuardianRecovery(bool tide, bool crystal)
        {
            tideRecovery.SetActive(tide);
            crystalRecovery.SetActive(crystal);
        }

        internal Transform BuildFloatingDeck(Transform parent)
        {
            Transform host = Child(parent, "Masonry ferry deck and hull");
            var hull = new SurfaceMesh();
            hull.Disc(new Vector2(0, -.5f), new Vector2(1.98f, 1.32f), new Color(.38f, .63f, .84f));
            Render(host, "Tapered blue stone hull", hull, 2, CourtOrder + 2);
            var plate = new SurfaceMesh();
            plate.Disc(Vector2.zero, new Vector2(1.96f, 1.15f), TideStone);
            Render(host, "Rideable ferry mosaic", plate, 3, CourtOrder + 3);
            var ripple = new SurfaceMesh();
            ripple.Rect(new Rect(-1.22f, -2.06f, 2.44f, 1.28f), new Color(.87f, .98f, 1, .65f));
            Render(host, "Ferry wake and drips", ripple, 4, CourtOrder);
            return host;
        }

        private void AddArch(string name, Vector2 point, float height)
        {
            float width = SpriteProp(transform, name, "MapDesignAdditions/StoneArch", point, height).bounds.size.x;
            foreach (float side in new[] { -.34f, .34f })
                Foundation(name + " pillar foot", point + new Vector2(width * side, .45f), new Vector2(width * .21f, .63f));
        }

        private void Pillar(Transform parent, string name, Vector2 point, float width, float height, Color tint, bool solid)
        {
            Transform host = Child(parent, name);
            host.localPosition = point;
            var stone = new SurfaceMesh();
            float w = width * .5f;
            stone.Disc(new Vector2(0, .29f), new Vector2(w * 1.4f, .38f), tint * .68f);
            stone.Disc(new Vector2(0, .37f), new Vector2(w * 1.28f, .31f), tint * .9f);
            stone.Quad(new Vector2(-w, .34f), new Vector2(-w * .48f, .56f),
                new Vector2(-w * .38f, height - .3f), new Vector2(-w * .88f, height - .42f), tint * 1.04f);
            stone.Quad(new Vector2(-w * .48f, .56f), new Vector2(w * .44f, .51f),
                new Vector2(w * .44f, height - .18f), new Vector2(-w * .38f, height - .3f), tint * .91f);
            stone.Quad(new Vector2(w * .44f, .51f), new Vector2(w, .43f),
                new Vector2(w * .86f, height - .28f), new Vector2(w * .44f, height - .18f), tint * .61f);
            stone.Disc(new Vector2(0, height - .28f), new Vector2(w * 1.25f, .26f), tint * .8f);
            stone.Disc(new Vector2(-w * .11f, height - .17f), new Vector2(w * 1.19f, .23f), tint * 1.09f);
            Render(host, "Stone shaft and coping", stone, 2, Mathf.RoundToInt(-host.position.y * 100));
            if (solid) Foundation(name + " footprint", point + Vector2.up * .25f, new Vector2(width * 1.2f, .52f));
        }

        private void Foundation(string name, Vector2 centre, Vector2 size)
        {
            Transform host = Child(solids, "Foundation-" + name);
            host.localPosition = centre;
            host.gameObject.AddComponent<BoxCollider2D>().size = size;
        }

        private SpriteRenderer SpriteProp(Transform parent, string name, string resource, Vector2 point, float height)
        {
            Sprite sprite = Resources.Load<Sprite>("Art/" + resource);
            if (sprite == null) throw new InvalidOperationException("Missing standalone ruins sprite: " + resource);
            var host = Child(parent, name);
            float scale = height / sprite.bounds.size.y;
            host.localScale = Vector3.one * scale;
            host.localPosition = (Vector3)point - new Vector3(sprite.bounds.center.x, sprite.bounds.min.y) * scale;
            var renderer = host.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteLit;
            renderer.sortingOrder = Mathf.RoundToInt(-(parent.position.y + point.y + .14f) * 100);
            return renderer;
        }

        private static Light2D Light(Transform parent, string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = Child(parent, name);
            host.localPosition = point;
            var light = host.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightInnerRadius = radius * .08f;
            light.pointLightOuterRadius = radius;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private void Render(Transform parent, string name, SurfaceMesh data, int mode, int order)
        {
            if (data.Vertices.Count == 0) return;
            Transform host = Child(parent, name);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(data.Vertices);
            mesh.SetUVs(0, data.UV);
            mesh.SetColors(data.Colors);
            mesh.SetTriangles(data.Triangles, 0);
            owned.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var render = host.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterial = surfaces[mode];
            render.sortingOrder = order;
        }

        private static Transform Child(Transform parent, string name)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            return host;
        }

        private void OnDestroy()
        {
            if (waterTiles != null) waterTiles.enabled = true;
            foreach (var item in owned)
            {
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
            }
        }

        private sealed class SurfaceMesh
        {
            internal readonly List<Vector3> Vertices = new List<Vector3>();
            internal readonly List<Vector2> UV = new List<Vector2>();
            internal readonly List<Color> Colors = new List<Color>();
            internal readonly List<int> Triangles = new List<int>();

            internal void Rect(Rect r, Color color) => Quad(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin),
                new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), color);

            internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
            {
                int i = Vertices.Count;
                Add(a, Vector2.zero, color);
                Add(b, Vector2.right, color);
                Add(c, Vector2.one, color);
                Add(d, Vector2.up, color);
                Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2);
                Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 3);
            }

            internal void Disc(Vector2 centre, Vector2 radii, Color color)
            {
                const int segments = 48;
                int first = Vertices.Count;
                Add(centre, Vector2.one * .5f, color);
                for (int i = 0; i <= segments; i++)
                {
                    float radians = i * Mathf.PI * 2 / segments;
                    var radial = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                    Add(centre + Vector2.Scale(radial, radii), (radial + Vector2.one) * .5f, color);
                    if (i == 0) continue;
                    Triangles.Add(first); Triangles.Add(first + i); Triangles.Add(first + i + 1);
                }
            }

            private void Add(Vector2 point, Vector2 uv, Color color)
            {
                Vertices.Add(point);
                UV.Add(uv);
                Colors.Add(color);
            }
        }
    }
}

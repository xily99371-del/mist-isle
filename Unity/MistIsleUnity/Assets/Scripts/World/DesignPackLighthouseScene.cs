using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    public sealed class DesignPackLighthouseScene : MonoBehaviour
    {
        private const int FloorOrder = -31000;
        private static readonly Color Ivory = new Color(.99f, .94f, .87f);
        private static readonly Color Lavender = new Color(.92f, .84f, 1f);
        private static readonly Color Gold = new Color(1f, .78f, .39f);
        private static readonly Color[] SealColors = {
            new Color(.52f, .97f, .39f), new Color(.27f, .81f, 1f), new Color(.78f, .54f, 1f)
        };
        private readonly List<UnityEngine.Object> materialsAndMeshes = new List<UnityEngine.Object>();
        private readonly GameObject[] sealLights = new GameObject[3];
        private Material[] surfaces;
        private Material spriteLit;
        private Transform solids;
        private Tilemap water;
        private TilemapRenderer tileWater;
        private Transform leftLeaf;
        private Transform rightLeaf;
        private SpriteRenderer gateFrame;
        private Transform traveler;
        private bool gateOpen;
        private Light2D lampRoom;
        private GameObject relitWindows;
        private GameObject returnGuides;
        private Transform beam;
        private float openTime;
        private Action completeOpening;
        public bool IsGateOpening => completeOpening != null;
        public bool BeaconRelit => lampRoom != null && lampRoom.enabled;

        internal static void Attach(Transform map, CoastalWorldLayout layout)
        {
            var root = Child(map, "Lighthouse cliffs, stairs and lamphouse");
            var stage = root.gameObject.AddComponent<DesignPackLighthouseScene>();
            stage.water = map.Find("Water").GetComponent<Tilemap>();
            stage.solids = map.Find("Collision");
            stage.Build(layout);
        }

        private void Build(CoastalWorldLayout layout)
        {
            spriteLit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            var stone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/Lighthouse/Tile_026");
            var mask = Shoreline();
            surfaces = new Material[10];
            for (int mode = 0; mode < surfaces.Length; mode++)
            {
                var material = new Material(shader) { name = "Lighthouse surface " + mode };
                material.SetFloat("_Mode", mode);
                material.SetTexture("_Stone", stone);
                material.SetTexture("_Shoreline", mask);
                material.SetVector("_MapExtent", new Vector4(80, 64, 0, 0));
                material.SetFloat("_ClifftopGrass", 1);
                surfaces[mode] = material;
                materialsAndMeshes.Add(material);
            }

            var paving = new DesignPackSurfaceMesh();
            paving.Rect(new Rect(0, 0, 80, 64), Ivory);
            Draw(transform, "Sun-worn cliff paving", paving, 0, -31999);
            var sea = new DesignPackSurfaceMesh();
            sea.Rect(new Rect(0, 0, 80, 64), Color.white);
            Draw(transform, "Animated deep sea on the real shoreline", sea, 5, -31900);
            var horizon = new DesignPackSurfaceMesh();
            horizon.Rect(new Rect(0, 64, 80, 18), Color.white);
            Draw(transform, "Open sea beyond the summit", horizon, 8, -31900);
            tileWater = water.GetComponent<TilemapRenderer>();
            tileWater.enabled = false;

            BuildCliffs();
            BuildWalkableFeatures(layout);
            BuildGate();
            BuildTower();
            BuildFoliage();
            SetInsertedSeals(0);
            SetRecovered(false);
        }

        private Texture2D Shoreline()
        {
            const int width = 80, height = 64;
            var ground = transform.parent.Find("Ground").GetComponent<Tilemap>();
            var tiles = ground.GetTilesBlock(new BoundsInt(0, 0, 0, width, height, 1));
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int neighbours = 0;
                    if (Wet(x - 1, y)) neighbours++;
                    if (Wet(x + 1, y)) neighbours++;
                    if (Wet(x, y - 1)) neighbours++;
                    if (Wet(x, y + 1)) neighbours++;
                    int index = y * width + x;
                    string tileName = tiles[index] != null ? tiles[index].name : string.Empty;
                    bool paved = tileName.EndsWith("_024", StringComparison.Ordinal) || tileName.EndsWith("_025", StringComparison.Ordinal)
                        || tileName.EndsWith("_026", StringComparison.Ordinal) || tileName.EndsWith("_027", StringComparison.Ordinal);
                    pixels[index] = new Color32((byte)(63 * neighbours), paved ? (byte)255 : (byte)0, Wet(x, y) ? (byte)255 : (byte)0, 255);
                }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = "Lighthouse terrain shoreline", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            materialsAndMeshes.Add(texture);
            return texture;
        }

        private bool Wet(int x, int y) => x < 0 || x >= 80 || y < 0 || y >= 64 || water.HasTile(new Vector3Int(x, y, 0));

        private void BuildCliffs()
        {
            var terraces = new DesignPackSurfaceMesh();
            var banks = new DesignPackSurfaceMesh();
            var spillways = new DesignPackSurfaceMesh();
            foreach (int baseY in new[] { 15, 28, 48, 57 })
                for (int x = 2; x < 78;)
                {
                    if (!WallFoot(x, baseY)) { x++; continue; }
                    int start = x++;
                    while (x < 78 && x - start < 4 && WallFoot(x, baseY)) x++;
                    float height = baseY == 57 ? 1.75f : baseY == 28 ? 3.45f : 2.85f;
                    AddRockFace(terraces, start, x, baseY - .14f, height);
                }
            for (int y = 4; y < 63; y++)
                for (int x = 1; x < 79;)
                {
                    if (Wet(x, y) || !Wet(x, y - 1)) { x++; continue; }
                    int start = x++;
                    while (x < 79 && x - start < 5 && !Wet(x, y) && Wet(x, y - 1)) x++;
                    float height = 1.85f + Mathf.Abs(Mathf.Sin(y * .31f + start * .43f)) * 2.25f;
                    AddRockFace(banks, start, x, y - height, height);
                    if (x - start < 2 || (start + y * 3) % 9 != 0) continue;
                    float centre = (start + x) * .5f;
                    spillways.Rect(new Rect(centre - .65f, y - height - .68f, 1.3f, height + .7f), new Color(.89f, .99f, 1f, .89f));
                }
            Draw(transform, "Continuous coastal rock faces", banks, 6, FloorOrder - 13);
            Draw(transform, "Continuous upper cliff shelves", terraces, 6, FloorOrder + 21);
            Draw(transform, "Terrace waterfalls", spillways, 4, FloorOrder - 12);
        }

        private bool WallFoot(int x, int y)
            => !Wet(x, y) && DesignPackLighthouseGeometry.IsTierWall(new Vector2(x + .5f, y + .5f));

        private static void AddRockFace(DesignPackSurfaceMesh mesh, float from, float to, float y, float height)
        {
            float Foot(float x) => y + Mathf.Sin(x * .7f + y) * .18f;
            float Crest(float x) => y + height + Mathf.Sin(x * .48f + y) * .38f + Mathf.Sin(x * 1.75f) * .19f;
            // Adjacent rock facets share exact vertices along the coast.
            mesh.Quad(new Vector2(from, Foot(from)), new Vector2(to, Foot(to)),
                new Vector2(to, Crest(to)), new Vector2(from, Crest(from)),
                Color.Lerp(Color.white, Lavender, Mathf.Abs(Mathf.Sin(from * .39f)) * .28f));
        }

        private void BuildWalkableFeatures(CoastalWorldLayout layout)
        {
            AddCourt("Resonance plaza inlaid circle", new Vector2(40, 36.4f), new Vector2(7.6f, 5.25f), Ivory);
            AddCourt("Observer's fourth trial court", new Vector2(40, 54.1f), new Vector2(7.75f, 2.96f), Ivory);
            AddCourt("Final arena mosaic", new Vector2(40, 60.35f), new Vector2(8.05f, 2.78f), Lavender);
            BuildObservatoryCourt();
            var lower = new DesignPackSurfaceMesh();
            Stair(lower, 39, 4, 9, 4.4f, Ivory);
            Stair(lower, 36.65f, 13.55f, 17.8f, 6.3f, Ivory);
            Stair(lower, 35.2f, 26.85f, 31.25f, 6.32f, Ivory);
            Stair(lower, 20.2f, 27.8f, 31.45f, 3.8f, Lavender);
            Stair(lower, 52.05f, 27.2f, 31.45f, 3.9f, Ivory);
            Stair(lower, 40, 45.6f, 51.2f, 5.5f, Ivory);
            Stair(lower, 40, 56.35f, 58.85f, 5.4f, Ivory);
            Draw(transform, "Travellable stone stair flights", lower, 2, FloorOrder + 2);

            var camp = SpriteProp("Halfway camp shelter", "Environment/Tent", new Vector2(16.2f, 29.05f), 3.1f);
            Foundation("Halfway shelter", new Vector2(16.2f, 29.7f), new Vector2(camp.bounds.size.x * .67f, 1f));
            SpriteProp("Halfway camp supplies", "Environment/Crate", new Vector2(20.2f, 30.1f), .86f);
            PointLight(transform, "Welcoming fire at the halfway camp", new Vector2(19, 29.65f), new Color(1f, .63f, .29f), 4.5f, .46f);

            var threshold = Barrier("Final arena veiled threshold", DesignPackLighthouseGeometry.FinalOpening);
            var mist = new DesignPackSurfaceMesh();
            mist.Rect(new Rect(36, 57.24f, 8f, 1.55f), new Color(.62f, .58f, 1f, .62f));
            Draw(threshold, "Observer's sealed veil", mist, 7, -5710);
            layout.RegisterBarrierOnly(DesignPackLighthouseGeometry.Threshold, threshold.gameObject);

            var broken = Barrier("Collapsed eastern return flight", DesignPackLighthouseGeometry.ShortcutOpening);
            var rock = new DesignPackSurfaceMesh();
            AddRockFace(rock, 56, 61, 47.86f, 2.85f);
            Draw(broken, "Unopened east shelf", rock, 6, FloorOrder + 21);
            var shortcut = Child(transform, "Opened eastern return stairs");
            var stair = new DesignPackSurfaceMesh();
            Stair(stair, 58.5f, 45.6f, 51.75f, 4.45f, Lavender);
            Draw(shortcut, "Walkable eastern return flight", stair, 2, FloorOrder + 5);
            shortcut.gameObject.SetActive(false);
            layout.RegisterField(DesignPackLighthouseGeometry.Shortcut, broken.gameObject, null, shortcut.gameObject);
            returnGuides = Child(transform, "Restored path lamps").gameObject;
            foreach (Vector2 location in new[] { new Vector2(55.6f, 52), new Vector2(60.8f, 46.15f),
                new Vector2(54.7f, 39), new Vector2(49.8f, 32.45f), new Vector2(49.25f, 24.45f), new Vector2(43, 19.65f) })
                PointLight(returnGuides.transform, "Warm return light", location, Gold, 3.5f, .38f);
            SpriteProp("East return sign", "Environment/Signpost", new Vector2(56.95f, 52.1f), 1.4f);
        }

        private void BuildObservatoryCourt()
        {
            var baseRing = new DesignPackSurfaceMesh();
            baseRing.Disc(new Vector2(40, 60.09f), new Vector2(8.23f, 2.87f), new Color(.68f, .67f, .77f));
            Draw(transform, "Raised rim of the observatory court", baseRing, 2, FloorOrder - 1);
            var compass = new DesignPackSurfaceMesh();
            foreach (float direction in new[] { 0f, 90f, 180f, 270f })
            {
                float angle = direction * Mathf.Deg2Rad;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var flank = new Vector2(-outward.y, outward.x) * .29f;
                Vector2 middle = new Vector2(40, 60.35f) + Vector2.Scale(outward, new Vector2(4.88f, 1.46f));
                Vector2 point = middle + outward * (Mathf.Abs(outward.x) > .5f ? 1.25f : .68f);
                compass.Quad(middle - outward * .45f, middle - flank, point, middle + flank, Gold);
            }
            Draw(transform, "Gold compass points around the Observer", compass, 2, FloorOrder + 6);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 point = new Vector2(40 + side * 6.9f, 60.7f);
                var obelisk = new DesignPackSurfaceMesh();
                obelisk.Rect(new Rect(point.x - .73f, point.y, 1.46f, .47f), Ivory);
                obelisk.Quad(point + new Vector2(-.49f, .39f), point + new Vector2(.49f, .39f),
                    point + new Vector2(.37f, 3.0f), point + new Vector2(-.37f, 3.0f), Lavender);
                obelisk.Disc(point + Vector2.up * 3.22f, new Vector2(.32f, .36f), Gold);
                Draw(transform, "Observatory lantern obelisk", obelisk, 2, -6070);
                Foundation("Observatory obelisk", point + Vector2.up * .27f, new Vector2(1.27f, .54f));
                PointLight(transform, "Lantern on the final terrace", point + Vector2.up * 2.6f, Gold, 5.1f, .28f);
            }
        }

        private void BuildGate()
        {
            const float frameHeight = 8.05f;
            gateFrame = SpriteProp("Three seals permanent stone arch", "MapDesignAdditions/ThreeSealArchV1", new Vector2(40, 48.64f), frameHeight);
            gateFrame.sortingOrder = -4860;
            float width = gateFrame.bounds.size.x;
            // The original fourteen-tile gate breach contains permanent column feet.
            // Its central four-unit portal is the route left after the shutter opens.
            Foundation("Western Three Seal arch foot", new Vector2(35.55f, 49), new Vector2(5.1f, 1.32f));
            Foundation("Eastern Three Seal arch foot", new Vector2(44.45f, 49), new Vector2(5.1f, 1.32f));
            float portal = Mathf.Clamp(width * .34f, 4.1f, 5.2f);
            leftLeaf = DoorLeaf("West bronze tide shutter", -portal * .5f, portal * .5f);
            rightLeaf = DoorLeaf("East bronze tide shutter", 0, portal * .5f);

            Vector2[] sockets = { new Vector2(36.95f, 36.15f), new Vector2(40, 37.68f), new Vector2(43.05f, 36.15f) };
            for (int i = 0; i < sockets.Length; i++)
            {
                var pedestal = new DesignPackSurfaceMesh();
                pedestal.Disc(sockets[i], new Vector2(.88f, .62f), Lavender);
                Draw(transform, "Limestone seal socket " + i, pedestal, 3, FloorOrder + 3);
                var active = Child(transform, "Placed seal " + i);
                var crystal = new DesignPackSurfaceMesh();
                Vector2 p = sockets[i];
                crystal.Quad(p, p + new Vector2(.48f, .68f), p + new Vector2(0, 1.6f), p + new Vector2(-.48f, .68f), SealColors[i]);
                Draw(active, "Floating seal glyph", crystal, 7, Mathf.RoundToInt(-p.y * 100) + 1);
                PointLight(active, "Placed seal light", p + Vector2.up * .6f, SealColors[i], 3.4f, .58f);
                sealLights[i] = active.gameObject;
            }
        }

        private Transform DoorLeaf(string name, float x, float width)
        {
            var pivot = Child(transform, name);
            var mesh = new DesignPackSurfaceMesh();
            mesh.Rect(new Rect(40 + x, 48.76f, width, 6.15f), new Color(.35f, .57f, .83f));
            for (int bar = 0; bar < 4; bar++)
                mesh.Rect(new Rect(40 + x + .08f + width * .23f * bar, 49.07f, .062f, 5.7f), Gold);
            mesh.Rect(new Rect(40 + x, 48.77f, width, .12f), Gold);
            Draw(pivot, "Sliding painted door", mesh, 2, -4863);
            return pivot;
        }

        private void BuildTower()
        {
            var feet = new Vector2(40, 62.1f);
            var tower = SpriteProp("M04 lighthouse tower", "MapDesignAdditions/LighthouseTowerUnlitV2", feet, 10.6f);
            tower.sortingOrder = -6210;
            Vector2 glass = feet + Vector2.up * 7.92f;
            lampRoom = PointLight(transform, "Restored lantern room", glass, Gold, 4.2f, .81f);
            relitWindows = Child(transform, "Warm glass as routes reopen").gameObject;
            var panes = new DesignPackSurfaceMesh();
            panes.Rect(new Rect(38.95f, glass.y - .39f, 2.1f, .93f), new Color(1, .73f, .27f, .72f));
            Draw(relitWindows.transform, "Golden lamphouse illumination", panes, 7, -6209);
            beam = Child(relitWindows.transform, "Sweeping light through sea air");
            beam.localPosition = glass;
            beam.localRotation = Quaternion.Euler(0, 0, -90);
            var cone = new DesignPackSurfaceMesh();
            cone.Quad(new Vector2(0, -.11f), new Vector2(30, -5.6f), new Vector2(30, 5.6f), new Vector2(0, .11f), Gold);
            Draw(beam, "Volumetric beacon cone", cone, 9, FloorOrder + 32);
        }

        private void BuildFoliage()
        {
            foreach (Vector2 p in new[] { new Vector2(29, 10.5f), new Vector2(45, 7.65f), new Vector2(19, 19.1f),
                new Vector2(29, 23), new Vector2(49, 21.2f), new Vector2(61, 25.85f), new Vector2(14, 34.6f),
                new Vector2(25, 37.2f), new Vector2(50, 37.5f), new Vector2(61, 34.5f), new Vector2(65, 45.1f),
                new Vector2(25, 47.05f), new Vector2(21, 52.45f), new Vector2(53, 55), new Vector2(27, 60.4f),
                new Vector2(51, 61.3f) })
            {
                if (Wet(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) continue;
                SpriteProp("Clifftop tree", "Environment/Tree", p, 3.95f + Mathf.Abs(Mathf.Sin(p.x)) * .85f);
                Foundation("Clifftop tree trunk", p + Vector2.up * .26f, new Vector2(.8f, .52f));
                SpriteProp("Violet clifftop flowers", "Environment/BushPink", p + new Vector2(1.25f, -.2f), 1.09f);
                SpriteProp("Pale clifftop flowers", "Environment/FlowerWhite", p + new Vector2(-1.05f, .25f), .89f);
            }
            AddArch("South landing arch", new Vector2(39, 6), 4.7f);
            AddArch("West colonnade arch", new Vector2(19.65f, 40), 4.5f);
            AddArch("East lookout arch", new Vector2(64, 44.8f), 4.45f);
            AddArch("Pillars at the lighthouse forecourt", new Vector2(31, 55.2f), 4.3f);
            foreach (Vector2 p in new[] { new Vector2(34, 12), new Vector2(41.8f, 14.8f), new Vector2(21, 34.5f),
                new Vector2(26.5f, 35), new Vector2(49.2f, 40.5f), new Vector2(56.1f, 42.45f), new Vector2(32, 53.35f),
                new Vector2(47, 55.7f), new Vector2(36.9f, 59.2f), new Vector2(45, 60) })
            {
                SpriteProp("Ledge flowers", "Environment/FlowerBlue", p, .8f);
                SpriteProp("Weathered clifftop stone", "Environment/RockSmall", p + new Vector2(.8f, .16f), .68f);
            }
            var flowerBanks = new[] { new Vector2(32.6f, 5.9f), new Vector2(49.5f, 10), new Vector2(25.2f, 13.8f),
                new Vector2(48.75f, 16.85f), new Vector2(20.1f, 24.75f), new Vector2(25.3f, 26f), new Vector2(55, 24.65f),
                new Vector2(13, 31.75f), new Vector2(22.75f, 32.55f), new Vector2(31.75f, 35.7f), new Vector2(45.9f, 35.1f),
                new Vector2(67.1f, 36.45f), new Vector2(13.9f, 40.95f), new Vector2(24.9f, 41.6f), new Vector2(31.7f, 45.85f),
                new Vector2(47.5f, 46.15f), new Vector2(62.65f, 47.1f), new Vector2(23.3f, 52), new Vector2(30.1f, 51.4f),
                new Vector2(49, 51.35f), new Vector2(65, 51.7f), new Vector2(30.4f, 60.4f), new Vector2(48.7f, 60.66f) };
            foreach (Vector2 p in flowerBanks)
            {
                if (Wet(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) continue;
                SpriteProp("Coastal heather", "Environment/BushPink", p, 1.3f + Mathf.Abs(Mathf.Sin(p.x)) * .5f);
                SpriteProp("Cream flowers between rocks", "Environment/FlowerWhite", p + new Vector2(.88f, -.31f), .93f);
            }
        }

        private void AddCourt(string name, Vector2 centre, Vector2 radii, Color tint)
        {
            var mesh = new DesignPackSurfaceMesh();
            mesh.Disc(centre, radii, tint);
            Draw(transform, name, mesh, 3, FloorOrder + 1);
        }

        private static void Stair(DesignPackSurfaceMesh mesh, float x, float start, float end, float width, Color tint)
        {
            int count = Mathf.CeilToInt((end - start) / .34f);
            float rise = (end - start) / count;
            for (int i = 0; i < count; i++)
            {
                float y = start + i * rise;
                mesh.Rect(new Rect(x - width * .5f, y, width, rise), tint);
                mesh.Rect(new Rect(x - width * .5f, y, width, .07f), new Color(.56f, .55f, .68f));
            }
        }

        private Transform Barrier(string name, Rect opening)
        {
            var host = Child(transform, name);
            var body = host.gameObject.AddComponent<BoxCollider2D>();
            body.offset = opening.center;
            body.size = opening.size;
            return host;
        }

        private void Foundation(string name, Vector2 point, Vector2 size)
        {
            var host = Child(solids, "Foundation-" + name);
            host.localPosition = point;
            host.gameObject.AddComponent<BoxCollider2D>().size = size;
        }

        private void AddArch(string name, Vector2 point, float height)
        {
            float width = SpriteProp(name, "MapDesignAdditions/LighthouseCloisterArchV1", point, height).bounds.size.x;
            foreach (float side in new[] { -.34f, .34f })
                Foundation(name + " pedestal", point + new Vector2(side * width, .44f), new Vector2(width * .2f, .64f));
        }

        private SpriteRenderer SpriteProp(string name, string resource, Vector2 point, float height)
        {
            Sprite sprite = Resources.Load<Sprite>("Art/" + resource);
            if (sprite == null) throw new InvalidOperationException("Missing lighthouse sprite: " + resource);
            var host = Child(transform, name);
            float scale = height / sprite.bounds.size.y;
            host.localScale = Vector3.one * scale;
            host.localPosition = (Vector3)point - new Vector3(sprite.bounds.center.x, sprite.bounds.min.y) * scale;
            var renderer = host.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteLit;
            renderer.sortingOrder = Mathf.RoundToInt(-(point.y + .13f) * 100);
            return renderer;
        }

        private static Light2D PointLight(Transform parent, string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = Child(parent, name);
            host.localPosition = point;
            var light = host.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightInnerRadius = radius * .1f;
            light.pointLightOuterRadius = radius;
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private void Draw(Transform parent, string name, DesignPackSurfaceMesh data, int mode, int order)
        {
            if (data.IsEmpty) return;
            var host = Child(parent, name);
            var mesh = data.Create(name);
            materialsAndMeshes.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surfaces[mode];
            renderer.sortingOrder = order;
        }

        internal void SetInsertedSeals(int count)
        {
            for (int i = 0; i < sealLights.Length; i++) sealLights[i].SetActive(i < count);
        }

        public void SetRecovered(bool recovered)
        {
            lampRoom.enabled = recovered;
            relitWindows.SetActive(recovered);
            returnGuides.SetActive(recovered);
            transform.parent.GetComponentInChildren<DesignPackAtmosphere>(true)?.SetBeaconRestored(recovered);
        }

        internal void OpenGate(Action opened)
        {
            if (IsGateOpening) return;
            openTime = 0f;
            completeOpening = opened;
        }

        internal void SetGateOpen(bool open)
        {
            gateOpen = open;
            completeOpening = null;
            leftLeaf.localPosition = rightLeaf.localPosition = Vector3.zero;
            leftLeaf.gameObject.SetActive(!open);
            rightLeaf.gameObject.SetActive(!open);
        }

        internal void WatchTraveler(Transform target) => traveler = target;

        private void Update()
        {
            if (traveler != null)
            {
                Vector2 player = transform.InverseTransformPoint(traveler.position);
                bool behindArch = gateOpen && Mathf.Abs(player.x - 40f) < 3.15f && player.y > 49.35f && player.y < 55.8f;
                Color tint = gateFrame.color;
                tint.a = Mathf.MoveTowards(tint.a, behindArch ? .42f : 1f, Time.deltaTime * 5f);
                if (tint.a != gateFrame.color.a) gateFrame.color = tint;
            }
            if (BeaconRelit)
                beam.localRotation = Quaternion.Euler(0, 0, -90f + Mathf.Sin(Time.time * .23f) * 110f);
            if (!IsGateOpening) return;
            openTime += Time.deltaTime;
            float t = Mathf.Clamp01(openTime / .9f);
            float slide = Mathf.SmoothStep(0, 2.65f, t);
            leftLeaf.localPosition = Vector3.left * slide;
            rightLeaf.localPosition = Vector3.right * slide;
            if (t < 1f) return;
            var finished = completeOpening;
            completeOpening = null;
            finished();
        }

        private static Transform Child(Transform parent, string name)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            return host;
        }

        private void OnDestroy()
        {
            if (tileWater != null) tileWater.enabled = true;
            foreach (var asset in materialsAndMeshes)
            {
                if (Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
            }
        }
    }
}

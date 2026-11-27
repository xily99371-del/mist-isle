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
        private DesignPackLighthouseSealCircuit sealCircuit;
        private Material[] surfaces;
        private Material spriteLit;
        private Transform solids;
        private Tilemap water;
        private TilemapRenderer tileWater;
        private Transform leftLeaf;
        private Transform rightLeaf;
        private SpriteRenderer gateFrame;
        private SpriteRenderer southLandingArch;
        private Transform traveler;
        private bool gateOpen;
        private Light2D lampRoom;
        private GameObject relitWindows;
        private GameObject returnGuides;
        private Light2D lookoutLamp;
        private GameObject westRelaySignal;
        private WorldInteraction westRelayInteraction;
        private Transform beam;
        private float openTime;
        private Action completeOpening;
        internal Transform StageRoot => transform;
        public bool IsGateOpening => completeOpening != null;
        public bool BeaconRelit => lampRoom != null && lampRoom.enabled;

        internal static void Attach(Transform map, CoastalWorldLayout layout, Action<string, string> onInteract)
        {
            var root = Child(map, "Lighthouse cliffs, stairs and lamphouse");
            var stage = root.gameObject.AddComponent<DesignPackLighthouseScene>();
            stage.water = map.Find("Water").GetComponent<Tilemap>();
            stage.solids = map.Find("Collision");
            stage.Build(layout, onInteract);
        }

        private void Build(CoastalWorldLayout layout, Action<string, string> onInteract)
        {
            spriteLit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            var stone = Resources.Load<Texture2D>("Art/DesignPack/Tiles/Lighthouse/Tile_026");
            var cliff = Resources.Load<Texture2D>("Art/MapDesignAdditions/CoastalSlateFaceV1");
            var mask = Shoreline();
            surfaces = new Material[14];
            for (int mode = 0; mode < surfaces.Length; mode++)
            {
                var material = new Material(shader) { name = "Lighthouse surface " + mode };
                material.SetFloat("_Mode", mode);
                material.SetTexture("_Stone", mode == 6 ? cliff : stone);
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
            DesignPackLighthouseHeadlands.Build(this);
            southLandingArch = DesignPackLighthouseSouthLanding.Build(this, spriteLit);
            BuildWalkableFeatures(layout);
            westRelaySignal = DesignPackLighthouseCloister.Build(this);
            westRelayInteraction = DesignPackWorldBuilder.Interaction(transform.parent.Find("Triggers"), layout,
                DesignPackLighthouseGeometry.WestRelayKind, DesignPackLighthouseGeometry.WestRelay, "查看西廊回讯标",
                DesignPackLighthouseGeometry.WestRelayMarker, .6f, onInteract);
            SetWestRelayRestored(false);
            lookoutLamp = DesignPackLighthouseEastLookout.Build(this, layout);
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

        internal bool Wet(int x, int y) => x < 0 || x >= 80 || y < 0 || y >= 64 || water.HasTile(new Vector3Int(x, y, 0));

        public void SetWestRelayRestored(bool restored)
        {
            if (westRelaySignal != null) westRelaySignal.SetActive(restored);
            if (westRelayInteraction != null)
                westRelayInteraction.SetPrompt(restored ? "读取西廊回讯" : "校准西廊回讯标 · 晶尘 ×1");
        }

        private void BuildCliffs()
        {
            var terraces = new DesignPackSurfaceMesh();
            var banks = new DesignPackSurfaceMesh();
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
                }
            Draw(transform, "Continuous coastal rock faces", banks, 6, FloorOrder - 13);
            Draw(transform, "Continuous upper cliff shelves", terraces, 6, FloorOrder + 21);
        }

        private bool WallFoot(int x, int y)
            => !DesignPackLighthouseMiddleTerrace.HasDressedCliffFace(x, y)
                && !Wet(x, y) && DesignPackLighthouseGeometry.IsTierWall(new Vector2(x + .5f, y + .5f));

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
            DesignPackLighthouseMiddleTerrace.Build(this, spriteLit);
            AddCourt("Observer fourth trial court", new Vector2(40, 54.1f), new Vector2(9.85f, 3.68f), Ivory, .62f);
            AddCourt("Lantern summit arena", new Vector2(40, 60.57f), new Vector2(10.35f, 3.06f), Lavender, .81f);
            BuildObservatoryCourt();
            Stair(transform, 40, 56.35f, 58.85f, 5.4f, Ivory);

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
            Stair(shortcut, 58.5f, 45.6f, 51.75f, 4.45f, Lavender);
            var cheeks = new DesignPackSurfaceMesh();
            cheeks.Rect(new Rect(55.95f, 45.5f, .58f, 6.42f), Lavender);
            cheeks.Rect(new Rect(60.46f, 45.5f, .58f, 6.42f), Lavender);
            Draw(shortcut, "Ashlar retaining cheeks of the return stairs", cheeks, 2, FloorOrder + 6);
            DesignPackLighthouseEastLookout.BuildReturnLandings(this, shortcut);
            shortcut.gameObject.SetActive(false);
            layout.RegisterField(DesignPackLighthouseGeometry.Shortcut, broken.gameObject, null, shortcut.gameObject);
            returnGuides = Child(transform, "Restored path lamps").gameObject;
            var guideLantern = Resources.Load<Sprite>("Art/Environment/Lantern");
            foreach (Vector2 location in new[] { new Vector2(55.6f, 52), new Vector2(60.8f, 46.15f),
                new Vector2(54.7f, 39), new Vector2(49.8f, 32.45f), new Vector2(49.25f, 24.45f), new Vector2(43, 19.65f) })
            {
                DesignPackWorldBuilder.Prop(returnGuides.transform, "Relit east return lantern", guideLantern, location, 1.66f, spriteLit);
                PointLight(returnGuides.transform, "Warm return light", location + Vector2.up * 1.13f, Gold, 3.8f, .38f);
            }
            SpriteProp("East return sign", "Environment/Signpost", new Vector2(56.95f, 52.1f), 1.4f);
        }

        private void BuildObservatoryCourt()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var vault = new Vector2(40f + side * 8.4f, 61f);
                AddArch("High side vault of the summit cloister", vault, 6.65f);
                Vector2 pillar = new Vector2(40f + side * 6.1f, 60.5f);
                var stone = SpriteProp("Tall summit cloister column", "MapDesignAdditions/IslandStoneColumnV1", pillar, 5.8f);
                stone.color = Color.Lerp(Lavender, Ivory, .54f);
                Vector2 foundation = pillar + Vector2.up * .27f;
                Foundation("Summit colonnade pedestal", foundation, new Vector2(1.46f, .8f));
                var baseCourse = new DesignPackSurfaceMesh();
                baseCourse.Rect(new Rect(vault.x - 3.8f, 60.07f, 7.6f, 2.05f), Ivory);
                Draw(transform, "Continuous ashlar footing under the summit cloister", baseCourse, 2, FloorOrder + 2);
                PointLight(transform, "Gold glow inside the summit vault", vault + Vector2.up * 2.8f, Gold, 6f, .31f);
                SpriteProp("Violet heather at the colonnade base", "MapDesignAdditions/ForestGlowFlowers",
                    new Vector2(40f + side * 10.1f, 59.27f), 1.1f);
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

            var pillars = DesignPackLighthouseResonance.Build(this, spriteLit, materialsAndMeshes, SealColors);
            Array.Copy(pillars, sealLights, sealLights.Length);
            sealCircuit = DesignPackLighthouseSealCircuit.Build(this, SealColors);
        }

        private Transform DoorLeaf(string name, float x, float width)
        {
            var pivot = Child(transform, name);
            var leaf = DesignPackWorldBuilder.PlaceArt(pivot, "Sliding bronze panel", "MapDesignAdditions/ThreeSealGateLeafV1",
                new Rect(40 + x, 48.76f, width, 6.15f), spriteLit, -4863);
            leaf.flipX = x >= 0;
            return pivot;
        }

        private void BuildTower()
        {
            var feet = new Vector2(40, 62.1f);
            const float towerHeight = 12.45f;
            var tower = SpriteProp("M04 lighthouse tower", "MapDesignAdditions/LighthouseTowerUnlitV2", feet, towerHeight);
            tower.sortingOrder = -6210;
            Vector2 glass = feet + Vector2.up * (7.92f * towerHeight / 10.6f);
            lampRoom = PointLight(transform, "Restored lantern room", glass, Gold, 5.1f, .81f);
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
                new Vector2(29, 23), new Vector2(49, 21.2f), new Vector2(61, 25.85f), new Vector2(10.7f, 35.4f),
                new Vector2(27.6f, 40.3f), new Vector2(50, 37.5f), new Vector2(61, 34.5f), new Vector2(68, 46.1f),
                new Vector2(25, 47.05f), new Vector2(21, 52.45f), new Vector2(53, 55), new Vector2(27, 60.4f),
                new Vector2(51, 61.3f) })
            {
                if (Wet(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) continue;
                SpriteProp("Clifftop tree", "Environment/Tree", p, 3.95f + Mathf.Abs(Mathf.Sin(p.x)) * .85f);
                Foundation("Clifftop tree trunk", p + Vector2.up * .26f, new Vector2(.8f, .52f));
                SpriteProp("Violet clifftop flowers", "Environment/BushPink", p + new Vector2(1.25f, -.2f), 1.09f);
                SpriteProp("Pale clifftop flowers", "Environment/FlowerWhite", p + new Vector2(-1.05f, .25f), .89f);
            }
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

        private void AddCourt(string name, Vector2 centre, Vector2 radii, Color tint, float height, bool compass = true)
        {
            var foundation = new DesignPackSurfaceMesh();
            const int segments = 32;
            Vector2 previous = centre - Vector2.right * radii.x;
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.PI + i * Mathf.PI / segments;
                Vector2 next = centre + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                foundation.Quad(previous - Vector2.up * height, next - Vector2.up * height, next, previous, tint * .76f);
                previous = next;
            }
            Draw(transform, name + " raised dressed stone foundation", foundation, 2, FloorOrder - 1);
            var apron = new DesignPackSurfaceMesh();
            apron.Disc(centre, radii, tint * .80f);
            Draw(transform, name + " ring of laid limestone", apron, 2, FloorOrder);
            var court = new DesignPackSurfaceMesh();
            court.Disc(centre + Vector2.up * .06f, radii - new Vector2(.56f, .31f), tint);
            Draw(transform, name + " court flagstones", court, 2, FloorOrder + 1);
            if (compass)
            {
                var emblem = new DesignPackSurfaceMesh();
                emblem.Disc(centre, Vector2.Scale(radii, new Vector2(.79f,.74f)), tint * .95f);
                Draw(transform, name + " inlaid compass stone", emblem, 3, FloorOrder + 2);
            }
        }

        internal void Stair(Transform parent, float x, float start, float end, float width, Color tint)
        {
            var treads = new DesignPackSurfaceMesh();
            var risers = new DesignPackSurfaceMesh();
            int steps = Mathf.RoundToInt((end - start) / .37f);
            float pitch = (end - start) / Mathf.Max(1, steps);
            for (int step = 0; step < steps; step++)
            {
                float y = start + pitch * step;
                float halfWidth = width * .5f - step * .014f;
                var weathered = Color.Lerp(tint, Ivory, ((step % 3) + 1) * .14f);
                treads.Rect(new Rect(x - halfWidth, y + pitch * .3f, halfWidth * 2f, pitch * .7f), weathered);
                risers.Rect(new Rect(x - halfWidth, y, halfWidth * 2f, pitch * .3f), weathered * .65f);
            }
            Draw(parent, "Walkable ashlar stair treads", treads, 2, FloorOrder + 4);
            Draw(parent, "Shadowed ashlar stair risers", risers, 2, FloorOrder + 5);
        }

        private Transform Barrier(string name, Rect opening)
        {
            var host = Child(transform, name);
            var body = host.gameObject.AddComponent<BoxCollider2D>();
            body.offset = opening.center;
            body.size = opening.size;
            return host;
        }

        internal BoxCollider2D Foundation(string name, Vector2 point, Vector2 size)
        {
            var host = Child(solids, "Foundation-" + name);
            host.localPosition = point;
            var body = host.gameObject.AddComponent<BoxCollider2D>();
            body.size = size;
            return body;
        }

        private void AddArch(string name, Vector2 point, float height)
        {
            float width = SpriteProp(name, "MapDesignAdditions/LighthouseCloisterArchV1", point, height).bounds.size.x;
            foreach (float side in new[] { -.34f, .34f })
                Foundation(name + " pedestal", point + new Vector2(side * width, .44f), new Vector2(width * .2f, .64f));
        }

        internal SpriteRenderer SpriteProp(string name, string resource, Vector2 point, float height)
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

        internal static Light2D PointLight(Transform parent, string name, Vector2 point, Color color, float radius, float intensity)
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

        internal void Draw(Transform parent, string name, DesignPackSurfaceMesh data, int mode, int order)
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

        public void SetInsertedSeals(int count)
        {
            for (int i = 0; i < sealLights.Length; i++) sealLights[i].SetActive(i < count);
            sealCircuit.Restore(count);
        }

        internal void PlaySealPlacement(int index)
        {
            for (int i = 0; i < sealLights.Length; i++) sealLights[i].SetActive(i <= index);
            sealCircuit.AnimatePlacement(index);
        }

        public void SetRecovered(bool recovered)
        {
            lampRoom.enabled = recovered;
            lookoutLamp.enabled = recovered;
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
                // The south opening is real alpha; its lintel only fades as the traveler climbs behind it.
                bool behindLandingLintel = Mathf.Abs(player.x - 39f) < 5.2f && player.y > 7.2f && player.y < 11.4f;
                Color arch = southLandingArch.color;
                arch.a = Mathf.MoveTowards(arch.a, behindLandingLintel ? .43f : 1f, Time.deltaTime * 6f);
                if (!Mathf.Approximately(arch.a, southLandingArch.color.a)) southLandingArch.color = arch;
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

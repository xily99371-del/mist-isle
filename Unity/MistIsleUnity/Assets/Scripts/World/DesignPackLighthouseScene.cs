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
        internal Transform SolidRoot => solids;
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
            var cascade = Resources.Load<Texture2D>("Art/MapDesignAdditions/TidewindHeadwaterFallV1");
            var mask = Shoreline();
            surfaces = new Material[19];
            for (int mode = 0; mode < surfaces.Length; mode++)
            {
                var material = new Material(shader) { name = "Lighthouse surface " + mode };
                material.SetFloat("_Mode", mode);
                material.SetTexture("_Stone", mode switch { 6 => cliff, 16 => cascade, _ => stone });
                material.SetTexture("_Shoreline", mask);
                material.SetVector("_MapExtent", new Vector4(80, 64, 0, 0));
                material.SetFloat("_ClifftopGrass", 1);
                surfaces[mode] = material;
                materialsAndMeshes.Add(material);
            }
            surfaces[0].SetTexture("_LowGrassArt", Resources.Load<Texture2D>("Art/MapDesignAdditions/LowGrassGroundV1"));

            var paving = new DesignPackSurfaceMesh();
            paving.Rect(new Rect(0, 0, 80, 64), Ivory);
            Draw(transform, "Sun-worn cliff paving", paving, 0, -31999);
            tileWater = water.GetComponent<TilemapRenderer>();
            tileWater.enabled = false;

            BuildCliffs();
            var shores = DesignPackLighthouseHeadlands.Build(this, spriteLit);
            DesignPackLighthouseSea.Build(this, spriteLit, mask, shores.West, shores.East, shores.Plunges);
            southLandingArch = DesignPackLighthouseSouthLanding.Build(this, spriteLit);
            DesignPackLighthouseLowerWalk.Build(this, spriteLit);
            BuildWalkableFeatures(layout);
            westRelaySignal = DesignPackLighthouseCloister.Build(this);
            westRelayInteraction = DesignPackWorldBuilder.Interaction(transform.parent.Find("Triggers"), layout,
                DesignPackLighthouseGeometry.WestRelayKind, DesignPackLighthouseGeometry.WestRelay, "查看西廊回讯标",
                DesignPackLighthouseGeometry.WestRelayMarker, .6f, onInteract);
            SetWestRelayRestored(false);
            lookoutLamp = DesignPackLighthouseEastLookout.Build(this, layout, spriteLit);
            BuildGate();
            BuildTower();
            BuildFoliage();
            DesignPackLighthouseCliffGardens.Build(this);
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
            foreach (int baseY in new[] { 15, 28, 48, 57 })
                for (int x = 2; x < 78;)
                {
                    if (!WallFoot(x, baseY)) { x++; continue; }
                    int start = x++;
                    while (x < 78 && x - start < 4 && WallFoot(x, baseY)) x++;
                    float height = baseY == 57 ? 1.75f : baseY == 28 ? 3.45f : 2.85f;
                    AddRockFace(terraces, start, x, baseY - .14f, height);
                }
            Draw(transform, "Continuous upper cliff shelves", terraces, 6, FloorOrder + 21);
        }

        private bool WallFoot(int x, int y)
            => !DesignPackLighthouseSouthLanding.HasDressedCliffFace(x, y)
                && !DesignPackLighthouseMiddleTerrace.HasDressedCliffFace(x, y)
                && !DesignPackLighthouseSummit.HasDressedCliffFace(x, y)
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
            DesignPackLighthouseSummit.Build(this, spriteLit);
            BuildObservatoryCourt();

            var threshold = Barrier("Final arena veiled threshold", DesignPackLighthouseGeometry.FinalOpening);
            var revealed = Child(transform, "Summit path revealed by the fourth trial");
            DesignPackLighthouseEffects.BuildThreshold(this, threshold, revealed);
            revealed.gameObject.SetActive(false);
            layout.RegisterField(DesignPackLighthouseGeometry.Threshold, threshold.gameObject, null, revealed.gameObject);

            var broken = Barrier("Collapsed eastern return flight", DesignPackLighthouseGeometry.ShortcutOpening);
            var rock = new DesignPackSurfaceMesh();
            AddRockFace(rock, 56, 61, 47.86f, 2.85f);
            Draw(broken, "Unopened east shelf", rock, 6, FloorOrder + 21);
            var shortcut = Child(transform, "Opened eastern return stairs");
            DesignPackLighthouseEastLookout.BuildReturnLandings(this, shortcut, spriteLit);
            var eastStair = new Rect(55.83f, 45.13f, 5.33f, 6.88f);
            DesignPackWorldBuilder.PlaceArt(shortcut, "Long east return stair with bound ashlar cheeks",
                "MapDesignAdditions/LighthouseAshlarStairV1", eastStair, spriteLit, FloorOrder + 24);
            DesignPackLighthouseSummit.BuildAshlarStairEdges(shortcut, "return stair", eastStair, upperWestLandingIsOpen: true);
            shortcut.gameObject.SetActive(false);
            layout.RegisterField(DesignPackLighthouseGeometry.Shortcut, broken.gameObject, null, shortcut.gameObject);
            returnGuides = Child(transform, "Restored path lamps").gameObject;
            DesignPackLighthouseSummit.BuildReturnEntranceGuides(returnGuides.transform, spriteLit);
            var guideLantern = Resources.Load<Sprite>("Art/Environment/Lantern");
            foreach (Vector2 location in new[] { new Vector2(55.98f, 52.82f), new Vector2(61.35f, 45.35f),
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
            var fadeShader = Resources.Load<Shader>("Art/MapDesignAdditions/LighthouseArchFade");
            var masonry = new Material(fadeShader) { name = "Three Seal arch height fade" };
            Bounds localArt = gateFrame.sprite.bounds;
            masonry.SetVector("_ArchFadeRange", new Vector4(localArt.min.y + localArt.size.y * .14f,
                localArt.min.y + localArt.size.y * .43f, 0f, 0f));
            gateFrame.sharedMaterial = masonry;
            materialsAndMeshes.Add(masonry);
            // The original fourteen-tile gate breach contains permanent column feet.
            // Its central four-unit portal is the route left after the shutter opens.
            Foundation("Western Three Seal arch foot", new Vector2(35.55f, 49), new Vector2(5.1f, 1.32f));
            Foundation("Eastern Three Seal arch foot", new Vector2(44.45f, 49), new Vector2(5.1f, 1.32f));
            float portal = Mathf.Clamp(width * .34f, 4.1f, 5.2f);
            leftLeaf = DoorLeaf("West bronze tide shutter", -portal * .5f, portal * .5f);
            rightLeaf = DoorLeaf("East bronze tide shutter", 0, portal * .5f);

            var pillars = DesignPackLighthouseResonance.Build(this, spriteLit, materialsAndMeshes, SealColors);
            Array.Copy(pillars, sealLights, sealLights.Length);
            sealCircuit = DesignPackLighthouseSealCircuit.Build(this, spriteLit, SealColors);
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
            lampRoom = PointLight(transform, "Restored lantern room", glass, Gold, 5.8f, .95f);
            relitWindows = Child(transform, "Warm glass as routes reopen").gameObject;
            var panes = new DesignPackSurfaceMesh();
            panes.Disc(glass + Vector2.up * .04f, new Vector2(1.22f, 1.06f), new Color(1, .80f, .37f, .78f));
            Draw(relitWindows.transform, "Amber light through the original lantern panes", panes, 13, -6209);
            DesignPackLighthouseEffects.BuildBeaconSpill(this, relitWindows.transform);
            beam = Child(relitWindows.transform, "Sweeping light through sea air");
            beam.localPosition = glass;
            beam.localRotation = Quaternion.Euler(0, 0, -14f);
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
            foreach (Vector2 p in new[] { new Vector2(34, 12), new Vector2(46.48f, 13.99f), new Vector2(21, 34.5f),
                new Vector2(26.5f, 35), new Vector2(49.2f, 40.5f), new Vector2(56.1f, 42.45f), new Vector2(32, 53.35f),
                new Vector2(47, 55.7f), new Vector2(36.9f, 59.2f), new Vector2(45, 60) })
            {
                SpriteProp("Ledge flowers", "Environment/FlowerBlue", p, .8f);
                SpriteProp("Weathered clifftop stone", "Environment/RockSmall", p + new Vector2(.8f, .16f), .68f);
            }
            var flowerBanks = new[] { new Vector2(32.6f, 5.9f), new Vector2(49.5f, 10), new Vector2(25.2f, 13.8f),
                new Vector2(48.75f, 16.85f), new Vector2(20.1f, 24.75f), new Vector2(25.3f, 26f), new Vector2(55, 24.65f),
                new Vector2(13, 31.75f), new Vector2(20.35f, 32.56f), new Vector2(28.99f, 36.78f), new Vector2(45.28f, 36.28f),
                new Vector2(67.1f, 36.45f), new Vector2(13.9f, 40.95f), new Vector2(24.9f, 41.6f), new Vector2(31.7f, 45.85f),
                new Vector2(49.75f, 46.18f), new Vector2(62.65f, 47.1f), new Vector2(23.3f, 52), new Vector2(30.1f, 51.4f),
                new Vector2(49, 51.35f), new Vector2(65, 51.7f), new Vector2(30.4f, 60.4f), new Vector2(48.7f, 60.66f) };
            foreach (Vector2 p in flowerBanks)
            {
                if (Wet(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y))) continue;
                SpriteProp("Coastal heather", "Environment/BushPink", p, 1.3f + Mathf.Abs(Mathf.Sin(p.x)) * .5f);
                SpriteProp("Cream flowers between rocks", "Environment/FlowerWhite", p + new Vector2(.88f, -.31f), .93f);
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

        internal void StoneRim(string name, params Vector2[] points)
        {
            var host = Child(solids, name);
            var edge = host.gameObject.AddComponent<EdgeCollider2D>();
            edge.points = points;
            edge.edgeRadius = .065f;
        }

        internal void KeepSpriteSection(SpriteRenderer original, string name, Rect portion)
        {
            Sprite source = original.sprite;
            float ppu = source.pixelsPerUnit;
            var rectangle = new Rect(source.rect.position + portion.position, portion.size);
            var section = Sprite.Create(source.texture, rectangle, Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
            section.name = name;
            TrackAsset(section);

            Transform child = Child(original.transform, name);
            child.localPosition = (portion.position - source.pivot) / ppu;
            var renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = section;
            renderer.sharedMaterial = original.sharedMaterial;
            renderer.color = original.color;
            renderer.sortingLayerID = original.sortingLayerID;
            renderer.sortingOrder = original.sortingOrder;
        }

        internal SpriteRenderer AddArch(string name, Vector2 point, float height)
        {
            var arch = SpriteProp(name, "MapDesignAdditions/LighthouseCloisterArchV1", point, height);
            float width = arch.bounds.size.x;
            foreach (float side in new[] { -.34f, .34f })
                Foundation(name + " pedestal", point + new Vector2(side * width, .44f), new Vector2(width * .2f, .64f));
            return arch;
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
            => Draw(parent, name, data, surfaces[mode], order);

        internal void Draw(Transform parent, string name, DesignPackSurfaceMesh data, Material material, int order)
        {
            if (data.IsEmpty) return;
            var host = Child(parent, name);
            var mesh = data.Create(name);
            materialsAndMeshes.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        internal void TrackAsset(UnityEngine.Object asset) => materialsAndMeshes.Add(asset);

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
                Bounds gateProjection = gateFrame.bounds;
                Vector2 foot = traveler.position;
                bool behindArch = gateOpen && player.y > 49.35f && foot.y < gateProjection.max.y + .25f
                    && foot.x > gateProjection.min.x - .26f && foot.x < gateProjection.max.x + .26f;
                Color tint = gateFrame.color;
                tint.a = Mathf.MoveTowards(tint.a, behindArch ? .25f : 1f, Time.deltaTime * 6f);
                if (tint.a != gateFrame.color.a) gateFrame.color = tint;
                // The south opening is real alpha; its lintel only fades as the traveler climbs behind it.
                bool behindLandingLintel = Mathf.Abs(player.x - 39f) < 5.2f && player.y > 7.2f && player.y < 11.4f;
                Color arch = southLandingArch.color;
                arch.a = Mathf.MoveTowards(arch.a, behindLandingLintel ? .43f : 1f, Time.deltaTime * 6f);
                if (!Mathf.Approximately(arch.a, southLandingArch.color.a)) southLandingArch.color = arch;
            }
            if (BeaconRelit)
                beam.localRotation = Quaternion.Euler(0, 0, -14f + Mathf.Sin(Time.time * .29f) * 75f);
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

using System;
using System.Collections.Generic;
using MistIsle.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    internal sealed partial class DesignPackTidewindScene : MonoBehaviour
    {
        private const int TerrainOrder = -31999;
        private const int FloorOrder = -29900;
        private static readonly Color Stone = new Color(.91f, .97f, 1f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Dictionary<int, Material> surfaces = new Dictionary<int, Material>();
        private readonly System.Random detail = new System.Random(1097);
        private DesignPackMap map;
        private bool[] trailCells;
        private Material spriteLit;
        private Transform solids;

        internal static void Attach(Transform root, WorldInteraction headwaterMarker)
        {
            var host = new GameObject("Tidewind stream, terraces and lookout");
            host.transform.SetParent(root, false);
            host.AddComponent<DesignPackTidewindScene>().Build(root, headwaterMarker);
        }

        private void Build(Transform root, WorldInteraction headwaterMarker)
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
            var paving = Sprite("DesignPack/Tiles/TidalRuins/Tile_026").texture;
            var cliff = Sprite("MapDesignAdditions/CoastalSlateFaceV1").texture;
            foreach (int mode in new[] { 0, 2, 4, 5, 6, 13 })
            {
                var material = new Material(shader) { name = "Tidewind surface " + mode };
                material.SetFloat("_Mode", mode);
                material.SetFloat("_Meadow", 1f);
                material.SetVector("_MapExtent", new Vector4(map.Width, map.Height, 0, 0));
                material.SetTexture("_Stone", mode == 6 ? cliff : mode == 2 ? paving : stone);
                material.SetTexture("_Shoreline", mask);
                material.SetTexture("_MeadowArt", Sprite("DesignPack/Tiles/Coastal/Tile_006").texture);
                owned.Add(material);
                surfaces.Add(mode, material);
            }
            surfaces[0].SetTexture("_LowGrassArt", Resources.Load<Texture2D>("Art/MapDesignAdditions/LowGrassGroundV1"));
            surfaces[0].SetTexture("_TrailArt", DesignPackCoastalComposition.RequiredGroundTexture("CampPackedSandV1"));
            surfaces[5].SetFloat("_TidewindFordMask", 1f);
            var groundMesh = new DesignPackSurfaceMesh();
            groundMesh.Rect(new Rect(0, 0, map.Width, map.Height), Color.white);
            Draw("Meadow and soil paths", groundMesh, 0, TerrainOrder);
            Draw("Flowing creek and wadeable margins", groundMesh, 5, TerrainOrder + 100);
            water.GetComponent<TilemapRenderer>().enabled = false;
            ground.GetComponent<TilemapRenderer>().enabled = false;

            BuildRockFaces();
            BuildHeadwater(headwaterMarker);
            BuildTimberCrossing();
            BuildBridgeFork();
            BuildLookout();
            BuildLookoutEastLoop();
            BuildGates();
            BuildEastRuins();
            BuildMeadowLanding();
            BuildVegetation();
            DesignPackTidewindEntry.Build(root, map, spriteLit);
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
                    var point = new Vector2(localX, localY);
                    var cellCenter = new Vector2(x / samples + .5f, y / samples + .5f);
                    bool ford = DesignPackTidewindGeometry.Ford(cellCenter);
                    bank = HeadwaterBank(point, bank);
                    float depth = Mathf.Clamp01(bank * .65f) * HeadwaterDepth(point);
                    float edge = Mathf.InverseLerp(-.36f, .56f, bank);
                    float straddleX = localX - .5f, straddleY = localY - .5f;
                    int firstX = Mathf.FloorToInt(straddleX), firstY = Mathf.FloorToInt(straddleY);
                    float t = straddleX - firstX;
                    float trail = Mathf.Lerp(
                        Mathf.Lerp(TrailAt(firstX, firstY), TrailAt(firstX + 1, firstY), t),
                        Mathf.Lerp(TrailAt(firstX, firstY + 1), TrailAt(firstX + 1, firstY + 1), t), straddleY - firstY);
                    trail = DesignPackTidewindEntry.VisibleTrail(point, trail);
                    trail = HeadwaterTrail(point, trail);
                    trail = DesignPackTidewindGeometry.MeadowTrail(point, trail);
                    trail = DesignPackTidewindGeometry.LeewardTrail(point, trail);
                    byte fordWeight = ford ? (byte)255 : (byte)0;
                    data[y * width + x] = new Color32((byte)(depth * 255), (byte)(trail * 255), (byte)(edge * 255), fordWeight);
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
                if (shelf == DesignPackTidewindGeometry.LeewardWestShelf
                    || shelf == DesignPackTidewindGeometry.EastStairShelf
                    || shelf == DesignPackTidewindGeometry.ForkShelf) continue;
                if (shelf == DesignPackTidewindGeometry.MeadowWestShelf || shelf == DesignPackTidewindGeometry.MeadowEastShelf) continue;
                if (shelf.height > 3f)
                {
                    // Keep the columns upright even where the cliff runs north to south.
                    DesignPackWorldBuilder.PlaceSideCliff(transform, shelf, spriteLit, TerrainOrder + 126, shelf.xMin > 40f);
                    continue;
                }
                float crest = shelf.yMin >= 46f ? 3.55f : shelf.yMin >= 39f ? 2.8f : 2.12f;
                float start = shelf == DesignPackTidewindGeometry.MeadowReturnShelf ? shelf.xMin + 1.45f : shelf.xMin;
                AddFace(rocks, start, HeadwaterCliffEnd(shelf), shelf.yMin - .14f, crest);
            }
            Draw("Continuous mossy ledges", rocks, 6, TerrainOrder + 126);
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
            DesignPackWorldBuilder.PlaceArt(transform, "M01_LOOKOUT_Art", "MapDesignAdditions/TidewindLookoutDeckV1",
                new Rect(deck.xMin, deck.yMin - 2.8f, deck.width, deck.height + 3.05f), spriteLit, FloorOrder);
            Rail(new Vector2(58.0f, 45.74f), new Vector2(63.99f, 45.74f));
            Rail(new Vector2(57.15f, 41.01f), new Vector2(59.42f, 41.01f));
            Rail(new Vector2(62.58f, 41.01f), new Vector2(64.85f, 41.01f));
            Rail(new Vector2(57.15f, 41.01f), new Vector2(57.16f, 43.33f));
            Rail(new Vector2(57.16f, 43.33f), new Vector2(58.0f, 45.74f));
            Rail(new Vector2(64.85f, 41.01f), new Vector2(64.84f, 43.33f));
            Rail(new Vector2(64.84f, 43.33f), new Vector2(63.99f, 45.74f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Lookout west deck stair cheek",
                DesignPackTidewindGeometry.LookoutWestStairJoin, new Vector2(59.73f, 40.60f), new Vector2(59.42f, 41.01f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Lookout east deck stair cheek",
                DesignPackTidewindGeometry.LookoutEastStairJoin, new Vector2(62.24f, 40.60f), new Vector2(62.58f, 41.01f));

            Place("Lookout brass telescope", "MapDesignAdditions/TidewindLookoutScopeV1", new Vector2(61.3f, 44.2f), 2.4f);
            Collider("Lookout tripod", new Vector2(61.3f, 44.43f), new Vector2(1.02f, .46f));
            Place("Lookout supply basket", "Environment/Barrel", new Vector2(64.2f, 42.1f), 1.04f);
            Collider("Lookout supply basket", new Vector2(64.2f, 42.35f), new Vector2(.66f, .46f));
            foreach (var point in new[] { new Vector2(54.1f,38.93f), new Vector2(56.12f,39.43f),
                new Vector2(64.9f,39.06f) })
            {
                Place("Moss on the lookout ledge", "Environment/RockLarge", point, 1.25f);
                Place("Flowering lookout ledge", "MapDesignAdditions/ForestGlowFlowers", point + new Vector2(.46f, .26f), .83f);
            }

            var stoneContact = new DesignPackSurfaceMesh();
            var shade = new Color(.16f, .20f, .15f, .46f);
            stoneContact.Disc(new Vector2(55.6f, 38.84f), new Vector2(3.61f, .68f), shade);
            stoneContact.Disc(new Vector2(64.55f, 38.88f), new Vector2(1.68f, .64f), shade);
            stoneContact.Disc(new Vector2(69.5f, 38.91f), new Vector2(.79f, .49f), shade);
            Draw("Lookout cliff foot shadows", stoneContact, 13, TerrainOrder + 125);
            Place("Mossy stone at the west end of the lookout cliff", "Environment/RockLarge", new Vector2(52.32f, 39.04f), .98f);
            Place("Loose slate at the east end of the lookout cliff", "Environment/RockSmall", new Vector2(69.71f, 39.05f), .78f);
        }

        private void BuildLookoutEastLoop()
        {
            // The narrow flight climbs through the existing slate shoulders, beside the wooden lookout.
            var stair = DesignPackWorldBuilder.PlaceArt(transform, "Lookout east trail stone flight",
                "MapDesignAdditions/TidewindRuinedStoneStairV1", new Rect(65.02f, 38.10f, 4.62f, 3.95f),
                spriteLit, FloorOrder - 4);
            stair.color = new Color(.96f, .97f, 1f);
            DesignPackWorldBuilder.Edge(solids, "Foundation-Lookout east trail west stair cheek",
                new Vector2(65.89f,38.34f), new Vector2(66.55f,39.17f), new Vector2(66.99f,40.03f),
                new Vector2(67.28f,40.86f), new Vector2(67.45f,41.55f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-Lookout east trail east stair cheek",
                new Vector2(67.86f,38.34f), new Vector2(68.22f,39.17f), new Vector2(68.49f,40.03f),
                new Vector2(68.64f,40.86f), new Vector2(68.83f,41.55f));

            var contact = new DesignPackSurfaceMesh();
            contact.Disc(new Vector2(66.46f, 38.22f), new Vector2(1.58f, .59f), new Color(.17f, .19f, .15f, .42f));
            contact.Disc(new Vector2(68.75f, 41.63f), new Vector2(1.62f, .43f), new Color(.20f, .24f, .16f, .28f));
            Draw("Contact shadows at the east lookout flight", contact, 13, TerrainOrder + 124);

            // Low stems frame the approach without disguising the accessible tread or the adjoining grass shoulder.
            Place("Flowers below the east lookout trail", "Environment/FlowerWhite", new Vector2(64.83f,37.47f), .58f);
            Place("Grass above the west lookout trail cheek", "MapDesignAdditions/ForestShrub", new Vector2(66.37f,41.90f), .73f);
            Place("Flowers above the narrow slate shoulder", "Environment/FlowerBlue", new Vector2(70.06f,43.38f), .61f);
            Place("Blossoms alongside the ruin return", "Environment/BushPink", new Vector2(73.19f,36.60f), .77f);

            // The two legacy trees now frame the grass apron from below, clear of the entire flight.
            MoveLookoutTree(new Vector2(65.95f,34f), new Vector2(63.53f,32.35f), 3.75f);
            MoveLookoutTree(new Vector2(69.6f,36.4f), new Vector2(70.53f,34.32f), 3.19f);

            var markerFoot = new Vector2(73.63f,44.46f);
            Place("Weathered boundary marker beside the east lookout trail", "MapDesignAdditions/IslandStoneColumnV1", markerFoot, 1.62f);
            Collider("Boundary marker beside the east lookout trail", markerFoot + Vector2.up * .18f, new Vector2(.52f,.35f));
            var buriedMasonry = new Vector2(72.91f,44.22f);
            Place("Slate remnants at the old boundary marker", "Environment/RockLarge", buriedMasonry, .78f);
            Collider("Slate remnants at the old boundary marker", buriedMasonry + Vector2.up * .14f, new Vector2(.62f,.28f));
            Place("Loose masonry below the boundary marker", "Environment/RockSmall", new Vector2(74.10f,44.22f), .60f);
            Place("Grass against the old boundary marker", "MapDesignAdditions/ForestShrub", new Vector2(73.43f,44.19f), .62f);
        }

        private void MoveLookoutTree(Vector2 original, Vector2 foot, float height)
        {
            Place("Shelter tree at the lookout's lower verge", DesignPackForestSanctuary.TreeKey(original), foot, height);
            DesignPackWorldBuilder.Box(solids, "PatrolTreeTrunk", foot + Vector2.up * .22f, new Vector2(.67f,.44f));
        }

        private void Rail(Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;
            var rail = DesignPackWorldBuilder.Box(solids, "Foundation-Lookout rail", (start + end) * .5f, new Vector2(delta.magnitude + .12f, .21f));
            rail.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private void BuildGates()
        {
            Arch("Glowglade forest gate", "MapDesignAdditions/LighthouseCloisterArchV1", new Vector2(40, 50.7f), 4.65f);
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
                        if (point.x > 76.65f && point.y > 35f && point.y < 43.5f) height = Mathf.Min(height, 3.2f);
                        string treeArt = detail.NextDouble() < .47 ? DesignPackForestSanctuary.TreeKey(point) : "Environment/Tree";
                        Color tint = Color.Lerp(new Color(.73f, .89f, .82f), new Color(1f, 1f, .83f), (float)detail.NextDouble());
                        if (HeadwaterPathDistance(point + Vector2.up * .3f) < .97f) continue;
                        if (OnHeadwaterBank(point))
                        {
                            // Keep the old solid foot where trees gave way to exposed, wet stone.
                            Place("Wet boulder at the headwater", "Environment/RockLarge", point, 1.13f).color = tint;
                        }
                        else
                        {
                            Place("Tidewind grove", treeArt, point, height).color = tint;
                        }
                        DesignPackWorldBuilder.Box(solids, "CoastalTreeTrunk", point + Vector2.up * .3f, new Vector2(.78f, .55f));
                    }
                    else if (detail.NextDouble() < .37)
                    {
                        string flower = detail.NextDouble() > .67 ? "FlowerBlue" : detail.NextDouble() > .5 ? "FlowerWhite" : "BushPink";
                        Place("Flower meadow cluster", "Environment/" + flower, point, .84f + Jitter(.24f));
                    }
                }
            for (int i = 0; i < 95; i++)
            {
                float y = 6.1f + (float)detail.NextDouble() * 45f;
                Vector2 stream = DesignPackTidewindGeometry.Stream(y);
                float side = i % 2 == 0 ? -1 : 1;
                var point = new Vector2(stream.x + side * (stream.y + .25f + Jitter(.6f)), y);
                if (point.y > 27.5f && point.y < 33.5f || IsLandmarkClearance(point)) continue;
                float height = .71f + Jitter(.25f);
                if (!OnHeadwaterBank(point))
                    Place("Streamside bloom", i % 3 == 0 ? "MapDesignAdditions/ForestShrub" : "MapDesignAdditions/ForestGlowFlowers",
                        point, height);
            }
            // Three interlocking beds fill the authored [24,37,9,7] encounter zone.
            // Their gaps admit the traveller and keep the south approach/main bridge
            // route open. The fixed first-capture crab at (28,39) retains clear space.
            var grassBeds = new[] {
                new Vector2(24.8f,37.6f), new Vector2(26f,37.8f), new Vector2(27.3f,37.65f),
                new Vector2(24.9f,38.65f), new Vector2(26.3f,38.85f),
                new Vector2(25f,39.65f), new Vector2(26.3f,39.9f),
                new Vector2(24.8f,40.65f), new Vector2(26f,40.95f), new Vector2(27.3f,40.65f),
                new Vector2(24.9f,42.2f), new Vector2(26.3f,42.35f), new Vector2(27.7f,42.2f),
                new Vector2(25.4f,43.45f), new Vector2(26.9f,43.35f), new Vector2(28.4f,43.4f),
                new Vector2(28.8f,41.8f), new Vector2(29.7f,41.6f),
                new Vector2(28.8f,40.7f), new Vector2(30f,40.5f),
                new Vector2(29.9f,39.2f), new Vector2(31.2f,39.5f),
                new Vector2(30f,38f), new Vector2(31.5f,38f),
                new Vector2(29.3f,37.2f), new Vector2(30.6f,37.2f)
            };
            var tallGrass = Sprite("MapDesignAdditions/TidewindEncounterGrassV1");
            Rect silhouette = ActorVisualSizing.GetVisibleLocalBounds(tallGrass);
            for (int i = 0; i < grassBeds.Length; ++i)
            {
                Vector2 point = grassBeds[i];
                if (DesignPackTidewindGeometry.Water(point) || DesignPackTidewindGeometry.Wall(point)) continue;
                float visibleHeight = .86f + (i % 4) * .045f;
                float scale = visibleHeight / silhouette.height;
                bool flip = i % 2 == 1;
                var spriteOffset = new Vector2(flip ? silhouette.center.x : -silhouette.center.x, -silhouette.yMin) * scale;
                var rooted = new GameObject("Encounter tall-grass tuft " + i.ToString("00"));
                rooted.transform.SetParent(transform, false);
                rooted.transform.localPosition = point;
                var visual = DesignPackWorldBuilder.Prop(rooted.transform, "Encounter grass clump", tallGrass,
                    spriteOffset, tallGrass.bounds.size.y * scale, spriteLit).GetComponent<SpriteRenderer>();
                visual.flipX = flip;
                visual.sortingOrder = Mathf.RoundToInt(-(rooted.transform.position.y + .13f) * 100);
                rooted.AddComponent<DesignPackEncounterGrassSway>().Configure(i * 1.73f);
            }
            BuildMeadowClusters();
            BuildPatrolTrailLandscape();
        }

        private void BuildPatrolTrailLandscape()
        {
            // Banks of blooms encircle the branch trails and mark the clear ground for walking and gathering.
            var beds = new[] {
                new Vector2(12.4f,17.15f), new Vector2(15.8f,12.4f), new Vector2(20.6f,12.2f),
                new Vector2(23.7f,14.35f), new Vector2(26.25f,17.75f), new Vector2(22.9f,21.9f),
                new Vector2(56.6f,18.6f), new Vector2(59.15f,15.35f), new Vector2(62.6f,12.8f),
                new Vector2(66.4f,14.75f), new Vector2(70.3f,14.1f), new Vector2(73.85f,17.45f),
                new Vector2(45.5f,48.4f), new Vector2(46.4f,43.3f), new Vector2(48.3f,37.35f),
                new Vector2(53.0f,36.8f), new Vector2(64.25f,34.4f), new Vector2(71.08f,36.78f)
            };
            string[] botanicals = { "ForestShrub", "ForestGlowFlowers", "ForestGlowFlowers" };
            foreach (Vector2 bed in beds)
            {
                if (IsLandmarkClearance(bed) || DesignPackTidewindGeometry.Water(bed)) continue;
                Place("Slate at meadow boundary", "Environment/RockSmall", bed, 1f + Jitter(.16f));
                for (int i = 0; i < 6; i++)
                {
                    Vector2 point = bed + new Vector2(Jitter(1.64f), Jitter(.88f));
                    if (IsLandmarkClearance(point) || DesignPackTidewindGeometry.Water(point)) continue;
                    Place("Wildflower bank", "MapDesignAdditions/" + botanicals[i % botanicals.Length], point,
                        (i % 3 == 0 ? 1.35f : .93f) + Jitter(.23f));
                }
            }

            var grove = new[] { new Vector2(46.65f,48.4f), new Vector2(43.65f,41.9f), new Vector2(49.4f,37.1f),
                new Vector2(55.85f,32.35f), new Vector2(71.45f,41.55f),
                new Vector2(9.35f,17.25f), new Vector2(12.4f,12.8f), new Vector2(24.75f,11.1f),
                new Vector2(59.95f,11.85f), new Vector2(67.5f,11.1f), new Vector2(72.9f,14.24f) };
            foreach (Vector2 foot in grove)
            {
                if (IsLandmarkClearance(foot) || IsTrail(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y))) continue;
                Place("Shelter trees on the patrol path", DesignPackForestSanctuary.TreeKey(foot), foot, 4.65f + Jitter(.7f));
                DesignPackWorldBuilder.Box(solids, "PatrolTreeTrunk", foot + Vector2.up * .27f, new Vector2(.83f, .54f));
            }
        }

        private void BuildMeadowClusters()
        {
            Vector2[] gardens = {
                new Vector2(10,32), new Vector2(13,25), new Vector2(14,15), new Vector2(21,15),
                new Vector2(24,20), new Vector2(25,37), new Vector2(35,43), new Vector2(34,50),
                new Vector2(44,36), new Vector2(46,23), new Vector2(52,32), new Vector2(55,39),
                new Vector2(66.85f,43.25f), new Vector2(65,35), new Vector2(69,23), new Vector2(66,16)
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

        private void BuildMeadowLanding()
        {
            DecorateMeadowShelf(DesignPackTidewindGeometry.MeadowWestShelf, "TidewindHeadwaterLowerWestV1",
                new Rect(15.08f, 22.79f, 2.92f, 2.68f), false);
            DecorateMeadowShelf(DesignPackTidewindGeometry.MeadowEastShelf, "TidewindHeadwaterLowerEastV1",
                new Rect(22.00f, 22.81f, 2.40f, 2.63f), true);
            var returnRock = DesignPackWorldBuilder.PlaceArt(transform, "Tapered stone at the meadow return path",
                "MapDesignAdditions/TidewindHeadwaterLowerWestV1", new Rect(27.02f, 24.78f, 2.75f, 2.53f),
                spriteLit, FloorOrder - 4);
            returnRock.color = new Color(.94f, .97f, .91f);

            // The same stone stair joins the two fixed shelves before and after the vine is cleared.
            var stair = DesignPackWorldBuilder.PlaceArt(transform, "Stone stair between the meadow's vine banks",
                "MapDesignAdditions/TidewindRuinedStoneStairV1", new Rect(17.48f, 22.15f, 4.70f, 3.907f),
                spriteLit, FloorOrder);
            stair.color = new Color(.93f, .97f, .91f);

            foreach (Vector2 foot in new[] { new Vector2(12.30f, 21.98f), new Vector2(18.54f, 21.96f),
                new Vector2(24.95f, 14.74f), new Vector2(26.90f, 19.07f) })
                Place("Flower bank on the meadow's grass edge", "MapDesignAdditions/ForestMeadowFlowerBankV1", foot, .84f);

            // These are riverbed details below the water pass. They do not extend the ford or block the capsule.
            foreach (Vector2 foot in new[] { new Vector2(29.36f, 16.52f), new Vector2(29.57f, 17.68f),
                new Vector2(30.28f, 19.54f), new Vector2(36.58f, 17.32f) })
            {
                var stone = Place("Pebble under the shallow water", "Environment/RockSmall", foot, .30f);
                stone.sortingOrder = TerrainOrder + 90;
            }
        }

        private void DecorateMeadowShelf(Rect shelf, string shoulderKey, Rect shoulderRect, bool flip)
        {
            var toe = DesignPackWorldBuilder.PlaceArt(transform, "Low slate beneath the meadow shelf",
                "MapDesignAdditions/CoastalSlateFaceV1", new Rect(shelf.xMin, shelf.yMin - .51f, shelf.width, .84f),
                spriteLit, FloorOrder - 4);
            toe.flipX = flip;
            var shoulder = DesignPackWorldBuilder.PlaceArt(transform, "Upper rock connecting the meadow shelf and its stair",
                "MapDesignAdditions/" + shoulderKey, shoulderRect, spriteLit, FloorOrder - 3);
            shoulder.color = new Color(.94f, .97f, .91f);
        }

        private bool IsLandmarkClearance(Vector2 point)
        {
            foreach (var node in map.Nodes)
                if (Vector2.SqrMagnitude(node.ApproachPosition - map.Origin - point) < 5.29f) return true;
            if (EastRuinArchitectureAt(point) || Vector2.SqrMagnitude(point - new Vector2(40, 51.2f)) < 11.56f) return true;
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
            if (vine)
            {
                Sprite vines = Sprite("MapDesignAdditions/TidewindMeadowVineGateV1");
                float height = (width + .28f) * vines.bounds.size.y / vines.bounds.size.x;
                DesignPackWorldBuilder.Prop(barrier, "Tangled vines across the meadow stair", vines,
                    new Vector2(0f, -.41f), height, material);
                return;
            }

            Sprite rubble = Sprite("MapDesignAdditions/TidewindCrystalStairRubbleV1");
            float rubbleHeight = (width + .12f) * rubble.bounds.size.y / rubble.bounds.size.x;
            DesignPackWorldBuilder.Prop(barrier, "Weathered rubble wedged across the crystal stair", rubble,
                new Vector2(0f, -.39f), rubbleHeight, material);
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

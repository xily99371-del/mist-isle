using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Five full-size maps from the supplied design data, isolated from the historical room builder.</summary>
    public static class DesignPackWorldBuilder
    {
        public static readonly string[] LayerNames = {
            "Ground", "Water", "TerrainBack", "Collision", "PropsBack", "Objects", "Characters", "PropsFront", "Triggers", "VFXMarkers"
        };
        public static readonly string[] CollisionCorrections = {
            "WorldConnections controls target spawn/facing; Layout.exits.spawn is not consistently a target coordinate.",
            "Cut every explicit exit rectangle and its 1-tile interior apron out of coarse collision and deep water.",
            "Connect every WorldConnections incoming spawn to its nearest supplied route before applying deep-water collision.",
            "Cut a 2-tile half-width corridor along supplied routes where coarse blockers overlap those routes.",
            "POI access spurs join the nearest supplied route; building interaction approaches are separate from exact source anchors.",
            "Keep source building rectangles as reference zones; reviewed M00 ground-contact polygons replace their coarse solid fill.",
            "M00 walkable dock decking sits above persistent water; the two sandy coves grade into wading shelves and solid offshore water.",
            "The M02 root bridge's source footprint is a flooded gap until its field gate restores the decking.",
            "M03 uses separated courts, a south causeway and actual deep gaps for the floating deck and powered crossing.",
            "M04 cliff terraces preserve the source anchors. Only the authored stairs cross their tier boundaries.",
            "M01/M02 Blueprint files are interchanged; their JSON map IDs, dimensions and coordinates remain authoritative."
        };

        public static CoastalWorldLayout Build(Transform parent, Action<string, string> onInteract, Func<string, bool> wasCollected = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (parent.Find("DesignPackWorld") != null) throw new InvalidOperationException("The design-pack world is already built.");
            var root = Child(parent, "DesignPackWorld");
            var layout = new CoastalWorldLayout();
            var art = new Art();
            foreach (var map in DesignPackCatalog.Maps)
            {
                var mapRoot = Child(root, map.Id + " — " + map.Name);
                mapRoot.position = map.Origin;
                layout.AddRoom(map.RoomId, map.Name, map.Spawn, map.Bounds);
                var layers = CreateLayers(mapRoot, art.Material);
                var plan = new TerrainPlan(map);
                BuildTiles(map, layers, plan, art);
                BuildFoundations(map, layers["Collision"]);
                BuildLandmarks(map, layers, layout, art, plan);
                BuildInteractions(map, layers, layout, art, onInteract, wasCollected);
                if (map.Id == "M02") DesignPackWorldConsequences.Attach(mapRoot);
                BuildExits(map, layers["Triggers"], layout, art, onInteract);
                SetOpeningLandmarks(map, layout);
                if (map.Id == "M01")
                {
                    DesignPackTidewindScene.Attach(mapRoot,
                        layout.Interactions.Single(item => item.Id == DesignPackTidewindScene.HeadwaterMark));
                    DesignPackTidewindRiverCourt.Attach(mapRoot, art.Material);
                    DesignPackTidewindSupplies.Attach(mapRoot, layout, art.Material, onInteract);
                }
                if (map.Id == "M02")
                {
                    DesignPackForestComposition.Attach(mapRoot);
                    DesignPackForestSanctuary.Attach(mapRoot, layout);
                    DesignPackForestWesternGlade.Attach(mapRoot, art.Material);
                    DesignPackForestCanopyPath.Attach(mapRoot, layout, art.Material);
                }
                if (map.Id == "M04") DesignPackLighthouseScene.Attach(mapRoot, layout, onInteract);
                if (map.Id == "M00") DesignPackCampLanding.Attach(mapRoot, art.Material);
                if (map.Id == "M00") DesignPackHarborMarket.Attach(mapRoot, art.Material);
                DesignPackAtmosphere.Attach(mapRoot, map.Id, map.Bounds);
                if (map.Id == "M00") {
                    DesignPackCoastalComposition.Attach(mapRoot);
                    DesignPackCampGuideYard.Attach(mapRoot, art.Material);
                    DesignPackCampTerraces.Attach(mapRoot);
                    DesignPackCampOverlook.Attach(mapRoot, art.Material);
                    DesignPackCampBoundaryCliffs.Attach(mapRoot);
                    DesignPackCampEastTrail.Attach(mapRoot, art.Material);
                }
                if (map.Id == "M03")
                {
                    DesignPackRuinsComposition.Attach(mapRoot);
                    DesignPackTwinSealCauseway.Attach(mapRoot, layout, art.Material);
                    DesignPackCrystalCourtGrounds.Attach(mapRoot, art.Material);
                    DesignPackRuinsNorthPass.Attach(mapRoot, art.Material);
                    DesignPackRuinsInterior.Attach(parent, mapRoot, layout, art.Material, onInteract);
                    DesignPackTideFerry.Attach(mapRoot,
                        layout.Interactions.Single(item => item.Id == DesignPackRuinsGeometry.Ferry),
                        layout.Interactions.Single(item => item.Id == DesignPackRuinsGeometry.EastLanding));
                }
                DesignPackWaypoints.Attach(mapRoot, map, layout, art.Material, onInteract);
                DesignPackGrounding.Attach(mapRoot);
            }
            DesignPackTravelerHut.Attach(root, layout, art.Material, onInteract);
            DesignPackCompanionCenter.Attach(root, layout, art.Material, onInteract);
            layout.Spawn = layout.GetSpawn("camp-0");
            layout.CameraBounds = layout.GetBounds("camp-0");
            Physics2D.SyncTransforms();
            return layout;
        }

        private static Dictionary<string, Transform> CreateLayers(Transform parent, Material material)
        {
            var grid = parent.gameObject.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            var result = new Dictionary<string, Transform>();
            for (int i = 0; i < LayerNames.Length; i++)
            {
                var layer = Child(parent, LayerNames[i]);
                var map = layer.gameObject.AddComponent<Tilemap>();
                map.tileAnchor = new Vector3(.5f, .5f, 0f);
                var renderer = layer.gameObject.AddComponent<TilemapRenderer>();
                renderer.sortingOrder = -32000 + i * 100;
                if (material != null) renderer.sharedMaterial = material;
                if (LayerNames[i] == "Collision" || LayerNames[i] == "Triggers" || LayerNames[i] == "VFXMarkers") renderer.enabled = false;
                result.Add(LayerNames[i], layer);
            }
            return result;
        }

        private static void BuildTiles(DesignPackMap map, Dictionary<string, Transform> layers, TerrainPlan plan, Art art)
        {
            int size = map.Width * map.Height;
            var ground = new TileBase[size]; var water = new TileBase[size];
            var cliff = new TileBase[size]; var collision = new TileBase[size];
            bool tidewind = map.Id == "M01";
            bool coastalCamp = map.Id == "M00";
            var bridgeFloor = tidewind || coastalCamp ? new TileBase[size] : null;
            var tiles = art.Tiles(map.Index);
            Tile collider = ScriptableObject.CreateInstance<Tile>(); collider.name = "DesignPackSolidCell"; collider.colliderType = Tile.ColliderType.Grid;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    int index = y * map.Width + x;
                    Vector2 point = new Vector2(x + .5f, y + .5f);
                    bool route = plan.OnRoute(point, 1.8f);
                    bool wet = plan.Water(point);
                    bool rootGap = plan.RootBridgeGap(point);
                    bool landingDeck = coastalCamp && DesignPackCampLanding.Deck.Contains(point);
                    bool rootValley = map.Id == "M02" && DesignPackForestGeometry.InRootValley(point);
                    bool canopyRavine = map.Id == "M02" && DesignPackForestGeometry.InLookoutShortcutRavine(point);
                    // Access spurs lead to shore pickups; they must not create new piers
                    // or punch holes in deep-water collision beside the one authored dock.
                    bool ruinsWet = map.Id == "M03" && wet;
                    bool ruinsDeepWater = ruinsWet && !DesignPackRuinsGeometry.TideShallows.Contains(point);
                    bool movableRuinsBarrier = map.Id == "M03" && (DesignPackRuinsGeometry.TwinSealDeckCell(new Vector2Int(x, y))
                        || DesignPackRuinsGeometry.BackwaterReefCells.Contains(new Vector2Int(x, y)));
                    bool lighthouseSea = map.Id == "M04" && wet;
                    bool tidewindDeck = tidewind && wet && DesignPackTidewindGeometry.BridgeDeck.Contains(point);
                    if (tidewind && wet) route = false;
                    if ((coastalCamp && wet) || rootValley || canopyRavine || ruinsWet || lighthouseSea) route = false;
                    int variant = (x * 3 + y * 5) % 4;
                    int row = 0;
                    if (map.Index == 0 && point.y < 12f) row = 2;
                    if (plan.Plaza(point)) row = map.Index <= 1 ? 2 : 3;
                    if (route) row = wet ? 4 : map.Index >= 3 ? 3 : 1;
                    // Row 1's first four cells are grass/dirt transitions, not full path
                    // surfaces. Water row 5 also mixes shallow and deep hues. Curate
                    // continuous surfaces instead of alternating incompatible cells.
                    int cell = row == 1 ? 12 + (variant % 2) : row == 0 ? 4 : row * 8 + variant;
                    ground[index] = tiles[cell];
                    if (wet && (!route || rootGap)) water[index] = tiles[44 + variant % 2];
                    if (tidewindDeck) bridgeFloor[index] = tiles[34];
                    if (landingDeck) bridgeFloor[index] = tiles[DesignPackCampLanding.Pier.Contains(point) ? 32 : 36];
                    if (!movableRuinsBarrier && (rootValley || ruinsDeepWater || lighthouseSea || plan.Blocked(point)))
                    {
                        collision[index] = collider;
                        if (!wet && !tidewind && map.Id != "M04" &&
                            (map.Id != "M03" || !DesignPackRuinsGeometry.HasAuthoredCanalFooting(x, y)))
                            cliff[index] = tiles[6 * 8 + variant];
                    }
                }
            var bounds = new BoundsInt(0, 0, 0, map.Width, map.Height, 1);
            layers["Ground"].GetComponent<Tilemap>().SetTilesBlock(bounds, ground);
            layers["Water"].GetComponent<Tilemap>().SetTilesBlock(bounds, water);
            layers["TerrainBack"].GetComponent<Tilemap>().SetTilesBlock(bounds, cliff);
            if (bridgeFloor != null)
            {
                layers["Objects"].GetComponent<Tilemap>().SetTilesBlock(bounds, bridgeFloor);
                // The tiles hold the deck footprint for grounding; the two crossings have their own timber renderers.
                layers["Objects"].GetComponent<TilemapRenderer>().enabled = false;
            }
            var solid = layers["Collision"].GetComponent<Tilemap>(); solid.SetTilesBlock(bounds, collision);
            var body = solid.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Static;
            var composite = solid.gameObject.AddComponent<CompositeCollider2D>(); composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            var cells = solid.gameObject.AddComponent<TilemapCollider2D>(); cells.compositeOperation = Collider2D.CompositeOperation.Merge;
            cells.ProcessTilemapChanges(); composite.GenerateGeometry();
        }

        private static void BuildFoundations(DesignPackMap map, Transform collision)
        {
            if (map.Id != "M00") return;
            // The source rectangles are coarse zoning references. These reviewed ground
            // outlines keep awnings, roofs, front steps and surrounding transparent canvas walkable.
            Foundation(collision, "M00_SUPPLY_SHOP", new[] {
                new Vector2(13.05f,27.05f), new Vector2(19.95f,27.05f), new Vector2(19.95f,28.65f),
                new Vector2(19.60f,29.10f), new Vector2(13.40f,29.10f), new Vector2(13.05f,28.65f) });
            Foundation(collision, "M00_TRAVELER_HUT", new[] {
                new Vector2(24.55f,37.05f), new Vector2(32.85f,37.05f), new Vector2(33.55f,38.05f),
                new Vector2(33.15f,39.35f), new Vector2(25.35f,39.45f), new Vector2(24.55f,38.55f) });
            // Reviewed against the independent wooden shed: the roof is visual only;
            // the stepped front and both side approaches remain outside the ground hull.
            Foundation(collision, "M00_STORAGE", new[] {
                new Vector2(47.15f,35.50f), new Vector2(49.05f,35.50f), new Vector2(49.25f,35.10f),
                new Vector2(52.20f,35.10f), new Vector2(54.65f,35.60f), new Vector2(54.65f,37.30f),
                new Vector2(53.95f,37.85f), new Vector2(48.25f,37.90f), new Vector2(47.15f,36.70f) });
        }

        private static void Foundation(Transform parent, string sourceId, Vector2[] points)
        {
            var foundation = Child(parent, "Foundation-" + sourceId);
            foundation.gameObject.AddComponent<PolygonCollider2D>().points = points;
        }

        private static bool IsBuildingFoundation(Rect rect) => rect.xMin == 12f || rect.xMin == 24f || rect.xMin == 47f;

        private static void BuildLandmarks(DesignPackMap map, Dictionary<string, Transform> layers, CoastalWorldLayout layout, Art art, TerrainPlan plan)
        {
            foreach (var node in map.Nodes)
            {
                var anchor = Child(layers["Objects"], node.SourceId + " — " + node.DisplayName);
                anchor.position = node.Position;
                layout.AddLandmark(node.SourceId, node.Position);
                Sprite sprite = null; float height = 1f; Vector2 placement = node.Position - map.Origin;
                switch (node.SourceId)
                {
                    case "M00_TRAVELER_HUT": sprite = art.Get("MapDesignAdditions/CampTravelerHutStructureV1"); height = 9f; placement = new Vector2(29f, 35f); break;
                    case "M00_STORAGE": sprite = art.Get("MapDesignAdditions/StorageShedV1"); height = 6.5f; placement = new Vector2(51f, 35f); break;
                    case "M00_SHIGUANG_STATION": sprite = art.Get("MapDesignAdditions/GuideStationV1"); height = 4.6f; placement = new Vector2(45f, 31.5f); break;
                    case "M00_NOTICE": sprite = art.Get("MapDesignAdditions/CoastalQuestBoardV1"); height = 1.92f; break;
                    case "M02_ANCIENT_GROVE": sprite = art.Get("MapDesignAdditions/AncientGroveTreeV1"); height = 14f; placement = new Vector2(47f, 43f); break;
                }
                if (sprite != null)
                {
                    var visual = Prop(layers["PropsBack"], node.SourceId + "_Art", sprite, placement, height, art.Material);
                    if (node.SourceId == "M00_NOTICE")
                    {
                        Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite);
                        float scale = height / Mathf.Max(.01f, visible.height);
                        visual.transform.localScale = Vector3.one * scale;
                        visual.transform.position = node.Position + new Vector2(-visible.center.x, -visible.yMin) * scale;
                    }
                    var foundation = layers["Collision"].Find("Foundation-" + node.SourceId)?.GetComponent<PolygonCollider2D>();
                    if (foundation != null)
                        // A sprite's decorative apron can extend south of its solid walls.
                        // Sort at the actual ground wall so a traveler touching it stays visible.
                        visual.GetComponent<SpriteRenderer>().sortingOrder = Mathf.RoundToInt(
                            -(foundation.transform.position.y + foundation.points.Min(point => point.y)) * 100f);
                    if (node.SourceId == "M02_WATERFALL_LOOKOUT")
                        visual.GetComponent<SpriteRenderer>().sortingOrder = -29900;
                }
                if (node.SourceId == "M00_SHIGUANG_STATION")
                {
                    Foundation(layers["Collision"], "M00_SHIGUANG_STATION", new[] {
                        new Vector2(43.35f,31.58f), new Vector2(46.15f,31.58f), new Vector2(46.8f,32f),
                        new Vector2(46.8f,32.85f), new Vector2(43.35f,32.85f) });
                    Box(layers["Collision"], "GuideStationLeftPost", new Vector2(42.85f,32.1f), new Vector2(.3f,.5f));
                    Box(layers["Collision"], "GuideStationRightPost", new Vector2(47.15f,32.15f), new Vector2(.35f,.5f));
                }
                if (node.SourceId == "M02_ANCIENT_GROVE")
                {
                    Foundation(layers["Collision"], "AncientTreeLeftButtress", new[] {
                        new Vector2(42.7f,43.4f),new Vector2(45.5f,43.3f),new Vector2(46.1f,44.6f),
                        new Vector2(46.2f,46.7f),new Vector2(45.5f,47.7f),new Vector2(44.6f,46.8f),new Vector2(43.6f,45.9f) });
                    Foundation(layers["Collision"], "AncientTreeRightButtress", new[] {
                        new Vector2(48.2f,43.2f),new Vector2(50.8f,43.4f),new Vector2(50f,45.2f),
                        new Vector2(48.4f,47.6f),new Vector2(47.7f,46.8f),new Vector2(47.9f,44.7f) });
                    Box(layers["Collision"], "AncientTreeTrunk", new Vector2(47f,46.9f), new Vector2(1.7f,.4f));
                }
            }
            // Give the supplied blocked ledges an actual cliff face. These sprites stay
            // on existing solid cells; they never invent a new impassable boundary.
            if (map.Id == "M01" || map.Id == "M04") return;
            foreach (Rect rect in map.CollisionRects)
            {
                if (map.Id == "M02" || map.Id == "M00" && IsBuildingFoundation(rect)) continue;
                var ledges = new List<Vector2>();
                if (rect.width > 20f && rect.height <= 3f)
                    for (float x = rect.xMin + 2f; x < rect.xMax - 1f; x += 3.8f) ledges.Add(new Vector2(x, rect.yMin + .2f));
                else if (rect.height > 20f && rect.width <= 5f)
                    for (float y = rect.yMin + 2f; y < rect.yMax - 3f; y += 3.8f) ledges.Add(new Vector2(rect.center.x, y));
                else ledges.Add(new Vector2(rect.center.x, rect.yMin + .2f));
                foreach (var point in ledges)
                    if (plan.Blocked(point) && !plan.Water(point) && !plan.OnRoute(point, 3.5f) && !plan.NearNode(point, 4f))
                        Prop(layers["TerrainBack"], "AuthoredCliffFace", art.Get("Environment/GrassCliff"), point, 3.4f, art.Material);
            }
            if (map.Id == "M00")
            {
                foreach (var point in new[] { new Vector2(23f, 27f), new Vector2(37f, 27f), new Vector2(39f, 31f), new Vector2(48f, 31f) })
                    Prop(layers["PropsBack"], "CourtyardLantern", art.Get("Environment/Lantern"), point, 1.8f, art.Material);
                var crate = art.Get("Environment/Crate");
                foreach (var (name, foot) in new[] { ("Lower harbor delivery crate", new Vector2(9f, 14f)),
                    ("Upper harbor delivery crate", new Vector2(12f, 15f)) })
                {
                    Prop(layers["PropsBack"], name, crate, foot, 1.2f, art.Material);
                    Box(layers["Collision"], "Foundation-" + name, foot + new Vector2(-.045f, .18f), new Vector2(1.16f, .35f));
                }
                foreach (var point in new[] { new Vector2(38f, 32f), new Vector2(41f, 33f), new Vector2(44f, 34f) })
                {
                    Prop(layers["PropsBack"], "CompanionGardenFence", art.Get("Environment/FenceTimber"), point, 1.5f, art.Material);
                    Box(layers["Collision"], "CompanionGardenFenceFootprint", point + Vector2.up * .12f, new Vector2(3.2f, .25f));
                }
                Vector2 westSeat = new Vector2(28.6f, 25.6f);
                Vector2 eastSeat = new Vector2(35.65f, 21.8f);
                Prop(layers["PropsBack"], "Campfire west stump seat", art.Get("Environment/FireSeat"), westSeat, .92f, art.Material);
                Prop(layers["PropsBack"], "Campfire east timber bench", art.Get("Environment/Log"), eastSeat, .82f, art.Material);
                Box(layers["Collision"], "Foundation-Wooden stump seat", westSeat + Vector2.up * .15f, new Vector2(.6f, .30f));
                Box(layers["Collision"], "Foundation-East timber bench", eastSeat + Vector2.up * .16f, new Vector2(1.02f, .30f));
                Prop(layers["PropsBack"], "Firewood behind the shelter", art.Get("Environment/Log"), new Vector2(34.65f, 27.4f), .70f, art.Material);
                var reef = new Vector2(4.65f, 10.6f);
                Prop(layers["PropsBack"], "Shelter for the reef cache", art.Get("Environment/RockLarge"), reef, 1.38f, art.Material);
                Box(layers["Collision"], "Foundation-Southwest reef rock", reef + Vector2.up * .21f, new Vector2(.86f, .42f));
                BuildCampWoodland(layers, art, plan);
                BuildCampShoreGarden(layers, art);
            }
            // Deliberate groves follow the map's perimeter and its blocked ledges, leaving
            // every supplied route and interaction approach clear. Trunk footprints are
            // authored independently from the transparent canopy rectangles.
            for (int band = 0; map.Id != "M00" && band < 3; band++)
            {
                int count = map.Index == 2 ? 28 : 19;
                for (int i = 0; i < count; i++)
                {
                    float t = (i + .5f) / count;
                    Vector2 point = band == 0 ? new Vector2(4f + t * (map.Width - 8f), map.Height - 5f - (i % 3)) :
                        band == 1 ? new Vector2(5f + (i % 3) * 1.3f, 11f + t * (map.Height - 19f)) :
                        new Vector2(map.Width - 6f - (i % 3) * 1.2f, 10f + t * (map.Height - 19f));
                    if (map.Id == "M03" && DesignPackRuinsGeometry.CrystalShoreCanopyGap.Contains(point)) continue;
                    if (plan.OnRoute(point, 4.5f) || plan.NearNode(point, 4f) || plan.Water(point)) continue;
                    string tree = map.Id == "M02" ? DesignPackForestSanctuary.TreeKey(point) : "Environment/Tree";
                    Prop(layers["PropsFront"], "PerimeterGrove", art.Get(tree), point, map.Id == "M02" ? 5.45f + 1.1f * Mathf.Sin(i * .82f + band) : 4.4f, art.Material);
                    Box(layers["Collision"], "TreeTrunkFootprint", point + Vector2.up * .3f, new Vector2(.9f, .6f));
                    Prop(layers["PropsBack"], "GroveUndergrowth", art.Get(i % 2 == 0 ? "Environment/BushWhite" : "Environment/BushPink"),
                        point + new Vector2(1.5f, -.5f), 1.3f, art.Material);
                }
            }
            foreach (var route in map.Routes)
                for (int i = 1; i < route.Length; i++)
                {
                    Vector2 delta = (route[i] - route[i - 1]).normalized;
                    Vector2 point = route[i] + new Vector2(-delta.y, delta.x) * 3.4f;
                    if (map.Id == "M03" && DesignPackRuinsGeometry.ArchiveEastRelayStair.Contains(point)) continue;
                    if (plan.NearNode(point, 3f) || plan.Water(point)) continue;
                    Prop(layers["PropsBack"], "RouteFlowerClump", art.Get(map.Index >= 2 ? "Environment/FlowerBlue" : "Environment/FlowerWhite"), point, 1.15f, art.Material);
                    Prop(layers["PropsBack"], "RouteStone", art.Get("Environment/RockSmall"), point + new Vector2(.85f, .4f), .65f, art.Material);
                }
            if (map.Id == "M02")
                foreach (var point in DesignPackForestGeometry.InteriorGroves)
                {
                    if (plan.OnRoute(point,4.1f) || plan.NearNode(point,5f) || plan.Water(point)) continue;
                    var crown = Prop(layers["PropsFront"], "InteriorForestGrove", art.Get(DesignPackForestSanctuary.TreeKey(point)), point,
                        5.9f + Mathf.Sin(point.x * 1.75f + point.y) * .8f, art.Material);
                    crown.GetComponent<SpriteRenderer>().color = new Color(.87f,.96f,.92f);
                    Box(layers["Collision"], "InteriorForestTrunk",point + Vector2.up * .3f,new Vector2(.9f,.6f));
                    Prop(layers["PropsBack"], "InteriorForestUnderstory",art.Get("Environment/BushWhite"),point + new Vector2(1.4f,-.25f),1.1f,art.Material);
                }
        }

        private static void BuildCampWoodland(Dictionary<string, Transform> layers, Art art, TerrainPlan plan)
        {
            // Separate groves frame the west overlook, hut, shed and southeast reef.
            var trees = new (Vector2 Foot, string Art, float Height)[] {
                (new Vector2(5.9f,34.1f), "ForestOak", 5.9f), (new Vector2(8.4f,36.8f), "Tree", 4.9f),
                (new Vector2(4.35f,38.9f), "ForestFir", 5.2f), (new Vector2(9.4f,42.05f), "ForestOak", 6.1f),
                (new Vector2(13.7f,43.2f), "ForestAmberOak", 5.05f), (new Vector2(18.9f,43.1f), "Tree", 5.35f),
                (new Vector2(22.45f,44.1f), "ForestOak", 6.55f), (new Vector2(27f,43.4f), "ForestFir", 5.7f),
                (new Vector2(31.4f,44.65f), "ForestOak", 6.3f), (new Vector2(35.35f,43.4f), "ForestAmberOak", 5.6f),
                (new Vector2(38.75f,40.3f), "ForestOak", 6.15f), (new Vector2(41.15f,43.1f), "Tree", 6.0f),
                (new Vector2(45.2f,39.2f), "ForestOak", 5.45f), (new Vector2(47.5f,43.5f), "ForestFir", 5.75f),
                (new Vector2(54.65f,42.9f), "ForestOak", 6.4f), (new Vector2(57.7f,40.65f), "Tree", 5.05f),
                (new Vector2(60.2f,37.5f), "ForestFir", 5.5f), (new Vector2(56.75f,33.6f), "ForestOak", 5.1f),
                (new Vector2(61.3f,31.9f), "ForestAmberOak", 4.5f), (new Vector2(6.2f,29.35f), "ForestFir", 5.1f),
                (new Vector2(4.95f,24.3f), "ForestOak", 5.45f), (new Vector2(8.45f,22f), "Tree", 5.2f),
                (new Vector2(6.4f,18f), "ForestAmberOak", 5.15f), (new Vector2(8.5f,19.3f), "ForestOak", 4.55f),
                (new Vector2(38.45f,12.4f), "ForestFir", 4.1f), (new Vector2(46.4f,14.05f), "ForestOak", 5.15f),
                (new Vector2(51.7f,14.8f), "Tree", 5.35f), (new Vector2(58.1f,14.95f), "ForestAmberOak", 4.7f)
            };
            for (int i = 0; i < trees.Length; i++)
            {
                var tree = trees[i];
                if (plan.OnRoute(tree.Foot, 3.7f) || plan.NearNode(tree.Foot, 3.8f) || plan.Water(tree.Foot)) continue;
                string path = tree.Art == "Tree" ? "Environment/Tree" : "MapDesignAdditions/" + tree.Art;
                var crown = Prop(layers["PropsFront"], "Coastal woodland " + tree.Art, art.Get(path), tree.Foot, tree.Height, art.Material);
                crown.GetComponent<SpriteRenderer>().color = i % 4 == 1 ? new Color(.88f, .96f, .91f) : Color.white;
                Box(layers["Collision"], "CampTreeTrunk", tree.Foot + Vector2.up * .26f, new Vector2(.83f, .52f));
                Vector2 understory = tree.Foot + new Vector2(i % 2 == 0 ? 1.35f : -1.32f, -.36f);
                Prop(layers["PropsFront"], "Woodland shrub", art.Get("MapDesignAdditions/ForestShrub"), understory, 1.25f + i % 3 * .22f, art.Material);
                Prop(layers["PropsFront"], "Woodland flowers", art.Get("MapDesignAdditions/ForestGlowFlowers"),
                    understory + new Vector2(.52f, -.44f), .72f, art.Material);
            }

            foreach (var foot in new[] { new Vector2(19.6f,20.95f), new Vector2(23.2f,23.65f),
                new Vector2(29.3f,15.25f), new Vector2(37.4f,16.7f), new Vector2(43.5f,20.15f), new Vector2(54.9f,29.5f),
                new Vector2(53.3f,18.65f), new Vector2(59.7f,18.05f), new Vector2(17.85f,12.55f) })
            {
                if (plan.OnRoute(foot, 2.05f) || plan.NearNode(foot, 2.1f) || plan.Water(foot)) continue;
                Prop(layers["PropsFront"], "Clearing edge shrubs", art.Get("MapDesignAdditions/ForestShrub"), foot, 1.42f, art.Material);
                Prop(layers["PropsFront"], "Clearing edge flowers", art.Get("Environment/FlowerWhite"), foot + new Vector2(.85f, -.45f), .81f, art.Material);
                Prop(layers["PropsFront"], "Clearing edge stones", art.Get("Environment/RockSmall"), foot + new Vector2(-.61f, -.63f), .58f, art.Material);
            }
        }

        private static void BuildCampShoreGarden(Dictionary<string, Transform> layers, Art art)
        {
            Transform plants = layers["PropsFront"], solids = layers["Collision"];

            foreach (var point in new[] { new Vector2(46.75f, 17.45f), new Vector2(49.6f, 17.2f), new Vector2(58.35f, 13.1f) })
            {
                Prop(plants, "Low shell path rail", art.Get("Environment/FenceTimber"), point, 1.26f, art.Material);
                Box(solids, "Shell path rail footprint", point + Vector2.up * .14f, new Vector2(2.46f, .24f));
            }
            foreach (var point in new[] { new Vector2(44.8f, 15.85f), new Vector2(48.1f, 16.2f), new Vector2(49.45f, 12.15f),
                new Vector2(53.7f, 15.5f), new Vector2(57.6f, 11.4f), new Vector2(60.2f, 16.0f), new Vector2(59.8f, 20f) })
            {
                Prop(plants, "Shell path slate and moss", art.Get("Environment/RockSmall"), point, .83f, art.Material);
                Prop(plants, "Dense shore flowers", art.Get("MapDesignAdditions/ForestGlowFlowers"), point + new Vector2(.78f, -.33f), 1.03f, art.Material);
                Prop(plants, "Shore windbreak shrub", art.Get("MapDesignAdditions/ForestShrub"), point + new Vector2(-.6f, .75f), 1.61f, art.Material);
            }
            Prop(plants, "Shell path lantern", art.Get("Environment/Lantern"), new Vector2(53.4f, 12.7f), 1.4f, art.Material);
            foreach (var dune in new[] { new Vector2(47.6f, 8.9f), new Vector2(50.3f, 9.35f),
                new Vector2(57.0f, 9.85f), new Vector2(59.4f, 8.4f), new Vector2(60.8f, 10.4f) })
            {
                Prop(plants, "Low slate in the dune grass", art.Get("Environment/RockSmall"), dune, .58f, art.Material);
                Prop(plants, "Shell cove beach grass", art.Get("MapDesignAdditions/ForestGlowFlowers"),
                    dune + new Vector2(.62f, .25f), .69f, art.Material);
            }
        }

        private static void BuildInteractions(DesignPackMap map, Dictionary<string, Transform> layers, CoastalWorldLayout layout,
            Art art, Action<string, string> onInteract, Func<string, bool> wasCollected)
        {
            foreach (var node in map.Nodes)
            {
                if (node.Kind == "") continue;
                Vector2 local = node.ApproachPosition - map.Origin;
                if (node.Kind == "ferry")
                {
                    Interaction(layers["Triggers"], layout, node.Kind, node.Id, "漂浮平台 · 西岸", DesignPackRuinsGeometry.WestPier, .75f, onInteract);
                    Interaction(layers["Triggers"], layout, node.Kind, DesignPackRuinsGeometry.EastLanding, "漂浮平台 · 东岸", DesignPackRuinsGeometry.EastPier, .75f, onInteract);
                    continue;
                }
                bool fixedEncounter = node.Kind == "encounter" && node.EncounterSpeciesIds.Length == 1;
                bool actor = node.Kind == "npc" || node.Kind == "starter" || node.Kind == "guardian" || node.Kind == "boss" ||
                    (fixedEncounter && node.Id == "tutorial-coast-crab");
                if (actor)
                {
                    var adoptedArt = node.Id == "shiguang" ? CharacterSpritePack.Load("Shiguang") : null;
                    Sprite pixel = node.Kind == "starter" ? CreatureWorldPixels.Idle(node.Id)
                        : node.Kind == "encounter" ? CreatureWorldPixels.Idle(node.EncounterSpeciesIds[0]) : null;
                    Sprite[] frames = adoptedArt?.Frames ?? (node.Kind == "npc" ? art.Frames(node.SpriteKey)
                        : new[] { pixel ?? art.Get(node.SpriteKey != "" ? node.SpriteKey : DefaultCreature(map.Id)) });
                    CreateActor(layers["Characters"], layout, node, frames, local, art.Material, onInteract, adoptedArt, pixel != null);
                    if (wasCollected != null && wasCollected(node.Id)) layout.SetActorVisible(node.Id, false);
                    continue;
                }
                if (node.Kind == "field" || node.Type == "gated_door")
                {
                    BuildGate(map, layers, layout, node, local, art, onInteract);
                    continue;
                }
                GameObject visual = null;
                if (node.Kind == "resource")
                {
                    Transform resourceLayer = node.Id == DesignPackRuinsGeometry.BackwaterCoral
                        ? Child(layers["Objects"], node.Id) : layers["Objects"];
                    float height = node.ResourceHeight > 0f ? node.ResourceHeight : node.ItemId switch
                    {
                        "shell" => .55f, "crystal" => 1f, _ => .8f
                    };
                    visual = Prop(resourceLayer, node.Id + "_Pickup", node.SpriteKey != "" ? art.Get(node.SpriteKey) : art.Resource(node.ItemId),
                        local, height, art.Material);
                    if (node.Id == DesignPackForestSporeCluster.ResourceId)
                        DesignPackForestSporeCluster.Attach(visual, node.ApproachPosition);
                    else if (node.Id == DesignPackForestComposition.PollenId)
                        DesignPackForestComposition.AttachPollenLight(visual, node.ApproachPosition);
                    else if (node.Id == DesignPackForestGeometry.EastSpringDew)
                        DesignPackForestComposition.AttachEastDewLight(visual, node.ApproachPosition);
                    else if (node.Id is DesignPackRuinsGeometry.CrystalResource or DesignPackRuinsGeometry.ConduitShards)
                        DesignPackRuinsComposition.AttachCrystalGlow(visual, node.ApproachPosition, .15f);
                    else if (node.Id == DesignPackRuinsGeometry.BackwaterShells)
                        DesignPackRuinsComposition.AttachBackwaterShellLight(visual, node.ApproachPosition);
                }
                else if (node.Kind == "encounter" && node.Id != DesignPackTidewindGeometry.EncounterGrass)
                {
                    bool crystalHabitat = node.Id == DesignPackRuinsGeometry.CrystalHabitat;
                    bool tideHabitat = node.Id == DesignPackRuinsGeometry.TideHabitat;
                    bool fireflyHabitat = node.Id == DesignPackForestComposition.MeadowId;
                    var sighting = crystalHabitat ? art.Get("MapDesignAdditions/CrystalClusterV1")
                        : tideHabitat ? art.Get("MapDesignAdditions/ShellBankV1")
                        : fireflyHabitat ? art.Get(DesignPackForestComposition.FlowerBank)
                        : fixedEncounter ? CreatureWorldPixels.Idle(node.EncounterSpeciesIds[0])
                        ?? art.Get(node.SpriteKey != "" ? node.SpriteKey : DefaultCreature(map.Id)) : art.Get("Environment/BushWhite");
                    string visualName = node.Id + (fixedEncounter ? "_Encounter" : "_EncounterGrass");
                    float height = crystalHabitat ? .62f : tideHabitat ? .52f : fireflyHabitat ? 1.24f : fixedEncounter ? 1f : 1.8f;
                    visual = Prop(layers["Objects"], visualName, sighting, local, height, art.Material);
                    if (crystalHabitat) DesignPackRuinsComposition.AttachCrystalGlow(visual, node.ApproachPosition, .13f);
                }
                else if (node.Kind == "chest")
                    visual = Prop(layers["Objects"], node.Id + "_Chest", art.Get(node.SpriteKey == "" ? "Environment/Crate" : node.SpriteKey), local, 1.2f, art.Material);
                else if (node.Kind == "campfire")
                {
                    if (node.Id is "M00_CAMPFIRE" or "M04_CAMP")
                        visual = DesignPackCampfireFlame.TryCreate(layers["Objects"], node.Id + "_Campfire", local, art.Material);
                    if (visual != null && node.Id == "M04_CAMP") visual.transform.localScale = Vector3.one * .82f;
                    if (visual == null)
                        visual = Prop(layers["Objects"], node.Id + "_Campfire", art.Get("Environment/CampfireRing") ?? art.Get("Environment/Campfire"), local, 2.3f, art.Material);
                }
                string prompt = node.Id == DesignPackCompanionCenter.DoorIn ? "储物棚 · 伙伴中心入口" : node.DisplayName;
                var interaction = Interaction(layers["Triggers"], layout, node.Kind, node.Id, prompt, local, .6f, onInteract, visual);
                if (node.Id == "M00_SHIGUANG_STATION")
                {
                    var approach = Child(interaction.transform, "Counter front approach");
                    approach.localPosition = new Vector2(45f, 31.08f) - local;
                    approach.gameObject.layer = interaction.gameObject.layer;
                    var counter = approach.gameObject.AddComponent<CircleCollider2D>();
                    counter.isTrigger = true;
                    counter.radius = .45f;
                    interaction.SetAlternateApproach(counter);
                }
                if (!string.IsNullOrEmpty(node.CollectedSpriteKey))
                {
                    var spent = art.Get(node.CollectedSpriteKey);
                    float spentHeight = visual.transform.localScale.y * spent.bounds.size.y;
                    string suffix = node.Kind == "chest" ? "_Open" : "_Picked";
                    interaction.SetCollectedVisual(Prop(visual.transform.parent, node.Id + suffix, spent, local, spentHeight, art.Material));
                }
                if (node.Id == DesignPackLighthouseGeometry.UpperCache)
                {
                    var baseStone = new Rect(local.x - 1.60f, local.y - .66f, 3.20f, 1.44f);
                    PlaceArt(layers["PropsBack"], "Forecourt reliquary plinth", "MapDesignAdditions/WayfinderPlinthV1",
                        baseStone, art.Material, -30975);
                    var body = Box(layers["Collision"], "Foundation-Forecourt relic coffer", local + Vector2.up * .20f,
                        new Vector2(1.37f, .40f));
                    interaction.RegisterInteractionBody(body);
                }
                DesignPackWorldConsequences.DecorateRecord(interaction.transform, node);
                if (node.Id == "M00_NOTICE")
                {
                    var foot = Box(layers["Collision"], "Foundation-Notice board posts", local + Vector2.up * .12f,
                        new Vector2(1.26f, .24f));
                    interaction.RegisterInteractionBody(foot);
                }
                if (node.Kind == "campfire")
                {
                    var foot = Box(layers["Collision"], node.Id + "_Foot", local + Vector2.up * .22f, new Vector2(.7f, .45f));
                    interaction.RegisterInteractionBody(foot);
                }
                if ((node.Kind == "resource" || node.Kind == "chest" || node.Kind == "encounter")
                    && wasCollected != null && wasCollected(node.Id)) interaction.Collect();
            }
        }

        private static string DefaultCreature(string map) => map == "M01" ? "Creatures/WildBird" : map == "M02" ? "Creatures/wild-04" : "Creatures/wild-07";

        private static void CreateActor(Transform parent, CoastalWorldLayout layout, DesignPackNode node, Sprite[] frames, Vector2 point,
            Material material, Action<string, string> onInteract, CharacterSpritePack characterPack, bool pixelCreature)
        {
            if (frames.Length == 0 || frames[0] == null) throw new InvalidOperationException("Missing approved world sprite for " + node.Id + ": " + node.SpriteKey);
            var actor = Child(parent, node.Id); actor.localPosition = point;
            bool guardian = node.Kind == "guardian" || node.Kind == "boss";
            float height = node.Kind == "npc" ? ActorVisualSizing.HumanVisibleHeight :
                guardian ? GuardianHeight(node.Id, frames[0]) : 1f;
            var sprite = Prop(actor, "Sprite", frames[0], Vector2.zero, height, material);
            var renderer = sprite.GetComponent<SpriteRenderer>();
            if (characterPack != null) CharacterSpritePack.FitSceneScale(renderer, frames[0]);
            else if (node.Kind == "npc") ActorVisualSizing.ApplyHuman(renderer, frames[0]);
            else if (pixelCreature)
            {
                var visible = ActorVisualSizing.GetVisibleLocalBounds(frames[0]);
                float scale = height / visible.height;
                renderer.transform.localScale = Vector3.one * scale;
                renderer.transform.localPosition = new Vector3(-visible.center.x, -visible.yMin) * scale;
            }
            var foot = actor.gameObject.AddComponent<CapsuleCollider2D>(); foot.direction = CapsuleDirection2D.Horizontal;
            foot.size = node.Kind == "npc" ? new Vector2(.45f, .32f) : guardian ? new Vector2(.84f, .36f) : new Vector2(.4f, .26f);
            foot.offset = Vector2.up * foot.size.y * .5f;
            actor.gameObject.AddComponent<WorldActorPresentation>().Configure(renderer, frames,
                characterPack?.FramesPerSecond ?? 8f, characterPack == null ? null : CharacterSpritePack.WalkingColumns);
            var interaction = Interaction(actor, layout, node.Kind, node.Id, node.DisplayName, Vector2.up * .15f, .6f, onInteract);
            interaction.RegisterInteractionBody(foot); layout.RegisterActor(node.Id, actor);
        }

        private static float GuardianHeight(string id, Sprite sprite)
        {
            Vector2 frame;
            switch (id)
            {
                case "glowglade-warden": frame = new Vector2(6.6f, 5.7f); break;
                case "tidal-warden": frame = new Vector2(8.2f, 6.25f); break;
                case "crystal-warden": frame = new Vector2(9.2f, 6.15f); break;
                case "final-boss": frame = new Vector2(6.65f, 6.85f); break;
                default: frame = new Vector2(5.6f, 5.4f); break;
            }
            return Mathf.Min(frame.y, frame.x * sprite.bounds.size.y / sprite.bounds.size.x);
        }

        private static void BuildGate(DesignPackMap map, Dictionary<string, Transform> layers, CoastalWorldLayout layout, DesignPackNode node, Vector2 point, Art art, Action<string, string> onInteract)
        {
            Transform parent = layers["Objects"];
            var barrier = Child(parent, "FieldBarrier-" + node.Id); barrier.localPosition = point;
            bool ruinsGate = node.Id == DesignPackRuinsGeometry.WaterGate || node.Id == DesignPackRuinsGeometry.Conduit;
            bool lighthouseGate = node.Id == DesignPackLighthouseGeometry.Gate;
            bool tidewindGate = map.Id == "M01";
            if (ruinsGate || lighthouseGate || tidewindGate) barrier.localPosition = node.Position - map.Origin;
            Vector2 size = tidewindGate ? new Vector2(node.Footprint.x + .12f, .76f) : lighthouseGate ? new Vector2(14f, .95f) :
                node.FieldAbility == "verdant" ? new Vector2(7f, .7f) : ruinsGate ? new Vector2(1.2f, .62f) : new Vector2(5f, .7f);
            var body = barrier.gameObject.AddComponent<BoxCollider2D>(); body.size = size;
            float gateHeight = node.FieldAbility == "verdant" ? 2.1f : .8f;
            bool rootBridge = node.Id == DesignPackForestGeometry.RootBridge;
            GameObject open = null;
            if (rootBridge)
                open = DesignPackForestComposition.BuildRootBridgeArt(barrier, parent, point, art.Material);
            else if (tidewindGate)
                DesignPackTidewindScene.DecorateShortcut(barrier, node.Footprint.x, node.FieldAbility == "verdant", art.Material);
            else if (!ruinsGate && !lighthouseGate)
            {
                Prop(barrier, "ClosedGate", art.Get(node.FieldAbility == "verdant" ? "Environment/Log" : "Environment/StoneWall"), Vector2.zero, gateHeight, art.Material);
                open = Prop(parent, "OpenGate-" + node.Id, art.Get("Environment/FlowerBlue"), point, .8f, art.Material);
            }
            if (open != null) open.SetActive(false);
            Vector2 approach = ruinsGate || lighthouseGate || tidewindGate ? point : rootBridge ? point + Vector2.left * (node.Footprint.x * .5f + 1.1f) : point + Vector2.down * 1.1f;
            var interaction = Interaction(parent, layout, node.Kind, node.Id, node.DisplayName, approach, .65f, onInteract);
            interaction.RegisterInteractionBody(body);
            layout.RegisterField(node.Id, barrier.gameObject, interaction, open);
            var mechanism = barrier.gameObject.AddComponent<DesignPackFieldMechanism>();
            mechanism.Configure(node, parent.parent, art.Tiles(map.Index)[node.Id == "M02_ROOT_BRIDGE" ? 34 : 25]);
        }

        private static void BuildExits(DesignPackMap map, Transform parent, CoastalWorldLayout layout, Art art, Action<string, string> onInteract)
        {
            foreach (var exit in map.Exits)
            {
                var trigger = Child(parent, exit.Id + " — " + exit.TargetMap);
                SetInteractionLayer(trigger.gameObject);
                trigger.position = exit.TriggerRect.center;
                var collider = trigger.gameObject.AddComponent<BoxCollider2D>(); collider.isTrigger = true; collider.size = exit.TriggerRect.size;
                var interaction = trigger.gameObject.AddComponent<WorldInteraction>();
                interaction.Initialize("exit", exit.TargetRoom, "前往" + DesignPackCatalog.GetMap(exit.TargetMap).Name, onInteract, null);
                layout.Register(interaction);
                trigger.gameObject.AddComponent<DesignPackExitTrigger>().Configure(onInteract, exit.TargetRoom);
                Vector2 point = exit.TriggerRect.center - map.Origin;
                Vector2 inward = point.x < 3f ? Vector2.right : point.x > map.Width - 3f ? Vector2.left : point.y < 3f ? Vector2.up : Vector2.down;
                Vector2 edge = point;
                if (inward.x > 0f) edge.x = .2f; else if (inward.x < 0f) edge.x = map.Width - .2f;
                else if (inward.y > 0f) edge.y = .2f; else edge.y = map.Height - .2f;
                Vector2 size = inward.x == 0f ? new Vector2(exit.TriggerRect.width, .4f) : new Vector2(.4f, exit.TriggerRect.height);
                if (exit.Id == DesignPackRuinsGeometry.NorthExit)
                {
                    // The closed shutters stop the traveler in front of the travel trigger.
                    edge.y = DesignPackRuinsGeometry.NorthExitGateY;
                    size.y = .36f;
                }
                var barrier = Box(parent, "ExitBarrier-" + exit.Id, edge, size);
                interaction.RegisterInteractionBody(barrier);
                layout.RegisterBarrierOnly(exit.Id, barrier.gameObject);
                if (exit.Id != DesignPackRuinsGeometry.NorthExit && exit.Id != DesignPackLighthouseGeometry.SouthExit)
                    Prop(parent, exit.Id + "_Signpost", art.Get("Environment/Signpost"), point + inward * 2.2f + new Vector2(inward.y, -inward.x) * 2f, 1.6f, art.Material);
                layout.AddLandmark(exit.Id, exit.TriggerRect.center);
            }
        }

        private static void SetOpeningLandmarks(DesignPackMap map, CoastalWorldLayout layout)
        {
            var points = new Dictionary<string, Vector2>();
            if (map.Id == "M00") {
                points.Add("arrival-dock", new Vector2(9f, 5f)); points.Add("dock-arrival", new Vector2(9f, 5f));
                points.Add("watcher-approach", new Vector2(27f, 31.5f));
                points.Add("shiguang-home", new Vector2(43f, 30f)); points.Add("shiguang-approach", new Vector2(43f, 28.5f));
                points.Add("starter-meeting", new Vector2(43f, 27f)); points.Add("campfire-approach", new Vector2(32f, 22.3f));
                points.Add("guide-camp-waypoint", new Vector2(50f, 25f)); points.Add("guide-exit-wait", new Vector2(59f, 25.8f));
                points.Add("coast-exit", new Vector2(62f, 24f));
            }
            if (map.Id == "M01") {
                points.Add("coast-arrival", new Vector2(3f, 28f)); points.Add("coast-waypoint-1", new Vector2(12f, 28f));
                points.Add("coast-waypoint-2", new Vector2(19f, 32f)); points.Add("coast-waypoint-3", new Vector2(28f, 34f));
                points.Add("tutorial-viewpoint", new Vector2(31f, 35f)); points.Add("tutorial-coast-crab", new Vector2(28f, 39f));
            }
            foreach (var point in points) layout.AddLandmark(point.Key, map.Origin + point.Value);
        }

        internal static WorldInteraction Interaction(Transform parent, CoastalWorldLayout layout, string kind, string id, string prompt,
            Vector2 point, float radius, Action<string, string> callback, GameObject visual = null)
        {
            var target = Child(parent, kind + "-" + id); target.localPosition = point;
            SetInteractionLayer(target.gameObject);
            var circle = target.gameObject.AddComponent<CircleCollider2D>(); circle.isTrigger = true; circle.radius = radius;
            var interaction = target.gameObject.AddComponent<WorldInteraction>(); interaction.Initialize(kind, id, prompt, callback, visual);
            layout.Register(interaction); return interaction;
        }
        private static Transform Child(Transform parent, string name)
        { var child = new GameObject(name).transform; child.SetParent(parent, false); return child; }
        private static void SetInteractionLayer(GameObject target)
        { int layer = LayerMask.NameToLayer("Interactable"); if (layer >= 0) target.layer = layer; }
        internal static BoxCollider2D Box(Transform parent, string name, Vector2 point, Vector2 size)
        { var child = Child(parent, name); child.localPosition = point; var body = child.gameObject.AddComponent<BoxCollider2D>(); body.size = size; return body; }
        internal static EdgeCollider2D Edge(Transform parent, string name, params Vector2[] points)
        {
            var body = Child(parent, name).gameObject.AddComponent<EdgeCollider2D>();
            body.points = points;
            body.edgeRadius = .065f;
            return body;
        }

        internal static GameObject Prop(Transform parent, string name, Sprite sprite, Vector2 point, float height, Material material)
        {
            if (sprite == null) return null;
            var child = Child(parent, name); child.localPosition = point;
            var renderer = child.gameObject.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
            if (material != null) renderer.sharedMaterial = material;
            float scale = height / Mathf.Max(.01f, sprite.bounds.size.y);
            child.localScale = Vector3.one * scale;
            child.localPosition -= new Vector3(sprite.bounds.center.x * scale, sprite.bounds.min.y * scale, 0f);
            renderer.sortingOrder = Mathf.RoundToInt(-(parent.position.y + point.y) * 100f);
            return child.gameObject;
        }

        internal static SpriteRenderer PlaceArt(Transform parent, string name, string key, Rect area, Material material, int order)
        {
            Sprite sprite = Resources.Load<Sprite>("Art/" + key);
            if (sprite == null) throw new InvalidOperationException("Missing authored scene art: " + key);
            var child = Child(parent, name);
            var scale = new Vector3(area.width / sprite.bounds.size.x, area.height / sprite.bounds.size.y, 1f);
            child.localScale = scale;
            child.localPosition = new Vector3(area.center.x, area.yMin) - Vector3.Scale(
                new Vector3(sprite.bounds.center.x, sprite.bounds.min.y, 0), scale);
            var renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (material != null) renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal static void PlaceSideCliff(Transform parent, Rect wall, Material material, int order, bool eastFacing)
        {
            string[] rockFaces = { "MapDesignAdditions/TidewindHeadwaterLowerWestV1", "MapDesignAdditions/CoastalSlateFaceV1",
                "MapDesignAdditions/TidewindHeadwaterLowerEastV1" };
            const float spacing = 2.72f;
            for (int section = 0; wall.yMin + section * spacing < wall.yMax; section++)
            {
                float y = wall.yMin + section * spacing;
                float height = Mathf.Min(3.42f, wall.yMax - y);
                var portion = new Rect(wall.xMin, y, wall.width, height);
                var sprite = PlaceArt(parent, "Upright rocks along the side escarpment", rockFaces[section % rockFaces.Length], portion, material, order);
                sprite.flipX = eastFacing;
                float shade = Mathf.Lerp(.82f, .98f, Mathf.PerlinNoise(wall.xMin * .13f, y * .19f));
                sprite.color = new Color(shade, shade * .99f, shade);
            }
        }

        private sealed class TerrainPlan
        {
            private readonly DesignPackMap map;
            private readonly DesignPackNode[] terrainNodes;
            private readonly List<Vector2[]> corridors = new List<Vector2[]>();
            public TerrainPlan(DesignPackMap data)
            {
                map = data;
                // Both shoreline harvests have authored footing. A generated approach would carve into their banks.
                terrainNodes = data.Nodes.Where(node => node.Id != "M03_TIDE_KELP" && node.Id != DesignPackRuinsGeometry.BackwaterCoral).ToArray();
                Vector2[][] routes = map.Id switch
                {
                    "M01" => map.Routes.Where(route => !DesignPackTidewindGeometry.IsLookoutSketch(route))
                        .Append(DesignPackTidewindGeometry.LookoutPath).Append(DesignPackTidewindGeometry.LookoutEastLoop).ToArray(),
                    "M04" => map.Routes.Select(DesignPackLighthouseGeometry.DressTerrainRoute).ToArray(),
                    _ => map.Routes
                };
                corridors.AddRange(routes);
                foreach (var node in terrainNodes)
                {
                    Vector2 target = node.ApproachPosition - map.Origin;
                    if (node.Type == "spawn" || node.Type == "spawn_transition" || node.Type == "puzzle_zone" || node.Type == "main_route") continue;
                    Vector2 nearest = target; float distance = float.MaxValue;
                    foreach (var route in routes)
                        for (int i = 1; i < route.Length; i++) {
                            Vector2 point = Closest(target, route[i - 1], route[i]); float d = Vector2.SqrMagnitude(point - target);
                            if (d < distance) { distance = d; nearest = point; }
                        }
                    corridors.Add(new[] { nearest, target });
                }
                foreach (var exit in map.Exits) {
                    Vector2 target = exit.TriggerRect.center - map.Origin;
                    Vector2 nearest = routes.SelectMany(route => route).OrderBy(point => Vector2.SqrMagnitude(point - target)).First();
                    corridors.Add(new[] { nearest, target });
                }
                foreach (var arrival in DesignPackCatalog.Maps.SelectMany(item => item.Exits).Where(exit => exit.TargetMap == map.Id))
                {
                    Vector2 target = arrival.Spawn - map.Origin;
                    Vector2 nearest = target; float distance = float.MaxValue;
                    foreach (var route in routes)
                        for (int i = 1; i < route.Length; i++) {
                            Vector2 point = Closest(target, route[i - 1], route[i]); float d = Vector2.SqrMagnitude(point - target);
                            if (d < distance) { distance = d; nearest = point; }
                        }
                    corridors.Add(new[] { nearest, target });
                }
                if (map.Id == "M00")
                {
                    corridors.Add(new[] { new Vector2(32f, 22.3f), new Vector2(50f, 25f), new Vector2(59f, 25.8f) });
                    corridors.Add(DesignPackHarborMarket.ApproachTrail);
                }
                if (map.Id == "M01")
                {
                    corridors.Add(new[] { new Vector2(3f, 28f), new Vector2(12f, 28f), new Vector2(19f, 32f), new Vector2(28f, 34f), new Vector2(31f, 35f) });
                    corridors.AddRange(DesignPackTidewindGeometry.Paths);
                }
                if (map.Id == "M02")
                {
                    corridors.Add(DesignPackForestGeometry.LookoutAscent);
                    corridors.Add(DesignPackForestGeometry.LookoutShortcut);
                    corridors.Add(DesignPackForestGeometry.EastReturn);
                    corridors.Add(DesignPackForestGeometry.BridgeApproach);
                    corridors.Add(DesignPackForestGeometry.NorthApproach);
                    corridors.Add(DesignPackForestGeometry.ClearingPath);
                }
                if (map.Id == "M03")
                {
                    corridors.Add(DesignPackRuinsGeometry.SouthCrossing);
                    corridors.Add(DesignPackRuinsGeometry.WestPierPath);
                    corridors.Add(DesignPackRuinsGeometry.ArchivePath);
                    corridors.Add(DesignPackRuinsGeometry.NorthPass);
                }
                if (map.Id == "M04")
                {
                    corridors.Add(DesignPackLighthouseGeometry.HalfwayCampTrail);
                    corridors.Add(DesignPackLighthouseGeometry.GateAscent);
                    corridors.Add(DesignPackLighthouseGeometry.GateEastAscent);
                    corridors.Add(DesignPackLighthouseGeometry.WestCloisterTrail);
                    corridors.Add(DesignPackLighthouseGeometry.ReturnTrail);
                }
            }
            public bool NearNode(Vector2 point, float radius) => terrainNodes.Any(node => Vector2.Distance(point, node.ApproachPosition - map.Origin) < radius);
            public bool OnRoute(Vector2 point, float radius)
            {
                foreach (var route in corridors)
                    for (int i = 1; i < route.Length; i++) if (Vector2.Distance(point, Closest(point, route[i - 1], route[i])) <= radius) return true;
                return false;
            }
            public bool Plaza(Vector2 point)
            {
                foreach (var node in map.Nodes)
                {
                    if (node.Type != "save_craft" && node.Type != "guardian_arena" && node.Type != "boss_arena" && node.Type != "hub_puzzle" && node.Type != "seal_insert") continue;
                    Vector2 delta = point - (node.Position - map.Origin);
                    if (delta.sqrMagnitude < (node.Type == "save_craft" ? 25f : 49f)) return true;
                }
                return false;
            }
            public bool Water(Vector2 point)
            {
                if (RootBridgeGap(point)) return true;
                switch (map.Id) {
                    case "M00": return DesignPackCampLanding.IsWater(point);
                    case "M01": return DesignPackTidewindGeometry.Water(point);
                    case "M02": return DesignPackForestGeometry.Water(point);
                    case "M03": return DesignPackRuinsGeometry.Water(point, OnRoute(point, 2.35f));
                    case "M04": return DesignPackLighthouseGeometry.Water(point);
                    default: return point.x < 5f || point.x > map.Width - 5f;
                }
            }
            public bool Blocked(Vector2 point)
            {
                if (map.Id == "M00")
                {
                    if (DesignPackCampLanding.Deck.Contains(point)) return false;
                    if (Water(point)) return !DesignPackCampLanding.IsWadingCell(point);
                }
                if (map.Id == "M01")
                    return DesignPackTidewindGeometry.Wall(point) || (Water(point) &&
                        !DesignPackTidewindGeometry.BridgeDeck.Contains(point) && !DesignPackTidewindGeometry.Ford(point));
                if (map.Id == "M03" && DesignPackRuinsGeometry.TideShallows.Contains(point)) return false;
                if (RootBridgeGap(point)) return true;
                if (map.Id == "M02" && DesignPackForestGeometry.InLookoutShortcutRavine(point))
                    return !DesignPackForestGeometry.LookoutShortcutDeck.Contains(point);
                if (map.Id == "M04")
                {
                    if (DesignPackLighthouseGeometry.IsTierWall(point)) return true;
                    if (DesignPackLighthouseGeometry.WestCloisterWatchShelf.Contains(point)) return Water(point);
                }
                if (map.Id == "M02" && (DesignPackForestGeometry.OnFixedWall(point) ||
                    DesignPackForestGeometry.RockFaceAt(point) && !OnRoute(point, 1.4f) && !NearNode(point, 1.6f))) return true;
                foreach (var exit in map.Exits) {
                    Rect apron = exit.TriggerRect; apron.position -= map.Origin + Vector2.one; apron.size += Vector2.one * 2f;
                    if (apron.Contains(point)) return false;
                }
                if (OnRoute(point, 2f) || NearNode(point, 1.8f)) return false;
                if (point.x < 1f || point.y < 1f || point.x > map.Width - 1f || point.y > map.Height - 1f) return true;
                foreach (var rect in map.CollisionRects) {
                    if (map.Id == "M00" && IsBuildingFoundation(rect)) continue;
                    if (rect.Contains(point)) return true;
                }
                return Water(point);
            }
            public bool RootBridgeGap(Vector2 point)
            {
                if (map.Id != "M02") return false;
                var node = map.Nodes.First(value => value.SourceId == "M02_ROOT_BRIDGE");
                return new Rect(node.Position - map.Origin - node.Footprint * .5f, node.Footprint).Contains(point);
            }
            private static Vector2 Closest(Vector2 point, Vector2 a, Vector2 b)
            { Vector2 delta = b - a; float length = delta.sqrMagnitude; return length < .0001f ? a : a + delta * Mathf.Clamp01(Vector2.Dot(point - a, delta) / length); }
        }

        private sealed class Art
        {
            public readonly Material Material = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            private readonly Dictionary<int, Tile[]> tiles = new Dictionary<int, Tile[]>();
            public Sprite Get(string key) => key == "" ? null : Resources.Load<Sprite>("Art/" + key);
            public Sprite[] Frames(string key) { var frames = Resources.LoadAll<Sprite>("Art/" + key); System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name)); return frames; }
            public Tile[] Tiles(int map)
            {
                if (tiles.TryGetValue(map, out var existing)) return existing;
                string region = new[] { "Coastal", "Coastal", "Forest", "TidalRuins", "Lighthouse" }[map];
                var sprites = Frames("DesignPack/Tiles/" + region);
                if (sprites.Length != 64) throw new InvalidOperationException("Import Design Pack Terrain first; 64 original 16px tiles required for " + region);
                var result = new Tile[64];
                for (int i = 0; i < result.Length; i++) {
                    Sprite sprite = sprites[i];
                    var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = region + "_Tile_" + i.ToString("000"); tile.sprite = sprite;
                    tile.colliderType = Tile.ColliderType.None;
                    Vector3 scale = new Vector3(1f / sprite.bounds.size.x, 1f / sprite.bounds.size.y, 1f);
                    tile.transform = Matrix4x4.TRS(-Vector3.Scale(sprite.bounds.center, scale), Quaternion.identity, scale);
                    result[i] = tile;
                }
                tiles.Add(map, result); return result;
            }
            public Sprite Resource(string item)
            {
                string key = item == "berry" ? "Environment/BushPink" : item == "dew" ? "Environment/FlowerBlue"
                    : item == "pollen" ? "Environment/FlowerWhite" : item == "shell" ? "MapDesignAdditions/ShellBankV1"
                    : item == "crystal" ? "MapDesignAdditions/CrystalClusterV1"
                    : item == "resonance-capsule" || item == "berry-treat" || item == "camp-token" ? "Environment/Crate" : null;
                if (key == null) throw new InvalidOperationException("No gathering prop configured for " + item);
                return Get(key) ?? throw new InvalidOperationException("Import the independent gathering prop: " + key);
            }
        }
    }

    /// <summary>Automatic boundary transitions use the same session callback as E interaction.</summary>
    public sealed class DesignPackExitTrigger : MonoBehaviour
    {
        private Action<string, string> callback;
        private string target;
        private static float lastTransition = float.NegativeInfinity;
        public void Configure(Action<string, string> action, string targetRoom) { callback = action; target = targetRoom; }
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerInteractionSensor>() == null || Time.unscaledTime - lastTransition < .7f) return;
            lastTransition = Time.unscaledTime; callback?.Invoke("exit", target);
        }
    }
}

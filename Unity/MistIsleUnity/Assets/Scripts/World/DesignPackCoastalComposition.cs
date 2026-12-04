using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>M00's worn camp clearing and rocky water edge. Adds presentation only; every solid cell remains authored by the world.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackCoastalComposition : MonoBehaviour
    {
        private const string HostName = "Coastal camp composition";
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<Vector2> decorationAnchors = new List<Vector2>();
        private Tilemap ground, water, collision;
        private TilemapRenderer waterRenderer;
        private bool previousWaterVisibility;
        private DesignPackMap map;
        private float westWall;
        private Material groundMaterial, rockMaterial, rimMaterial, washMaterial;
        public int CliffSegmentCount { get; private set; }
        public IReadOnlyList<Vector2> DecorationAnchors => decorationAnchors;
        public bool HasBlendedGround { get; private set; }

        public static DesignPackCoastalComposition Attach(Transform mapRoot)
        {
            if (mapRoot == null) throw new ArgumentNullException(nameof(mapRoot));
            var existing = mapRoot.Find(HostName);
            if (existing != null) return existing.GetComponent<DesignPackCoastalComposition>();
            var layers = mapRoot.GetComponentsInChildren<Tilemap>(true);
            var ground = layers.FirstOrDefault(layer => layer.name == "Ground");
            var water = layers.FirstOrDefault(layer => layer.name == "Water");
            var collision = layers.FirstOrDefault(layer => layer.name == "Collision");
            if (ground == null || water == null || collision == null)
                throw new InvalidOperationException("Coastal composition requires the authored Ground, Water and Collision tilemaps.");
            var host = new GameObject(HostName);
            host.transform.SetParent(mapRoot, false);
            var composition = host.AddComponent<DesignPackCoastalComposition>();
            composition.map = DesignPackCatalog.GetMap("M00");
            composition.ground = ground; composition.water = water; composition.collision = collision;
            composition.Build();
            return composition;
        }

        private void Build()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/CoastalComposition");
            if (shader == null) throw new InvalidOperationException("Missing coastal composition shader.");
            var data = CreateSurfaceData();
            westWall = DesignPackCampBoundaryCliffs.WestWall(map);
            groundMaterial = Material(shader, data, 0f);
            groundMaterial.SetTexture("_GrassTex", RequiredGroundTexture("CampShortTurfV1"));
            groundMaterial.SetTexture("_SandTex", RequiredGroundTexture("CampPackedSandV1"));
            groundMaterial.SetTexture("_CampPavingTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_027").texture);
            rockMaterial = Material(shader, data, 1f);
            rockMaterial.SetFloat("_WestCliffWidth", westWall);
            rimMaterial = Material(shader, data, 2f);
            washMaterial = Material(shader, data, 3f);
            var groundMesh = new DesignPackSurfaceMesh();
            groundMesh.Rect(new Rect(0, 0, map.Width, map.Height), Color.white);
            Render("Worn sand clearing and continuous camp paths", groundMesh, groundMaterial, -31998);
            HasBlendedGround = true;
            BuildCoast();
            BuildTide(shader, data);
            AddGardenClumps();
        }

        private Material Material(Shader shader, Texture data, float mode)
        {
            var material = new Material(shader) { name = "M00 coastal composition " + mode };
            material.SetTexture("_SurfaceData", data);
            material.SetVector("_MapSize", new Vector4(map.Width, map.Height, 0, 0));
            material.SetFloat("_SurfaceMode", mode);
            material.SetTexture("_GrassTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_004").texture);
            material.SetTexture("_GrassDetailTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_006").texture);
            material.SetTexture("_SandTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_016").texture);
            material.SetTexture("_SandDetailTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_017").texture);
            material.SetTexture("_RockTex", RequiredSprite("MapDesignAdditions/CoastalSlateFaceV1").texture);
            owned.Add(material);
            return material;
        }

        internal static Texture2D RequiredGroundTexture(string name)
        {
            return Resources.Load<Texture2D>("Art/MapDesignAdditions/" + name)
                ?? throw new InvalidOperationException("Missing camp ground artwork: " + name);
        }

        private Texture2D CreateSurfaceData()
        {
            // R is the soft path footprint, G the continuous water edge, B the wading footprint, and A the ground coverage.
            int width = map.Width, height = map.Height;
            var paths = new bool[width, height];
            var wadingCells = new bool[width, height];
            var grass = RequiredSprite("DesignPack/Tiles/Coastal/Tile_004");
            var sourcePath = new HashSet<Sprite>(new[] { RequiredSprite("DesignPack/Tiles/Coastal/Tile_012"), RequiredSprite("DesignPack/Tiles/Coastal/Tile_013") });
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                var cell = new Vector3Int(x, y, 0);
                var center = new Vector2(x + .5f, y + .5f);
                var sprite = ground.GetSprite(cell);
                paths[x, y] = sourcePath.Contains(sprite) || y > 12 && sprite != null && sprite != grass
                    && Vector2.Distance(center, new Vector2(32f, 24f)) < 6f;
                wadingCells[x, y] = water.HasTile(cell) && DesignPackCampLanding.IsWadingCell(center);
            }
            const int samples = 4;
            var texture = new Texture2D(width * samples, height * samples, TextureFormat.RGBA32, false, true)
                { name = "M00 actual path and shore data", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var colors = new Color32[texture.width * texture.height];
            for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
            {
                float px = (x + .5f) / samples, py = (y + .5f) / samples;
                int cellX = Mathf.FloorToInt(px), cellY = Mathf.FloorToInt(py);
                float weight = 0, total = 0;
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                {
                    int sx = cellX + dx, sy = cellY + dy;
                    if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                    float distance = (sx + .5f - px) * (sx + .5f - px) + (sy + .5f - py) * (sy + .5f - py);
                    float amount = Mathf.Exp(-distance / 1.05f);
                    total += amount;
                    if (paths[sx, sy]) weight += amount;
                }
                var cell = new Vector3Int(cellX, cellY, 0);
                var point = new Vector2(px, py);
                float sand = DesignPackCampEastTrail.SandWeight(point, weight / Mathf.Max(.001f, total));
                float wetness = Mathf.Clamp01(.5f + DesignPackCampLanding.WaterDepth(point));
                colors[y * texture.width + x] = new Color32((byte)Mathf.RoundToInt(255f * sand),
                    (byte)Mathf.RoundToInt(255f * wetness), wadingCells[cellX, cellY] ? (byte)255 : (byte)0,
                    ground.HasTile(cell) ? (byte)255 : (byte)0);
            }
            texture.SetPixels32(colors); texture.Apply(false, true); owned.Add(texture);
            return texture;
        }

        private void BuildCoast()
        {
            var faces = new DesignPackSurfaceMesh(); var rims = new DesignPackSurfaceMesh(); var wash = new DesignPackSurfaceMesh();
            var westFaces = new DesignPackSurfaceMesh();
            var westWash = new DesignPackSurfaceMesh();
            int x = 0;
            while (x < map.Width)
            {
                if (!SolidCoastalColumn(x))
                {
                    x++;
                    continue;
                }
                int first = x++;
                while (x < map.Width && SolidCoastalColumn(x)) x++;
                // A lone tile beside a sandy approach makes a pointed shard, not a rock bank.
                if (x - first < 2) continue;
                AddCoastalStrip(first, x, first == 0 ? westFaces : faces, rims, first == 0 ? westWash : wash);
            }
            Render("Gray rock faces at solid water banks", faces, rockMaterial, -31890);
            Render("Low grass and stone bank lip", rims, rimMaterial, -31889);
            Render("Wave wash beneath coastal rock ledges", wash, washMaterial, -31888);
            if (!westFaces.IsEmpty) RenderSouthwestJoin(westFaces, westWash);
        }

        private void RenderSouthwestJoin(DesignPackSurfaceMesh faces, DesignPackSurfaceMesh wash)
        {
            // The original TerrainBack tiles would otherwise show through the edge of the two
            // cliff presentations. Cover them only in this band of already-solid dry cells.
            var bed = new DesignPackSurfaceMesh();
            float shore = DesignPackCampLanding.WaterDepth(new Vector2(westWall, 0f));
            int end = Mathf.CeilToInt(shore + DesignPackCampBoundaryCliffs.SouthwestBlendSpan);
            for (int y = Mathf.FloorToInt(DesignPackCampLanding.WaterDepth(Vector2.zero)); y < end; y++)
                for (int x = 0; x + .5f < westWall; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (collision.HasTile(cell) && !water.HasTile(cell))
                        bed.Rect(new Rect(x, y, 1f, 1f), Color.white);
                }
            int legacyOrder = transform.parent.Find("TerrainBack").GetComponent<TilemapRenderer>().sortingOrder;
            Render("Southwest headland ground under the shaped rock", bed, groundMaterial, legacyOrder + 1);
            Render("Continuous rock face at the southwest bend", faces, rockMaterial, legacyOrder + 2);
            Render("Wave wash beneath the southwest bend", wash, washMaterial, legacyOrder + 3);
        }

        private bool SolidCoastalColumn(int x)
        {
            for (int y = 1; y < 12; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!water.HasTile(cell) || !collision.HasTile(cell) || water.HasTile(cell + Vector3Int.up)
                    || !ground.HasTile(cell + Vector3Int.up)) continue;
                // Leave the landing and shell-gathering approach open to sand and shallow water.
                var bank = new Vector2(x + .5f, y + 1f);
                return Vector2.Distance(bank, map.Spawn - map.Origin) >= 5f
                    && Vector2.Distance(bank, new Vector2(55f, 7f)) >= 3.2f;
            }
            return false;
        }

        private void AddCoastalStrip(int first, int end, DesignPackSurfaceMesh faces, DesignPackSurfaceMesh rims, DesignPackSurfaceMesh wash)
        {
            // The toe follows the same shore as the tide. At the west headland the upper ledge
            // rises into the existing solid side wall and joins its face at the same profile.
            (Vector2 Crest, Vector2 Toe, float U) CrossSection(float x)
            {
                float west = first == 0 ? 1f : Mathf.Clamp01((x - first) / .8f);
                float east = end == map.Width ? 1f : Mathf.Clamp01((end - x) / .8f);
                float taper = Mathf.SmoothStep(0f, 1f, Mathf.Min(west, east));
                float shore = DesignPackCampLanding.WaterDepth(new Vector2(x, 0f));
                float rise = first == 0
                    ? DesignPackCampBoundaryCliffs.SouthwestRise * (1f - Mathf.SmoothStep(0f, 1f, x / westWall))
                    : 0f;
                var crest = new Vector2(x, shore + .055f + rise);
                float relief = Mathf.Lerp(.88f, 1.94f, Mathf.PerlinNoise(x * .24f, .4f)) + Mathf.Sin(x * 2.3f) * .13f;
                var toe = new Vector2(x, shore + .055f - Mathf.Lerp(.12f, relief, taper));
                return (crest, toe, .5f * (west + 1f - east));
            }

            const int samplesPerTile = 4;
            var left = CrossSection(first);
            for (int sample = first * samplesPerTile + 1; sample <= end * samplesPerTile; sample++)
            {
                var right = CrossSection((float)sample / samplesPerTile);
                faces.Quad(left.Toe, right.Toe, right.Crest, left.Crest, Color.white, left.U, right.U);
                float lip = Mathf.InverseLerp(westWall, westWall + .52f, (left.Crest.x + right.Crest.x) * .5f);
                rims.Quad(left.Crest + Vector2.down * .10f, right.Crest + Vector2.down * .10f,
                    right.Crest + Vector2.up * .22f, left.Crest + Vector2.up * .22f, new Color(1f, 1f, 1f, lip), left.U, right.U);
                wash.Quad(left.Toe + Vector2.down * .16f, right.Toe + Vector2.down * .16f,
                    right.Toe + Vector2.up * .14f, left.Toe + Vector2.up * .14f, Color.white, left.U, right.U);
                left = right;
                CliffSegmentCount++;
            }
        }

        private void BuildTide(Shader shader, Texture data)
        {
            var surface = Material(shader, data, 6f);
            surface.SetTexture("_ShallowTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_042").texture);
            surface.SetTexture("_DeepTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_046").texture);
            var sea = new DesignPackSurfaceMesh();
            sea.Rect(new Rect(0f, 0f, map.Width, 14f), Color.white);
            waterRenderer = water.GetComponent<TilemapRenderer>();
            previousWaterVisibility = waterRenderer.enabled;
            Render("Clear tidal shallows and moving coastal water", sea, surface, waterRenderer.sortingOrder + 6);
            waterRenderer.enabled = false;

            var rockShade = Material(shader, data, 4f);
            rockShade.SetTexture("_RockTex", RequiredSprite("Environment/RockLarge").texture);
            var foam = new DesignPackSurfaceMesh();
            AddOffshoreRock(new Vector2(4.2f, 3.35f), 1.44f, rockShade, foam);
            AddOffshoreRock(new Vector2(5.95f, 2.45f), 1.06f, rockShade, foam);
            AddOffshoreRock(new Vector2(3.15f, 2.05f), .64f, rockShade, foam);
            Render("Broken foam around offshore slate", foam, Material(shader, data, 7f), -31892);
        }

        private void AddOffshoreRock(Vector2 foot, float height, Material material, DesignPackSurfaceMesh foam)
        {
            Vector3Int cell = Vector3Int.FloorToInt(foot);
            if (!water.HasTile(cell) || !collision.HasTile(cell) || DesignPackCampLanding.Deck.Contains(foot)) return;
            var sprite = RequiredSprite("Environment/RockLarge");
            var renderer = DesignPackWorldBuilder.Prop(transform, "Offshore slate with breaking surf", sprite, foot, height, material)
                .GetComponent<SpriteRenderer>();
            renderer.sortingOrder = -31891;
            foam.Disc(foot + Vector2.up * (height * .19f), new Vector2(height * 1.35f, height * .52f), Color.white);
        }

        private void AddGardenClumps()
        {
            var candidates = new[] {
                new Vector2(24f,26.8f),new Vector2(26f,30f),new Vector2(33f,31f),new Vector2(37f,30.2f),
                new Vector2(39.8f,18.1f),new Vector2(27.4f,16.5f),new Vector2(33f,15.7f),new Vector2(20f,23f),
                new Vector2(20f,28.5f),new Vector2(37f,36f),new Vector2(57f,30f),new Vector2(57f,18f),
                new Vector2(16f,17f),new Vector2(47f,16f),new Vector2(49f,20f),new Vector2(23f,35f),
                new Vector2(40f,36.5f),new Vector2(29f,30.5f),new Vector2(24f,19f),new Vector2(43f,18f),
                new Vector2(9.4f,21.1f),new Vector2(12.8f,16.7f),new Vector2(18.7f,34.2f),new Vector2(19.6f,38.2f),
                new Vector2(38.4f,41.25f),new Vector2(54f,32.8f),new Vector2(56.8f,13.85f),new Vector2(37.9f,14.3f),
                new Vector2(31.3f,12.9f),new Vector2(15f,11.9f),new Vector2(23.25f,13.15f),
                new Vector2(28.45f,10.85f),new Vector2(34.8f,12.25f),new Vector2(42.15f,13.45f),
                new Vector2(46.4f,16.05f),new Vector2(48.8f,10.25f),new Vector2(55.45f,10.85f)
            };
            for (int index = 0; index < candidates.Length; index++)
            {
                var point = candidates[index];
                if (!CanDecorate(point)) continue;
                decorationAnchors.Add(point);
                AddProp("Camp flower border", index % 3 == 0 ? "FlowerBlue" : "FlowerWhite", point, 1.1f);
                AddProp("Small border flowers", index % 3 == 0 ? "FlowerWhite" : "FlowerBlue", point + new Vector2(.68f, .18f), .64f);
                AddProp("Border grass and stones", "RockSmall", point + new Vector2(-.55f, -.14f), .52f);
                if (index % 3 == 1) AddProp("Flowering camp shrub", "BushPink", point + new Vector2(-.3f, .55f), 1.15f);
            }
        }

        private bool CanDecorate(Vector2 point)
        {
            foreach (var node in map.Nodes)
                if (Vector2.Distance(point, node.ApproachPosition - map.Origin) < 2.8f) return false;
            foreach (var route in map.Routes) for (int index = 1; index < route.Length; index++)
                if (SegmentDistance(point, route[index - 1], route[index]) < 3.4f) return false;
            foreach (var rect in map.CollisionRects)
                if (new Rect(rect.x - .9f, rect.y - .9f, rect.width + 1.8f, rect.height + 1.8f).Contains(point)) return false;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                var cell = Vector3Int.FloorToInt(point + new Vector2(dx, dy));
                if (!ground.HasTile(cell) || water.HasTile(cell) || collision.HasTile(cell)) return false;
                var sprite = ground.GetSprite(cell);
                if (sprite != null && (sprite.name.IndexOf("Tile_012", StringComparison.Ordinal) >= 0
                    || sprite.name.IndexOf("Tile_013", StringComparison.Ordinal) >= 0)) return false;
            }
            return true;
        }

        private static float SegmentDistance(Vector2 point, Vector2 from, Vector2 to)
        {
            var delta = to - from;
            return Vector2.Distance(point, from + delta * Mathf.Clamp01(Vector2.Dot(point - from, delta) / Mathf.Max(.0001f, delta.sqrMagnitude)));
        }

        private void AddProp(string name, string asset, Vector2 point, float height)
        {
            var sprite = RequiredSprite("Environment/" + asset);
            var host = new GameObject(name, typeof(SpriteRenderer)); host.transform.SetParent(transform, false);
            float scale = height / sprite.bounds.size.y;
            host.transform.localScale = Vector3.one * scale;
            host.transform.localPosition = (Vector3)point - new Vector3(sprite.bounds.center.x * scale, sprite.bounds.min.y * scale, 0f);
            var renderer = host.GetComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.sharedMaterial = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            renderer.sortingOrder = Mathf.RoundToInt(-(transform.position.y + point.y) * 100f);
        }

        private Sprite RequiredSprite(string path) => Resources.Load<Sprite>("Art/" + path)
            ?? throw new InvalidOperationException("Missing approved coastal art: " + path);

        private void Render(string name, DesignPackSurfaceMesh batch, Material material, int order)
        {
            if (batch.IsEmpty) return;
            var mesh = batch.Create(name);
            owned.Add(mesh);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            if (waterRenderer != null) waterRenderer.enabled = previousWaterVisibility;
            foreach (var asset in owned)
                if (asset != null) { if (Application.isPlaying) Destroy(asset); else DestroyImmediate(asset); }
            owned.Clear();
        }

    }
}

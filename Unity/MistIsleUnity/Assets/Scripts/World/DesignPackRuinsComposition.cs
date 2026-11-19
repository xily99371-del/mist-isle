using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    public sealed partial class DesignPackRuinsComposition : MonoBehaviour
    {
        private const int CourtOrder = -30950;
        private static readonly Color Limestone = new Color(.89f, .92f, 1f);
        private static readonly Color TideStone = new Color(.71f, .91f, 1f);
        private static readonly Color CrystalStone = new Color(.86f, .77f, 1f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material[] surfaces;
        private Material spriteLit;
        private Material contactShade;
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
            surfaces = new Material[7];
            for (int mode = 0; mode < surfaces.Length; mode++)
            {
                var material = new Material(shader) { name = "Ruins masonry pass " + mode };
                material.SetFloat("_Mode", mode);
                material.SetTexture("_Stone", mode == 6
                    ? Resources.Load<Texture2D>("Art/MapDesignAdditions/CoastalSlateFaceV1") : stone);
                material.SetTexture("_Shoreline", shoreline);
                surfaces[mode] = material;
                owned.Add(material);
            }

            contactShade = new Material(shader) { name = "Ruins architectural contact shade" };
            contactShade.SetFloat("_Mode", 13);
            contactShade.SetTexture("_Stone", stone);
            owned.Add(contactShade);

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
            BuildTideHabitat();
            BuildCrystalHabitat();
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
                    bool shallow = DesignPackRuinsGeometry.TideShallows.Contains(new Vector2(x + .5f, y + .5f));
                    pixels[i] = new Color32((byte)(wetNeighbours * 63), shallow ? (byte)255 : (byte)0,
                        tiles[i] != null ? (byte)255 : (byte)0, 255);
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
            // The bridge has its own open, load-bearing bays instead of a filled shoreline face.
            if (y == 25 && x >= 48 && x < 62) return false;
            var wetNeighbour = new Vector2(x + .5f, y - .5f);
            return !Wet(x, y) && Wet(x, y - 1) && !DesignPackRuinsGeometry.SluiceBed.Contains(wetNeighbour)
                && !DesignPackRuinsGeometry.TideShallows.Contains(wetNeighbour);
        }

        private void BuildCourts()
        {
            BuildArrivalForecourt();
            BuildTideTempleForecourt();
            BuildArenaTerraces("Tide", DesignPackRuinsGeometry.TideTerrace, DesignPackRuinsGeometry.TideTerraceRadii, TideStone);
            BuildArenaTerraces("Crystal", DesignPackRuinsGeometry.CrystalCourt, new Vector2(6.05f, 3.85f), CrystalStone);
            BuildSouthCauseway();
            var paving = new SurfaceMesh();
            paving.Rect(new Rect(46.9f, 41.55f, 3.1f, 2.9f), TideStone);
            paving.Rect(new Rect(60f, 41.55f, 3.3f, 2.9f), TideStone);
            paving.Rect(new Rect(54.45f, 70.9f, 3.1f, 6.6f), Limestone);
            Render(transform, "Ferry landings and north gate approach", paving, 2, CourtOrder - 5);

            AddSteps(transform, new Vector2(91, 42.45f), 3.6f, 2.16f, CrystalStone);
            AddSteps(transform, new Vector2(56, 72), 3.05f, 3.6f, Limestone);
        }

        private void BuildTideTempleForecourt()
        {
            var face = new SurfaceMesh();
            var paving = new SurfaceMesh();
            var coping = new SurfaceMesh();
            var shade = new SurfaceMesh();
            Color ragstone = new Color(.65f, .72f, .77f);
            Color apron = Color.Lerp(Limestone, TideStone, .35f);

            // The long colonnade shares a single stone podium, with its centre opening onto the court below.
            paving.Quad(new Vector2(18.84f, 60.15f), new Vector2(38.16f, 60.15f),
                new Vector2(37.91f, 61.92f), new Vector2(19.08f, 61.92f), Limestone);
            paving.Quad(new Vector2(22.47f, 57.73f), new Vector2(33.91f, 57.73f),
                new Vector2(37.82f, 60.15f), new Vector2(19.18f, 60.15f), apron);
            // The temple apron widens above the shallow bay, with a narrow stone edge along the water below it.
            paving.Quad(new Vector2(26.10f, 56.05f), new Vector2(33.15f, 56.05f),
                new Vector2(33.91f, 57.73f), new Vector2(22.47f, 57.73f), apron);
            paving.Quad(new Vector2(26.10f, 53.82f), new Vector2(32.19f, 53.82f),
                new Vector2(33.15f, 56.05f), new Vector2(26.10f, 56.05f), apron);
            paving.Quad(new Vector2(26.59f, 51.52f), new Vector2(30.46f, 51.52f),
                new Vector2(32.19f, 53.82f), new Vector2(26.10f, 53.82f), apron);

            foreach (float side in new[] { -1f, 1f })
            {
                float inner = 28.5f + side * 2.45f;
                float outer = 28.5f + side * 9.64f;
                Vector2 a = new Vector2(inner, 59.43f), b = new Vector2(outer, 59.48f);
                face.Quad(a, b, b + Vector2.up * .67f, a + Vector2.up * .72f, ragstone);
                coping.Quad(a + Vector2.up * .66f, b + Vector2.up * .61f,
                    b + Vector2.up * .94f, a + Vector2.up * .94f, Limestone);
                shade.Disc(new Vector2((inner + outer) * .5f, 59.54f), new Vector2(3.82f, .76f),
                    new Color(.15f, .19f, .24f, .5f));
            }

            var wornPlaque = new SurfaceMesh();
            wornPlaque.Disc(new Vector2(28.4f, 55.83f), new Vector2(2.14f, 1.58f),
                Color.Lerp(Limestone, TideStone, .67f));
            Render(transform, "Tide Temple paired podium faces", face, 2, CourtOrder - 3);
            Render(transform, "Tide Temple continuous limestone forecourt", paving, 2, CourtOrder - 6);
            Render(transform, "Tide Temple fresh and worn coping", coping, 2, CourtOrder - 2);
            Render(transform, "Temple court plaque set into the paving", wornPlaque, 3, CourtOrder - 4);
            Render(transform, "Temple podium contact shade", shade, contactShade, CourtOrder - 5);

            var stair = DesignPackWorldBuilder.PlaceArt(transform, "Tide Temple south processional stair",
                "MapDesignAdditions/CampHutStoneStairV1", new Rect(26.62f, 50f, 3.76f, 1.96f), spriteLit, CourtOrder + 2);
            stair.color = new Color(.83f, .9f, .94f);
            TempleBorder("Salt-stained slate on the western apron", "Environment/RockLarge", new Vector2(23.43f, 56.91f), 1.16f);
            TempleBorder("West court blooms between flagstones", "Environment/FlowerBlue", new Vector2(24.31f, 56.63f), .66f);
            TempleBorder("White flowers below the western podium", "Environment/FlowerWhite", new Vector2(21.18f, 59.15f), .71f);
            TempleBorder("East remnant of the temple foundation", "Environment/RockLarge", new Vector2(33.34f, 58.12f), 1.26f);
            TempleBorder("Temple east foundation flowers", "MapDesignAdditions/ForestGlowFlowers", new Vector2(33.92f, 57.75f), .75f);
            TempleBorder("Loose stones where the court meets the sluice path", "Environment/RockSmall", new Vector2(32.93f, 53.62f), .64f);
            TempleBorder("Shells along the tidal flags", "MapDesignAdditions/ShellBankV1", new Vector2(31.99f, 54.18f), .83f);
        }

        private void TempleBorder(string name, string artwork, Vector2 foot, float height)
        {
            if (!Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y)))
                SpriteProp(transform, name, artwork, foot, height);
        }

        private void BuildArenaTerraces(string name, Vector2 centre, Vector2 radii, Color tint)
        {
            // Two actual stone tiers and their exposed front elevations. The emblem is laid into
            // the upper court; it does not supply the outline, the collision, or the stairs.
            var upper = radii - new Vector2(1.14f, .84f);
            Color lowerTint = Color.Lerp(Limestone, tint, .56f);
            bool tide = name == "Tide";
            BuildArenaFoundation(name, centre, radii, lowerTint, tide);
            var innerWall = new SurfaceMesh();
            ArcFace(innerWall, centre + Vector2.up * .48f, upper, .65f, tint);
            var islandPaving = new SurfaceMesh();
            islandPaving.Disc(centre, radii, lowerTint * .88f);
            var innerPaving = new SurfaceMesh();
            innerPaving.Disc(centre + Vector2.up * .48f, upper, Color.Lerp(tint, Limestone, .68f));
            var inlay = new SurfaceMesh();
            inlay.Disc(centre - Vector2.right * .55f + Vector2.up * .15f,
                new Vector2(upper.x * .49f, upper.y * .54f), tint);
            Render(transform, name + " arena load-bearing lower terrace", islandPaving, 2, -30950);
            Render(transform, name + " arena raised upper front", innerWall, 6, -30949);
            Render(transform, name + " arena upper paving", innerPaving, 2, -30948);
            Render(transform, name + " arena inlaid ring", inlay, 3, -30946);
            DrawCourtStairs(name, centre - new Vector2(0, radii.y - 1.04f), tide ? 3.25f : 2.95f, tint);
        }

        private struct FoundationProfile
        {
            internal Vector2 Crest, Coping, Shelf, Toe;
        }

        private static FoundationProfile ArenaFoundationProfile(Vector2 centre, Vector2 radii, float angle, bool tide)
        {
            Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 crest = centre + Vector2.Scale(radial, radii);
            // The real landing and crystal stairs need their clear water approach. Only their flanking faces taper.
            float approach = tide
                ? Mathf.InverseLerp(61.5f, 64.3f, crest.x)
                : Mathf.InverseLerp(2.25f, 4.15f, Mathf.Abs(crest.x - DesignPackRuinsGeometry.CrystalCourt.x));
            float peak = tide ? 4.62f : 4.12f;
            float naturalEdge = .32f * Mathf.Sin(crest.x * 1.58f) + .19f * Mathf.Sin(crest.x * 2.8f + .4f);
            float depth = Mathf.Lerp(.38f, peak + naturalEdge, Mathf.SmoothStep(0f, 1f, approach));
            return new FoundationProfile {
                Crest = crest,
                Coping = crest - Vector2.Scale(radial, new Vector2(.24f,.21f)),
                Shelf = crest + new Vector2(radial.x * (.16f + approach * .12f), -depth * (.69f + naturalEdge * .11f)),
                Toe = crest + new Vector2(radial.x * (.30f + approach * .20f), -depth)
            };
        }

        private void BuildArenaFoundation(string name, Vector2 centre, Vector2 radii, Color tint, bool tide)
        {
            const int segments = 36;
            var volume = new SurfaceMesh();
            var cliff = new SurfaceMesh();
            var tideBand = new SurfaceMesh();
            var buttresses = new SurfaceMesh();
            var copingFace = new SurfaceMesh();
            var cap = new SurfaceMesh();
            var wash = new SurfaceMesh();
            Color submerged = Color.Lerp(tint, new Color(.45f,.58f,.72f), .67f);
            var left = ArenaFoundationProfile(centre, radii, Mathf.PI, tide);
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.PI + i * Mathf.PI / segments;
                var right = ArenaFoundationProfile(centre, radii, angle, tide);
                Vector2 leftJoint = Vector2.Lerp(left.Crest, left.Shelf, .24f);
                Vector2 rightJoint = Vector2.Lerp(right.Crest, right.Shelf, .24f);
                volume.Quad(left.Toe, right.Toe, right.Crest, left.Crest, submerged);
                cliff.Quad(left.Shelf + Vector2.down * .09f, right.Shelf + Vector2.down * .09f,
                    right.Crest, left.Crest, tint);
                tideBand.Quad(left.Toe, right.Toe, right.Shelf, left.Shelf, submerged);
                copingFace.Quad(leftJoint, rightJoint, right.Crest, left.Crest, Color.Lerp(Limestone, tint, .30f));
                cap.Quad(left.Crest, right.Crest, right.Coping, left.Coping, Limestone);

                // The larger rocks project from the same ledge and share the lower foundation.
                if (i % 7 == 3 && left.Crest.y - left.Toe.y > 2.1f)
                {
                    Vector2 projection = new Vector2(.09f * Mathf.Sin(angle * 7f), -.17f);
                    buttresses.Quad(left.Toe + projection, right.Toe + projection,
                        Vector2.Lerp(right.Shelf, right.Crest, .47f), Vector2.Lerp(left.Shelf, left.Crest, .47f),
                        Color.Lerp(tint, Limestone, .21f));
                }
                if (i % 5 != 0 && left.Crest.y - left.Toe.y > 1.25f)
                    wash.Quad(left.Toe + Vector2.down * .23f, right.Toe + Vector2.down * .23f,
                        right.Toe + Vector2.up * .16f, left.Toe + Vector2.up * .16f,
                        new Color(.55f,.73f,.81f,.65f));
                left = right;
            }

            Render(transform, name + " arena stone foundation under the whole terrace", volume, 2, -30958);
            Render(transform, name + " arena weathered load-bearing cliff", cliff, 6, -30957);
            Render(transform, name + " arena cold rock at the waterline", tideBand, 6, -30956);
            Render(transform, name + " arena integrated projecting rock ribs", buttresses, 6, -30955);
            Render(transform, name + " arena limestone overhang", copingFace, 6, -30954);
            Render(transform, name + " arena waterline and tide wash", wash, 4, -30952);
            Render(transform, name + " arena solid stone crown", cap, 2, -30947);
        }

        private static void ArcFace(SurfaceMesh batch, Vector2 centre, Vector2 radii, float height, Color tint)
        {
            const int segments = 24;
            Vector2 left = centre - Vector2.right * radii.x;
            for (int index = 1; index <= segments; index++)
            {
                float angle = Mathf.PI + index * Mathf.PI / segments;
                var right = centre + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                batch.Quad(left + Vector2.down * height, right + Vector2.down * height, right, left, tint);
                left = right;
            }
        }

        private void DrawCourtStairs(string name, Vector2 origin, float width, Color tint)
        {
            var treads = new SurfaceMesh();
            var risers = new SurfaceMesh();
            for (int i = 0; i < 7; i++)
            {
                float y = origin.y + .34f * i;
                float run = width - .055f * i;
                treads.Rect(new Rect(origin.x - run * .5f, y + .10f, run, .24f), Color.Lerp(tint, Limestone, .4f));
                risers.Rect(new Rect(origin.x - run * .5f, y, run, .10f), tint * .68f);
            }
            Render(transform, name + " arena dressed stair treads", treads, 2, -30943);
            Render(transform, name + " arena stair risers", risers, 2, -30942);
        }

        private void AddSteps(Transform parent, Vector2 start, float width, float height, Color tint)
        {
            var steps = DesignPackWorldBuilder.PlaceArt(parent, "Weathered ruins stairs", "MapDesignAdditions/IslandStoneSteps",
                new Rect(start.x - width * .5f, start.y, width, height), spriteLit, CourtOrder + 2);
            steps.color = tint;
        }

        private void BuildLandmarks()
        {
            var templeFoot = new Vector2(28.5f, 60.4f);
            float templeWidth = SpriteProp(transform, "M03_TIDE_TEMPLE_Art", "MapDesignAdditions/TideTempleColonnadeV1", templeFoot, 6.8f).bounds.size.x;
            foreach (float part in new[] { -.453f, -.315f, -.167f, .177f, .325f, .453f })
                Foundation("Tide temple pillar foot", templeFoot + new Vector2(part * templeWidth, .55f), new Vector2(1.35f, .72f));
            Foundation("Closed tide temple rear wall", templeFoot + Vector2.up * .78f, new Vector2(templeWidth * .29f, .92f));

            BuildArchiveFront();
            foreach (var point in new[] { new Vector2(23, 49), new Vector2(32, 50),
                new Vector2(45, 42), new Vector2(50.4f, 68.15f), new Vector2(58.5f, 73.7f) })
            {
                if (Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y))) continue;
                Pillar(transform, "Weathered pillar", point, .57f, 2.4f + .8f * Mathf.Abs(Mathf.Sin(point.x)), point.x > 80 ? CrystalStone : Limestone, true);
            }
            foreach (var point in new[] { new Vector2(13, 34), new Vector2(11, 43), new Vector2(20, 35), new Vector2(21, 62),
                new Vector2(35, 64), new Vector2(44, 56.9f), new Vector2(36, 32), new Vector2(44, 24), new Vector2(68, 28),
                new Vector2(63, 46.9f), new Vector2(69, 42), new Vector2(73, 48), new Vector2(80, 31), new Vector2(84, 42),
                new Vector2(105, 37), new Vector2(85.5f, 54), new Vector2(97, 57), new Vector2(101, 61) })
            {
                string asset = point.x > 77f ? "MapDesignAdditions/CrystalClusterV1" : "Environment/FlowerBlue";
                SpriteProp(transform, "Bank detail", asset, point, point.x > 77f ? 1.55f : .9f);
            }
            Light(transform, "Temple reflected daylight", templeFoot + new Vector2(0, 2.2f), new Color(.4f, .84f, 1), 6.8f, .21f);
            BuildGuardianLandmarks();
        }

        private void BuildArchiveFront()
        {
            var archiveFoot = new Vector2(91f, 38.25f);
            var plaza = new SurfaceMesh();
            var plinths = new SurfaceMesh();
            var ledges = new SurfaceMesh();
            var shade = new SurfaceMesh();

            // The entrance court flares into two abutments. Its centre stays an open walk from the southern field switch.
            plaza.Quad(new Vector2(82.5f, 35.45f), new Vector2(99.5f, 35.45f),
                new Vector2(103.6f, 39.05f), new Vector2(79.2f, 39.05f), Color.Lerp(CrystalStone, Limestone, .84f));
            shade.Disc(archiveFoot + new Vector2(.72f, -.28f), new Vector2(11.85f,.95f),
                new Color(.16f,.12f,.24f,.50f));

            var front = SpriteProp(transform, "M03_CRYSTAL_ARCHIVE_Art", "MapDesignAdditions/CrystalArchiveFacadeV1", archiveFoot, 8.32f);
            // The central foundation keeps the original circulation; the two enlarged end supports sit away from the door and eastern path.
            Foundation("Archive masonry foundation", archiveFoot + Vector2.up * .65f, new Vector2(front.bounds.size.x * .79f, 1.16f));
            BuildArchiveAbutment(new Vector2(80.65f,38.24f), new Vector2(82.0f,40.45f), false, plinths, ledges, shade);
            BuildArchiveAbutment(new Vector2(102.95f,38.24f), new Vector2(104.25f,39.5f), true, plinths, ledges, shade);

            // Two framed rows of laid stone guide the foot from the conduit at (91, 32.6) to the existing door at (91, 37.05).
            for (int i = 0; i < 4; i++)
            {
                float y = 36.39f + .28f * i;
                float inset = .1f * i;
                ledges.Rect(new Rect(88.58f + inset, y, 4.84f - 2f * inset, .08f), CrystalStone * .64f);
                plaza.Rect(new Rect(88.58f + inset, y + .08f, 4.84f - 2f * inset, .20f), Limestone);
            }
            Render(transform, "Archive stone approach terrace", plaza, 2, CourtOrder - 8);
            Render(transform, "Archive structural wings and anchored steps", plinths, 6, CourtOrder - 7);
            Render(transform, "Archive foundations and entrance stair nosing", ledges, 2, CourtOrder - 6);
            Render(transform, "Archive natural grounding shadows", shade, contactShade, CourtOrder - 4);
            Light(transform, "Archive shelf light", archiveFoot + Vector2.up * 2.4f, new Color(.74f,.54f,1f), 8.8f, .27f);
        }

        private void BuildArchiveAbutment(Vector2 pivot, Vector2 canopy, bool east,
            SurfaceMesh plinths, SurfaceMesh ledges, SurfaceMesh shadow)
        {
            float side = east ? 1f : -1f;
            float outer = pivot.x + side * 2.02f;
            float inner = pivot.x - side * 1.62f;
            float west = Mathf.Min(outer, inner);
            float eastEdge = Mathf.Max(outer, inner);
            var sill = new Vector2(west, pivot.y + .2f);
            plinths.Quad(new Vector2(west - .15f, pivot.y - 1.09f), new Vector2(eastEdge + .07f, pivot.y - .96f),
                new Vector2(eastEdge, pivot.y + .46f), sill, CrystalStone);
            ledges.Rect(new Rect(west, pivot.y + .13f, eastEdge - west, .40f), Limestone);
            shadow.Disc(pivot + new Vector2(.42f, -.31f), new Vector2(2.43f,1.02f), new Color(.12f,.10f,.19f,.57f));

            var wingFoot = pivot + new Vector2(side * -1.05f, .97f);
            var wing = SpriteProp(transform, "Archive vaulted side gallery", "MapDesignAdditions/LighthouseCloisterArchV1",
                wingFoot, 5.8f);
            wing.color = new Color(.77f,.72f,.91f);
            wing.flipX = east;
            foreach (float leg in new[] { -.34f, .34f })
            {
                Vector2 foot = wingFoot + new Vector2(wing.bounds.size.x * leg, .26f);
                if (Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y))) continue;
                Foundation("Archive side vault plinth", foot, new Vector2(.88f, .56f));
            }
            Pillar(transform, "Archive load-bearing gallery column", pivot, 1.75f, 7.55f, CrystalStone, false);
            Foundation("Archive gallery column footing", pivot + Vector2.up * .46f, new Vector2(1.88f,.72f));

            if (!Wet(Mathf.FloorToInt(canopy.x), Mathf.FloorToInt(canopy.y)))
            {
                var tree = SpriteProp(transform, "Archive bank canopy", "MapDesignAdditions/ForestOak", canopy, 5.55f);
                tree.color = new Color(.69f,.78f,.68f);
            }
            var cluster = pivot + new Vector2(side * 1.37f, -.56f);
            SpriteProp(transform, "Archive crystal in the buttress stone", "MapDesignAdditions/CrystalClusterV1", cluster, 1.72f);
            SpriteProp(transform, "Archive moss over the outer corner", "MapDesignAdditions/ForestShrub", cluster + new Vector2(side * .45f, -.24f), 1.12f);
            Light(transform, "Archive violet undercroft light", pivot + new Vector2(0, 1.6f), new Color(.71f,.50f,1f), 5.65f, .26f);
        }

        private void BuildGuardianLandmarks()
        {
            var stage = new Vector2(67.15f, 49.2f);
            var arch = SpriteProp(transform, "Tide arena rear limestone colonnade",
                "MapDesignAdditions/LighthouseCloisterArchV1", stage, 7.1f);
            arch.color = new Color(.86f,.92f,1f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 pier = stage + new Vector2(side * 3.48f, .36f);
                Foundation("Tide arena structural arch pier", pier, new Vector2(1.35f,.86f));
                Light(transform, "Tide arena coffer reflections", pier + Vector2.up * 1.8f,
                    new Color(.46f,.77f,1f), 7.3f, .24f);
            }
            foreach (var foot in new[] { new Vector2(61.6f, 47.6f), new Vector2(63.3f, 49.35f),
                new Vector2(71.25f, 49.25f), new Vector2(73f, 47.7f) })
            {
                if (Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y))) continue;
                Pillar(transform, "Tide arena load-bearing outer pillar", foot, 1.25f, 5.6f, TideStone, true);
            }
            var sideTerraces = new SurfaceMesh();
            ArcFace(sideTerraces, stage + new Vector2(-.02f,.65f), new Vector2(6.7f,1.4f), .85f, TideStone);
            Render(transform, "Tide arena rear connected parapet", sideTerraces, 6, -30941);
            var eddies = new SurfaceMesh();
            eddies.Rect(new Rect(60.1f, 42.7f, .68f, 1.3f), Color.white);
            eddies.Rect(new Rect(73.7f, 42.55f, .8f, 1.6f), Color.white);
            Render(transform, "Tide arena bank spillways", eddies, 4, -30955);

            var crystalCourt = DesignPackRuinsGeometry.CrystalCourt;
            var crystalArch = SpriteProp(transform, "Crystal arena high vault",
                "MapDesignAdditions/LighthouseCloisterArchV1", crystalCourt + new Vector2(0, 3.15f), 6.1f);
            crystalArch.color = new Color(.83f,.74f,.99f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 point = crystalCourt + new Vector2(side * 4.85f, 2.3f);
                if (Wet(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y))) continue;
                Pillar(transform, "Crystal arena vault pillar", point, 1.28f, 5.6f, CrystalStone, true);
                Vector2 facet = point + new Vector2(side * .68f, -.45f);
                SpriteProp(transform, "Crystal court geode", "MapDesignAdditions/CrystalClusterV1", facet, 3.45f);
                Light(transform, "Crystal court prism light", point + Vector2.up * .95f, new Color(.75f, .56f, 1f), 6.3f, .28f);
            }
        }

        private void BuildWaterworks()
        {
            highWater = Child(transform, "Raised sluice water and closed weir").gameObject;
            lowBed = Child(transform, "Exposed walkable sluice bed").gameObject;
            var curtain = new SurfaceMesh();
            curtain.Quad(new Vector2(34.17f,52.10f), new Vector2(36.51f,52.16f),
                new Vector2(36.47f,56.27f), new Vector2(34.28f,56.23f), Color.white);
            curtain.Quad(new Vector2(36.52f,52.15f), new Vector2(39.47f,51.97f),
                new Vector2(39.40f,56.33f), new Vector2(36.61f,56.27f), Color.white);
            curtain.Quad(new Vector2(39.47f,51.99f), new Vector2(41.83f,52.12f),
                new Vector2(41.67f,56.24f), new Vector2(39.57f,56.31f), Color.white);
            Render(highWater.transform, "Sluice spill curtain", curtain, 4, -31885);
            var grating = new SurfaceMesh();
            var weirHeader = new SurfaceMesh();
            var shoulders = new SurfaceMesh();
            var banks = new SurfaceMesh();
            var fallingFoam = new SurfaceMesh();
            Color soaked = new Color(.57f, .65f, .71f);
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = 38 + side * 4f;
                float land = edge + side * 1.22f;
                shoulders.Quad(new Vector2(edge, 52.25f), new Vector2(land, 52.44f),
                    new Vector2(land - side * .17f, 57.33f), new Vector2(edge, 57.46f), Limestone);
                banks.Quad(new Vector2(edge - side * .34f, 51.91f), new Vector2(edge, 52.25f),
                    new Vector2(edge, 56.58f), new Vector2(edge - side * .43f, 56.33f), soaked);
                banks.Quad(new Vector2(edge - side * .31f, 51.35f), new Vector2(land + side * .21f, 51.65f),
                    new Vector2(land, 52.44f), new Vector2(edge, 52.25f), TideStone);
                var coping = new Vector2(edge + side * .08f, 52.48f);
                weirHeader.Rect(new Rect(coping.x - .18f, coping.y, .36f, 4.84f), TideStone);
            }
            var darkSlots = new SurfaceMesh();
            darkSlots.Rect(new Rect(34.09f, 55.88f, 7.82f, .72f), soaked * .67f);
            foreach (float x in new[] { 34.35f, 36.53f, 39.47f, 41.33f })
                grating.Rect(new Rect(x, 55.61f, .28f, 1.24f), soaked);
            weirHeader.Rect(new Rect(33.62f, 56.48f, 8.76f, .43f), new Color(.70f, .77f, .85f));
            weirHeader.Rect(new Rect(33.64f, 56.91f, 8.72f, .29f), Limestone);
            fallingFoam.Disc(new Vector2(35.43f, 52.12f), new Vector2(1.44f,.55f), new Color(.57f,.86f,.92f,.76f));
            fallingFoam.Disc(new Vector2(38.21f, 52.00f), new Vector2(1.60f,.46f), new Color(.54f,.86f,.94f,.72f));
            fallingFoam.Disc(new Vector2(40.64f, 52.12f), new Vector2(1.30f,.48f), new Color(.57f,.83f,.91f,.70f));
            Render(transform, "Wet retaining foundations on both sides of the weir", banks, 6, CourtOrder - 5);
            Render(transform, "Continuous dry stone shoulders along the waterworks", shoulders, 2, CourtOrder - 4);
            Render(transform, "Shadow beneath the sluice lintel", darkSlots, 2, CourtOrder - 3);
            Render(transform, "Stone partitions above the spill slots", grating, 2, CourtOrder - 1);
            Render(transform, "Sluice coping and heavy lintel", weirHeader, 2, CourtOrder);
            Render(highWater.transform, "Whitewater dispersing at the sluice foot", fallingFoam, contactShade, CourtOrder - 7);
            var exposed = new SurfaceMesh();
            exposed.Rect(DesignPackRuinsGeometry.SluiceBed, Color.Lerp(TideStone, Limestone, .32f));
            Render(lowBed.transform, "Unearthed cross-channel paving", exposed, 2, CourtOrder + 1);
            AddSteps(lowBed.transform, new Vector2(38, 51.69f), 2.82f, 2.12f, Limestone);
            var runoff = new SurfaceMesh();
            runoff.Rect(new Rect(34.09f, 53.55f, .32f, 2.24f), new Color(.67f,.82f,.94f,.60f));
            runoff.Rect(new Rect(41.63f, 53.21f, .25f, 2.6f), new Color(.61f,.80f,.96f,.63f));
            Render(lowBed.transform, "Residual runoff along the sides of the lowered bed", runoff, 4, CourtOrder + 3);
            BuildSluiceDrain();
            Pillar(transform, "Western water gate pier", new Vector2(33.48f, 55.99f), .74f, 3.84f, Limestone, true);
            Pillar(transform, "Eastern water gate pier", new Vector2(42.58f, 55.96f), .74f, 3.85f, Limestone, true);
            Pillar(transform, "Water level switch", new Vector2(38, 51.5f), .54f, 1.25f, TideStone, false);
            sluiceLight = Light(transform, "Sluice indicator", new Vector2(38, 52.5f), new Color(.28f, .76f, 1f), 3f, .17f);
            foreach (var point in new[] { DesignPackRuinsGeometry.WestPier, DesignPackRuinsGeometry.EastPier })
            {
                Vector2 lamp = point + new Vector2(0, 1.29f);
                SpriteProp(transform, "Ferry landing lantern", "Environment/Lantern", lamp, 1.54f);
                Foundation("Ferry landing lantern", lamp + Vector2.up * .17f, new Vector2(.52f, .43f));
                Light(transform, "Mooring light", lamp + Vector2.up * .8f, new Color(.68f, .88f, 1), 3.2f, .22f);
            }
            SetSluiceOpen(false);

        }

        private void BuildConduitBridge()
        {
            poweredBridge = Child(transform, "Powered crystal bridge").gameObject;
            var deck = new SurfaceMesh();
            deck.Rect(DesignPackRuinsGeometry.CrystalSpan, CrystalStone);
            Render(poweredBridge.transform, "Raised crystal causeway", deck, 2, CourtOrder + 1);
            AddSteps(poweredBridge.transform, new Vector2(91, 45.03f), 3.82f, 3.42f, CrystalStone);
            AddSteps(poweredBridge.transform, new Vector2(91, 48.45f), 3.82f, 3.42f, CrystalStone);
            var edge = new SurfaceMesh();
            edge.Rect(new Rect(89, 45, .22f, 7), new Color(.68f, .57f, .94f));
            edge.Rect(new Rect(92.78f, 45, .22f, 7), new Color(.68f, .57f, .94f));
            Render(poweredBridge.transform, "Power traces along both rails", edge, 2, CourtOrder + 2);
            foreach (var point in new[] { new Vector2(89.25f, 45.5f), new Vector2(92.75f, 45.5f), new Vector2(89.25f, 51.6f), new Vector2(92.75f, 51.6f) })
                SpriteProp(poweredBridge.transform, "Charged bridge crystal", "MapDesignAdditions/CrystalClusterV1", point, 1.34f);
            var pedestal = new SurfaceMesh();
            pedestal.Disc(new Vector2(91f, 34.16f), new Vector2(1.26f,.61f), Color.Lerp(CrystalStone,Limestone,.41f));
            Render(transform, "Dedicated stone bed beneath the conduit", pedestal, 2, CourtOrder - 3);
            Pillar(transform, "Conduit control pedestal", new Vector2(91, 34), .93f, 1.45f, CrystalStone, false);
            SpriteProp(transform, "Conduit core crystal", "MapDesignAdditions/CrystalClusterV1", new Vector2(91, 34.94f), 1.16f);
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
            sluiceDrain.gameObject.SetActive(false);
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
            var ferry = DesignPackWorldBuilder.PlaceArt(host, "Rideable ferry mosaic", "MapDesignAdditions/IslandSealPlatform",
                new Rect(-1.98f, -1.62f, 3.96f, 2.82f), spriteLit, CourtOrder + 3);
            ferry.color = TideStone;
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
            var image = DesignPackWorldBuilder.PlaceArt(parent, name, "MapDesignAdditions/IslandStoneColumnV1",
                new Rect(point.x - width * .7f, point.y, width * 1.4f, height), spriteLit,
                Mathf.RoundToInt(-(parent.position.y + point.y) * 100));
            image.color = Color.Lerp(Color.white, tint, .6f);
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
            => Render(parent, name, data, surfaces[mode], order);

        private void Render(Transform parent, string name, SurfaceMesh data, Material material, int order)
        {
            if (data.IsEmpty) return;
            Transform host = Child(parent, name);
            var mesh = data.Create(name);
            owned.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var render = host.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterial = material;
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

    }
}

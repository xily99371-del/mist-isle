using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>M02 presentation on the authored floor: worn paths, grove court, layered cliffs and a flowing waterfall.</summary>
    [DisallowMultipleComponent]
    public sealed partial class DesignPackForestComposition : MonoBehaviour
    {
        private const string HostName = "Glowglade forest composition";
        private static readonly Vector2 UpperCascadeFoot = new Vector2(18.67f, 61.4f);
        private static readonly Vector2 LowerCascadeFoot = new Vector2(16.77f, 52.64f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private static readonly Vector2[] ascent = AscentFromHiddenClearing();
        public static IReadOnlyList<Vector2> LookoutAscent => ascent;
        private Tilemap ground, water, collision;
        private Material[] materials;
        private readonly List<TilemapRenderer> replacedLayers = new List<TilemapRenderer>();
        public int StairTreadCount { get; private set; }
        public bool HasBlendedGround { get; private set; }
        public Vector2 WaterfallFoot => LowerCascadeFoot;
        public Rect WaterfallBounds => DesignPackForestGeometry.WaterfallCurtain;

        private static Vector2[] AscentFromHiddenClearing()
        {
            var path=new List<Vector2>{new Vector2(16,44)};
            path.AddRange(DesignPackForestGeometry.LookoutAscent);return path.ToArray();
        }

        public static DesignPackForestComposition Attach(Transform mapRoot)
        {
            if (mapRoot == null) throw new ArgumentNullException(nameof(mapRoot));
            var existing = mapRoot.Find(HostName);
            if (existing != null) return existing.GetComponent<DesignPackForestComposition>();
            var ground = mapRoot.Find("Ground")?.GetComponent<Tilemap>();
            var water = mapRoot.Find("Water")?.GetComponent<Tilemap>();
            var collision = mapRoot.Find("Collision")?.GetComponent<Tilemap>();
            if (ground == null || water == null || collision == null)
                throw new InvalidOperationException("Forest composition requires the authored Ground, Water and Collision tilemaps.");
            var host = new GameObject(HostName); host.transform.SetParent(mapRoot, false);
            var result = host.AddComponent<DesignPackForestComposition>();
            result.ground = ground; result.water = water; result.collision = collision;
            result.Build();
            return result;
        }

        private void Build()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/ForestComposition");
            if (shader == null) throw new InvalidOperationException("Missing forest composition shader.");
            Texture data = BuildSurfaceData();
            materials = new Material[RootValleyMossMode + 1];
            for (int mode = 0; mode < materials.Length; mode++)
            {
                var material = new Material(shader) { name = "M02 forest surface " + mode };
                material.SetFloat("_SurfaceMode", mode); material.SetVector("_MapSize", new Vector4(96,72,0,0));
                material.SetTexture("_SurfaceData", data);
                material.SetTexture("_GrassTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_004").texture);
                material.SetTexture("_PathTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_012").texture);
                material.SetTexture("_CliffTex", RequiredSprite(mode == 9 || mode == RootValleyRockMode
                    ? "MapDesignAdditions/CoastalSlateFaceV1" : "Environment/GrassCliff").texture);
                material.SetTexture("_RockTex", RequiredSprite("Environment/RockLarge").texture);
                material.SetTexture("_StoneTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_026").texture);
                materials[mode] = material; owned.Add(material);
            }
            materials[0].SetTexture("_LowGrassArt", Resources.Load<Texture2D>("Art/MapDesignAdditions/LowGrassGroundV1"));
            materials[0].SetTexture("_PathTex", DesignPackCoastalComposition.RequiredGroundTexture("CampPackedSandV1"));
            materials[10].SetTexture("_FallTex", RequiredSprite("MapDesignAdditions/TidewindHeadwaterFallV1").texture);
            materials[11].SetTexture("_FallTex", RequiredSprite("MapDesignAdditions/ForestWaterfallCurtainV1").texture);
            materials[RootValleyWaterMode].SetTexture("_WaterTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_044").texture);
            materials[RootValleyMossMode].SetTexture("_LowGrassArt", materials[0].GetTexture("_LowGrassArt"));
            var floor = new Batch(); floor.Quad(Vector2.zero, new Vector2(96,0), new Vector2(96,72), new Vector2(0,72));
            Render("Continuous forest floor and root-worn court", floor, 0, -31996); HasBlendedGround = true;
            Render("Animated woodland streams and soft river banks", floor, 8, -31897);
            foreach (string layer in new[] { "Ground", "Water", "TerrainBack" })
            {
                var renderer = transform.parent.Find(layer).GetComponent<TilemapRenderer>();
                if (!renderer.enabled) continue;
                replacedLayers.Add(renderer);
                renderer.enabled = false;
            }
            BuildContinuousScarps();
            BuildCliffsAndFalls();
            BuildAncientGroveCourt();
            BuildGroveTerrace();
            BuildStairs();
            BuildSouthPass();
            BuildFireflyMeadow();
            BuildRootValley();
            BuildEastBank();
            AddWoodlandBorders();
        }

        private Texture2D BuildSurfaceData()
        {
            const int width = 96, height = 72;
            var paths = new float[width,height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                var sprite = ground.GetSprite(new Vector3Int(x,y,0));
                string name = sprite == null ? "" : sprite.name;
                paths[x,y] = name.Contains("Tile_012") || name.Contains("Tile_013")
                    || name.Contains("Tile_024") || name.Contains("Tile_025") || name.Contains("Tile_026") || name.Contains("Tile_027") ? 1f : 0f;
            }
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false,true)
                { name = "M02 actual floor and path data", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[width*height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                float worn = 0f, total = 0f;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int sx = x+dx, sy = y+dy; if (sx<0 || sy<0 || sx>=width || sy>=height) continue;
                    float weight = dx==0 && dy==0 ? 4f : dx==0 || dy==0 ? 2f : 1f;
                    worn += paths[sx,sy]*weight; total += weight;
                }
                pixels[y*width+x] = new Color(worn/total, Walkable(new Vector2(x+.5f,y+.5f)) ? 1f : 0f,
                    water.HasTile(new Vector3Int(x,y,0)) ? 1f : 0f, MeadowCoverage(new Vector2(x+.5f,y+.5f)));
            }
            texture.SetPixels(pixels); texture.Apply(false,true); owned.Add(texture); return texture;
        }

        private bool Walkable(Vector2 point)
        {
            var cell = new Vector3Int(Mathf.FloorToInt(point.x),Mathf.FloorToInt(point.y),0);
            return ground.HasTile(cell) && !water.HasTile(cell) && !collision.HasTile(cell);
        }

        private void BuildContinuousScarps()
        {
            var rock = new Batch();
            Material lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            foreach (Rect wall in DesignPackForestGeometry.RimWalls)
            {
                if (wall.height > wall.width)
                    DesignPackWorldBuilder.PlaceSideCliff(transform, wall, lit, -31005, wall.xMin > 48f);
                else AddScarp(rock, wall, 2.7f);
            }
            DesignPackWorldBuilder.PlaceSideCliff(transform, new Rect(62f, 2f, 5f, 19f), lit, -31005, true);
            DesignPackWorldBuilder.PlaceSideCliff(transform, new Rect(31f, 35f, 2.8f, 6f), lit, -31005, true);
            Render("Continuous forest perimeter and interior escarpments", rock, 9, -31005);
        }

        private static void AddScarp(Batch rock, Rect wall, float height)
        {
            Vector2 Foot(float x) => new Vector2(x, wall.yMin - .14f + .19f * Mathf.Sin(x * .79f));
            Vector2 Crest(float x) => new Vector2(x, wall.yMin + height + .28f * Mathf.Sin(x * 1.23f + wall.yMin));
            for (float left = wall.xMin; left < wall.xMax;)
            {
                float right = Mathf.Min(wall.xMax, left + 1.6f + .24f * Mathf.Sin(left));
                rock.Quad(Foot(left), Foot(right), Crest(right), Crest(left));
                left = right;
            }
        }

        private void BuildCliffsAndFalls()
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            PlaceWaterfallRock("Broad slate sill under the spring", "ForestGroveTerraceV1",
                new Rect(10.9f, 62.25f, 18.35f, 4.45f), lit);
            PlaceWaterfallRock("High rock shoulder behind the lookout", "TidewindHeadwaterUpperWestV1",
                new Rect(20.75f, 58.72f, 8.10f, 4.82f), lit);
            PlaceWaterfallRock("West shoulder of the middle cascade", "TidewindHeadwaterLowerWestV1",
                new Rect(10.18f, 55.1f, 7.42f, 6.40f), lit);
            PlaceWaterfallRock("West rocks at the plunge pool", "TidewindHeadwaterUpperWestV1",
                new Rect(10.7f, 50.75f, 5.89f, 4.72f), lit);
            PlaceWaterfallRock("Broken spillway ledge beside the lower lip", "TidewindHeadwaterLowerEastV1",
                new Rect(18.45f, 57.67f, 3.45f, 3.92f), lit);

            var upperWater = new Batch();
            AddCascade(upperWater, new Vector2(19.2f, 66.38f), UpperCascadeFoot, 3.88f, 4.12f);
            Render("Upper waterfall into the middle basin", upperWater, 10, -30947);

            var lowerWater = new Batch();
            AddCascade(lowerWater, new Vector2(18.52f, 61.05f), LowerCascadeFoot, 3.98f, 2.84f);
            Render("Lower waterfall beside the overlook ascent", lowerWater, 11, -30945);

            var pools = new Batch();
            pools.Rect(new Rect(16.25f, 60.93f, 4.83f, 1.60f));
            pools.TintLast(new Color(.84f, .97f, 1f, .56f));
            pools.Rect(new Rect(13.8f, 51.17f, 5.31f, 2.9f));
            pools.TintLast(new Color(.84f, .97f, 1f, .58f));
            Render("Waterfall plunge pools", pools, 3, -30948);
            var foam = new Batch();
            foam.Rect(new Rect(16.72f, 60.9f, 3.50f, 1.33f));
            foam.TintLast(new Color(.87f, 1f, .99f, .25f));
            foam.Rect(new Rect(14.45f, 51.65f, 4.17f, 2.02f));
            foam.TintLast(new Color(.87f, 1f, .99f, .32f));
            Render("Moving waterfall splash rings", foam, 4, -30939);
            AddWaterlineBoulders();
            BuildMist(LowerCascadeFoot + Vector2.up * .06f, 6f, 2.55f);
            BuildMist(UpperCascadeFoot + Vector2.up * .06f, 4f, 3.30f);
        }

        private void PlaceWaterfallRock(string name, string key, Rect bounds, Material lit)
        {
            var rock = DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/" + key, bounds, lit, -30970);
            rock.color = new Color(.88f, .96f, .91f);
        }

        private static void AddCascade(Batch water, Vector2 lip, Vector2 foot, float lipWidth, float footWidth)
        {
            var top = Vector2.right * (lipWidth * .5f);
            var bottom = Vector2.right * (footWidth * .5f);
            water.Quad(foot - bottom, foot + bottom, lip + top, lip - top);
        }

        private static void Tier(Batch faces, Batch lips, Vector2[] edge, float depth)
        {
            for(int i=1;i<edge.Length;i++)
            {
                Vector2 a=edge[i-1], b=edge[i];
                faces.Quad(a+Vector2.down*depth,b+Vector2.down*depth,b,a,
                    i%2==0 ? Vector2.zero : new Vector2(1,0),i%2==0 ? Vector2.one : new Vector2(0,1));
                lips.Quad(a-Vector2.up*.08f,b-Vector2.up*.08f,b+Vector2.up*.22f,a+Vector2.up*.22f);
            }
        }

        private void BuildAncientGroveCourt()
        {
            var court = new Batch();
            var centre = new Vector2(47.06f, 43.24f);
            Vector2[] edge =
            {
                new Vector2(37.46f, 44.32f), new Vector2(39.21f, 42.09f), new Vector2(42.38f, 40.80f),
                new Vector2(45.43f, 40.18f), new Vector2(48.37f, 39.92f), new Vector2(51.26f, 40.55f),
                new Vector2(54.39f, 41.64f), new Vector2(56.59f, 43.58f), new Vector2(55.2f, 45.26f),
                new Vector2(52.23f, 46.01f), new Vector2(47.63f, 46.64f), new Vector2(41.68f, 46.31f)
            };
            var stone = new Color(.88f, .94f, .8f, .88f);
            var earth = new Color(.8f, .83f, .66f, 0f);
            for (int i = 0; i < edge.Length; i++)
            {
                Vector2 outerLeft = edge[i];
                Vector2 outerRight = edge[(i + 1) % edge.Length];
                Vector2 innerLeft = Vector2.Lerp(centre, outerLeft, .73f);
                Vector2 innerRight = Vector2.Lerp(centre, outerRight, .73f);
                court.Triangle(centre, innerLeft, innerRight, stone);
                court.Quad(outerLeft, outerRight, innerRight, innerLeft);
                court.TintLast(earth, stone);
            }
            Render("Ancient roots worn stone and moss apron", court, 5, -31012);

            // The short retaining flanks follow the two existing buttress colliders around the open central switch.
            var ledges = new Batch();
            ledges.Quad(new Vector2(42.7f, 43.21f), new Vector2(44.36f, 43.02f),
                new Vector2(44.63f, 44.34f), new Vector2(43.05f, 43.86f));
            ledges.Quad(new Vector2(44.36f, 43.02f), new Vector2(45.78f, 43.26f),
                new Vector2(45.83f, 44.18f), new Vector2(44.63f, 44.34f));
            ledges.Quad(new Vector2(48.24f, 43.15f), new Vector2(49.58f, 43.06f),
                new Vector2(49.55f, 44.35f), new Vector2(48.34f, 44.15f));
            ledges.Quad(new Vector2(49.58f, 43.06f), new Vector2(50.82f, 43.34f),
                new Vector2(50.46f, 44.02f), new Vector2(49.55f, 44.35f));
            Render("Twin ancient root buttress ledges", ledges, 9, -31004);

            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var planting = new[]
            {
                ("Slate worn by ancient outer roots", "Environment/RockLarge", new Vector2(40.66f, 43.55f), 1.04f),
                ("Blue flowers beyond the west roots", "Environment/FlowerBlue", new Vector2(39.91f, 43.04f), .7f),
                ("Pale flowers sheltered by west slate", "Environment/FlowerWhite", new Vector2(40.93f, 43.04f), .62f),
                ("West court low undergrowth", "MapDesignAdditions/ForestGlowFlowers", new Vector2(39.31f, 41.93f), .89f),
                ("West trail loose slate", "Environment/RockSmall", new Vector2(40.25f, 40.85f), .55f),
                ("Loose slate at the east root tip", "Environment/RockSmall", new Vector2(53.1f, 43.81f), .84f),
                ("Flowers beneath the east root tip", "Environment/FlowerWhite", new Vector2(53.82f, 43.33f), .67f),
                ("East court scrub", "MapDesignAdditions/ForestShrub", new Vector2(53.72f, 42.28f), 1.06f),
                ("East low shade flowers", "Environment/FlowerBlue", new Vector2(52.79f, 41.92f), .76f),
                ("East approach loose stone", "Environment/RockSmall", new Vector2(52.25f, 40.87f), .57f)
            };
            foreach (var (name, art, foot, height) in planting)
                if (Walkable(foot)) DesignPackWorldBuilder.Prop(transform, name, RequiredSprite(art), foot, height, lit);
        }

        private void BuildStairs()
        {
            var treads = new Batch();
            var apron = new Batch();
            var shade = new Color(.80f, .86f, .88f, .43f);
            var sprayEdge = new Color(.80f, .86f, .88f, .05f);
            var lower = DryStairSection(ascent[0], StairMiter(0));
            for (int leg = 1; leg < ascent.Length; leg++)
            {
                Vector2 from = ascent[leg - 1], to = ascent[leg];
                Vector2 fromMiter = StairMiter(leg - 1), toMiter = StairMiter(leg);
                int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / .45f);
                for (int step = 1; step <= steps; step++)
                {
                    float along = (float)step / steps;
                    var upper = DryStairSection(Vector2.Lerp(from, to, along), Vector2.Lerp(fromMiter, toMiter, along));
                    Vector2 centre = (lower.Left + lower.Right + upper.Left + upper.Right) * .25f;
                    if (Walkable(centre))
                    {
                        if (leg <= 2)
                            AddLowerAscentSlab(apron, lower, upper, leg == 1 && step == 1);
                        else
                        {
                            treads.Quad(Vector2.Lerp(lower.Left, lower.Right, .25f), Vector2.Lerp(lower.Left, lower.Right, .75f),
                                Vector2.Lerp(upper.Left, upper.Right, .75f), Vector2.Lerp(upper.Left, upper.Right, .25f));
                            treads.TintLast(sprayEdge, shade, shade, sprayEdge);
                        }
                        StairTreadCount++;
                    }

                    lower = upper;
                }
            }
            // The dry approach continues behind the spray and beneath the painted flights.
            Render("Worn stone ramp from the nursery to the escarpment", apron, 5, -30952);
            Render("Paired side-ascent stone treads", treads, 5, -30951);
        }

        private static void AddLowerAscentSlab(Batch apron,
            (Vector2 Left, Vector2 Right) lower, (Vector2 Left, Vector2 Right) upper, bool firstStep)
        {
            Vector2 innerLeft = Vector2.Lerp(lower.Left, lower.Right, .21f);
            Vector2 innerRight = Vector2.Lerp(lower.Left, lower.Right, .79f);
            Vector2 nextLeft = Vector2.Lerp(upper.Left, upper.Right, .21f);
            Vector2 nextRight = Vector2.Lerp(upper.Left, upper.Right, .79f);
            Color stone = new Color(.76f, .80f, .61f, .88f);
            Color fade = new Color(.76f, .80f, .61f, 0f);
            Color entry = firstStep ? fade : stone;

            apron.Quad(lower.Left, innerLeft, nextLeft, upper.Left);
            apron.TintLast(fade, entry, stone, fade);
            apron.Quad(innerLeft, innerRight, nextRight, nextLeft);
            apron.TintLast(entry, stone);
            apron.Quad(innerRight, lower.Right, upper.Right, nextRight);
            apron.TintLast(entry, fade, fade, stone);
        }

        private static Vector2 StairMiter(int corner)
        {
            Vector2 SideOf(int leg)
            {
                Vector2 forward = (ascent[leg + 1] - ascent[leg]).normalized;
                return new Vector2(-forward.y, forward.x);
            }

            Vector2 entry = SideOf(Mathf.Max(0, corner - 1));
            Vector2 exit = SideOf(Mathf.Min(corner, ascent.Length - 2));
            Vector2 bisector = (entry + exit).normalized;
            return bisector * (1.12f / Mathf.Max(.66f, Vector2.Dot(bisector, exit)));
        }

        private (Vector2 Left, Vector2 Right) DryStairSection(Vector2 centre, Vector2 edge)
        {
            // Narrow a shared cross-section only where either side would enter wet or blocked terrain.
            for (int inset = 0; inset < 5; inset++)
            {
                Vector2 across = edge * (1f - inset * .12f);
                Vector2 left = centre - across, right = centre + across;
                if (Walkable(left) && Walkable(right)) return (left, right);
            }

            return (centre, centre);
        }

        private void AddWaterlineBoulders()
        {
            var candidates=new[] {new Vector2(15.1f,65),new Vector2(17.2f,65.4f),new Vector2(21.6f,65.8f),new Vector2(25.4f,65.8f),
                new Vector2(28.1f,64.2f),new Vector2(15.8f,60.2f),new Vector2(20.8f,61.9f),new Vector2(28.6f,61),
                new Vector2(16.1f,52.1f),new Vector2(20.7f,52.2f),new Vector2(22.1f,52.5f)};
            for(int i=0;i<candidates.Length;i++)
            {
                var point=candidates[i];if(NearAscent(point,1.7f)||Vector2.Distance(point,new Vector2(24,58))<4.3f)continue;
                bool besideWater=false;
                var cell=new Vector3Int(Mathf.FloorToInt(point.x),Mathf.FloorToInt(point.y),0);
                if(!water.HasTile(cell)&&!collision.HasTile(cell))continue;
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)if(water.HasTile(cell+new Vector3Int(x,y,0)))besideWater=true;
                if(!besideWater)continue;
                AddProp("Irregular water-bank boulder","RockLarge",point,1.2f+(i%3)*.36f,-30943);
                AddProp("Water-bank moss flowers",i%2==0?"FlowerWhite":"FlowerBlue",point+new Vector2(.55f,.25f),.72f,-30942);
            }
        }

        private void AddWoodlandBorders()
        {
            Physics2D.SyncTransforms();
            var points=new[] {new Vector2(34,13),new Vector2(29,11),new Vector2(33,20),new Vector2(14,27),new Vector2(18,28),
                new Vector2(31,33),new Vector2(39,30),new Vector2(41,27),new Vector2(12,33),new Vector2(10,48),new Vector2(13,52),
                new Vector2(30,56),new Vector2(33,61),new Vector2(69,22),new Vector2(75,22),new Vector2(89,34),new Vector2(88,47),
                new Vector2(88,57),new Vector2(83,66),new Vector2(70,61),new Vector2(73,47),new Vector2(37,63),new Vector2(42,62),new Vector2(55,59),new Vector2(62,63)};
            for(int i=0;i<points.Length;i++)
            {
                var point=points[i];if(!CanPlant(point))continue;
                AddProp("Forest flowering understory",i%4==0?"BushPink":"BushWhite",point,1.05f+(i%3)*.17f,Mathf.RoundToInt(-(transform.parent.position.y+point.y)*100));
                AddProp("Low blue forest flowers","FlowerBlue",point+new Vector2(.72f,-.15f),.72f,Mathf.RoundToInt(-(transform.parent.position.y+point.y-.15f)*100));
                AddProp("Forest trail stones","RockSmall",point+new Vector2(-.55f,-.25f),.5f,Mathf.RoundToInt(-(transform.parent.position.y+point.y-.25f)*100));
            }
        }

        private bool CanPlant(Vector2 point)
        {
            if(!Walkable(point)||NearAscent(point,2.3f))return false;
            var cell=new Vector3Int(Mathf.FloorToInt(point.x),Mathf.FloorToInt(point.y),0);
            var sprite=ground.GetSprite(cell);if(sprite!=null&&(sprite.name.Contains("Tile_012")||sprite.name.Contains("Tile_013")||sprite.name.Contains("Tile_02")))return false;
            foreach(var node in DesignPackCatalog.GetMap("M02").Nodes)
                if(Vector2.Distance(point,node.ApproachPosition-DesignPackCatalog.GetMap("M02").Origin)<Mathf.Max(2.3f,node.Footprint.x*.5f+.9f))return false;
            foreach(var hit in Physics2D.OverlapCircleAll((Vector2)transform.parent.position+point,.65f))
                if(!hit.isTrigger&&hit.transform.IsChildOf(transform.parent))return false;
            return true;
        }

        private static bool NearAscent(Vector2 point,float radius)
        {
            for(int i=1;i<ascent.Length;i++)
            {
                Vector2 a=ascent[i-1],d=ascent[i]-a;float t=Mathf.Clamp01(Vector2.Dot(point-a,d)/d.sqrMagnitude);
                if(Vector2.Distance(point,a+d*t)<radius)return true;
            }
            return false;
        }

        private void BuildMist(Vector2 point, float rate, float width)
        {
            var host=new GameObject("Waterfall spray particles"); host.transform.SetParent(transform,false); host.transform.localPosition=point;
            var system=host.AddComponent<ParticleSystem>(); system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main; main.loop=true; main.duration=3; main.startLifetime=new ParticleSystem.MinMaxCurve(.9f,1.7f);
            main.startSpeed=.1f; main.startSize=new ParticleSystem.MinMaxCurve(.18f,.45f);
            main.startColor=new Color(.86f,.96f,.97f,.065f); main.maxParticles=20; main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=system.emission; emission.rateOverTime=rate;
            var shape=system.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(width,.4f,.01f);
            var velocity=system.velocityOverLifetime; velocity.enabled=true; velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.x=new ParticleSystem.MinMaxCurve(-.35f,.35f); velocity.y=new ParticleSystem.MinMaxCurve(.35f,.9f);
            velocity.z=new ParticleSystem.MinMaxCurve(0f,0f);
            var renderer=host.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=materials[6]; renderer.sortingOrder=-29870;
            renderer.renderMode=ParticleSystemRenderMode.Billboard; system.Play();
        }

        private void AddProp(string name,string asset,Vector2 point,float height,int order)
        {
            var sprite=RequiredSprite("Environment/"+asset);
            var host=new GameObject(name); host.transform.SetParent(transform,false);
            float scale=height/sprite.bounds.size.y; host.transform.localScale=Vector3.one*scale;
            host.transform.localPosition=(Vector3)point-new Vector3(sprite.bounds.center.x*scale,sprite.bounds.min.y*scale,0);
            var renderer=host.AddComponent<SpriteRenderer>(); renderer.sprite=sprite; renderer.sortingOrder=order;
            renderer.sharedMaterial=Resources.Load<Material>("Settings/MistIsleSpriteLit");
        }

        private static Sprite RequiredSprite(string path)
            => Resources.Load<Sprite>("Art/"+path) ?? throw new InvalidOperationException("Missing approved forest sprite: "+path);

        private void Render(string name, Batch batch, int mode, int order)
        {
            if(batch.Vertices.Count==0) return;
            var host=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); host.transform.SetParent(transform,false);
            var mesh=new Mesh {name=name}; mesh.SetVertices(batch.Vertices); mesh.SetUVs(0,batch.UV); mesh.SetColors(batch.Colors);
            mesh.SetTriangles(batch.Indices,0); mesh.RecalculateBounds(); owned.Add(mesh); host.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=host.GetComponent<MeshRenderer>(); renderer.sharedMaterial=materials[mode]; renderer.sortingOrder=order;
        }

        private void OnDestroy()
        {
            foreach (var layer in replacedLayers)
                if (layer != null) layer.enabled = true;
            foreach(var asset in owned) if(asset!=null)
            { if(Application.isPlaying) Destroy(asset); else DestroyImmediate(asset); }
        }

        private sealed class Batch
        {
            public readonly List<Vector3> Vertices=new List<Vector3>(); public readonly List<Vector2> UV=new List<Vector2>();
            public readonly List<Color> Colors=new List<Color>(); public readonly List<int> Indices=new List<int>();
            public void TintLast(Color tint){for(int i=Colors.Count-4;i<Colors.Count;i++)Colors[i]=tint;}
            public void TintLast(Color lower, Color upper) => TintLast(lower, lower, upper, upper);

            public void TintLast(Color bottomLeft, Color bottomRight, Color topRight, Color topLeft)
            {
                int start = Colors.Count - 4;
                Colors[start] = bottomLeft;
                Colors[start + 1] = bottomRight;
                Colors[start + 2] = topRight;
                Colors[start + 3] = topLeft;
            }

            public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
            {
                int start = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c);
                UV.Add(Vector2.zero); UV.Add(Vector2.right); UV.Add(Vector2.up);
                Colors.Add(tint); Colors.Add(tint); Colors.Add(tint);
                Indices.Add(start); Indices.Add(start + 1); Indices.Add(start + 2);
            }

            public void Rect(Rect r) => Quad(new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax));
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d) => Quad(a,b,c,d,Vector2.zero,Vector2.one);
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 uvMin,Vector2 uvMax)
            {
                int start=Vertices.Count; Vertices.Add(a);Vertices.Add(b);Vertices.Add(c);Vertices.Add(d);
                UV.Add(uvMin);UV.Add(new Vector2(uvMax.x,uvMin.y));UV.Add(uvMax);UV.Add(new Vector2(uvMin.x,uvMax.y));
                for(int i=0;i<4;i++) Colors.Add(Color.white);
                Indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
        }
    }
}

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
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private static readonly Vector2[] ascent = AscentFromHiddenClearing();
        public static IReadOnlyList<Vector2> LookoutAscent => ascent;
        private Tilemap ground, water, collision;
        private Material[] materials;
        private readonly List<TilemapRenderer> replacedLayers = new List<TilemapRenderer>();
        public int StairTreadCount { get; private set; }
        public bool HasBlendedGround { get; private set; }
        public Vector2 WaterfallFoot => new Vector2(WaterfallBounds.center.x, WaterfallBounds.yMin);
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
            materials = new Material[10];
            for (int mode = 0; mode < materials.Length; mode++)
            {
                var material = new Material(shader) { name = "M02 forest surface " + mode };
                material.SetFloat("_SurfaceMode", mode); material.SetVector("_MapSize", new Vector4(96,72,0,0));
                material.SetTexture("_SurfaceData", data);
                material.SetTexture("_GrassTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_004").texture);
                material.SetTexture("_PathTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_012").texture);
                material.SetTexture("_CliffTex", RequiredSprite(mode == 9
                    ? "MapDesignAdditions/CoastalSlateFaceV1" : "Environment/GrassCliff").texture);
                material.SetTexture("_RockTex", RequiredSprite("Environment/RockLarge").texture);
                material.SetTexture("_StoneTex", RequiredSprite("DesignPack/Tiles/Forest/Tile_026").texture);
                materials[mode] = material; owned.Add(material);
            }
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
            BuildLookout();
            BuildStairs();
            BuildSouthPass();
            BuildFireflyMeadow();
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
            foreach (Rect wall in DesignPackForestGeometry.RimWalls)
                AddScarp(rock, wall, 2.7f);
            foreach (Rect wall in DesignPackForestGeometry.CourtWalls)
                AddScarp(rock, wall, wall.yMin == 43f ? 3.2f : 2.38f);
            AddScarp(rock, new Rect(62f, 2f, 5f, 19f), 2f);
            AddScarp(rock, new Rect(31f, 35f, 2.8f, 6f), 1.9f);
            Render("Continuous forest perimeter and sanctuary escarpments", rock, 9, -31005);
        }

        private static void AddScarp(Batch rock, Rect wall, float height)
        {
            if (wall.height > wall.width * 1.6f)
            {
                // The side cliff's face profile runs across its width, continuously along the path.
                rock.Quad(new Vector2(wall.xMax, wall.yMin), new Vector2(wall.xMax, wall.yMax),
                    new Vector2(wall.xMin, wall.yMax), new Vector2(wall.xMin, wall.yMin));
                return;
            }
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
            var faces = new Batch(); var lips = new Batch();
            foreach(var profile in DesignPackForestGeometry.CliffProfiles) Tier(faces,lips,profile.Crest,profile.Depth);
            // The ledge face sits beneath the lookout. The south-west ascent is drawn as actual stairs over its cut.
            var front = new List<Vector2>();
            for (int i=0;i<=16;i++) { float a=Mathf.Lerp(180f,360f,i/16f)*Mathf.Deg2Rad; front.Add(new Vector2(24+Mathf.Cos(a)*3.8f,58+Mathf.Sin(a)*2.8f)); }
            Tier(faces,lips,front.ToArray(),1.35f);
            Render("Multi-tier slate cliff faces",faces,1,-30970);
            Render("Mossy ledge lips",lips,1,-30969);
            var fall = new Batch();
            // Individual strips follow a slightly uneven edge; the shader animates water DOWN every strip.
            const int strips=12;
            Rect curtain=WaterfallBounds;
            for(int i=0;i<strips;i++)
            {
                float x0=curtain.xMin+i*curtain.width/strips, x1=curtain.xMin+(i+1)*curtain.width/strips;
                float top0=curtain.yMax+Mathf.Sin(i*.8f)*.13f, top1=curtain.yMax+Mathf.Sin((i+1)*.8f)*.13f;
                fall.Quad(new Vector2(x0,curtain.yMin),new Vector2(x1,curtain.yMin),new Vector2(x1,top1),new Vector2(x0,top0),
                    new Vector2(i/(float)strips,0),new Vector2((i+1)/(float)strips,1));
            }
            Render("Animated falling water",fall,2,-30945);
            var pool = new Batch(); pool.Rect(new Rect(15.6f,51.8f,5.8f,2.8f));
            Render("Waterfall plunge pool",pool,3,-30940);
            var foam = new Batch(); foam.Rect(new Rect(16.0f,52.0f,5f,2.3f));
            Render("Moving waterfall splash rings",foam,4,-30939);
            AddWaterlineBoulders();
            BuildMist();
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

        private void BuildLookout()
        {
            var center=new Vector2(24,58);
            DesignPackWorldBuilder.PlaceArt(transform, "Round stone waterfall overlook", "MapDesignAdditions/IslandSealPlatform",
                new Rect(20.3f, 55.18f, 7.4f, 5.54f), Resources.Load<Material>("Settings/MistIsleSpriteLit"), -29925);
            for(int i=0;i<12;i++)
            {
                float degrees=i*30; if(degrees>=195 && degrees<=240) continue;
                float angle=degrees*Mathf.Deg2Rad;
                AddStone("Low overlook edge marker",center+new Vector2(Mathf.Cos(angle)*3.35f,Mathf.Sin(angle)*2.45f),.65f);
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
            var risers = new Batch();
            var noses = new Batch();
            var apron = new Batch();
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
                            AddLowerAscentSlab(apron, risers, lower, upper, leg, step);
                        else
                        {
                            treads.Quad(lower.Left, lower.Right, upper.Right, upper.Left);
                            Vector2 riserLeft = Vector2.Lerp(lower.Left, upper.Left, .26f);
                            Vector2 riserRight = Vector2.Lerp(lower.Right, upper.Right, .26f);
                            risers.Quad(lower.Left, lower.Right, riserRight, riserLeft);
                            risers.TintLast(new Color(.84f, .91f, .84f, 1f), new Color(1.04f, 1.06f, .95f, 1f));
                            noses.Quad(riserLeft, riserRight, Vector2.Lerp(lower.Right, upper.Right, .37f),
                                Vector2.Lerp(lower.Left, upper.Left, .37f));
                            noses.TintLast(new Color(1.12f, 1.11f, 1.04f, 1f));
                        }
                        StairTreadCount++;
                    }

                    lower = upper;
                }
            }
            Render("Worn stone ramp from the nursery to the escarpment", apron, 5, -29893);
            Render("Paired side-ascent stone treads", treads, 5, -29892);
            Render("Side-ascent stair riser faces", risers, 7, -29891);
            Render("Separate worn stair noses", noses, 5, -29889);
        }

        private static void AddLowerAscentSlab(Batch apron, Batch risers,
            (Vector2 Left, Vector2 Right) lower, (Vector2 Left, Vector2 Right) upper, int leg, int step)
        {
            Vector2 innerLeft = Vector2.Lerp(lower.Left, lower.Right, .21f);
            Vector2 innerRight = Vector2.Lerp(lower.Left, lower.Right, .79f);
            Vector2 nextLeft = Vector2.Lerp(upper.Left, upper.Right, .21f);
            Vector2 nextRight = Vector2.Lerp(upper.Left, upper.Right, .79f);
            Color stone = new Color(.76f, .80f, .61f, .88f);
            Color fade = new Color(.76f, .80f, .61f, 0f);
            Color entry = leg == 1 && step == 1 ? fade : stone;

            apron.Quad(lower.Left, innerLeft, nextLeft, upper.Left);
            apron.TintLast(fade, entry, stone, fade);
            apron.Quad(innerLeft, innerRight, nextRight, nextLeft);
            apron.TintLast(entry, stone);
            apron.Quad(innerRight, lower.Right, upper.Right, nextRight);
            apron.TintLast(entry, fade, fade, stone);

            // Broad exposed layers interrupt the rocky slope only where the high bank starts.
            if (leg != 2 || step % 4 != 1) return;
            risers.Quad(innerLeft, innerRight, Vector2.Lerp(innerRight, nextRight, .29f),
                Vector2.Lerp(innerLeft, nextLeft, .23f));
            risers.TintLast(new Color(.73f, .79f, .59f, .67f), new Color(.88f, .92f, .72f, .52f));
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

        private void BuildMist()
        {
            var host=new GameObject("Waterfall spray particles"); host.transform.SetParent(transform,false); host.transform.localPosition=WaterfallFoot;
            var system=host.AddComponent<ParticleSystem>(); system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main; main.loop=true; main.duration=3; main.startLifetime=new ParticleSystem.MinMaxCurve(.9f,1.7f);
            main.startSpeed=.1f; main.startSize=new ParticleSystem.MinMaxCurve(.18f,.45f);
            main.startColor=new Color(.86f,.96f,.97f,.065f); main.maxParticles=20; main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=system.emission; emission.rateOverTime=6f;
            var shape=system.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(3.7f,.4f,.01f);
            var velocity=system.velocityOverLifetime; velocity.enabled=true; velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.x=new ParticleSystem.MinMaxCurve(-.35f,.35f); velocity.y=new ParticleSystem.MinMaxCurve(.35f,.9f);
            velocity.z=new ParticleSystem.MinMaxCurve(0f,0f);
            var renderer=host.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial=materials[6]; renderer.sortingOrder=-29870;
            renderer.renderMode=ParticleSystemRenderMode.Billboard; system.Play();
        }

        private void AddStone(string name, Vector2 point, float height)
            => AddProp(name,"RockSmall",point,height,-29880);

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

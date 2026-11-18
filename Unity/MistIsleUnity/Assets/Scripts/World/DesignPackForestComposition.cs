using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>M02 presentation on the authored floor: worn paths, grove court, layered cliffs and a flowing waterfall.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackForestComposition : MonoBehaviour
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
                material.SetTexture("_CliffTex", RequiredSprite("Environment/GrassCliff").texture);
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
            BuildLookout();
            BuildStairs();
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
                    water.HasTile(new Vector3Int(x,y,0)) ? 1f : 0f, 1);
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
            var platform = new Batch();
            const int segments=48; var center=new Vector2(24,58);
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments, b=(i+1)*Mathf.PI*2/segments;
                platform.Triangle(center,center+new Vector2(Mathf.Cos(a)*3.7f,Mathf.Sin(a)*2.72f),
                    center+new Vector2(Mathf.Cos(b)*3.7f,Mathf.Sin(b)*2.72f));
            }
            Render("Round stone waterfall overlook",platform,5,-29925);
            for(int i=0;i<12;i++)
            {
                float degrees=i*30; if(degrees>=195 && degrees<=240) continue;
                float angle=degrees*Mathf.Deg2Rad;
                AddStone("Low overlook edge marker",center+new Vector2(Mathf.Cos(angle)*3.35f,Mathf.Sin(angle)*2.45f),.65f);
            }
        }

        private void BuildStairs()
        {
            var treads=new Batch(); var risers=new Batch(); var noses=new Batch();
            for(int leg=1;leg<ascent.Length;leg++)
            {
                Vector2 from=ascent[leg-1], to=ascent[leg], direction=(to-from).normalized;
                Vector2 side=new Vector2(-direction.y,direction.x);
                int steps=Mathf.CeilToInt(Vector2.Distance(from,to)/.45f);
                for(int step=0;step<steps;step++)
                {
                    Vector2 point=Vector2.Lerp(from,to,(step+.5f)/steps);
                    // Never paint traversable-looking steps on a water/solid cell awaiting a Builder correction.
                    if(!Walkable(point) || !Walkable(point+side*.95f) || !Walkable(point-side*.95f)) continue;
                    float leftWidth=1.12f+Mathf.Sin((step+leg*17)*1.9f)*.07f;
                    float rightWidth=1.12f+Mathf.Sin((step+leg*11)*2.3f)*.07f;
                    Vector2 a=point-side*leftWidth-direction*.24f, b=point+side*rightWidth-direction*.24f;
                    treads.Quad(a,b,b+direction*.43f,a+direction*.43f);
                    risers.Quad(a-Vector2.up*.12f,b-Vector2.up*.12f,b,a);
                    noses.Quad(a+direction*.025f,b+direction*.025f,b+direction*.085f,a+direction*.085f);
                    noses.TintLast(new Color(1.06f,1.06f,1.02f,1));
                    StairTreadCount++;
                }
            }
            Render("Paired side-ascent stone treads",treads,5,-29890);
            Render("Side-ascent stair riser faces",risers,7,-29891);
            Render("Separate worn stair noses",noses,5,-29889);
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
            public void Rect(Rect r) => Quad(new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax));
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d) => Quad(a,b,c,d,Vector2.zero,Vector2.one);
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 uvMin,Vector2 uvMax)
            {
                int start=Vertices.Count; Vertices.Add(a);Vertices.Add(b);Vertices.Add(c);Vertices.Add(d);
                UV.Add(uvMin);UV.Add(new Vector2(uvMax.x,uvMin.y));UV.Add(uvMax);UV.Add(new Vector2(uvMin.x,uvMax.y));
                for(int i=0;i<4;i++) Colors.Add(Color.white);
                Indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            public void Triangle(Vector2 a,Vector2 b,Vector2 c)
            {
                int start=Vertices.Count;Vertices.Add(a);Vertices.Add(b);Vertices.Add(c);
                UV.Add(Vector2.one*.5f);UV.Add(Vector2.zero);UV.Add(Vector2.one);
                Colors.Add(Color.white);Colors.Add(Color.white);Colors.Add(Color.white);Indices.AddRange(new[]{start,start+1,start+2});
            }
        }
    }
}

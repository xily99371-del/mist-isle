using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>The hut's raised north garden: visible ledge faces are solid, while the stone stair and upper garden remain walkable.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackCampTerraces : MonoBehaviour
    {
        private const string HostName = "North hut terrace";
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<PolygonCollider2D> ledges = new List<PolygonCollider2D>();
        private Material cliffMaterial, sideMaterial, slabMaterial, boulderMaterial;
        public IReadOnlyList<PolygonCollider2D> LedgeColliders => ledges;
        public Rect StairCorridor => new Rect(25.1f, 29.95f, 4.3f, 3.3f);
        public int StairCount { get; private set; }

        public static DesignPackCampTerraces Attach(Transform mapRoot)
        {
            if (mapRoot == null) throw new ArgumentNullException(nameof(mapRoot));
            var existing = mapRoot.Find(HostName);
            if (existing != null) return existing.GetComponent<DesignPackCampTerraces>();
            var ground = mapRoot.GetComponentsInChildren<Tilemap>(true).FirstOrDefault(layer => layer.name == "Ground");
            if (ground == null) throw new InvalidOperationException("The camp terrace requires the authored M00 Ground layer.");
            var host = new GameObject(HostName);
            host.transform.SetParent(mapRoot, false);
            var terrace = host.AddComponent<DesignPackCampTerraces>();
            terrace.Build(ground);
            return terrace;
        }

        private void Build(Tilemap originalGround)
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/CoastalComposition");
            if (shader == null) throw new InvalidOperationException("Missing approved coastal stone shader.");
            var data = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "Terrace stone surface data" };
            data.SetPixel(0, 0, new Color(0, 1, 0, 1)); data.Apply(false, true); owned.Add(data);
            cliffMaterial = StoneMaterial(shader, data, "Environment/GrassCliff", 1f);
            sideMaterial = StoneMaterial(shader, data, "Environment/GrassCliff", 4f);
            slabMaterial = StoneMaterial(shader, data, "Environment/RockLarge", 4f);
            boulderMaterial = StoneMaterial(shader, data, "Environment/RockLarge", 4f);
            BuildGardenFloor(originalGround);
            BuildLedges();
            BuildStairs();
            AddGardenDetails();
        }

        private Material StoneMaterial(Shader shader, Texture data, string art, float mode)
        {
            var material = new Material(shader) { name = "North terrace stone " + mode };
            material.SetTexture("_SurfaceData", data); material.SetVector("_MapSize", new Vector4(64, 48, 0, 0));
            material.SetFloat("_SurfaceMode", mode); material.SetTexture("_RockTex", Sprite(art).texture);
            owned.Add(material);
            return material;
        }

        private void BuildGardenFloor(Tilemap original)
        {
            var host = new GameObject("Raised grass garden and stone landing");
            host.transform.SetParent(transform, false);
            var material = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/TerrainLit")) { name = "North terrace grass and paving" };
            material.SetColor("_Color", new Color(1.03f, 1.02f, .97f, 1f));
            material.SetFloat("_DetailContrast", .38f); material.SetFloat("_PaletteBlend", .12f); material.SetFloat("_MacroAmount", .02f);
            owned.Add(material);
            var grass = Sprite("DesignPack/Tiles/Coastal/Tile_004");
            var pavingA = Sprite("DesignPack/Tiles/Coastal/Tile_028"); var pavingB = Sprite("DesignPack/Tiles/Coastal/Tile_029");
            for (int y = 33; y <= 42; y++) for (int x = 23; x <= 35; x++)
            {
                bool inside = x + .5f > 23.65f && x + .5f < 35.1f && y + .5f < 42.7f;
                if (!inside) continue;
                bool landing = y <= 35 && x >= 26 && x <= 29 || y == 36 && x >= 28 && x <= 30;
                var cell = new GameObject("Terrace surface cell",typeof(SpriteRenderer));cell.transform.SetParent(host.transform,false);
                cell.transform.localPosition=original.CellToLocalInterpolated(new Vector3(x,y,0)+original.tileAnchor);
                var renderer=cell.GetComponent<SpriteRenderer>();renderer.sprite=landing ? (x+y)%2==0 ? pavingA : pavingB : grass;
                renderer.sharedMaterial=material;renderer.sortingOrder=-31780;
            }
        }

        private void BuildLedges()
        {
            // Each collider is generated from the same crest and depth as its visible rock face.
            // There is no rear wall across the roof or garden.
            var faces = new MeshBatch();var sides = new MeshBatch();
            SolidFaceRun(faces,"West front ledge",new[] {new Vector2(22.45f,33.15f),new Vector2(25.1f,33.15f)},Vector2.down*1.6f);
            SolidFaceRun(faces,"East front ledge",new[] {new Vector2(29.4f,33.15f),new Vector2(34.45f,33.15f),new Vector2(35.1f,34.2f)},Vector2.down*1.6f);
            var west=new[] {new Vector2(23.65f,33.15f),new Vector2(23.35f,35.8f),new Vector2(23.65f,38.3f),new Vector2(23.2f,41.8f)};
            var east=new[] {new Vector2(35.1f,34.2f),new Vector2(35.65f,36.1f),new Vector2(35.1f,38.8f),new Vector2(35.2f,41.8f)};
            SolidFaceRun(sides,"West garden side ledge",west,new Vector2(-1.15f,-.45f),true);
            SolidFaceRun(sides,"East garden side ledge",east,new Vector2(1.15f,-.45f),true);
            var corner = new[] {new Vector2(35.1f,32.6f),new Vector2(36.25f,33.75f),new Vector2(35.1f,34.2f)};
            Ledge("East terrace corner",corner);
            faces.Quad(corner[0],corner[1],corner[2],corner[2],Vector2.zero,Vector2.one);
            Render("Layered gray hut terrace faces", faces, cliffMaterial, -31770);
            Render("Textured side rock shoulders", sides, sideMaterial, -31770);

            AddGrassLips(west,90f);AddGrassLips(east,-90f);
            AddGrassLips(new[]{new Vector2(22.45f,33.15f),new Vector2(25.1f,33.15f)},0f);
            AddGrassLips(new[]{new Vector2(29.4f,33.15f),new Vector2(34.45f,33.15f)},0f);

            foreach (var point in new[] {new Vector2(22.65f,31.55f),new Vector2(32.9f,31.7f),new Vector2(35.85f,34.3f),new Vector2(22.7f,38.0f),new Vector2(35.9f,40f)})
                Prop("Terrace slate outcrop", "RockLarge", point, 1.7f, boulderMaterial, -31765);
            foreach(var point in new[]{new Vector2(22.85f,34.4f),new Vector2(22.7f,36.15f),new Vector2(22.85f,39.4f),new Vector2(35.9f,35.3f),new Vector2(35.7f,37.8f),new Vector2(35.85f,40.4f)})
                Prop("Broken slate shoulder", "RockLarge",point,1.1f,boulderMaterial,-31764);
        }

        private void Ledge(string name, Vector2[] points)
        {
            var host = new GameObject(name, typeof(PolygonCollider2D)); host.transform.SetParent(transform, false);
            var collider = host.GetComponent<PolygonCollider2D>(); collider.points = points; ledges.Add(collider);
        }

        private void SolidFaceRun(MeshBatch batch, string name, Vector2[] crest, Vector2 depth, bool cropped = false)
        {
            var polygon = new Vector2[crest.Length * 2];
            for(int index=0;index<crest.Length;index++)
            { polygon[index]=crest[index];polygon[polygon.Length-1-index]=crest[index]+depth; }
            Ledge(name,polygon);
            FaceRun(batch,crest,depth,cropped);
        }

        private void FaceRun(MeshBatch batch, Vector2[] crest, Vector2 depth, bool cropped)
        {
            for (int segment = 1; segment < crest.Length; segment++)
            {
                int pieces = Mathf.CeilToInt(Vector2.Distance(crest[segment - 1], crest[segment]) / 1.6f);
                for (int piece = 0; piece < pieces; piece++)
                {
                    var left = Vector2.Lerp(crest[segment - 1], crest[segment], (float)piece / pieces);
                    var right = Vector2.Lerp(crest[segment - 1], crest[segment], (float)(piece + 1) / pieces);
                    batch.Quad(left + depth, right + depth, right, left,
                        cropped ? new Vector2(.1f,.12f) : Vector2.zero,cropped ? new Vector2(.92f,.65f) : Vector2.one);
                }
            }
        }

        private void BuildStairs()
        {
            var treads = new MeshBatch(); var risers = new MeshBatch();
            var backing=new MeshBatch();
            backing.Quad(new Vector2(StairCorridor.xMin,StairCorridor.yMin),new Vector2(StairCorridor.xMax,StairCorridor.yMin),
                new Vector2(StairCorridor.xMax,StairCorridor.yMax),new Vector2(StairCorridor.xMin,StairCorridor.yMax),Vector2.zero,Vector2.one);
            Render("Stone backing beneath stair joints",backing,cliffMaterial,-31761);
            const int count = 7; float depth = StairCorridor.height / count;
            for (int index = 0; index < count; index++)
            {
                float y = StairCorridor.yMin + index * depth;
                float inset = index % 3 == 0 ? .04f : 0f;
                for (int block = 0; block < 3; block++)
                {
                    float left = StairCorridor.xMin + block * StairCorridor.width / 3f + inset;
                    float right = StairCorridor.xMin + (block + 1) * StairCorridor.width / 3f - .035f;
                    treads.Quad(new Vector2(left,y+.11f),new Vector2(right,y+.11f),new Vector2(right,y+depth),new Vector2(left,y+depth),new Vector2(.20f,.63f),new Vector2(.58f,.84f));
                }
                risers.Quad(new Vector2(StairCorridor.xMin,y),new Vector2(StairCorridor.xMax,y),new Vector2(StairCorridor.xMax,y+.11f),new Vector2(StairCorridor.xMin,y+.11f),Vector2.zero,Vector2.one);
                StairCount++;
            }
            Render("Seven walkable stone stair treads", treads, slabMaterial, -31760);
            Render("Stone stair risers", risers, cliffMaterial, -31759);
        }

        private void AddGrassLips(Vector2[] crest, float angle)
        {
            // Native UV slice of the existing standalone cliff art; the source image is never changed or exported.
            var source=Sprite("Environment/GrassCliff");var rect=source.rect;
            var cap=UnityEngine.Sprite.Create(source.texture,new Rect(rect.x,rect.y+rect.height*.72f,rect.width,rect.height*.26f),new Vector2(.5f,0),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            cap.name="Approved cliff grass cap UV slice";owned.Add(cap);
            float scale=.34f/cap.bounds.size.y;
            for(int segment=1;segment<crest.Length;segment++)
            {
                float length=Vector2.Distance(crest[segment-1],crest[segment]);int count=Mathf.CeilToInt(length/.85f);
                for(int index=0;index<count;index++)
                {
                    var host=new GameObject("Living turf on rock crest",typeof(SpriteRenderer));host.transform.SetParent(transform,false);
                    host.transform.localPosition=Vector2.Lerp(crest[segment-1],crest[segment],(index+.5f)/count);
                    host.transform.localScale=Vector3.one*scale;host.transform.localRotation=Quaternion.Euler(0,0,angle);
                    var renderer=host.GetComponent<SpriteRenderer>();renderer.sprite=cap;renderer.sharedMaterial=Resources.Load<Material>("Settings/MistIsleSpriteLit");renderer.sortingOrder=-31766;
                }
            }
        }

        private void AddGardenDetails()
        {
            foreach (var point in new[] {new Vector2(24.0f,34.7f),new Vector2(23.65f,39.7f),new Vector2(34.65f,34.7f),new Vector2(35.1f,40.1f),new Vector2(31.6f,34.8f)})
            {
                Prop("Hut terrace flowers", "FlowerWhite", point, .85f, null);
                Prop("Small terrace blue flowers", "FlowerBlue", point + new Vector2(.45f,.2f), .5f, null);
            }
            foreach (var point in new[] {new Vector2(24.4f,30.1f),new Vector2(30.1f,30.2f)})
            {
                Prop("Stone stair lantern", "Lantern", point, 1.8f, null);
                var host = new GameObject("Stair landing lamplight", typeof(Light2D)); host.transform.SetParent(transform, false);
                host.transform.localPosition = point + Vector2.up * .7f;
                var light = host.GetComponent<Light2D>(); light.lightType = Light2D.LightType.Point;
                light.color = new Color(1f,.77f,.49f); light.intensity = .22f; light.pointLightInnerRadius = .4f; light.pointLightOuterRadius = 3f;
            }
        }

        private void Prop(string name, string art, Vector2 point, float height, Material material, int? order = null)
        {
            var sprite = Sprite("Environment/" + art);
            var host = new GameObject(name, typeof(SpriteRenderer)); host.transform.SetParent(transform, false);
            float scale = height / sprite.bounds.size.y; host.transform.localScale = Vector3.one * scale;
            host.transform.localPosition = (Vector3)point - new Vector3(sprite.bounds.center.x * scale,sprite.bounds.min.y * scale,0f);
            var renderer = host.GetComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.sharedMaterial = material != null ? material : Resources.Load<Material>("Settings/MistIsleSpriteLit");
            renderer.sortingOrder = order ?? Mathf.RoundToInt(-(transform.position.y + point.y)*100f);
        }

        private Sprite Sprite(string path) => Resources.Load<Sprite>("Art/" + path)
            ?? throw new InvalidOperationException("Missing approved terrace art: " + path);

        private void Render(string name, MeshBatch batch, Material material, int order)
        {
            var mesh = new Mesh { name = name }; mesh.SetVertices(batch.Vertices); mesh.SetUVs(0,batch.Uv);
            mesh.SetColors(batch.Colors); mesh.SetTriangles(batch.Triangles,0); mesh.RecalculateBounds(); owned.Add(mesh);
            var host = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); host.transform.SetParent(transform,false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
                if (asset != null) { if (Application.isPlaying) Destroy(asset); else DestroyImmediate(asset); }
            owned.Clear();
        }

        private sealed class MeshBatch
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();
            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 uvMin, Vector2 uvMax)
            {
                int start = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                Uv.Add(uvMin); Uv.Add(new Vector2(uvMax.x,uvMin.y)); Uv.Add(uvMax); Uv.Add(new Vector2(uvMin.x,uvMax.y));
                for(int index=0;index<4;index++)Colors.Add(Color.white);
                Triangles.Add(start);Triangles.Add(start+1);Triangles.Add(start+2);Triangles.Add(start);Triangles.Add(start+2);Triangles.Add(start+3);
            }
        }
    }
}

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
        private static readonly Vector2[] WestCrest = {
            new Vector2(23.65f,33.15f), new Vector2(23.35f,35.8f),
            new Vector2(23.65f,38.3f), new Vector2(23.2f,41.8f)
        };
        private static readonly Vector2[] EastCrest = {
            new Vector2(35.1f,34.2f), new Vector2(35.65f,36.1f),
            new Vector2(35.1f,38.8f), new Vector2(35.2f,41.8f)
        };
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<PolygonCollider2D> ledges = new List<PolygonCollider2D>();
        private Material cliffMaterial, sideMaterial, boulderMaterial;
        public IReadOnlyList<PolygonCollider2D> LedgeColliders => ledges;
        public Rect StairCorridor => new Rect(25.1f, 29.95f, 4.3f, 3.3f);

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
            terrace.Build();
            return terrace;
        }

        private void Build()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/CoastalComposition");
            if (shader == null) throw new InvalidOperationException("Missing approved coastal stone shader.");
            var data = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { name = "Terrace stone surface data" };
            data.SetPixel(0, 0, new Color(0, 1, 0, 1)); data.Apply(false, true); owned.Add(data);
            cliffMaterial = StoneMaterial(shader, data, "MapDesignAdditions/CoastalSlateFaceV1", 1f);
            sideMaterial = StoneMaterial(shader, data, "Environment/GrassCliff", 4f);
            boulderMaterial = StoneMaterial(shader, data, "Environment/RockLarge", 4f);
            BuildGardenFloor(shader);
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

        private void BuildGardenFloor(Shader shader)
        {
            var material = new Material(shader) { name = "North garden short turf" };
            owned.Add(material);
            material.SetFloat("_SurfaceMode", 11f);
            material.SetTexture("_GrassTex", DesignPackCoastalComposition.RequiredGroundTexture("CampShortTurfV1"));
            var lawn = new MeshBatch();
            lawn.Quad(WestCrest[0], new Vector2(34.45f,33.15f), EastCrest[0], WestCrest[0], Vector2.zero, Vector2.one);
            for (int i = 1; i < WestCrest.Length; i++)
                lawn.Quad(WestCrest[i-1], EastCrest[i-1], EastCrest[i], WestCrest[i], Vector2.zero, Vector2.one);
            var rearWest = WestCrest[WestCrest.Length-1];
            var rearEast = EastCrest[EastCrest.Length-1];
            lawn.Quad(rearWest, rearEast, rearEast + Vector2.up * 1.2f, rearWest + Vector2.up * 1.2f, Vector2.zero, Vector2.one);
            Render("Raised grass garden", lawn, material, -31780);
            DesignPackWorldBuilder.PlaceArt(transform, "Stone path from the stair to the cottage door",
                "MapDesignAdditions/HutGardenApproachV1", new Rect(25.6f,33.07f,3.5f,3.77f),
                Resources.Load<Material>("Settings/MistIsleSpriteLit"), -31777);
        }

        private void BuildLedges()
        {
            // Each collider is generated from the same crest and depth as its visible rock face.
            // There is no rear wall across the roof or garden.
            var faces = new MeshBatch();var sides = new MeshBatch();
            SolidFaceRun(faces,"West front ledge",new[] {new Vector2(22.45f,33.15f),new Vector2(25.1f,33.15f)},Vector2.down*1.6f);
            SolidFaceRun(faces,"East front ledge",new[] {new Vector2(29.4f,33.15f),new Vector2(34.45f,33.15f),new Vector2(35.1f,34.2f)},Vector2.down*1.6f);
            SolidFaceRun(sides,"West garden side ledge",WestCrest,new Vector2(-1.15f,-.45f),true);
            SolidFaceRun(sides,"East garden side ledge",EastCrest,new Vector2(1.15f,-.45f),true);
            var corner = new[] {new Vector2(35.1f,32.6f),new Vector2(36.25f,33.75f),new Vector2(35.1f,34.2f)};
            Ledge("East terrace corner",corner);
            faces.Quad(corner[0],corner[1],corner[2],corner[2],Vector2.zero,Vector2.one);
            Render("Layered gray hut terrace faces", faces, cliffMaterial, -31770);
            Render("Textured side rock shoulders", sides, sideMaterial, -31770);

            AddGrassLips(WestCrest,90f);AddGrassLips(EastCrest,-90f);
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
            Rect corridor = StairCorridor;
            var artBounds = new Rect(corridor.xMin - 1.05f, corridor.yMin - .15f, corridor.width + 2.1f, corridor.height + .65f);
            DesignPackWorldBuilder.PlaceArt(transform, "Walkable hut terrace stairs", "MapDesignAdditions/CampHutStoneStairV1",
                artBounds, Resources.Load<Material>("Settings/MistIsleSpriteLit"), -31759);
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

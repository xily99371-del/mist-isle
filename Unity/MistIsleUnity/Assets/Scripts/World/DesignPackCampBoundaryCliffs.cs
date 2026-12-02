using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Continuous M00 outer rock bands, constrained to existing dry collision cells. Does not author collision.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackCampBoundaryCliffs : MonoBehaviour
    {
        private const string HostName = "Continuous camp boundary cliffs";
        internal const float SouthwestRise = 2.35f;
        internal const float SouthwestBlendSpan = 5.18f;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<SpriteRenderer> replacedLegacy = new List<SpriteRenderer>();
        private readonly List<RectInt> solidPatches = new List<RectInt>();
        private readonly HashSet<Vector3Int> coveredCells = new HashSet<Vector3Int>();
        private Transform sourceMap;
        private bool built;
        public int CoveredCellCount => coveredCells.Count;
        public IReadOnlyList<RectInt> SolidPatches => solidPatches;
        public bool CoversCell(Vector3Int cell) => coveredCells.Contains(cell);
        public int SupersededSpriteCount => replacedLegacy.Count;

        public static DesignPackCampBoundaryCliffs Attach(Transform mapRoot)
        {
            if (mapRoot == null) throw new ArgumentNullException(nameof(mapRoot));
            var existing = mapRoot.Find(HostName);
            if (existing != null) return existing.GetComponent<DesignPackCampBoundaryCliffs>();
            var layers = mapRoot.GetComponentsInChildren<Tilemap>(true);
            var collision = layers.FirstOrDefault(layer => layer.name == "Collision");
            var water = layers.FirstOrDefault(layer => layer.name == "Water");
            if (collision == null || water == null) throw new InvalidOperationException("Camp boundary cliffs require actual Collision and Water layers.");
            var host = new GameObject(HostName); host.transform.SetParent(mapRoot, false);
            var component = host.AddComponent<DesignPackCampBoundaryCliffs>(); component.sourceMap = mapRoot;
            component.Build(collision, water);
            return component;
        }

        private void Build(Tilemap collision, Tilemap water)
        {
            var map = DesignPackCatalog.GetMap("M00");
            float west = WestWall(map);
            float north = map.CollisionRects.Where(rect => rect.yMax >= map.Height && rect.width >= map.Width * .8f).Select(rect => rect.yMin).DefaultIfEmpty(map.Height - 1f).Min();
            float east = map.CollisionRects.Where(rect => rect.xMax >= map.Width && rect.height >= map.Height * .8f).Select(rect => rect.xMin).DefaultIfEmpty(map.Width - 1f).Min();
            for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++)
            {
                var cell = new Vector3Int(x,y,0);
                bool edge = x + .5f < west || y + .5f >= north || x + .5f >= east;
                if (!edge || !collision.HasTile(cell) || water.HasTile(cell)) continue;
                // Source trigger and the real walkable apron remain open even if collision authoring changes later.
                if (map.Exits.Any(exit => exit.TriggerRect.Contains(map.Origin + new Vector2(x + .5f,y + .5f)))) continue;
                coveredCells.Add(cell);
            }
            BuildSolidPatches(map.Width,map.Height);
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/CampBoundaryCliffs");
            if (shader == null) throw new InvalidOperationException("Missing continuous camp boundary cliff shader.");
            var material = new Material(shader) { name = "M00 continuous faceted outer cliffs" };
            material.SetVector("_BandLimits",new Vector4(west,north,east,map.Height));
            material.SetVector("_MapSize",new Vector4(map.Width,map.Height,0,0));
            material.SetVector("_SouthwestShoulder", new Vector4(DesignPackCampLanding.WaterDepth(Vector2.zero),
                DesignPackCampLanding.WaterDepth(new Vector2(west, 0f)), SouthwestRise, SouthwestBlendSpan));
            material.SetTexture("_FaceTex", RequiredSprite("MapDesignAdditions/CoastalSlateFaceV1").texture);
            material.SetTexture("_CornerTex", RequiredSprite("Environment/GrassCliffCorner").texture);
            material.SetTexture("_StoneTex", RequiredSprite("Environment/RockLarge").texture);
            material.SetTexture("_CrestTex", RequiredSprite("DesignPack/Tiles/Coastal/Tile_004").texture);
            owned.Add(material);
            foreach (var patch in solidPatches) RenderPatch(patch,material);
            AddNorthLedgePlants(north);
            AddSouthwestFootstones(west);

            foreach (var renderer in sourceMap.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.name != "AuthoredCliffFace" || !renderer.enabled) continue;
                Vector3 local = sourceMap.InverseTransformPoint(renderer.transform.position);
                // These are the historical spaced boundary sprites, not the hut terrace, trees or southern shore.
                if (local.x >= west + 1f && local.y < north && local.x < east) continue;
                replacedLegacy.Add(renderer); renderer.enabled = false;
            }
            built = true;
        }

        internal static float WestWall(DesignPackMap map)
            => map.CollisionRects.Where(rect => rect.xMin <= 0f && rect.height >= map.Height * .8f)
                .Select(rect => rect.xMax).DefaultIfEmpty(1f).Max();

        private void BuildSolidPatches(int width,int height)
        {
            var remaining = new HashSet<Vector3Int>(coveredCells);
            // Exact rectangle cover of solid cells: meshes and native shadow shapes never span the camp interior.
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                if (!remaining.Contains(new Vector3Int(x,y,0))) continue;
                int endX=x+1;while(endX<width&&remaining.Contains(new Vector3Int(endX,y,0)))endX++;
                int endY=y+1;
                while(endY<height)
                {
                    bool full=true;for(int cx=x;cx<endX;cx++)if(!remaining.Contains(new Vector3Int(cx,endY,0))){full=false;break;}
                    if(!full)break;endY++;
                }
                var patch=new RectInt(x,y,endX-x,endY-y);solidPatches.Add(patch);
                for(int cy=y;cy<endY;cy++)for(int cx=x;cx<endX;cx++)remaining.Remove(new Vector3Int(cx,cy,0));
            }
        }

        private void RenderPatch(RectInt patch,Material material)
        {
            var mesh=new Mesh {name="Opaque joined cliff patch "+patch};
            mesh.vertices=new[]{new Vector3(patch.xMin,patch.yMin,0),new Vector3(patch.xMax,patch.yMin,0),new Vector3(patch.xMax,patch.yMax,0),new Vector3(patch.xMin,patch.yMax,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();owned.Add(mesh);
            var host=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));host.transform.SetParent(transform,false);
            host.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=host.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=-31740;
            // With a renderer on each exact solid rectangle, the public runtime default shape is its real bounds.
            // A single caster around the combined L-shaped world would incorrectly shadow the whole interior.
            var shadow=host.AddComponent<ShadowCaster2D>();shadow.castsShadows=true;shadow.selfShadows=false;
        }

        private void AddNorthLedgePlants(float north)
        {
            // The small patches sit within the dry boundary above the lookout and storage paths.
            var spriteMaterial = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var shrub = RequiredSprite("MapDesignAdditions/ForestShrub");
            var flowers = RequiredSprite("MapDesignAdditions/ForestGlowFlowers");
            (Sprite sprite, float x, float depth, float height)[] plants = {
                (shrub, 6.25f, 1.14f, 1.17f), (flowers, 8.15f, .54f, .49f),
                (flowers, 19.6f, 1.58f, .65f), (shrub, 35.7f, 1.2f, 1.05f),
                (flowers, 45.35f, 1.1f, .64f), (shrub, 53.4f, 1.42f, 1.2f),
                (flowers, 57.9f, .68f, .57f), (shrub, 60.6f, 1.3f, .9f)
            };
            foreach (var plant in plants)
            {
                var foot = new Vector2(plant.x, north + plant.depth);
                if (!CoversCell(Vector3Int.FloorToInt(foot))) continue;
                var prop = DesignPackWorldBuilder.Prop(transform, "North cliff ledge plant", plant.sprite, foot, plant.height, spriteMaterial);
                prop.GetComponent<SpriteRenderer>().sortingOrder = -31735;
            }
        }

        private void AddSouthwestFootstones(float west)
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            foreach (var stone in new[] { (Inset: .93f, Y: 9.18f, Height: .87f), (Inset: .55f, Y: 10.63f, Height: .52f) })
            {
                var foot = new Vector2(west - stone.Inset, stone.Y);
                if (!CoversCell(Vector3Int.FloorToInt(foot))) continue;
                var rock = DesignPackWorldBuilder.Prop(transform, "Southwest cliff footstone",
                    RequiredSprite("Environment/RockLarge"), foot, stone.Height, lit).GetComponent<SpriteRenderer>();
                rock.color = new Color(.90f, .94f, 1f);
                rock.sortingOrder = -31735;
            }
        }

        private static Sprite RequiredSprite(string path) => Resources.Load<Sprite>("Art/" + path)
            ?? throw new InvalidOperationException("Missing approved cliff artwork: " + path);

        private void OnEnable()
        {
            if(!built)return;
            foreach(var renderer in replacedLegacy)if(renderer!=null)renderer.enabled=false;
        }
        private void OnDisable()
        {
            foreach(var renderer in replacedLegacy)if(renderer!=null)renderer.enabled=true;
        }
        private void OnDestroy()
        {
            foreach(var renderer in replacedLegacy)if(renderer!=null)renderer.enabled=true;
            foreach(var asset in owned)if(asset!=null){if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);}
            owned.Clear();
        }
    }
}

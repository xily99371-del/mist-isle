using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Runtime;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Soft ground-contact and short cast shadows from physical contact hulls. No light or collision mutation.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackGrounding : MonoBehaviour
    {
        private const string HostName = "Ground contact and directional shade";
        private const int ShadowOrder = -29820;
        private readonly List<Contact> contacts = new List<Contact>();
        private Transform mapRoot;
        private DesignPackMap map;
        private Tilemap water;
        private Tilemap bridgeFloor;
        private Texture2D receiverMask;
        private Color32[] receiverPixels;
        private Material material;
        private bool maskDirty;
        private float discoverAt;
        public int StaticContactCount => contacts.Count(contact => !(contact.Source is CapsuleCollider2D));
        public int ActorContactCount => contacts.Count(contact => contact.Source is CapsuleCollider2D);
        public int ReceiverRevision { get; private set; }
        public Vector2 CastDirection => new Vector2(.86f,-.51f).normalized;

        public static DesignPackGrounding Attach(Transform ownerMap)
        {
            if (ownerMap == null) throw new ArgumentNullException(nameof(ownerMap));
            var previous = ownerMap.Find(HostName);
            if (previous != null && previous.GetComponent<DesignPackGrounding>() != null)
                return previous.GetComponent<DesignPackGrounding>();
            var source = DesignPackCatalog.Maps.FirstOrDefault(value => ownerMap.name.StartsWith(value.Id, StringComparison.Ordinal));
            if (source == null) throw new ArgumentException("Expected an authored M00..M04 map root.", nameof(ownerMap));
            var host = previous != null ? previous.gameObject : new GameObject(HostName); host.transform.SetParent(ownerMap,false);
            var result = host.AddComponent<DesignPackGrounding>();
            result.Initialize(ownerMap,source);
            return result;
        }

        private void Initialize(Transform owner, DesignPackMap data)
        {
            mapRoot=owner; map=data;
            water=mapRoot.Find("Water")?.GetComponent<Tilemap>();
            bridgeFloor=mapRoot.Find("Objects")?.GetComponent<Tilemap>();
            if(water==null) throw new InvalidOperationException("Ground contact needs the authored Water tilemap.");
            var shader=Resources.Load<Shader>("Art/MapDesignAdditions/GroundContact");
            if(shader==null) throw new InvalidOperationException("Missing collider ground-contact shader.");
            receiverMask=new Texture2D(map.Width,map.Height,TextureFormat.RGBA32,false,true)
                {name=map.Id+" dry ground shadow receivers",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            receiverPixels=new Color32[map.Width*map.Height];
            material=new Material(shader){name=map.Id+" collider-derived ground shadows"};
            material.SetTexture("_ReceiverMask",receiverMask);
            material.SetVector("_MapSize",new Vector4(map.Width,map.Height,0,0));
            Tilemap.tilemapTileChanged+=OnTilesChanged;
            maskDirty=true; RefreshNow();
        }

        private void OnTilesChanged(Tilemap changed, Tilemap.SyncTile[] tiles)
        { if(changed==water || changed==bridgeFloor) maskDirty=true; }

        public bool ReceivesShadowAt(Vector2 worldPosition)
        {
            Vector2 local=mapRoot.InverseTransformPoint(worldPosition);
            int x=Mathf.FloorToInt(local.x),y=Mathf.FloorToInt(local.y);
            return x>=0&&y>=0&&x<map.Width&&y<map.Height&&receiverPixels[y*map.Width+x].r>127;
        }

        private void RefreshMask()
        {
            for(int y=0;y<map.Height;y++) for(int x=0;x<map.Width;x++)
                receiverPixels[y*map.Width+x]=water.HasTile(new Vector3Int(x,y,0)) && !(bridgeFloor!=null && bridgeFloor.HasTile(new Vector3Int(x,y,0)))
                    ?new Color32(0,0,0,255):new Color32(255,255,255,255);
            receiverMask.SetPixels32(receiverPixels); receiverMask.Apply(false,false);
            maskDirty=false; ReceiverRevision++;
        }

        private static bool IsStaticContact(Collider2D body)
        {
            if(body.isTrigger || !(body is PolygonCollider2D || body is BoxCollider2D)) return false;
            string name=body.name;
            return name.StartsWith("Foundation-",StringComparison.Ordinal)||name.IndexOf("TreeTrunk",StringComparison.OrdinalIgnoreCase)>=0
                ||name.IndexOf("Buttress",StringComparison.OrdinalIgnoreCase)>=0;
        }

        private void Discover()
        {
            foreach(var body in mapRoot.GetComponentsInChildren<Collider2D>(true))
                if(IsStaticContact(body)||body is CapsuleCollider2D && body.GetComponent<WorldActorPresentation>()!=null) AddContact(body);
            // Builder attaches before CreatePlayer. Discover the traveler's real foot collider when it becomes available.
            var session=mapRoot.GetComponentInParent<GameSession>();
            if(session!=null && session.PlayerTransform!=null) AddContact(session.PlayerTransform.GetComponent<CapsuleCollider2D>());
        }

        private void AddContact(Collider2D body)
        {
            if(body==null||contacts.Any(value=>value.Source==body)) return;
            var host=new GameObject("Contact — "+body.name,typeof(MeshFilter),typeof(MeshRenderer));
            host.transform.SetParent(transform,false);
            var mesh=new Mesh {name=body.name+" contact bounds"}; mesh.MarkDynamic();
            host.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=host.GetComponent<MeshRenderer>(); renderer.sharedMaterial=material; renderer.sortingOrder=ShadowOrder;
            contacts.Add(new Contact{Source=body,Host=host,Mesh=mesh,Renderer=renderer});
        }

        public MeshRenderer RendererFor(Collider2D source) => contacts.FirstOrDefault(value=>value.Source==source)?.Renderer;

        public void RefreshNow()
        {
            if(mapRoot==null)return;
            Discover(); discoverAt=Time.unscaledTime+1f;
            if(maskDirty) RefreshMask();
            foreach(var contact in contacts) UpdateContact(contact,true);
        }

        private void LateUpdate()
        {
            if(mapRoot==null)return;
            if(Time.unscaledTime>=discoverAt) {Discover();discoverAt=Time.unscaledTime+1f;}
            if(maskDirty) RefreshMask();
            foreach(var contact in contacts) UpdateContact(contact,false);
        }

        private void UpdateContact(Contact contact,bool force)
        {
            var source=contact.Source;
            bool active=enabled&&source!=null&&source.enabled&&source.gameObject.activeInHierarchy;
            if(active && source is CapsuleCollider2D)
            {
                Vector2 local=mapRoot.InverseTransformPoint(source.transform.position);
                active=local.x>=0&&local.y>=0&&local.x<map.Width&&local.y<map.Height;
            }
            contact.Renderer.enabled=active;
            if(!active)return;
            Matrix4x4 matrix=mapRoot.worldToLocalMatrix*source.transform.localToWorldMatrix;
            if(!force&&contact.Built&&matrix==contact.Matrix)return;
            contact.Matrix=matrix;contact.Built=true;
            var points=Hull(source);
            if(points.Length<3||points.Length>32){contact.Renderer.enabled=false;return;}
            var packed=new Vector4[32];
            Vector2 minimum=Vector2.one*float.PositiveInfinity,maximum=Vector2.one*float.NegativeInfinity;
            for(int i=0;i<points.Length;i++)
            {
                Vector2 point=mapRoot.InverseTransformPoint(source.transform.TransformPoint(points[i]+source.offset));
                packed[i]=point;minimum=Vector2.Min(minimum,point);maximum=Vector2.Max(maximum,point);
            }
            bool actor=source is CapsuleCollider2D;
            bool building=source.name.StartsWith("Foundation-",StringComparison.Ordinal);
            float softness=actor ? .075f : building ? .18f : .13f;
            // Keep the cast short relative to a 1.62-unit person / 5-unit tree / 9-unit house,
            // but let it clear the baked roots and front steps in the approved artwork.
            Vector2 cast=CastDirection*(actor ? .18f : building ? 1.5f : .8f);
            minimum=Vector2.Min(minimum,minimum+cast)-Vector2.one*softness*1.7f;
            maximum=Vector2.Max(maximum,maximum+cast)+Vector2.one*softness*1.7f;
            contact.Mesh.Clear();
            contact.Mesh.vertices=new[] {new Vector3(minimum.x,minimum.y),new Vector3(maximum.x,minimum.y),
                new Vector3(maximum.x,maximum.y),new Vector3(minimum.x,maximum.y)};
            contact.Mesh.triangles=new[] {0,1,2,0,2,3}; contact.Mesh.RecalculateBounds();
            var properties=new MaterialPropertyBlock();
            properties.SetVectorArray("_Hull",packed);properties.SetFloat("_HullCount",points.Length);
            properties.SetFloat("_Softness",softness);properties.SetVector("_CastOffset",cast);
            properties.SetColor("_ShadowColor",new Color(.11f,.14f,.13f,actor ? .24f : building ? .22f : .19f));
            contact.Renderer.SetPropertyBlock(properties);
        }

        private static Vector2[] Hull(Collider2D source)
        {
            if(source is PolygonCollider2D polygon) return polygon.GetPath(0);
            if(source is BoxCollider2D box)
            {
                Vector2 half=box.size*.5f;
                return new[]{new Vector2(-half.x,-half.y),new Vector2(half.x,-half.y),half,new Vector2(-half.x,half.y)};
            }
            var capsule=(CapsuleCollider2D)source;
            bool horizontal=capsule.direction==CapsuleDirection2D.Horizontal;
            float radius=(horizontal?capsule.size.y:capsule.size.x)*.5f;
            float halfSegment=Mathf.Max(0,(horizontal?capsule.size.x:capsule.size.y)*.5f-radius);
            var result=new Vector2[16];
            for(int side=0;side<2;side++) for(int i=0;i<8;i++)
            {
                float angle=(-Mathf.PI*.5f+Mathf.PI*i/7f)+side*Mathf.PI;
                Vector2 point=new Vector2(Mathf.Cos(angle)*radius+(side==0?halfSegment:-halfSegment),Mathf.Sin(angle)*radius);
                result[side*8+i]=horizontal?point:new Vector2(point.y,point.x);
            }
            return result;
        }

        private void OnDisable(){foreach(var contact in contacts)if(contact.Renderer!=null)contact.Renderer.enabled=false;}
        private void OnEnable(){if(mapRoot!=null)RefreshNow();}
        private void OnDestroy()
        {
            Tilemap.tilemapTileChanged-=OnTilesChanged;
            foreach(var contact in contacts){Release(contact.Mesh);if(contact.Host!=null)Release(contact.Host);}
            Release(material);Release(receiverMask);
        }
        private static void Release(UnityEngine.Object value)
        {if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        private sealed class Contact
        {
            public Collider2D Source;public GameObject Host;public Mesh Mesh;public MeshRenderer Renderer;
            public Matrix4x4 Matrix;public bool Built;
        }
    }
}

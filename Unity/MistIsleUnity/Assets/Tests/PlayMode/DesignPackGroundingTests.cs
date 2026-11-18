using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackGroundingTests
    {
        private GameObject root,daylight;
        private GameSession session;
        private string directory;
        private readonly Dictionary<Camera,bool> cameras=new Dictionary<Camera,bool>();
        private readonly Dictionary<AudioListener,bool> listeners=new Dictionary<AudioListener,bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {cameras.Add(camera,camera.enabled);camera.enabled=false;}
            foreach(var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {listeners.Add(listener,listener.enabled);listener.enabled=false;}
            directory=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"MistIsle-Grounding-"+Guid.NewGuid().ToString("N")));
            root=new GameObject("Grounding real-session fixture");
            session=root.AddComponent<GameSession>();session.SaveDirectoryOverride=directory;
            yield return null;
            var save=new WorldSaveData{selectedStarterSpeciesId="crystal-gecko",openingStage=(int)OpeningStage.Complete,captureTutorialCompleted=true};
            var partner=new CreatureInstance(session.Catalog["crystal-gecko"],3,true);
            save.roster.Add(partner);save.deployedIds.Add(partner.instanceId);
            Assert.That(session.Saves.Save(save,out var reason),Is.True,reason);session.ContinueJourney();
            if(!Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None).Any(light=>light.lightType==Light2D.LightType.Global))
            {daylight=new GameObject("Verification daylight",typeof(Light2D));daylight.GetComponent<Light2D>().lightType=Light2D.LightType.Global;daylight.GetComponent<Light2D>().intensity=1f;}
        }

        private Transform Map(string id)
        {
            var map=DesignPackCatalog.GetMap(id);
            return root.transform.Find("DesignPackWorld/"+id+" — "+map.Name);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);if(daylight!=null)Object.Destroy(daylight);
            foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if(!cameras.ContainsKey(camera))Object.Destroy(camera.gameObject);
            yield return null;
            foreach(var pair in cameras)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            foreach(var pair in listeners)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            cameras.Clear();listeners.Clear();
            string allowed=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!directory.StartsWith(allowed,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(directory).StartsWith("MistIsle-Grounding-",StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to remove an unverified grounding fixture directory.");
            if(Directory.Exists(directory))Directory.Delete(directory,true);
        }

        [UnityTest]
        public IEnumerator ActualFoundationHullsCreateSmallContactShadowsWithoutChangingPhysicsOrLights()
        {
            Transform map=Map("M00");
            var colliders=map.GetComponentsInChildren<Collider2D>(true);
            var lights=root.GetComponentsInChildren<Light2D>(true);
            var hull=colliders.OfType<PolygonCollider2D>().Single(value=>value.name=="Foundation-M00_TRAVELER_HUT");
            var points=hull.points.ToArray();
            var grounding=DesignPackGrounding.Attach(map);
            Assert.That(DesignPackGrounding.Attach(map),Is.SameAs(grounding));
            Assert.That(grounding.StaticContactCount,Is.GreaterThan(3));
            Assert.That(grounding.ActorContactCount,Is.GreaterThanOrEqualTo(3));
            Assert.That(map.GetComponentsInChildren<Collider2D>(true),Is.EquivalentTo(colliders));
            Assert.That(root.GetComponentsInChildren<Light2D>(true),Is.EquivalentTo(lights));
            Assert.That(hull.points,Is.EqualTo(points));
            var shadow=grounding.RendererFor(hull);
            Assert.That(shadow,Is.Not.Null);Assert.That(shadow.sharedMaterial.shader.isSupported,Is.True);
            var block=new MaterialPropertyBlock();shadow.GetPropertyBlock(block);
            Assert.That(block.GetFloat("_HullCount"),Is.EqualTo(points.Length));
            var actual=block.GetVectorArray("_Hull");
            for(int i=0;i<points.Length;i++)
                Assert.That(Vector2.Distance(actual[i],map.InverseTransformPoint(hull.transform.TransformPoint(points[i]+hull.offset))),Is.LessThan(.001f));
            Assert.That(shadow.bounds.size.y,Is.LessThan(4f),"A ground-contact hull must not become a house-height sprite rectangle.");
            Assert.That(shadow.sortingOrder,Is.LessThan(-20000));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActorShadeFollowsTheColliderRootAndIgnoresSpriteBobOrOtherMaps()
        {
            var map=Map("M00");var grounding=DesignPackGrounding.Attach(map);
            var actor=session.World.GetActor("watcher");var body=actor.GetComponent<CapsuleCollider2D>();
            var shadow=grounding.RendererFor(body);Assert.That(shadow,Is.Not.Null);
            Vector3 original=shadow.bounds.center;
            actor.GetComponentInChildren<SpriteRenderer>().transform.localPosition+=Vector3.up*.6f;
            grounding.RefreshNow();Assert.That(Vector3.Distance(original,shadow.bounds.center),Is.LessThan(.001f));
            actor.position+=new Vector3(1.1f,-.4f);grounding.RefreshNow();
            Assert.That(Vector3.Distance(shadow.bounds.center,original+new Vector3(1.1f,-.4f)),Is.LessThan(.001f));
            actor.position=DesignPackCatalog.GetMap("M01").Origin+new Vector2(4,28);grounding.RefreshNow();
            Assert.That(shadow.enabled,Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaterReceiversRefreshWhenTheActualRootBridgeOpens()
        {
            var map=Map("M02");var grounding=DesignPackGrounding.Attach(map);
            DesignPackCatalog.TryGetInteraction("M02_ROOT_BRIDGE",out var bridge);
            Assert.That(grounding.ReceivesShadowAt(bridge.Position),Is.False);
            int before=grounding.ReceiverRevision;
            session.Progress.completedFieldIds.Add(bridge.Id);session.World.OpenField(bridge.Id);
            yield return null;yield return null;
            Assert.That(grounding.ReceiverRevision,Is.GreaterThan(before));
            Assert.That(grounding.ReceivesShadowAt(bridge.Position),Is.True);
            session.World.ResetFields(_=>false);yield return null;yield return null;
            Assert.That(grounding.ReceivesShadowAt(bridge.Position),Is.False);
        }

        [UnityTest]
        public IEnumerator PlayerScaleAndFullMapBeforeAfterShowGroundingWithoutWaterDarkening()
        {
            foreach(var atmosphere in root.GetComponentsInChildren<DesignPackAtmosphere>())atmosphere.enabled=false;
            var preview=new GameObject("Grounding inspection camera",typeof(Camera)).GetComponent<Camera>();
            preview.enabled=false;preview.orthographic=true;preview.clearFlags=CameraClearFlags.SolidColor;
            preview.backgroundColor=new Color(.08f,.16f,.21f);
            string captures=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Captures","Grounding041"));Directory.CreateDirectory(captures);
            foreach(var id in new[]{"M00","M02"})
            {
                var map=DesignPackCatalog.GetMap(id);var grounding=DesignPackGrounding.Attach(Map(id));
                session.ChangeRoom(map.RoomId,false);
                Vector2 foot=map.Origin+(id=="M00"?new Vector2(28,33):new Vector2(47,39));
                session.PlayerTransform.GetComponent<Rigidbody2D>().position=foot;session.PlayerTransform.position=foot;Physics2D.SyncTransforms();
                grounding.RefreshNow();
                preview.aspect=16f/9f;preview.orthographicSize=6.5f;
                Vector2 centre=map.Origin+(id=="M00"?new Vector2(29,36.8f):new Vector2(48,43));
                preview.transform.position=new Vector3(centre.x,centre.y,-10);
                grounding.enabled=false;var before=Capture(preview,1280,720,Path.Combine(captures,id+"-player-before.png"));
                grounding.enabled=true;var after=Capture(preview,1280,720,Path.Combine(captures,id+"-player-after.png"));
                int darker=0;for(int i=0;i<before.Length;i++)
                    if(before[i].r+before[i].g+before[i].b-after[i].r-after[i].g-after[i].b>4)darker++;
                Assert.That(darker,Is.GreaterThan(20),id+" ground-contact shade did not change the actual rendered scene.");
                preview.aspect=(float)map.Width/map.Height;preview.orthographicSize=map.Height*.5f;
                preview.transform.position=new Vector3(map.Bounds.center.x,map.Bounds.center.y,-10);
                grounding.enabled=false;Capture(preview,map.Width*16,map.Height*16,Path.Combine(captures,id+"-full-before.png"));
                grounding.enabled=true;Capture(preview,map.Width*16,map.Height*16,Path.Combine(captures,id+"-full-after.png"));
                Debug.Log("GROUNDING_CAPTURE: "+id+", changed darker pixels="+darker+", static="+grounding.StaticContactCount+", actors="+grounding.ActorContactCount);
            }
            File.WriteAllText(Path.Combine(captures,"capture-mode.txt"),"WORLD-ONLY real GameSession camera captures at player scale and full-map scale, same-frame before/after. Includes actual traveler sprite; excludes screen-space UI and physical input claims. Other geometry is pinned0.4.1.\n");
            Object.Destroy(preview.gameObject);yield return null;
        }

        [UnityTest]
        public IEnumerator RenderedWaterPixelsStayUnchangedWhileDryGroundReceivesTheSameCaster()
        {
            foreach(var atmosphere in root.GetComponentsInChildren<DesignPackAtmosphere>())atmosphere.enabled=false;
            var map=Map("M00");var water=map.Find("Water").GetComponent<Tilemap>();
            var tile=ScriptableObject.CreateInstance<Tile>();tile.sprite=Resources.Load<Sprite>("Art/DesignPack/Tiles/Coastal/Tile_044");
            water.SetTile(new Vector3Int(20,20,0),tile);
            var caster=new GameObject("TreeTrunkFootprint-water-edge-test",typeof(BoxCollider2D));
            caster.transform.SetParent(map,false);caster.transform.localPosition=new Vector3(20.5f,20.5f);
            caster.GetComponent<BoxCollider2D>().size=new Vector2(1.2f,.6f);
            var grounding=DesignPackGrounding.Attach(map);
            var camera=new GameObject("Water receiver inspection camera",typeof(Camera)).GetComponent<Camera>();
            camera.enabled=false;camera.orthographic=true;camera.orthographicSize=1f;camera.aspect=1f;camera.transform.position=new Vector3(20.5f,20.5f,-10);
            string captures=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Captures","Grounding041"));Directory.CreateDirectory(captures);
            grounding.enabled=false;var before=Capture(camera,96,96,Path.Combine(captures,"water-mask-before.png"));
            grounding.enabled=true;var after=Capture(camera,96,96,Path.Combine(captures,"water-mask-after.png"));
            int dryChanges=0;
            for(int y=0;y<96;y++)for(int x=0;x<96;x++)
            {
                var a=before[y*96+x];var b=after[y*96+x];int difference=Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b);
                if(x>=28&&x<=67&&y>=28&&y<=67)Assert.That(difference,Is.LessThanOrEqualTo(2),"A ground shadow was painted onto the water receiver.");
                else if(difference>4)dryChanges++;
            }
            Assert.That(dryChanges,Is.GreaterThan(10));
            Object.Destroy(camera.gameObject);Object.Destroy(tile);yield return null;
        }

        private static Color32[] Capture(Camera camera,int width,int height,string file)
        {
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=RenderTexture.active;var old=camera.targetTexture;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(file,texture.EncodeToPNG());return texture.GetPixels32();
            }
            finally{camera.targetTexture=old;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(texture);}
        }
    }
}

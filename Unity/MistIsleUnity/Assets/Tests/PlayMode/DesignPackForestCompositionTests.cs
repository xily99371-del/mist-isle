using System.Collections;
using System.Linq;
using MistIsle.Player;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackForestCompositionTests
    {
        private GameObject root;
        private Transform forest;
        private CoastalWorldLayout layout;
        private DesignPackForestComposition composition;
        private Vector2 origin;
        private Rigidbody2D body;
        private CapsuleCollider2D feet;
        private PhysicsMaterial2D frictionless;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root=new GameObject("IsolatedForestCompositionTests");
            layout=DesignPackWorldBuilder.Build(root.transform,(_,__)=>{});
            var map=DesignPackCatalog.GetMap("M02"); origin=map.Origin;
            forest=root.transform.Find("DesignPackWorld/"+map.Id+" — "+map.Name);
            composition=DesignPackForestComposition.Attach(forest);
            var probe=new GameObject("ActualTravelerCapsule",typeof(Rigidbody2D),typeof(CapsuleCollider2D));
            probe.transform.SetParent(root.transform,false); body=probe.GetComponent<Rigidbody2D>();
            body.gravityScale=0;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            feet=probe.GetComponent<CapsuleCollider2D>();feet.direction=CapsuleDirection2D.Horizontal;
            feet.size=new Vector2(.52f,.34f);feet.offset=new Vector2(0,.17f);
            frictionless=new PhysicsMaterial2D("ForestCapsuleFrictionless"){friction=0,bounciness=0};feet.sharedMaterial=frictionless;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if(root!=null) Object.Destroy(root); yield return null;
            if(frictionless!=null) Object.DestroyImmediate(frictionless);
        }

        [UnityTest]
        public IEnumerator TheSideAscentAndRoundOverlookAreActualContinuousWalkableFloor()
        {
            var route=DesignPackForestComposition.LookoutAscent;
            Place(origin+route[0]);yield return new WaitForFixedUpdate();
            for(int leg=1;leg<route.Count;leg++) yield return Walk(origin+route[leg]);
            Assert.That(Vector2.Distance(body.position,origin+new Vector2(24,58)),Is.LessThan(.15f));
            for(int leg=route.Count-2;leg>=0;leg--) yield return Walk(origin+route[leg]);
            Assert.That(composition.StairTreadCount,Is.GreaterThan(30),"Most of the visible ascent is still wet or blocked.");
            var water=forest.Find("Water").GetComponent<Tilemap>();var solid=forest.Find("Collision").GetComponent<Tilemap>();
            var treads=composition.GetComponentsInChildren<MeshFilter>().Single(mesh=>mesh.name=="Paired side-ascent stone treads");
            var vertices=treads.sharedMesh.vertices;
            for(int i=0;i<vertices.Length;i+=4)
            {
                Vector2 centre=(vertices[i]+vertices[i+1]+vertices[i+2]+vertices[i+3])*.25f;
                var cell=new Vector3Int(Mathf.FloorToInt(centre.x),Mathf.FloorToInt(centre.y),0);
                Assert.That(water.HasTile(cell)||solid.HasTile(cell),Is.False,"A tread pretends a blocked cell is walkable: "+cell);
            }
            Assert.That(composition.WaterfallBounds.Contains(new Vector2(24,58)),Is.False,"The waterfall crosses the platform centre.");
        }

        [UnityTest]
        public IEnumerator WaterfallStairBendBlocksBothCheeksAndConnectsTheLandingInBothDirections()
        {
            var lower = new Vector2(17f, 50f);
            var westProbe = new Vector2(17.87f, 53.48f);
            var turn = new Vector2(18f, 54f);
            var eastProbe = new Vector2(18.68f, 54.45f);
            var upper = new Vector2(21f, 56f);
            var collision = forest.Find("Collision");
            Place(origin + lower);
            yield return new WaitForFixedUpdate();
            yield return Walk(origin + westProbe);
            yield return PushAgainstCheek("west", new Vector2(16.55f, 53.48f));
            yield return Walk(origin + westProbe);
            yield return Walk(origin + turn);
            yield return Walk(origin + eastProbe);
            yield return PushAgainstCheek("east", new Vector2(19.66f, 53.12f));
            yield return Walk(origin + eastProbe);
            yield return Walk(origin + upper);
            yield return Walk(origin + eastProbe);
            yield return Walk(origin + turn);
            yield return Walk(origin + westProbe);
            yield return Walk(origin + lower);

            IEnumerator PushAgainstCheek(string side, Vector2 beyondWall)
            {
                var wall = collision.Find("Foundation-Waterfall climb " + side + " stair cheek").GetComponent<EdgeCollider2D>();
                yield return Drive(origin + beyondWall, wall);
                Assert.That(feet.IsTouching(wall), Is.True, "Traveler passed the " + side + " wall at the bend.");
                Assert.That(feet.bounds.center.y - origin.y, Is.GreaterThan(53.28f),
                    "The capsule must reach the new return above the old straight flight.");
            }
        }

        [UnityTest]
        public IEnumerator FallingWaterAndVisibleCliffFacesStopTheCapsuleOutsideTheOpenStairs()
        {
            var solid=forest.Find("Collision").GetComponent<CompositeCollider2D>();
            foreach(var leg in new[] { (new Vector2(22,58.5f),new Vector2(18.5f,58.5f)), (new Vector2(31,64),new Vector2(25,64)) })
            {
                Place(origin+leg.Item1);yield return new WaitForFixedUpdate();
                yield return Drive(origin+leg.Item2);
                Assert.That(Vector2.Distance(body.position,origin+leg.Item2),Is.GreaterThan(.5f),"The capsule walked through the visible waterfall/cliff.");
                Assert.That(feet.IsTouching(solid),Is.True,"The stopping point was not an actual terrain collision.");
            }
        }

        [UnityTest]
        public IEnumerator NurseryStairCheeksStopSidewaysInputAndKeepTheSavedCacheFeetAndLookoutBranch()
        {
            var archFoot = new Vector2(12.62030f, 42.47794f);
            var recordFoot = new Vector2(15.72772f, 42.98194f);
            var cacheFoot = new Vector2(14.55194f, 44.74593f);
            var westCacheFoot = new Vector2(13.46014f, 44.74593f);
            var branch = new Vector2(16f, 44f);
            Rect mapBounds = DesignPackCatalog.GetMap("M02").Bounds;
            foreach (var oldFoot in new[] { archFoot, recordFoot, cacheFoot, westCacheFoot, branch })
                Assert.That(PlayerFootprintSafety.IsClear(feet, origin + oldFoot, mapBounds), Is.True,
                    "A documented nursery foot position is blocked: " + oldFoot);

            Place(origin + archFoot);
            yield return new WaitForFixedUpdate();
            yield return Walk(origin + recordFoot);
            yield return Walk(origin + cacheFoot);
            yield return Walk(origin + westCacheFoot);
            yield return Walk(origin + cacheFoot);
            yield return Walk(origin + recordFoot);
            yield return Walk(origin + branch);
            yield return Walk(origin + new Vector2(19f, 45f));
            yield return Walk(origin + new Vector2(17f, 50f));

            var solids = forest.Find("Collision");
            foreach (var side in new[] { (name: "west", targetX: 12.31f), (name: "east", targetX: 16.10f) })
            {
                var cheek = solids.Find("Foundation-Nursery stair " + side.name + " cheek").GetComponent<EdgeCollider2D>();
                Place(origin + new Vector2(14.40f, 44.38f));
                yield return new WaitForFixedUpdate();
                yield return Drive(origin + new Vector2(side.targetX, 44.38f), cheek);
                Assert.That(feet.IsTouching(cheek), Is.True, "Sideways input crossed the nursery " + side.name + " cheek.");
            }

            var rim = solids.Find("Foundation-Nursery terrace east rim").GetComponent<EdgeCollider2D>();
            Place(origin + new Vector2(18.55f, 45.98f));
            yield return new WaitForFixedUpdate();
            yield return Drive(origin + new Vector2(16.62f, 45.98f), rim);
            Assert.That(feet.IsTouching(rim), Is.True, "The still-walkable eastern branch must not admit a shortcut through the rock face.");
        }

        [UnityTest]
        public IEnumerator GuardianCourtRetainingWallsAndStairCheeksBlockTheVisibleStone()
        {
            var solids = forest.Find("Collision");
            var west = solids.Find("West guardian dais retaining edge").GetComponent<EdgeCollider2D>();
            var east = solids.Find("East guardian dais retaining edge").GetComponent<EdgeCollider2D>();
            var checks = new[]
            {
                (edge: west, from: new Vector2(74.45f, 46.0f), to: new Vector2(74.45f, 49.35f)),
                (edge: east, from: new Vector2(83.15f, 45.55f), to: new Vector2(83.15f, 49.15f)),
                (edge: west, from: new Vector2(79f, 47.04f), to: new Vector2(76.7f, 47.04f)),
                (edge: east, from: new Vector2(79f, 47.04f), to: new Vector2(81.32f, 47.04f))
            };
            foreach (var check in checks)
            {
                Place(origin + check.from);
                yield return new WaitForFixedUpdate();
                yield return Drive(origin + check.to, check.edge);
                Assert.That(feet.IsTouching(check.edge), Is.True, "The capsule did not meet " + check.edge.name);
                Assert.That(Vector2.Distance(body.position, origin + check.to), Is.GreaterThan(.45f));
            }
        }

        [UnityTest]
        public IEnumerator GuardianCourtKeepsTheCenterRouteEastLandingAndNorthApproachOpen()
        {
            var map = DesignPackCatalog.GetMap("M02");
            Assert.That(layout.OpenField("M02_SEAL_GATE"), Is.True);
            Assert.That(layout.OpenField("M02_SANCTUARY_RETURN"), Is.True);

            // Real stair foot saved on 0.4.59 and summit foot saved on 0.4.57.
            var oldEastFoot = new Vector2(82.92169f, 46.73313f);
            var oldCourtFoot = new Vector2(79.08203f, 52.22382f);
            Assert.That(PlayerFootprintSafety.IsClear(feet, origin + oldEastFoot, map.Bounds), Is.True);
            Assert.That(PlayerFootprintSafety.IsClear(feet, origin + oldCourtFoot, map.Bounds), Is.True);

            var landing = new Vector2(79f, 45.20f);
            var turn = new Vector2(83f, 45.20f);
            Place(origin + new Vector2(83f, 42.35f));
            yield return new WaitForFixedUpdate();
            yield return Walk(origin + turn);
            yield return Walk(origin + landing);
            yield return Walk(origin + new Vector2(79f, 49.9f));
            yield return Walk(origin + landing);
            yield return Walk(origin + turn);
            yield return Walk(origin + new Vector2(83f, 42.35f));

            Place(origin + new Vector2(81f, 63.2f));
            yield return new WaitForFixedUpdate();
            yield return Walk(origin + new Vector2(81f, 59f));
            yield return Walk(origin + new Vector2(79.2f, 55.6f));
            yield return Walk(origin + oldCourtFoot);
        }

        [UnityTest]
        public IEnumerator RootValleyKeepsItsOriginalBridgeFootprintAndWaterWithBothBanksJoined()
        {
            const string bridgeId = "M02_ROOT_BRIDGE";
            var map = DesignPackCatalog.GetMap("M02");
            var objects = forest.Find("Objects");
            var barrier = objects.Find("FieldBarrier-" + bridgeId);
            var bridge = objects.Find("OpenGate-" + bridgeId);
            var gate = barrier.GetComponent<DesignPackFieldMechanism>();
            var water = forest.Find("Water").GetComponent<Tilemap>();
            var solids = forest.Find("Collision");
            var crossingCell = new Vector3Int(59, 37, 0);
            Assert.That(gate.LocalFootprint, Is.EqualTo(new Rect(56.5f, 35.5f, 7f, 3f)));
            Assert.That(barrier.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(2));
            Assert.That(bridge.gameObject.activeSelf, Is.False);
            Assert.That(water.HasTile(crossingCell), Is.True);
            var lips = solids.GetComponentsInChildren<EdgeCollider2D>().Where(edge => edge.name.Contains("root valley")).ToArray();
            Assert.That(lips.Length, Is.EqualTo(4));
            foreach (var face in lips)
                Assert.That(face.points.All(point => point.y < gate.LocalFootprint.yMin || point.y > gate.LocalFootprint.yMax), Is.True);

            var oldWestFoot = new Vector2(55.03888f, 36.98917f);
            Assert.That(PlayerFootprintSafety.IsClear(feet, origin + oldWestFoot, map.Bounds), Is.True);
            Place(origin + oldWestFoot);
            yield return new WaitForFixedUpdate();
            yield return Drive(origin + new Vector2(60f, oldWestFoot.y), solids.GetComponent<CompositeCollider2D>());
            Assert.That((body.position - origin).x, Is.LessThan(56.25f), "The closed bridge let the capsule over deep water.");

            Assert.That(layout.OpenField(bridgeId), Is.True);
            Assert.That(barrier.gameObject.activeSelf, Is.False);
            Assert.That(bridge.gameObject.activeSelf, Is.True);
            Bounds rootDeck = bridge.GetComponent<SpriteRenderer>().bounds;
            Assert.That(rootDeck.min.x - origin.x, Is.LessThan(gate.LocalFootprint.xMin));
            Assert.That(rootDeck.max.x - origin.x, Is.GreaterThan(gate.LocalFootprint.xMax));
            Assert.That(water.HasTile(crossingCell), Is.True, "Restoring the roots drained the water below.");
            yield return Walk(origin + new Vector2(60f, 37f));
            yield return Walk(origin + new Vector2(65.2f, 37f));
            yield return Walk(origin + new Vector2(68f, 36.9f));
            yield return Walk(origin + new Vector2(68f, 31f));
            yield return Walk(origin + new Vector2(74f, 28.9f));
            yield return Walk(origin + new Vector2(78.8f, 28.45f));
            yield return Walk(origin + new Vector2(74f, 28.9f));
            yield return Walk(origin + new Vector2(68f, 31f));
            yield return Walk(origin + new Vector2(68f, 36.9f));
            yield return Walk(origin + new Vector2(60f, 37f));
            yield return Walk(origin + new Vector2(55.1f, 37f));
        }

        [UnityTest]
        public IEnumerator WaterfallPixelsAndNativeSprayActuallyChangeOverTime()
        {
            var sun=new GameObject("ForestTestDaylight",typeof(Light2D));sun.transform.SetParent(root.transform,false);
            sun.GetComponent<Light2D>().lightType=Light2D.LightType.Global;
            var camera=new GameObject("ForestFallCapture",typeof(Camera)).GetComponent<Camera>();camera.transform.SetParent(root.transform,false);
            camera.enabled=false;camera.orthographic=true;camera.orthographicSize=5;camera.aspect=1;
            camera.transform.position=new Vector3(origin.x+18.5f,57,-10);
            yield return new WaitForSeconds(.3f);
            var before=Capture(camera);yield return new WaitForSeconds(.55f);var after=Capture(camera);
            int changed=0,lit=0;
            for(int y=24;y<232;y++) for(int x=88;x<168;x++)
            {
                var a=before[y*256+x];var b=after[y*256+x];
                if(a.r+a.g+a.b>50) lit++;
                if(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>12) changed++;
            }
            Assert.That(lit,Is.GreaterThan(5000),"The fall rendered blank/black instead of actual geometry.");
            Assert.That(changed,Is.GreaterThan(1200),"The waterfall is a static blue plane.");
            var spray=composition.GetComponentInChildren<ParticleSystem>();
            Assert.That(spray,Is.Not.Null);Assert.That(spray.isPlaying,Is.True);Assert.That(spray.particleCount,Is.GreaterThan(3));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompositionReusesTheFiftyTilemapsAndNeverChangesTheWorldCollision()
        {
            var solid=forest.Find("Collision").GetComponent<Tilemap>();
            var tiles=solid.GetTilesBlock(new BoundsInt(0,0,0,96,72,1));
            int colliderCount=root.GetComponentsInChildren<Collider2D>(true).Length;
            int meshCount=composition.GetComponentsInChildren<MeshFilter>().Length;
            Assert.That(DesignPackForestComposition.Attach(forest),Is.SameAs(composition));
            Assert.That(composition.GetComponentsInChildren<MeshFilter>().Length,Is.EqualTo(meshCount));
            Assert.That(root.GetComponentsInChildren<Tilemap>(true).Length,Is.EqualTo(50));
            Assert.That(root.GetComponentsInChildren<Collider2D>(true).Length,Is.EqualTo(colliderCount));
            Assert.That(solid.GetTilesBlock(new BoundsInt(0,0,0,96,72,1)),Is.EqualTo(tiles));
            var water = forest.Find("Water").GetComponent<Tilemap>();
            var ravineUnderDeck = new Vector3Int(32, 55, 0);
            Assert.That(water.HasTile(ravineUnderDeck), Is.True, "The closed canopy crossing should show the ravine.");
            Assert.That(layout.OpenField("M02_LOOKOUT_SHORTCUT"), Is.True);
            Assert.That(water.HasTile(ravineUnderDeck), Is.True, "Restoring the roots does not drain the water beneath them.");
            Object.Destroy(composition.gameObject);yield return null;
            Assert.That(solid.GetTilesBlock(new BoundsInt(0,0,0,96,72,1)),Is.EqualTo(tiles));
            Assert.That(Resources.Load<Sprite>("Art/DesignPack/Tiles/Forest/Tile_004"),Is.Not.Null,"A borrowed original texture was destroyed.");
        }

        [UnityTest]
        public IEnumerator TheLookoutSporeClusterHasClearFeetAndItsWholeLightFollowsCollection()
        {
            var cluster = root.GetComponentsInChildren<DesignPackForestSporeCluster>(true).Single();
            var sprite = cluster.GetComponent<SpriteRenderer>();
            var lamp = cluster.GetComponentInChildren<Light2D>(true);
            Assert.That(sprite.sprite, Is.SameAs(Resources.Load<Sprite>("Art/" + DesignPackForestSporeCluster.SpriteKey)));
            Assert.That(sprite.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(sprite.sprite.texture.isReadable, Is.True, "Alpha bounds must also be measurable without a graphics device.");
            Assert.That(sprite.sprite.texture.GetPixel(0, 0).a, Is.Zero, "The independent mushroom prop has an opaque background.");
            Assert.That(sprite.sharedMaterial, Is.SameAs(Resources.Load<Material>("Settings/MistIsleSpriteLit")));
            Assert.That(ActorVisualSizing.GetVisibleWorldHeight(sprite), Is.EqualTo(.82f).Within(.015f));
            Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite.sprite);
            Assert.That(sprite.transform.position.y + visible.yMin * sprite.transform.lossyScale.y,
                Is.EqualTo(origin.y + 58.7f).Within(.003f), "Transparent margins lifted the mushrooms off their authored foot.");
            Assert.That(cluster.GetComponentsInChildren<Collider2D>(true), Is.Empty, "A harvest prop obstructed the overlook.");
            Assert.That(lamp, Is.Not.Null);
            Assert.That(lamp.isActiveAndEnabled, Is.True);
            Assert.That(lamp.transform.lossyScale.x, Is.EqualTo(1f).Within(.01f), "Sprite scaling shrank the URP light to a few pixels.");
            Assert.That(lamp.pointLightOuterRadius, Is.InRange(1.4f, 1.7f));
            Assert.That(lamp.intensity, Is.InRange(.12f, .16f));

            Place(origin + new Vector2(24f, 58f)); yield return new WaitForFixedUpdate();
            yield return Walk(origin + new Vector2(25.5f, 57.9f));
            var target = root.GetComponentsInChildren<WorldInteraction>().Single(value => value.Id == "M02_LOOKOUT_SPORES");
            target.Collect();
            Assert.That(cluster.gameObject.activeSelf, Is.False);
            Assert.That(lamp.isActiveAndEnabled, Is.False, "A collected mushroom left its cyan light on the empty ground.");
            target.SetAvailable(true); yield return null;
            Assert.That(cluster.gameObject.activeSelf, Is.True);
            Assert.That(lamp.isActiveAndEnabled, Is.True);
        }

        private void Place(Vector2 point)
        {body.linearVelocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms();}

        private IEnumerator Walk(Vector2 target)
        {
            yield return Drive(target);
            Assert.That(Vector2.Distance(body.position,target),Is.LessThan(.16f),"A solid cell stopped the real capsule before "+target+" at "+body.position);
        }

        private IEnumerator Drive(Vector2 target, Collider2D stopAt = null)
        {
            Vector2 direction=(target-body.position).normalized;
            int frames=Mathf.CeilToInt(Vector2.Distance(target,body.position)/(4.2f*Time.fixedDeltaTime))+7;
            for(int i=0;i<frames&&Vector2.Dot(target-body.position,direction)>.025f
                &&(stopAt==null||!feet.IsTouching(stopAt));i++)
            {body.linearVelocity=direction*4.2f;yield return new WaitForFixedUpdate();}
            body.linearVelocity=Vector2.zero;
        }

        private static Color32[] Capture(Camera camera)
        {
            var target=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=RenderTexture.active;var oldTarget=camera.targetTexture;
            var pixels=new Texture2D(256,256,TextureFormat.RGB24,false);
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();return pixels.GetPixels32();}
            finally{camera.targetTexture=oldTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(pixels);}
        }
    }
}

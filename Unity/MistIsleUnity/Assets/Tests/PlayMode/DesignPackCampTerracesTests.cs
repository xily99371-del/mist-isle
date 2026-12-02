using System.Collections;
using System.Linq;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackCampTerracesTests
    {
        private GameObject root;
        private Transform camp;
        private CoastalWorldLayout world;
        private Rigidbody2D body;
        private CapsuleCollider2D feet;
        private PhysicsMaterial2D frictionless;
        private DesignPackCampTerraces terrace;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root = new GameObject("IsolatedCampTerracesTests");
            world = DesignPackWorldBuilder.Build(root.transform, (_, __) => { });
            camp = root.transform.Find("DesignPackWorld").GetChild(0);
            var probe = new GameObject("RealTravelerFootCapsule",typeof(Rigidbody2D),typeof(CapsuleCollider2D)); probe.transform.SetParent(root.transform,false);
            body=probe.GetComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            feet=probe.GetComponent<CapsuleCollider2D>();feet.direction=CapsuleDirection2D.Horizontal;
            feet.size=new Vector2(.52f,.34f);feet.offset=new Vector2(0,.17f);
            frictionless=new PhysicsMaterial2D("Terrace test frictionless feet") {friction=0,bounciness=0};feet.sharedMaterial=frictionless;
            terrace=DesignPackCampTerraces.Attach(camp);
            Physics2D.SyncTransforms();yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);yield return null;
            if(frictionless!=null)Object.DestroyImmediate(frictionless);
        }

        [UnityTest]
        public IEnumerator ActualFeetCanAscendTheStoneStairReadTheHutAndDescend()
        {
            Assert.That(terrace.transform.Find("Walkable hut terrace stairs").GetComponent<SpriteRenderer>().sprite.name,
                Is.EqualTo("CampHutStoneStairV1"));
            yield return ClearLeg(new Vector2(28.15f,29.2f),new Vector2(28.15f,34.55f));
            yield return ClearLeg(new Vector2(28.15f,34.55f),new Vector2(27f,34.25f));
            yield return ClearLeg(new Vector2(27f,34.25f),new Vector2(28.15f,34.55f));
            yield return ClearLeg(new Vector2(28.15f,34.55f),new Vector2(28.15f,29.2f));
        }

        [UnityTest]
        public IEnumerator BothStairMarginsRemainOpenBesideTheWatcher()
        {
            foreach(float x in new[]{25.5f,29f})
            {
                yield return ClearLeg(new Vector2(x,29.2f),new Vector2(x,34.4f));
                yield return ClearLeg(new Vector2(x,34.4f),new Vector2(x,29.2f));
            }
        }

        [UnityTest]
        public IEnumerator FrontRockFacesStopBodiesOutsideTheVisibleStairOpening()
        {
            yield return SolidLeg(new Vector2(24f,29.8f),new Vector2(24f,32.5f),Ledge("West front ledge"));
            yield return SolidLeg(new Vector2(31.5f,29.8f),new Vector2(31.5f,32.5f),Ledge("East front ledge"));
        }

        [UnityTest]
        public IEnumerator SideRockFacesStopCrossingFromBothLevels()
        {
            var west=Ledge("West garden side ledge");var east=Ledge("East garden side ledge");
            yield return SolidLeg(new Vector2(20.5f,36.5f),new Vector2(24.05f,36.5f),west);
            yield return SolidLeg(new Vector2(24.05f,36.5f),new Vector2(22f,36.5f),west);
            yield return SolidLeg(new Vector2(38f,36.5f),new Vector2(34.6f,36.5f),east);
            yield return SolidLeg(new Vector2(34.6f,36.5f),new Vector2(37f,36.5f),east);
        }

        [UnityTest]
        public IEnumerator HouseFrontRoofSidesAndBackRemainWalkableWithoutAnAirWall()
        {
            yield return ClearLeg(new Vector2(24.05f,36.45f),new Vector2(34.6f,36.45f));
            yield return ClearLeg(new Vector2(24.05f,36.45f),new Vector2(24.05f,40.1f));
            yield return ClearLeg(new Vector2(34.6f,36.45f),new Vector2(34.6f,40.1f));
            yield return ClearLeg(new Vector2(24.05f,40.1f),new Vector2(34.6f,40.1f));
            foreach(var point in new[]{new Vector2(24.2f,41.5f),new Vector2(33.7f,42.3f),new Vector2(27,34.25f),new Vector2(27,33)})
                Assert.That(terrace.LedgeColliders.Any(shape=>shape.OverlapPoint(point)),Is.False,"New ledge covers a roof-side walk or source approach: "+point);
        }

        [UnityTest]
        public IEnumerator StableActorsApproachesFoundationsAndSourceTilesAreUnchanged()
        {
            Assert.That(world.GetActor("watcher").position,Is.EqualTo(new Vector3(27,33,0)));
            var hut=world.Interactions.Single(item=>item.Id=="M00_TRAVELER_HUT");
            Assert.That(hut.transform.position,Is.EqualTo(new Vector3(28.55f,36.35f,0)));
            Assert.That(terrace.LedgeColliders.Any(shape=>shape.OverlapPoint(hut.transform.position)),Is.False);
            var foundation=camp.GetComponentsInChildren<PolygonCollider2D>().Single(item=>item.name=="Foundation-M00_TRAVELER_HUT");
            Assert.That(foundation.points[0],Is.EqualTo(new Vector2(24.55f,37.05f)));
            Assert.That(foundation.points.Length,Is.EqualTo(6));
            var collision=camp.Find("Collision").GetComponent<Tilemap>();
            Assert.That(collision.GetTilesBlock(new BoundsInt(23,30,0,14,13,1)).All(tile=>tile==null),Is.True,"Terrace replaced original tile collision rather than adding visible ledge outlines.");
            Assert.That(DesignPackCampTerraces.Attach(camp),Is.SameAs(terrace));
            Assert.That(terrace.GetComponentsInChildren<Collider2D>(true).All(shape=>terrace.LedgeColliders.Any(ledge=>ledge==shape)),Is.True);
            Assert.That(root.GetComponentsInChildren<Tilemap>().Length,Is.EqualTo(50),"The ten authored layers per map were changed by a decorative floor.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator RemovingTheTerraceRemovesOnlyItsNewWallsAndOwnedAssets()
        {
            var foundation=camp.GetComponentsInChildren<PolygonCollider2D>().Single(item=>item.name=="Foundation-M00_TRAVELER_HUT");
            var wallReferences=terrace.LedgeColliders.ToArray();
            var floorMaterial=terrace.transform.Find("Raised grass garden").GetComponent<MeshRenderer>().sharedMaterial;
            var path=terrace.transform.Find("Stone path from the stair to the cottage door").GetComponent<SpriteRenderer>();
            Assert.That(path.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/HutGardenApproachV1")));
            var threshold=world.Interactions.Single(item=>item.Id=="M00_TRAVELER_HUT").transform.position;
            Assert.That(path.bounds.Contains(threshold), Is.True);
            Object.Destroy(terrace.gameObject);yield return null;
            Assert.That(wallReferences.All(shape=>shape==null),Is.True);
            Assert.That(floorMaterial==null,Is.True);
            Assert.That(foundation,Is.Not.Null);
            Assert.That(foundation.points[0],Is.EqualTo(new Vector2(24.55f,37.05f)));
            Assert.That(camp.Find("Coastal camp composition"),Is.Not.Null);
        }

        private PolygonCollider2D Ledge(string name)=>terrace.LedgeColliders.Single(shape=>shape.name==name);
        private void Place(Vector2 point){body.linearVelocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms();}
        private IEnumerator MoveToward(Vector2 target)
        {
            Vector2 direction=(target-body.position).normalized;
            int remaining=Mathf.CeilToInt(Vector2.Distance(body.position,target)/(4.2f*Time.fixedDeltaTime))+5;
            while(remaining-->0&&Vector2.Dot(target-body.position,direction)>.025f)
            {body.linearVelocity=direction*4.2f;yield return new WaitForFixedUpdate();}
            body.linearVelocity=Vector2.zero;
        }
        private IEnumerator ClearLeg(Vector2 from,Vector2 to)
        {
            Place(from);yield return new WaitForFixedUpdate();yield return MoveToward(to);
            Assert.That(Vector2.Distance(body.position,to),Is.LessThan(.15f),"A real foot capsule was blocked: "+from+" -> "+to+", stopped at "+body.position);
        }
        private IEnumerator SolidLeg(Vector2 from,Vector2 to,Collider2D wall)
        {
            Place(from);yield return new WaitForFixedUpdate();yield return MoveToward(to);
            Assert.That(Vector2.Distance(body.position,to),Is.GreaterThan(.2f),"Feet crossed the visible rock face "+wall.name);
            Assert.That(feet.IsTouching(wall),Is.True,"Movement did not actually contact the tested ledge "+wall.name);
        }
    }
}

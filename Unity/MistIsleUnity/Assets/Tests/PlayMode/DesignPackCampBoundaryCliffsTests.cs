using System.Collections;
using System.Linq;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackCampBoundaryCliffsTests
    {
        private GameObject root;
        private Transform camp;
        private CoastalWorldLayout world;
        private Tilemap collision,water;
        private DesignPackCampBoundaryCliffs cliffs;
        private Rigidbody2D body;
        private CapsuleCollider2D feet;
        private PhysicsMaterial2D frictionless;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            root=new GameObject("IsolatedCampBoundaryCliffsTests");
            world=DesignPackWorldBuilder.Build(root.transform,(_,__)=>{});
            camp=root.transform.Find("DesignPackWorld").GetChild(0);
            collision=camp.Find("Collision").GetComponent<Tilemap>();water=camp.Find("Water").GetComponent<Tilemap>();
            cliffs=DesignPackCampBoundaryCliffs.Attach(camp);
            var probe=new GameObject("Actual traveler foot capsule",typeof(Rigidbody2D),typeof(CapsuleCollider2D));probe.transform.SetParent(root.transform,false);
            body=probe.GetComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            feet=probe.GetComponent<CapsuleCollider2D>();feet.direction=CapsuleDirection2D.Horizontal;feet.size=new Vector2(.52f,.34f);feet.offset=new Vector2(0,.17f);
            frictionless=new PhysicsMaterial2D("Boundary feet frictionless") {friction=0,bounciness=0};feet.sharedMaterial=frictionless;
            Physics2D.SyncTransforms();yield return null;
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);yield return null;
            if(frictionless!=null)Object.DestroyImmediate(frictionless);
        }

        [UnityTest]
        public IEnumerator MeshUnionCoversEveryDrySolidBoundaryCellAndBothNorthCornersWithoutSeams()
        {
            var patches=cliffs.SolidPatches;
            int expected=0;
            for(int y=0;y<48;y++)for(int x=0;x<64;x++)
            {
                var cell=new Vector3Int(x,y,0);
                bool solid=(x<3||y>=45||x>=63)&&collision.HasTile(cell)&&!water.HasTile(cell);
                Assert.That(cliffs.CoversCell(cell),Is.EqualTo(solid),"Coverage differs from actual dry collision at "+cell);
                if(!solid)continue;expected++;
                foreach(float dy in new[]{.02f,.5f,.98f})foreach(float dx in new[]{.02f,.5f,.98f})
                    Assert.That(patches.Count(patch=>Contains(patch,new Vector2(x+dx,y+dy))),Is.EqualTo(1),"A gap or duplicate rock surface exists inside "+cell);
            }
            Assert.That(cliffs.CoveredCellCount,Is.EqualTo(expected));
            Assert.That(patches.Sum(patch=>patch.width*patch.height),Is.EqualTo(expected));
            foreach(var cell in new[]{new Vector3Int(0,47,0),new Vector3Int(2,45,0),new Vector3Int(63,47,0),new Vector3Int(62,45,0)})
                Assert.That(cliffs.CoversCell(cell),Is.True,"Open north corner: "+cell);
            Assert.That(cliffs.GetComponentsInChildren<MeshFilter>().Length,Is.EqualTo(patches.Count));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NativeShadowShapesCoverOnlyTheirActualSolidRectanglesAndGenerateRealMeshes()
        {
            var casters=cliffs.GetComponentsInChildren<ShadowCaster2D>();
            Assert.That(casters.Length,Is.EqualTo(cliffs.SolidPatches.Count));
            foreach(var caster in casters)
            {
                Assert.That(caster.castsShadows,Is.True);Assert.That(caster.selfShadows,Is.False);
                Assert.That(caster.shapePath.Length,Is.EqualTo(4));
                Assert.That(caster.mesh,Is.Not.Null);Assert.That(caster.mesh.vertexCount,Is.GreaterThan(0));
                var points=caster.shapePath;
                float left=points.Min(point=>point.x),right=points.Max(point=>point.x),bottom=points.Min(point=>point.y),top=points.Max(point=>point.y);
                for(int y=Mathf.FloorToInt(bottom);y<Mathf.CeilToInt(top);y++)for(int x=Mathf.FloorToInt(left);x<Mathf.CeilToInt(right);x++)
                    Assert.That(cliffs.CoversCell(new Vector3Int(x,y,0)),Is.True,"A native caster spans walkable camp ground.");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BoundaryAddsNoCollisionAndKeepsAuthoredWaterShoreAndTenMapLayersIntact()
        {
            Assert.That(cliffs.GetComponentsInChildren<Collider2D>(true),Is.Empty);
            Assert.That(root.GetComponentsInChildren<Tilemap>().Length,Is.EqualTo(50));
            for(int x=0;x<64;x++)for(int y=0;y<5;y++)Assert.That(cliffs.CoversCell(new Vector3Int(x,y,0)),Is.False);
            foreach(var patch in cliffs.SolidPatches)
                for(int y=patch.yMin;y<patch.yMax;y++)for(int x=patch.xMin;x<patch.xMax;x++)
                    Assert.That(collision.HasTile(new Vector3Int(x,y,0))&&!water.HasTile(new Vector3Int(x,y,0)),Is.True);
            foreach(var rect in DesignPackCatalog.GetMap("M00").Exits.Select(exit=>exit.TriggerRect))
                for(int y=(int)rect.yMin;y<rect.yMax;y++)for(int x=(int)rect.xMin;x<rect.xMax;x++)
                    Assert.That(cliffs.CoversCell(new Vector3Int(x,y,0)),Is.False,"Authored exit was painted shut.");
            Assert.That(DesignPackCampBoundaryCliffs.Attach(camp),Is.SameAs(cliffs));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NorthShelvesUseAuthoredRockAndGrassAndKeepLedgePlantsOffTravelRoutes()
        {
            var face = Resources.Load<Sprite>("Art/MapDesignAdditions/CoastalSlateFaceV1");
            var crest = Resources.Load<Sprite>("Art/DesignPack/Tiles/Coastal/Tile_004");
            var material = cliffs.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.That(material.GetTexture("_FaceTex"), Is.SameAs(face.texture));
            Assert.That(material.GetTexture("_CrestTex"), Is.SameAs(crest.texture));

            var plants = cliffs.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.name == "North cliff ledge plant").ToArray();
            Assert.That(plants.Length, Is.EqualTo(8));
            Assert.That(plants.Select(renderer => renderer.sprite).Distinct().Count(), Is.EqualTo(2));
            foreach (var plant in plants)
            {
                Vector3 foot = camp.InverseTransformPoint(new Vector3(plant.bounds.center.x, plant.bounds.min.y));
                Vector3Int cell = Vector3Int.FloorToInt(foot);
                Assert.That(cell.y, Is.GreaterThanOrEqualTo(45));
                Assert.That(cliffs.CoversCell(cell), Is.True, "A ledge plant stands outside dry boundary rock.");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ActualFeetCanCrossTheOnlyEastExitWithoutAnAirWall()
        {
            Assert.That(world.SetFieldOpen(DesignPackCatalog.GetMap("M00").Exits.Single().Id,true),Is.True,"The story-controlled exit gate must be opened before testing its passage.");
            Physics2D.SyncTransforms();
            Place(new Vector2(59,24));yield return new WaitForFixedUpdate();yield return MoveToward(new Vector2(65,24));
            Assert.That(Vector2.Distance(body.position,new Vector2(65,24)),Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator ExistingSolidNorthWestAndEastFacesStillStopActualFeet()
        {
            var actualWall=collision.GetComponent<CompositeCollider2D>();
            foreach(var leg in new[]{new[]{new Vector2(3.6f,38),new Vector2(1.5f,38)},new[]{new Vector2(32,44),new Vector2(32,46)},new[]{new Vector2(62.5f,35),new Vector2(64,35)}})
            {
                Place(leg[0]);yield return new WaitForFixedUpdate();yield return MoveToward(leg[1]);
                Assert.That(Vector2.Distance(body.position,leg[1]),Is.GreaterThan(.2f));
                Assert.That(feet.IsTouching(actualWall),Is.True,"The probe did not touch the original boundary collider.");
            }
        }

        [UnityTest]
        public IEnumerator SouthwestStoneFootStaysOnTheOriginalWallAndTheSandApproachRemainsOpen()
        {
            float west = cliffs.GetComponentInChildren<MeshRenderer>().sharedMaterial.GetVector("_BandLimits").x;
            var footstones = cliffs.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.name == "Southwest cliff footstone").ToArray();
            Assert.That(footstones, Has.Length.EqualTo(2));
            foreach (var stone in footstones)
            {
                Vector3 foot = camp.InverseTransformPoint(new Vector3(stone.bounds.center.x, stone.bounds.min.y));
                Assert.That(cliffs.CoversCell(Vector3Int.FloorToInt(foot)), Is.True);
                Assert.That(camp.InverseTransformPoint(stone.bounds.max).x, Is.LessThan(west));
            }

            Place(new Vector2(7.7f, 9.65f));
            yield return new WaitForFixedUpdate();
            var sandyEdge = new Vector2(3.6f, 9.65f);
            yield return MoveToward(sandyEdge);
            Assert.That(Vector2.Distance(body.position, sandyEdge), Is.LessThan(.15f), "The old west beach approach should remain open.");
            yield return MoveToward(new Vector2(2.1f, 9.65f));
            Assert.That(body.position.x, Is.InRange(3.2f, 3.5f));
            Assert.That(feet.IsTouching(collision.GetComponent<CompositeCollider2D>()), Is.True);
        }

        [UnityTest]
        public IEnumerator DisablingAndRemovingTheBandRestoresOnlyTheReplacedSpritesAndLeavesTreesAlone()
        {
            var legacy=camp.GetComponentsInChildren<SpriteRenderer>(true).Where(renderer=>renderer.name=="AuthoredCliffFace").ToArray();
            var trees=camp.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer=>renderer.name.StartsWith("Coastal woodland ",System.StringComparison.Ordinal)).ToArray();
            Assert.That(cliffs.SupersededSpriteCount,Is.GreaterThan(5),"Missing superseded boundary rock sprites.");
            Assert.That(trees.Length,Is.GreaterThan(5),"Missing camp woodland canopies.");
            Assert.That(legacy.All(renderer=>!renderer.enabled),Is.True);
            cliffs.gameObject.SetActive(false);
            Assert.That(legacy.All(renderer=>renderer.enabled),Is.True);Assert.That(trees.All(renderer=>renderer.enabled),Is.True);
            cliffs.gameObject.SetActive(true);Assert.That(legacy.All(renderer=>!renderer.enabled),Is.True);
            var meshes=cliffs.GetComponentsInChildren<MeshFilter>().Select(filter=>filter.sharedMesh).ToArray();
            Object.Destroy(cliffs.gameObject);yield return null;
            Assert.That(legacy.All(renderer=>renderer.enabled),Is.True);Assert.That(trees.All(renderer=>renderer.enabled),Is.True);
            Assert.That(meshes.All(mesh=>mesh==null),Is.True);
        }

        private static bool Contains(RectInt rect,Vector2 point)=>point.x>=rect.xMin&&point.x<rect.xMax&&point.y>=rect.yMin&&point.y<rect.yMax;
        private void Place(Vector2 point){body.linearVelocity=Vector2.zero;body.position=point;body.transform.position=point;Physics2D.SyncTransforms();}
        private IEnumerator MoveToward(Vector2 target)
        {
            Vector2 direction=(target-body.position).normalized;
            int remaining=Mathf.CeilToInt(Vector2.Distance(body.position,target)/(4.2f*Time.fixedDeltaTime))+5;
            while(remaining-->0&&Vector2.Dot(target-body.position,direction)>.025f)
            {body.linearVelocity=direction*4.2f;yield return new WaitForFixedUpdate();}
            body.linearVelocity=Vector2.zero;
        }
    }
}

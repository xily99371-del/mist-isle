using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackFoundationTests
    {
        private GameObject root;
        private CoastalWorldLayout layout;
        private Rigidbody2D body;
        private CapsuleCollider2D feet;
        private PhysicsMaterial2D material;
        private string saveDirectory;
        private readonly Dictionary<Camera, bool> previousCameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> previousListeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCameras.Clear(); previousListeners.Clear();
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) previousCameras.Add(camera, camera.enabled);
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) previousListeners.Add(listener, listener.enabled);
            root = new GameObject("DesignPackFoundationTests");
            layout = DesignPackWorldBuilder.Build(root.transform, (_, __) => { });
            var probe = new GameObject("ActualTravelerFootprintProbe", typeof(Rigidbody2D), typeof(CapsuleCollider2D));
            probe.transform.SetParent(root.transform, false);
            body = probe.GetComponent<Rigidbody2D>(); body.gravityScale = 0f; body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            feet = probe.GetComponent<CapsuleCollider2D>(); feet.direction = CapsuleDirection2D.Horizontal;
            feet.size = new Vector2(.52f, .34f); feet.offset = new Vector2(0f, .17f);
            material = new PhysicsMaterial2D("FrictionlessFoundationProbe") { friction = 0f, bounciness = 0f }; feet.sharedMaterial = material;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!previousCameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
            yield return null;
            foreach (var pair in previousCameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in previousListeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            if (material != null) Object.DestroyImmediate(material);
            if (saveDirectory != null && Directory.Exists(saveDirectory))
            {
                string parent = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string full = Path.GetFullPath(saveDirectory);
                if (!full.StartsWith(parent, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(full).StartsWith("MistIsle-FoundationSort-", StringComparison.Ordinal))
                    throw new InvalidOperationException("Refusing to remove an unverified test save directory.");
                Directory.Delete(full, true);
            }
            saveDirectory = null;
        }

        [UnityTest]
        public IEnumerator TheCompanionCenterPavilionAndNurseryHaveActualWalkingRoutesAndFootprints()
        {
            var courtyard = root.GetComponentsInChildren<Transform>().Single(value => value.name == "Courtyard — 海岸伙伴中心");
            var origin = (Vector2)courtyard.position;
            yield return ClearLeg(origin + new Vector2(16f, 2.57f), origin + new Vector2(16f, 15.11f));
            yield return ClearLeg(origin + new Vector2(16f, 12.6f), origin + new Vector2(23.33f, 12.6f));
            yield return ClearLeg(origin + new Vector2(16f, 12.6f), origin + new Vector2(8.5f, 12.6f));
            yield return ClearLeg(origin + new Vector2(16f, 2.85f), origin + new Vector2(24.3f, 2.85f));
            Collider2D ledge = courtyard.Find("Courtyard foundations/Foundation-West terrace").GetComponent<Collider2D>();
            Collider2D trough = courtyard.Find("Courtyard foundations/Foundation-Nursery trough legs 1").GetComponent<Collider2D>();
            yield return SolidLeg(origin + new Vector2(11.8f, 9.04f), origin + new Vector2(11.8f, 11.25f), ledge);
            yield return SolidLeg(origin + new Vector2(24.3f, 2.85f), origin + new Vector2(24.3f, 4.45f), trough);
        }

        [UnityTest]
        public IEnumerator TheWestLookoutHasAContinuousStairRouteAndSolidCliffFaces()
        {
            var terrace = root.GetComponentsInChildren<Transform>().Single(value => value.name == "Northwest lookout terrace");
            var art = terrace.Find("M00_WEST_LOOKOUT_Art").GetComponent<SpriteRenderer>();
            Assert.That(art.sprite.name, Is.EqualTo("CampNorthwestLookoutV1"));
            var path = new[] {
                new Vector2(20.72f, 30.72f), new Vector2(20.58f, 31.68f), new Vector2(19.82f, 32.86f),
                new Vector2(19.16f, 34.35f), new Vector2(18.49f, 36.05f), new Vector2(18.19f, 37.06f),
                new Vector2(17.32f, 37.98f), new Vector2(16.31f, 39.05f)
            };
            Place(path[0]);
            yield return new WaitForFixedUpdate();
            foreach (var step in path.Skip(1))
            {
                yield return MoveToward(step);
                Assert.That(Vector2.Distance(body.position, step), Is.LessThan(.15f), "Stair was blocked at " + body.position);
            }

            var cliff = terrace.Find("Foundation-West lookout rock face").GetComponent<PolygonCollider2D>();
            yield return SolidLeg(new Vector2(13.85f, 31.2f), new Vector2(13.85f, 34.4f), cliff);
            var rail = terrace.GetComponentsInChildren<BoxCollider2D>().Single(value => value.transform.localPosition.x > 15f && value.transform.localPosition.x < 17f);
            yield return SolidLeg(new Vector2(15.3f, 39.05f), new Vector2(15.3f, 41.75f), rail);
        }

        [UnityTest]
        public IEnumerator TheSurveyedSupplyApproachPassesWestOfTheSampleCrate()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            Vector2 turn = origin + new Vector2(57f, 20.25f);
            Vector2 post = layout.Interactions.Single(target => target.Id == "M01_LEEWARD_SUPPLY_POST").transform.position;
            yield return ClearLeg(origin + new Vector2(57f, 23f), turn);
            yield return MoveToward(post);
            Assert.That(Vector2.Distance(body.position, post), Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator TheShopCounterBlocksBodiesButAllFourAwningSidesStayWalkable()
        {
            var polygon = Foundation("M00_SUPPLY_SHOP");
            Assert.That(polygon.points.Length, Is.GreaterThan(4), "The coarse map zone was reused as an exact footprint.");
            yield return ClearLeg(new Vector2(12.5f,26.35f),new Vector2(20.5f,26.35f));
            yield return ClearLeg(new Vector2(12.5f,26.35f),new Vector2(12.5f,29.7f));
            yield return ClearLeg(new Vector2(20.5f,26.35f),new Vector2(20.5f,29.7f));
            yield return ClearLeg(new Vector2(12.5f,29.7f),new Vector2(20.5f,29.7f));
            foreach (var point in new[] {new Vector2(14f,27.5f),new Vector2(16.5f,28.2f),new Vector2(19.3f,28.2f)})
                yield return SolidLeg(new Vector2(point.x,25.8f),point,polygon);
            Assert.That(polygon.OverlapPoint(new Vector2(16.5f,34f)), Is.False, "Transparent space above the shop is still a solid wall.");
        }

        [UnityTest]
        public IEnumerator TheHouseKeepsFrontStepsAndBothRoofSidesOpenWhileItsWallsRemainSolid()
        {
            var polygon = Foundation("M00_TRAVELER_HUT");
            Assert.That(polygon.points.Length, Is.GreaterThan(4));
            yield return ClearLeg(new Vector2(24.05f,36.45f),new Vector2(34.6f,36.45f));
            yield return ClearLeg(new Vector2(24.05f,36.45f),new Vector2(24.05f,40.1f));
            yield return ClearLeg(new Vector2(34.6f,36.45f),new Vector2(34.6f,40.1f));
            yield return ClearLeg(new Vector2(24.05f,40.1f),new Vector2(34.6f,40.1f));
            var house = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "M00_TRAVELER_HUT_Art");
            Assert.That(house.sortingOrder, Is.GreaterThan(Mathf.RoundToInt(-body.position.y * 100f)), "The roof must occlude a traveler behind the house.");
            foreach (var point in new[] {new Vector2(26.2f,37.5f),new Vector2(29f,38f),new Vector2(31.5f,37.6f)})
            {
                yield return SolidLeg(new Vector2(point.x,36f),point,polygon);
                Assert.That(house.sortingOrder, Is.LessThan(Mathf.RoundToInt(-body.position.y * 100f)), "The house apron hides a traveler physically stopped at its front wall.");
            }
            Assert.That(polygon.OverlapPoint(new Vector2(24.2f,41.5f)), Is.False);
            Assert.That(polygon.OverlapPoint(new Vector2(33.7f,42.3f)), Is.False);
        }

        [UnityTest]
        public IEnumerator TheWoodenStorageShedKeepsItsFrontStepsAndRoofSidesClearButBlocksItsBase()
        {
            var polygon = Foundation("M00_STORAGE");
            Assert.That(polygon.points.Length, Is.GreaterThan(4));
            yield return ClearLeg(new Vector2(46.5f,34.45f),new Vector2(55.3f,34.45f));
            yield return ClearLeg(new Vector2(46.5f,34.45f),new Vector2(46.5f,38.5f));
            yield return ClearLeg(new Vector2(55.3f,34.45f),new Vector2(55.3f,38.5f));
            yield return ClearLeg(new Vector2(46.5f,38.5f),new Vector2(55.3f,38.5f));
            yield return ClearLeg(new Vector2(49.5f,33.8f),new Vector2(49.5f,34.45f));
            yield return SolidLeg(new Vector2(47.6f,34.3f),new Vector2(47.6f,35.9f),polygon);
            yield return SolidLeg(new Vector2(51.2f,38.8f),new Vector2(51.2f,37.4f),polygon);
            yield return SolidLeg(new Vector2(55.4f,36.7f),new Vector2(54f,36.7f),polygon);
            Assert.That(polygon.OverlapPoint(new Vector2(51f,41.7f)), Is.False);
            var visual = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "M00_STORAGE_Art");
            Assert.That(visual.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/StorageShedV1")), "Storage still uses the provisional tent.");
        }

        [UnityTest]
        public IEnumerator GuideDeskAndPostsBlockBodiesWithoutMakingTheCanopyAnAirWall()
        {
            var polygon = Foundation("M00_SHIGUANG_STATION");
            yield return ClearLeg(new Vector2(42.2f,30.9f),new Vector2(47.8f,30.9f));
            // The garden's real fence ends at x42.6/y33.25, beside the west canopy.
            // Walk to that fence rather than expecting to pass through its timber.
            yield return ClearLeg(new Vector2(42.2f,30.9f),new Vector2(42.2f,32.3f));
            yield return ClearLeg(new Vector2(47.8f,30.9f),new Vector2(47.8f,33.5f));
            yield return ClearLeg(new Vector2(42.2f,33.5f),new Vector2(47.8f,33.5f));
            yield return SolidLeg(new Vector2(45f,30.9f),new Vector2(45f,32f),polygon);
            Assert.That(polygon.OverlapPoint(new Vector2(45f,35f)), Is.False, "The canvas roof became a full-height air wall.");
            var visual = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "M00_SHIGUANG_STATION_Art");
            Assert.That(visual.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/GuideStationV1")));
        }

        [UnityTest]
        public IEnumerator TidewindBridgeCrossesItsStreamAndWaterOnBothSidesRemainsSolid()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            var grid = root.transform.Find("DesignPackWorld/M01 — " + DesignPackCatalog.GetMap("M01").Name);
            var water = grid.Find("Water").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var collision = grid.Find("Collision").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var atmosphere = grid.GetComponentInChildren<DesignPackAtmosphere>();
            Assert.That(atmosphere.HasAnimatedWater, Is.True);
            Assert.That(atmosphere.FoamSegmentCount, Is.Zero, "Tile-edge foam overlays the continuous creek.");
            foreach (var point in new[] {new Vector3Int(35,24,0),new Vector3Int(34,38,0)})
            {
                Assert.That(water.HasTile(point), Is.True, "The bridge no longer connects visible banks.");
                Assert.That(collision.HasTile(point), Is.True, "Stream is only a decorative surface.");
            }
            var span = new Vector3Int(38,29,0);
            Assert.That(water.HasTile(span), Is.True, "Crossing visually drains the creek under the planks.");
            Assert.That(collision.HasTile(span), Is.False, "The deck has no walking surface.");
            var shallow = new Vector3Int(29,17,0);
            Assert.That(water.HasTile(shallow), Is.True);
            Assert.That(collision.HasTile(shallow), Is.False, "The shallow bank is dry or impassable.");
            yield return ClearLeg(origin + new Vector2(34f,29.35f), origin + new Vector2(42f,29.35f));
            yield return SolidLeg(origin + new Vector2(31f,33.4f), origin + new Vector2(37f,33.4f), collision.GetComponent<CompositeCollider2D>());
            yield return ClearLeg(origin + new Vector2(61f,38.15f), origin + new Vector2(61f,43.2f));
        }

        [UnityTest]
        public IEnumerator TheLandingsAndWadingShelvesCarryTheTravelerButTheOpenSeaDoesNot()
        {
            var camp = root.transform.Find("DesignPackWorld").GetChild(0);
            var water = camp.Find("Water").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var deck = camp.Find("Objects").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var collision = camp.Find("Collision").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var sea = collision.GetComponent<CompositeCollider2D>();
            foreach (var cell in new[] { new Vector3Int(9,5,0), new Vector3Int(10,8,0), new Vector3Int(13,3,0) })
            {
                Assert.That(water.HasTile(cell), Is.True, "The dock drained the sea at " + cell);
                Assert.That(deck.HasTile(cell), Is.True, "Missing timber above " + cell);
                Assert.That(collision.HasTile(cell), Is.False);
            }
            var grounding = camp.GetComponentInChildren<DesignPackGrounding>();
            Assert.That(grounding.ReceivesShadowAt(new Vector2(9f, 5f)), Is.True);
            Assert.That(grounding.ReceivesShadowAt(new Vector2(17.5f, 10.5f)), Is.False);
            foreach (var cell in new[] { new Vector3Int(17,10,0), new Vector3Int(52,5,0) })
            {
                Assert.That(water.HasTile(cell), Is.True, "A wading shelf is drawn dry.");
                Assert.That(deck.HasTile(cell), Is.False, "A wading shelf gained a second dock.");
                Assert.That(collision.HasTile(cell), Is.False);
            }
            yield return ClearLeg(new Vector2(9,5), new Vector2(10.65f,5.45f));
            yield return ClearLeg(new Vector2(10.65f,5.45f), new Vector2(10.65f,10.65f));
            yield return ClearLeg(new Vector2(13.5f,5.45f), new Vector2(13.5f,3.35f));
            yield return SolidLeg(new Vector2(13.5f,3.35f), new Vector2(13.5f,2f), sea);
            yield return ClearLeg(new Vector2(17.5f,11.65f), new Vector2(17.5f,9.65f));
            yield return SolidLeg(new Vector2(17.5f,9.65f), new Vector2(17.5f,8.1f), sea);
            yield return ClearLeg(new Vector2(52.5f,7.4f), new Vector2(52.5f,5.5f));
            yield return SolidLeg(new Vector2(52.5f,5.5f), new Vector2(52.5f,4.2f), sea);
        }

        [UnityTest]
        public IEnumerator LighthouseWestAscentAndUnlockedEasternDescentCarryTheTraveler()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M04").Origin;
            var stage = root.GetComponentInChildren<DesignPackLighthouseScene>();
            var wall = stage.transform.Find("Collapsed eastern return flight").GetComponent<Collider2D>();
            yield return ClearLeg(origin + new Vector2(22.05f, 27.1f), origin + new Vector2(22.05f, 32.2f));
            yield return ClearLeg(origin + new Vector2(20.23f, 38.2f), origin + new Vector2(20.23f, 41.85f));
            yield return SolidLeg(origin + new Vector2(58.5f, 51.45f), origin + new Vector2(58.5f, 46f), wall);

            Assert.That(layout.SetFieldOpen("M04_FINAL_THRESHOLD", true), Is.True);
            Assert.That(layout.SetFieldOpen("M04_RETURN_STAIRS", true), Is.True);
            var route = new[] { new Vector2(40, 59), new Vector2(40, 56), new Vector2(45, 55),
                new Vector2(53, 53.65f), new Vector2(58.5f, 51), new Vector2(58.5f, 46),
                new Vector2(57, 39), new Vector2(52, 34), new Vector2(52, 29), new Vector2(48, 23),
                new Vector2(43, 19), new Vector2(38, 16), new Vector2(39, 12), new Vector2(39, 3.16f) };
            Place(origin + route[0]);
            yield return new WaitForFixedUpdate();
            foreach (var end in route.Skip(1))
            {
                yield return MoveToward(origin + end);
                Assert.That(Vector2.Distance(body.position, origin + end), Is.LessThan(.16f), "Return route stopped before " + end);
            }
        }

        [UnityTest]
        public IEnumerator WalkableFloorArtStaysBelowTheActualTravelerAtTheAuthoredDockSpawn()
        {
            Object.Destroy(root); yield return null;
            foreach (var pair in previousCameras) if (pair.Key != null) pair.Key.enabled = false;
            foreach (var pair in previousListeners) if (pair.Key != null) pair.Key.enabled = false;
            root = new GameObject("FoundationSortActualSession");
            var session = root.AddComponent<GameSession>();
            saveDirectory = Path.Combine(Path.GetTempPath(), "MistIsle-FoundationSort-" + Guid.NewGuid().ToString("N"));
            session.SaveDirectoryOverride = saveDirectory;
            yield return null; session.NewJourney(); yield return null;
            Assert.That((Vector2)session.PlayerTransform.position, Is.EqualTo(new Vector2(9f,5f)));
            var traveler = session.PlayerTransform.GetComponentInChildren<SpriteRenderer>();
            foreach (string name in new[] { "M00_SPAWN_DOCK_Art", "M01_BRIDGE_Art" })
            {
                var floor = root.GetComponentsInChildren<SpriteRenderer>().Single(renderer => renderer.name == name);
                Assert.That(floor.sortingOrder, Is.LessThan(traveler.sortingOrder), name + " is drawn in front of the spawned traveler.");
                Assert.That(floor.sortingOrder, Is.GreaterThan(-31500), name + " disappeared under its terrain tilemaps.");
            }
            var dock = root.GetComponentsInChildren<SpriteRenderer>().Single(renderer => renderer.name == "M00_SPAWN_DOCK_Art");
            var bridge = root.GetComponentsInChildren<SpriteRenderer>().Single(renderer => renderer.name == "M01_BRIDGE_Art");
            Assert.That(Resources.Load<Sprite>("Art/MapDesignAdditions/Dock"), Is.Not.Null, "The standalone approved dock was not imported.");
            Assert.That(dock.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/Dock")), "The spawn dock silently fell back to the old rope-platform image.");
            Assert.That(bridge.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/TidewindFootbridgeV1")));
            var timberDeck = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "M01_LOOKOUT_Art");
            Assert.That(timberDeck.sprite.name, Is.EqualTo("TidewindLookoutDeckV1"));
            Assert.That(timberDeck.sortingOrder, Is.InRange(-31499, traveler.sortingOrder - 1));
            Assert.That(timberDeck.bounds.size.x, Is.EqualTo(8f).Within(.01f));
            var lookout = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "Round stone waterfall overlook");
            Assert.That(lookout.sortingOrder, Is.LessThan(traveler.sortingOrder), "The new stone lookout is in front of the traveler.");
            Assert.That(lookout.bounds.size.x, Is.InRange(7.3f,8f), "The supplied eight-tile lookout lost its walking surface.");
        }

        private PolygonCollider2D Foundation(string id)
            => root.GetComponentsInChildren<PolygonCollider2D>().Single(value => value.name == "Foundation-" + id);
        private void Place(Vector2 point)
        { body.linearVelocity = Vector2.zero; body.position = point; body.transform.position = point; Physics2D.SyncTransforms(); }
        private IEnumerator MoveToward(Vector2 target)
        {
            Vector2 direction = (target - body.position).normalized;
            int steps = Mathf.CeilToInt(Vector2.Distance(body.position,target) / (4.2f * Time.fixedDeltaTime)) + 5;
            for (int i = 0; i < steps && Vector2.Dot(target - body.position,direction) > .025f; i++)
            { body.linearVelocity = direction * 4.2f; yield return new WaitForFixedUpdate(); }
            body.linearVelocity = Vector2.zero;
        }
        private IEnumerator ClearLeg(Vector2 start, Vector2 end)
        {
            Place(start); yield return new WaitForFixedUpdate();
            yield return MoveToward(end);
            Assert.That(Vector2.Distance(body.position,end), Is.LessThan(.15f), "An air wall stopped a real traveler body: " + start + " -> " + end + ", stopped at " + body.position);
        }
        private IEnumerator SolidLeg(Vector2 start, Vector2 target, Collider2D wall)
        {
            Place(start); yield return new WaitForFixedUpdate();
            yield return MoveToward(target);
            Assert.That(Vector2.Distance(body.position,target), Is.GreaterThan(.2f), "The traveler passed through " + wall.name);
            Assert.That(feet.IsTouching(wall), Is.True, "The tested movement did not actually contact " + wall.name);
        }
    }
}

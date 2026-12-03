using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Player;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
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
            var sensor = body.gameObject.AddComponent<PlayerInteractionSensor>();
            sensor.Configure(LayerMask.GetMask("Interactable"), 1.8f);
            var plot = layout.Interactions.Single(target => target.Id == "M00_CENTER_PLOT_A");
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(plot), "The original south approach must still use the first plot.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            yield return ClearLeg(origin + new Vector2(16f, 5.59f), origin + new Vector2(20.03f, 5.59f));
            yield return MoveToward(origin + new Vector2(23.39f, 5.13f));
            Assert.That(Vector2.Distance(body.position, origin + new Vector2(23.39f, 5.13f)), Is.LessThan(.15f));
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(plot), "The paved north approach must activate that same plot without reaching through the trough.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            yield return ClearLeg(origin + new Vector2(16f, 13.45f), origin + new Vector2(16f, 9.3f));
            yield return MoveToward(origin + new Vector2(19.25f, 8.8f));
            yield return MoveToward(origin + new Vector2(23.9f, 8.46f));
            Assert.That(Vector2.Distance(body.position, origin + new Vector2(23.9f, 8.46f)), Is.LessThan(.15f));
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M00_CENTER_PLOT_C")));
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            yield return ClearLeg(origin + new Vector2(24.3f, 5.61f), origin + new Vector2(27.15f, 5.89f));
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M00_CENTER_PLOT_B")));
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            var deskFoot = origin + new Vector2(9.559814f, 4.857999f);
            yield return ClearLeg(origin + new Vector2(12.1f, deskFoot.y), deskFoot);
            Assert.That(PlayerFootprintSafety.IsClear(feet, deskFoot, layout.GetBounds("camp-companion-center")), Is.True,
                "A save beside the storage desk should keep its real interaction footpoint.");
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
        public IEnumerator TheLeewardCacheAndDewStayReachableAroundTheClosedCrystalStair()
        {
            const string shortcut = "M01_ROCK_SHORTCUT";
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            Vector2 Point(float x, float y) => origin + new Vector2(x, y);
            var gate = root.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "FieldBarrier-" + shortcut);
            var rubble = gate.GetComponentInChildren<SpriteRenderer>();
            Assert.That(rubble.sprite.name, Is.EqualTo("TidewindCrystalStairRubbleV1"));
            Assert.That(rubble.bounds.min.x, Is.EqualTo(gate.bounds.min.x).Within(.01f));
            Assert.That(rubble.bounds.max.x, Is.EqualTo(gate.bounds.max.x).Within(.01f));
            Assert.That(rubble.bounds.min.y, Is.EqualTo(Point(68.5f, 23.61f).y).Within(.01f));
            Vector2 upperStair = Point(68.48f, 25.76f);
            Vector2 lowerStair = Point(68.48f, 22.45f);

            Assert.That(layout.IsFieldOpen(shortcut), Is.False);
            yield return SolidLeg(upperStair, lowerStair, gate);
            Place(Point(56f, 28f));
            yield return new WaitForFixedUpdate();
            Vector2[] lowerTrail = {
                Point(57f, 23f), Point(57f, 20.25f), Point(58.55f, 20.25f), Point(60.16f, 19.55f),
                Point(61.47f, 18.44f), Point(62.45f, 16.45f), Point(63.60f, 16.88f), Point(64.30f, 18.53f),
                Point(67.89f, 18.87f), Point(67.89f, 20.13f), Point(73.02f, 20.13f), Point(76.46f, 20.13f),
                Point(76.46f, 26.17f), Point(76.46f, 27.94f)
            };
            foreach (Vector2 target in lowerTrail)
            {
                yield return MoveToward(target);
                Assert.That(Vector2.Distance(body.position, target), Is.LessThan(.15f), "The lower trail was blocked at " + body.position);
            }
            Assert.That((Vector2)layout.Interactions.Single(target => target.Id == "M01_LEEWARD_DEW").transform.position,
                Is.EqualTo(Point(62.45f, 16.45f)));
            Assert.That(PlayerFootprintSafety.IsClear(feet, Point(67.89f, 18.87f), layout.GetBounds("coast-0")), Is.True,
                "The old native chest approach must still be a lawful save position.");

            Assert.That(layout.SetFieldOpen(shortcut, true), Is.True);
            Assert.That(rubble.gameObject.activeInHierarchy, Is.False);
            var rails = root.GetComponentsInChildren<EdgeCollider2D>();
            var westRail = rails.Single(edge => edge.name == "Foundation-West stone-stair retaining cheek");
            var eastRail = rails.Single(edge => edge.name == "Foundation-East stone-stair retaining cheek");
            Vector2 midStair = Point(68.44f, 23.63f);
            // Project each actual stop back to the sampled tread as the capsule slides along the sloping rail.
            yield return SolidLeg(midStair, Point(66.50f, 23.63f), westRail);
            float westX = body.position.x - origin.x - .37f * (body.position.y - midStair.y);
            Assert.That(westX, Is.EqualTo(67.80f).Within(.12f), "The traveler's feet should stop inside the west stone rail.");
            yield return SolidLeg(midStair, Point(70.50f, 23.63f), eastRail);
            float eastX = body.position.x - origin.x - .32f * (body.position.y - midStair.y);
            Assert.That(eastX, Is.EqualTo(69.16f).Within(.12f), "The traveler's feet should stop inside the east stone rail.");
            yield return ClearLeg(upperStair, lowerStair);
            yield return ClearLeg(lowerStair, upperStair);
            yield return ClearLeg(lowerStair, Point(68.48f, 21.19f));
            yield return MoveToward(Point(69.74f, 21.19f));
            Assert.That(Vector2.Distance(body.position, Point(69.74f, 21.19f)), Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator TheHarborUnloadingShelterHasSolidPosedPostsAndAnOpenMarketApproach()
        {
            var foundations = root.GetComponentsInChildren<BoxCollider2D>();
            var front = foundations.Single(value => value.name == "Foundation-Front post under the unloading awning");
            var east = foundations.Single(value => value.name == "Foundation-East post under the unloading awning");
            yield return SolidLeg(new Vector2(11.90f, 16.95f), new Vector2(11.90f, 17.71f), front);
            yield return SolidLeg(new Vector2(12.93f, 19.01f), new Vector2(12.93f, 18.18f), east);
            yield return ClearLeg(new Vector2(15.54f, 16.4f), new Vector2(15.9f, 20f));
        }

        [UnityTest]
        public IEnumerator HarborDeliveryCratesBlockTheirVisibleBasesAndLeaveTheWalkingRouteOpen()
        {
            var props = root.GetComponentsInChildren<SpriteRenderer>();
            var boxes = root.GetComponentsInChildren<BoxCollider2D>();
            foreach (string name in new[] { "Lower harbor delivery crate", "Upper harbor delivery crate" })
            {
                var crate = props.Single(renderer => renderer.name == name);
                var box = boxes.Single(collider => collider.name == "Foundation-" + name);
                Assert.That(box.bounds.min.y, Is.EqualTo(crate.bounds.min.y).Within(.02f));
                Vector2 bottom = new Vector2(crate.bounds.center.x, crate.bounds.min.y);
                yield return SolidLeg(bottom - Vector2.up * .78f, bottom + Vector2.up * .21f, box);
            }

            yield return ClearLeg(new Vector2(12.3f, 11.15f), new Vector2(14.9f, 13.6f));
            var bend = new Vector2(15.5f, 16.4f);
            yield return MoveToward(bend);
            Assert.That(Vector2.Distance(body.position, bend), Is.LessThan(.15f));
        }

        [UnityTest]
        public IEnumerator TheEasternRuinsGatewayKeepsTheMainArchAndRoadOpenButTheBrokenSillSolid()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            var sill = root.GetComponentsInChildren<BoxCollider2D>()
                .Single(value => value.name == "Foundation-Eastern ruins Sill below the small arch");
            yield return SolidLeg(origin + new Vector2(77.72f, 28.43f), origin + new Vector2(77.72f, 29.74f), sill);
            yield return ClearLeg(origin + new Vector2(74.52f, 28.42f), origin + new Vector2(74.52f, 31.0f));
            yield return ClearLeg(origin + new Vector2(74.52f, 28.05f), origin + new Vector2(78.8f, 28.05f));
        }

        [UnityTest]
        public IEnumerator TheTidewindLookoutStairsKeepTheirOpenTreadsAndSolidStoneCheeks()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            var edges = root.GetComponentsInChildren<EdgeCollider2D>();
            var lowerWest = edges.Single(edge => edge.name == "Foundation-Lookout west lower stair cheek");
            var deckEast = edges.Single(edge => edge.name == "Foundation-Lookout east deck stair cheek");
            yield return ClearLeg(origin + new Vector2(61f, 35.97f), origin + new Vector2(61f, 43f));
            yield return SolidLeg(origin + new Vector2(61f, 37.10f), origin + new Vector2(58.91f, 37.10f), lowerWest);
            yield return SolidLeg(origin + new Vector2(61f, 39.65f), origin + new Vector2(62.86f, 39.65f), deckEast);
        }

        [UnityTest]
        public IEnumerator TheEastLookoutLoopWalksBothWaysToTheRuinsRoadAndKeepsSolidStairEdges()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            Vector2[] checkpoints = {
                new Vector2(61f,36f), new Vector2(63.35f,36.12f), new Vector2(66.4f,38.05f),
                new Vector2(67.52f,39.55f), new Vector2(68.16f,41.60f), new Vector2(69f,42f),
                new Vector2(72.65f,42.14f), new Vector2(76f,42f), new Vector2(75.72f,38.9f),
                new Vector2(74.18f,35.65f), new Vector2(71.1f,33.65f), new Vector2(70.3f,29.05f)
            };
            Place(origin + checkpoints[0]);
            yield return new WaitForFixedUpdate();
            foreach (var point in checkpoints.Skip(1).Concat(checkpoints.Reverse().Skip(1)))
            {
                yield return MoveToward(origin + point);
                Assert.That(Vector2.Distance(body.position, origin + point), Is.LessThan(.15f),
                    "The east lookout loop stopped before " + point + " at " + (body.position - origin));
            }

            var edges = root.GetComponentsInChildren<EdgeCollider2D>();
            var west = edges.Single(edge => edge.name == "Foundation-Lookout east trail west stair cheek");
            var east = edges.Single(edge => edge.name == "Foundation-Lookout east trail east stair cheek");
            Vector2 mid = origin + new Vector2(67.52f, 39.55f);
            yield return SolidLeg(mid, origin + new Vector2(65.9f, 39.55f), west);
            yield return SolidLeg(mid, origin + new Vector2(69.1f, 39.55f), east);
        }

        [UnityTest]
        public IEnumerator TheWaterfallClimbKeepsItsOriginalTurnAndBlocksSideEntryThroughStone()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            var edges = root.GetComponentsInChildren<EdgeCollider2D>();
            var west = edges.Single(edge => edge.name == "Foundation-Waterfall climb west stair cheek");
            var east = edges.Single(edge => edge.name == "Foundation-Waterfall climb east stair cheek");
            yield return ClearLeg(origin + new Vector2(17f, 50f), origin + new Vector2(18f, 54f));
            yield return MoveToward(origin + new Vector2(21f, 56f));
            Assert.That(Vector2.Distance(body.position, origin + new Vector2(21f, 56f)), Is.LessThan(.15f));
            yield return SolidLeg(origin + new Vector2(17.54f, 52.13f), origin + new Vector2(16.35f, 52.13f), west);
            yield return SolidLeg(origin + new Vector2(17.54f, 52.13f), origin + new Vector2(18.87f, 52.13f), east);
        }

        [UnityTest]
        public IEnumerator TheForestSealGateSortsAtItsFeetAndKeepsTheOpenedArchWalkable()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            var gate = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "Forest seal gate stone frame");
            var shutter = root.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "FieldBarrier-M02_SEAL_GATE");
            var traveler = body.gameObject.AddComponent<SpriteRenderer>();
            body.gameObject.AddComponent<TravelerPresentation>();
            Vector2 front = origin + new Vector2(81f, 60.2f);
            Vector2 north = origin + new Vector2(81f, 67f);

            Place(front);
            yield return null;
            Assert.That(gate.sortingOrder, Is.LessThan(traveler.sortingOrder));
            yield return SolidLeg(front, origin + new Vector2(81f, 62f), shutter);

            Assert.That(layout.SetFieldOpen("M02_SEAL_GATE", true), Is.True);
            yield return ClearLeg(front, north);
            yield return null;
            Assert.That(gate.sortingOrder, Is.GreaterThan(traveler.sortingOrder),
                "The gate's stone lintel must draw over a traveler behind the arch.");
        }

        [UnityTest]
        public IEnumerator TheShopCounterBlocksBodiesButAllFourAwningSidesStayWalkable()
        {
            var polygon = Foundation("M00_SUPPLY_SHOP");
            Assert.That(polygon.points.Length, Is.GreaterThan(4), "The coarse map zone was reused as an exact footprint.");
            var canopy = root.GetComponentsInChildren<SpriteRenderer>().Single(item => item.name == "M00_SUPPLY_SHOP_Art");
            Assert.That(canopy.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/HarborMarketHallV2")));
            Assert.That(canopy.bounds.size.y, Is.GreaterThan(7.4f));
            var deck = root.GetComponentsInChildren<SpriteRenderer>().Single(item => item.name == "Walkable timber market deck and south ramp");
            Assert.That(deck.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/HarborMarketDeckV1")));
            Assert.That(deck.sortingOrder, Is.LessThan(canopy.sortingOrder));
            var wall = Foundation("Southeast market deck retaining wall");
            yield return SolidLeg(new Vector2(18.5f,22f), new Vector2(18.5f,24.7f), wall);
            yield return ClearLeg(new Vector2(14.6f,21.9f), new Vector2(14.6f,26.35f));
            yield return ClearLeg(new Vector2(20.35f,26.35f), new Vector2(20.35f,27.9f));
            yield return ClearLeg(new Vector2(22.5f,27.9f), new Vector2(20.35f,27.9f));
            yield return ClearLeg(new Vector2(12.5f,26.35f),new Vector2(20.5f,26.35f));
            yield return ClearLeg(new Vector2(12.5f,26.35f),new Vector2(12.5f,29.7f));
            yield return ClearLeg(new Vector2(20.5f,26.35f),new Vector2(20.5f,29.7f));
            yield return ClearLeg(new Vector2(12.5f,29.7f),new Vector2(20.5f,29.7f));
            foreach (var point in new[] {new Vector2(14f,27.5f),new Vector2(16.5f,28.2f),new Vector2(19.3f,28.2f)})
                yield return SolidLeg(new Vector2(point.x,25.8f),point,polygon);
            Assert.That(polygon.OverlapPoint(new Vector2(16.5f,34f)), Is.False, "Transparent space above the shop is still a solid wall.");

            var oldSaveFoot = new Vector2(15.15f, 25.18f);
            var approach = new[] { new Vector2(10.45f, 9.65f), new Vector2(12.3f, 11.15f), new Vector2(14.9f, 13.6f),
                new Vector2(15.5f, 16.4f), new Vector2(15.9f, 20f), oldSaveFoot };
            Rect camp = layout.GetBounds("camp-0");
            for (int i = 1; i < approach.Length; i++)
                for (int sample = 0; sample <= 10; sample++)
                {
                    Vector2 point = Vector2.Lerp(approach[i - 1], approach[i], sample / 10f);
                    Assert.That(PlayerFootprintSafety.IsClear(feet, point, camp), Is.True,
                        "A new market structure blocked the dry approach at " + point);
                }
            yield return ClearLeg(new Vector2(15.9f, 20f), oldSaveFoot);
            var sensor = body.gameObject.AddComponent<PlayerInteractionSensor>();
            sensor.Configure(LayerMask.GetMask("Interactable"), 1.8f);
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M00_SUPPLY_SHOP")));
            Assert.That(sensor.TryInteractCurrent(), Is.True);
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
            yield return ClearLeg(new Vector2(45f, 29.05f), new Vector2(45f, 31.08f));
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
        public IEnumerator GuideYardKeepsTheOldDeskStorageAndEastTrailConnectedAroundItsNewBench()
        {
            var awning = root.GetComponentsInChildren<SpriteRenderer>()
                .Single(sprite => sprite.name == "East drying awning and preparation bench");
            Assert.That(awning.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/GuideDryingAwningV1")));
            Assert.That(awning.bounds.size.x / awning.bounds.size.y, Is.EqualTo(384f / 228f).Within(.003f));
            Assert.That(awning.bounds.min.y, Is.EqualTo(29.42f).Within(.003f));
            var boxes = root.GetComponentsInChildren<BoxCollider2D>();
            foreach (var (side, x) in new[] { ("west", 50.717f), ("middle", 52.675f), ("east", 54.633f) })
            {
                var post = boxes.Single(box => box.name == "Guide drying awning " + side + " foot");
                Assert.That(post.bounds.min.y, Is.EqualTo(awning.bounds.min.y).Within(.01f));
                yield return SolidLeg(new Vector2(x, 28.73f), new Vector2(x, 30.02f), post);
            }
            var cabinet = boxes.Single(box => box.name == "Guide drying cabinet footprint");
            yield return SolidLeg(new Vector2(51.52f, 28.73f), new Vector2(51.52f, 30.02f), cabinet);
            Assert.That(cabinet.bounds.max.y, Is.LessThan(30.10f));

            yield return ClearLeg(new Vector2(45f, 28f), new Vector2(48.65f, 28.78f));
            yield return ClearLeg(new Vector2(48.65f, 28.78f), new Vector2(52.65f, 28.75f));
            yield return ClearLeg(new Vector2(52.65f, 28.75f), new Vector2(48.65f, 28.78f));
            yield return ClearLeg(new Vector2(48.65f, 28.78f), new Vector2(49f, 33f));
            yield return ClearLeg(new Vector2(49f, 33f), new Vector2(49.5f, 34.45f));
            yield return ClearLeg(new Vector2(49f, 32.10f), new Vector2(55.55f, 32.01f));
            yield return ClearLeg(new Vector2(55.66f, 31.01f), new Vector2(55.7f, 27.68f));
            yield return ClearLeg(new Vector2(55.7f, 27.68f), new Vector2(59f, 24.15f));
        }

        [UnityTest]
        public IEnumerator CampEastGateKeepsSavedCrossingsOpenAndBlocksBothPostFeet()
        {
            var threshold = root.GetComponentsInChildren<Transform>().Single(value => value.name == "Camp east trail threshold");
            var near = threshold.Find("East gate near post").GetComponent<SpriteRenderer>();
            var far = threshold.Find("East gate far post").GetComponent<SpriteRenderer>();
            var banner = threshold.Find("East gate blue banner beam").GetComponent<SpriteRenderer>();
            var foundations = root.GetComponentsInChildren<BoxCollider2D>();
            var nearFoot = foundations.Single(value => value.name == "Foundation-East trail waygate near foot");
            var farFoot = foundations.Single(value => value.name == "Foundation-East trail waygate far foot");
            var grounding = threshold.parent.GetComponentInChildren<DesignPackGrounding>();
            Assert.That(grounding.RendererFor(nearFoot).enabled, Is.True);
            Assert.That(grounding.RendererFor(farFoot).enabled, Is.True);
            Assert.That(far.sortingOrder, Is.LessThan(banner.sortingOrder));
            Assert.That(banner.sortingOrder, Is.LessThan(near.sortingOrder));
            Assert.That(banner.sortingOrder, Is.LessThan(Mathf.RoundToInt(-24.2f * 100f)));
            Assert.That(near.bounds.min.y, Is.EqualTo(nearFoot.bounds.min.y).Within(.01f));
            Assert.That(far.bounds.min.y, Is.EqualTo(farFoot.bounds.min.y).Within(.01f));

            var savedApron = new Vector2(60.916f, 24.204f);
            var rememberedReturn = new Vector2(61.64f, 24.152f);
            var authoredReturn = DesignPackCatalog.GetExit("coast-0", "camp-0").Spawn;
            yield return ClearLeg(new Vector2(47.392f, 24.204f), savedApron);
            yield return ClearLeg(rememberedReturn, authoredReturn);
            yield return ClearLeg(authoredReturn, new Vector2(55.676f, 24.236f));
            yield return SolidLeg(new Vector2(58.27f, 23.23f), new Vector2(58.27f, 22.15f), nearFoot);
            yield return SolidLeg(new Vector2(59.72f, 25.10f), new Vector2(59.72f, 26.35f), farFoot);
        }

        [UnityTest]
        public IEnumerator CampfirePlazaKeepsItsActualTravelerRoutesAndNoticeReadingApproachOpen()
        {
            var sensor = body.gameObject.AddComponent<PlayerInteractionSensor>();
            int mask = LayerMask.GetMask("Interactable");
            Assert.That(mask, Is.Not.Zero);
            sensor.Configure(mask, 1.8f);
            // One continuous journey through the arrival side, fire, east anchor, northern
            // stairs and the notice board's south reading position; no teleport between legs.
            var path = new[] {
                new Vector2(24f,18f), new Vector2(31f,23f), new Vector2(32f,22.3f),
                new Vector2(34.5f,25f), new Vector2(31f,27.5f), new Vector2(28.15f,29.2f),
                new Vector2(28.15f,34.4f), new Vector2(28.15f,29.2f), new Vector2(31f,27.5f),
                new Vector2(34.5f,25f), new Vector2(37.5f,21f), new Vector2(38.1f,18.7f),
                new Vector2(38.1f,16.85f), new Vector2(36f,16.85f)
            };
            Place(path[0]);
            yield return new WaitForFixedUpdate();
            for (int index = 1; index < path.Length; index++)
            {
                yield return MoveToward(path[index]);
                Assert.That(Vector2.Distance(body.position, path[index]), Is.LessThan(.15f),
                    "New plaza furniture blocked real traveler feet on " + path[index - 1] + " -> " + path[index] + "; stopped at " + body.position);
                if (index == 2)
                {
                    yield return null;
                    Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M00_CAMPFIRE")),
                        "The authored fire approach is visually open but cannot select its real interaction.");
                    Assert.That(sensor.TryInteractCurrent(), Is.True);
                }
                if (index == 3)
                {
                    yield return null;
                    Assert.That(sensor.Current, Is.Not.Null, "The east anchor arrival has no usable interaction.");
                    Assert.That(((WorldInteraction)sensor.Current).Kind, Is.EqualTo("waypoint"));
                }
            }
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M00_NOTICE")),
                "The board's south reading position lost line of sight through its own footprint.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            var fireFoot = root.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "M00_CAMPFIRE_Foot");
            yield return SolidLeg(new Vector2(32f,22.3f), new Vector2(32f,24.22f), fireFoot);
        }

        [UnityTest]
        public IEnumerator CampfireFlamesReallyChangeSilhouetteWithoutMovingTheirAlphaBaseOrDuplicatingLight()
        {
            var camp = root.transform.Find("DesignPackWorld").GetChild(0);
            var fire = camp.GetComponentsInChildren<DesignPackCampfireFlame>().Single();
            Assert.That(fire.transform.position, Is.EqualTo(new Vector3(32f,24f,0f)));
            Assert.That(fire.Frames.Count, Is.EqualTo(3));
            Assert.That(fire.Frames.Distinct().Count(), Is.EqualTo(3), "The flame loop reused one still image.");
            Assert.That(fire.GetComponentsInChildren<Collider2D>(), Is.Empty, "The animation added a second physical hearth.");
            Assert.That(fire.GetComponentsInChildren<Light2D>(), Is.Empty, "The existing atmosphere already owns the fire light.");
            Assert.That(fire.HearthRenderer.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/CampfireHearthV1")));

            var alpha = new Dictionary<Sprite, Rect>();
            foreach (var sprite in fire.Frames.Concat(new[] { fire.HearthRenderer.sprite }))
            {
                Assert.That(sprite.texture.isReadable, Is.True, "A real alpha measurement must not silently fall back to canvas bounds.");
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(sprite.texture.GetPixel(0,0).a, Is.Zero);
                alpha.Add(sprite, VisibleAlphaBounds(sprite));
            }
            Vector3 hearthBase = fire.HearthRenderer.transform.TransformPoint(new Vector3(
                alpha[fire.HearthRenderer.sprite].center.x, alpha[fire.HearthRenderer.sprite].yMin, 0f));
            Assert.That(hearthBase.x, Is.EqualTo(32f).Within(.001f));
            Assert.That(hearthBase.y, Is.EqualTo(24f).Within(.001f));
            Assert.That(alpha[fire.HearthRenderer.sprite].width * fire.HearthRenderer.transform.lossyScale.x,
                Is.EqualTo(2.65f).Within(.001f));

            var fireFoot = camp.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "M00_CAMPFIRE_Foot");
            Assert.That(fireFoot.size, Is.EqualTo(new Vector2(.7f,.45f)));
            Assert.That(Vector2.Distance(fireFoot.transform.position, new Vector2(32f,24.22f)), Is.LessThan(.001f));
            Assert.That(layout.Interactions.Single(target => target.Id == "M00_CAMPFIRE").OwnsCollider(fireFoot), Is.True);

            var atmosphere = camp.GetComponentInChildren<DesignPackAtmosphere>();
            int lampCount = camp.GetComponentsInChildren<Light2D>().Length;
            Assert.That(DesignPackAtmosphere.Attach(camp, "M00", DesignPackCatalog.GetMap("M00").Bounds), Is.SameAs(atmosphere));
            Assert.That(camp.GetComponentsInChildren<Light2D>().Length, Is.EqualTo(lampCount));
            var warm = camp.GetComponentsInChildren<Light2D>().Where(light => light.lightType != Light2D.LightType.Global
                && Vector2.Distance(light.transform.position, new Vector2(32f,24.85f)) < 1f).ToArray();
            Assert.That(warm.Length, Is.EqualTo(1), "Two light sources now illuminate the same flame.");
            Assert.That(warm[0].name, Is.EqualTo("Campfire warmth — M00_CAMPFIRE"));
            Assert.That(warm[0].pointLightOuterRadius, Is.EqualTo(5.8f).Within(.001f));
            Assert.That(atmosphere.DynamicParticleCount, Is.GreaterThanOrEqualTo(18), "The original rising embers disappeared.");

            var visited = new HashSet<Sprite>();
            var fixedScale = fire.FlameRenderer.transform.localScale;
            float shortest = float.MaxValue, tallest = 0f;
            float deadline = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < deadline && visited.Count < 3)
            {
                yield return null;
                var renderer = fire.FlameRenderer;
                Assert.That(fire.FrameIndex, Is.InRange(0,2));
                Assert.That(renderer.sprite, Is.SameAs(fire.Frames[fire.FrameIndex]));
                Assert.That(renderer.transform.localScale, Is.EqualTo(fixedScale), "Frame changes stretched the entire fire instead of changing its authored shape.");
                Rect visible = alpha[renderer.sprite];
                Vector3 flameBase = renderer.transform.TransformPoint(new Vector3(visible.center.x,visible.yMin,0f));
                Assert.That(flameBase.x, Is.EqualTo(32f).Within(.001f));
                Assert.That(flameBase.y, Is.EqualTo(24.48f).Within(.001f), "The flame jumps on its log bed when its canvas changes.");
                float height = visible.height * renderer.transform.lossyScale.y;
                shortest = Mathf.Min(shortest,height); tallest = Mathf.Max(tallest,height);
                visited.Add(renderer.sprite);
            }
            Assert.That(visited.Count, Is.EqualTo(3), "Runtime Update never displayed all three genuine fire silhouettes.");
            Assert.That(tallest-shortest, Is.GreaterThan(.2f), "The intended tall/squat flame rhythm was normalized away.");
            Assert.That(camp.GetComponentsInChildren<Light2D>().Length, Is.EqualTo(lampCount));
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
            var landingArt = camp.GetComponentsInChildren<SpriteRenderer>();
            var dockArt = landingArt.Single(renderer => renderer.name == "M00_SPAWN_DOCK_Art");
            Assert.That(dockArt.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/CampWharfJoinV1")));
            Assert.That(dockArt.bounds.min.y, Is.LessThan(7f));
            Assert.That(dockArt.bounds.max.y, Is.GreaterThan(11f));
            var eastRampRail = camp.GetComponentsInChildren<EdgeCollider2D>()
                .Single(edge => edge.name == "East upper landing rail");
            foreach (var cell in new[] { new Vector3Int(17,10,0), new Vector3Int(52,5,0) })
            {
                Assert.That(water.HasTile(cell), Is.True, "A wading shelf is drawn dry.");
                Assert.That(deck.HasTile(cell), Is.False, "A wading shelf gained a second dock.");
                Assert.That(collision.HasTile(cell), Is.False);
            }
            yield return ClearLeg(new Vector2(9,5), new Vector2(10.65f,5.45f));
            yield return ClearLeg(new Vector2(10.65f,5.45f), new Vector2(10.65f,10.65f));
            yield return SolidLeg(new Vector2(13.44f,10.35f), new Vector2(14.85f,10.35f), eastRampRail);
            yield return SolidLeg(new Vector2(13.06f, 9.45f), new Vector2(13.06f, 8.47f), sea);
            yield return ClearLeg(new Vector2(11.1f,9.68f), new Vector2(13.67f,9.68f));
            yield return ClearLeg(new Vector2(13.67f,9.68f), new Vector2(13.67f,11.75f));
            yield return ClearLeg(new Vector2(13.5f,5.45f), new Vector2(13.5f,3.35f));
            yield return SolidLeg(new Vector2(13.5f,3.35f), new Vector2(13.5f,2f), sea);
            yield return ClearLeg(new Vector2(17.5f,11.65f), new Vector2(17.5f,9.65f));
            yield return SolidLeg(new Vector2(17.5f,9.65f), new Vector2(17.5f,8.1f), sea);
            yield return ClearLeg(new Vector2(52.5f,7.4f), new Vector2(52.5f,5.5f));
            yield return SolidLeg(new Vector2(52.5f,5.5f), new Vector2(52.5f,4.2f), sea);
        }

        [UnityTest]
        public IEnumerator DefeatedTideGuardianFadesOnlyWhileTheTravelerWalksBehindIt()
        {
            Object.Destroy(root);
            yield return null;
            foreach (var pair in previousCameras) if (pair.Key != null) pair.Key.enabled = false;
            foreach (var pair in previousListeners) if (pair.Key != null) pair.Key.enabled = false;
            root = new GameObject("FoundationTideGuardianSession");
            var session = root.AddComponent<GameSession>();
            saveDirectory = Path.Combine(Path.GetTempPath(), "MistIsle-FoundationSort-" + Guid.NewGuid().ToString("N"));
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;

            var save = new WorldSaveData {
                roomId = "tidal-0", openingStage = (int)OpeningStage.Complete,
                selectedStarterSpeciesId = "moatail", captureTutorialCompleted = true
            };
            save.roster.Add(new CreatureInstance(session.Catalog["moatail"], 20, true));
            Assert.That(session.Saves.Save(save, out var reason), Is.True, reason);
            session.ContinueJourney();
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            session.PlayerTransform.GetComponent<TopDownPlayerMotor>().enabled = false;
            var traveler = body.GetComponentInChildren<SpriteRenderer>();
            var guardian = session.World.GetActor("tidal-warden").GetComponentInChildren<SpriteRenderer>();
            Color original = guardian.color;
            Vector2 origin = DesignPackCatalog.GetMap("M03").Origin;

            yield return ClearLeg(origin + new Vector2(70.6f, 46.8f), origin + new Vector2(67.2f, 46.8f));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.sortingOrder, Is.GreaterThan(traveler.sortingOrder));
            Assert.That(guardian.color, Is.EqualTo(original), "The undefeated guardian stays opaque behind the bridge.");

            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.RefreshDesignWorldConsequences();
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color, Is.EqualTo(new Color(original.r, original.g, original.b, original.a * .30f)));
            Assert.That(guardian.sortingOrder, Is.GreaterThan(traveler.sortingOrder));

            session.Say("潮庭", "水声沿石槽流远了。");
            yield return null;
            Assert.That(guardian.color, Is.EqualTo(original), "Dialogue must show the guardian at its original opacity.");
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color.a, Is.LessThan(original.a));

            Vector2 front = origin + new Vector2(67.2f, 43.65f);
            yield return MoveToward(front);
            Assert.That(Vector2.Distance(body.position, front), Is.LessThan(.15f));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color, Is.EqualTo(original));
            Assert.That(guardian.sortingOrder, Is.LessThan(traveler.sortingOrder));
        }

        [UnityTest]
        public IEnumerator LighthouseSouthSwitchbackConnectsTheHalfwayHearthAndTheEasternRoute()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M04").Origin;
            var campApproach = new Vector2(19.1f, 27.72f);
            var sensor = body.gameObject.AddComponent<PlayerInteractionSensor>();
            sensor.Configure(LayerMask.GetMask("Interactable"), 1.8f);

            Place(origin + new Vector2(36.65f, 14.03f));
            yield return new WaitForFixedUpdate();
            yield return WalkRoute(new Vector2(36.65f, 17.7f), new Vector2(32f, 19.25f),
                new Vector2(29f, 21.9f), new Vector2(26f, 22f), new Vector2(20.7f, 26.8f), campApproach);
            yield return null;
            Assert.That(sensor.Current, Is.SameAs(layout.Interactions.Single(target => target.Id == "M04_CAMP")),
                "The old resting point must still select the halfway hearth after walking up from the landing.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);

            // Continue up to the main terrace, then walk down the lower east stairs to the original fork.
            yield return WalkRoute(new Vector2(21.5f, 28.3f), new Vector2(22.1f, 32.15f),
                new Vector2(30.3f, 33.1f), new Vector2(39.2f, 33.65f), new Vector2(52f, 34f),
                new Vector2(52f, 29f), new Vector2(48f, 23f), new Vector2(43f, 19f), new Vector2(38.85f, 21.6f));
            yield return WalkRoute(new Vector2(34.25f, 23.62f), new Vector2(34.90f, 27.55f),
                new Vector2(36.60f, 31.25f), new Vector2(39.2f, 33.65f));

            IEnumerator WalkRoute(params Vector2[] route)
            {
                foreach (Vector2 point in route)
                {
                    Vector2 start = body.position - origin;
                    yield return MoveToward(origin + point);
                    Assert.That(Vector2.Distance(body.position, origin + point), Is.LessThan(.15f),
                        "The lighthouse route stopped between " + start + " and " + point + " at " + (body.position - origin));
                }
            }
        }

        [UnityTest]
        public IEnumerator LighthouseWestAscentAndUnlockedEasternDescentCarryTheTraveler()
        {
            Vector2 origin = DesignPackCatalog.GetMap("M04").Origin;
            var stage = root.GetComponentInChildren<DesignPackLighthouseScene>();
            var summitReturn = stage.transform.Find("Restored path lamps/Summit return approach").gameObject;
            Assert.That(summitReturn.activeInHierarchy, Is.False);
            var wall = stage.transform.Find("Collapsed eastern return flight").GetComponent<Collider2D>();
            yield return ClearLeg(origin + new Vector2(22.05f, 27.1f), origin + new Vector2(22.05f, 32.2f));
            yield return ClearLeg(origin + new Vector2(18.30f, 38.2f), origin + new Vector2(18.30f, 43.54f));
            yield return ClearLeg(origin + new Vector2(18.30f, 43.54f), origin + new Vector2(17.12f, 43.54f));
            yield return ClearLeg(origin + new Vector2(17.12f, 43.54f), origin + new Vector2(17.12f, 44f));
            yield return SolidLeg(origin + new Vector2(58.5f, 51.45f), origin + new Vector2(58.5f, 46f), wall);

            Assert.That(layout.SetFieldOpen("M04_FINAL_THRESHOLD", true), Is.True);
            Assert.That(summitReturn.activeInHierarchy, Is.False, "The fourth trial opens the summit without lighting the return lamps.");
            Assert.That(layout.SetFieldOpen("M04_RETURN_STAIRS", true), Is.True);
            stage.SetRecovered(true);
            Assert.That(summitReturn.GetComponentsInChildren<SpriteRenderer>(), Has.Length.EqualTo(2));
            Assert.That(summitReturn.GetComponentsInChildren<Light2D>(), Has.Length.EqualTo(2));
            Assert.That(stage.GetComponentsInChildren<Light2D>().Count(light => light.name == "Lantern reveals the summit steps"), Is.EqualTo(2));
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
            Vector2 spawnFoot = session.PlayerTransform.position;
            Assert.That(Vector2.Distance(spawnFoot, new Vector2(9f, 5f)), Is.LessThan(.01f),
                $"Actual dock spawn foot is {spawnFoot.ToString("F6")}.");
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
            Assert.That(dock.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/CampWharfJoinV1")),
                "The coastal landing must use the integrated timber neck and ramp.");
            Assert.That(bridge.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/TidewindFootbridgeV1")));
            var timberDeck = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.name == "M01_LOOKOUT_Art");
            Assert.That(timberDeck.sprite.name, Is.EqualTo("TidewindLookoutDeckV1"));
            Assert.That(timberDeck.sortingOrder, Is.InRange(-31499, traveler.sortingOrder - 1));
            Assert.That(timberDeck.bounds.size.x, Is.EqualTo(8f).Within(.01f));
            var lookoutArt = Resources.Load<Sprite>("Art/MapDesignAdditions/ForestWaterfallOverlookV1");
            Assert.That(lookoutArt, Is.Not.Null, "The standalone forest lookout was not imported.");
            var lookout = root.GetComponentsInChildren<SpriteRenderer>().Single(value => value.sprite == lookoutArt);
            Assert.That(lookout.sortingOrder, Is.LessThan(traveler.sortingOrder), "The new stone lookout is in front of the traveler.");
            Assert.That(lookout.bounds.size.x, Is.InRange(8f,10f), "The eight-tile platform and integrated west threshold no longer fit their site.");
        }

        private static Rect VisibleAlphaBounds(Sprite sprite)
        {
            var texture = sprite.texture;
            var pixels = texture.GetPixels32();
            Rect region = sprite.rect;
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (int y = Mathf.FloorToInt(region.yMin); y < Mathf.CeilToInt(region.yMax); y++)
                for (int x = Mathf.FloorToInt(region.xMin); x < Mathf.CeilToInt(region.xMax); x++)
                {
                    if (pixels[y * texture.width + x].a < 32) continue;
                    minX = Mathf.Min(minX,x); minY = Mathf.Min(minY,y);
                    maxX = Mathf.Max(maxX,x); maxY = Mathf.Max(maxY,y);
                }
            Assert.That(maxX, Is.GreaterThanOrEqualTo(minX), sprite.name + " has no visible subject.");
            return new Rect((minX-region.x-sprite.pivot.x)/sprite.pixelsPerUnit,
                (minY-region.y-sprite.pivot.y)/sprite.pixelsPerUnit,
                (maxX-minX+1)/sprite.pixelsPerUnit,(maxY-minY+1)/sprite.pixelsPerUnit);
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

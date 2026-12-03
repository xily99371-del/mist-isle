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
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignPackEncounterZoneTests
    {
        private GameObject root;
        private GameSession session;
        private Rigidbody2D player;
        private string saveDirectory;
        private string temporaryLeaf;
        private readonly Dictionary<Camera, bool> previousCameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> previousListeners = new Dictionary<AudioListener, bool>();
        private DesignPackEncounterZone zone;
        private DesignPackNode node;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            temporaryLeaf = "MistIsle-WildGrass-" + Guid.NewGuid().ToString("N");
            saveDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), temporaryLeaf));
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { previousCameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { previousListeners.Add(listener, listener.enabled); listener.enabled = false; }
            root = new GameObject("ActualWildGrassSession");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(saveDirectory, "chapter-01.json")));
            var starter = new CreatureInstance(session.Catalog["moss-lumi"], 3, true);
            var data = new WorldSaveData {
                selectedStarterSpeciesId = starter.speciesId, roomId = "coast-0",
                openingStage = (int)OpeningStage.Complete, captureTutorialCompleted = true
            };
            data.roster.Add(starter); data.deployedIds.Add(starter.instanceId);
            Assert.That(session.Saves.Save(data, out var reason), Is.True, reason);
            session.ContinueJourney();
            session.GetComponent<OpeningDirector>().enabled = false;
            player = session.PlayerTransform.GetComponent<Rigidbody2D>();
            // Drive the actual dynamic Rigidbody directly, without pretending that keyboard input was sent.
            session.PlayerTransform.GetComponent<TopDownPlayerMotor>().enabled = false;
            DesignPackEncounterZone.Install(session, root.transform);
            Assert.That(DesignPackCatalog.TryGetInteraction("M01_ENCOUNTER_GRASS", out node), Is.True);
            zone = root.GetComponentsInChildren<DesignPackEncounterZone>().Single(value => value.NodeId == node.Id);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (player != null) player.linearVelocity = Vector2.zero;
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!previousCameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
            yield return null;
            foreach (var pair in previousCameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in previousListeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            previousCameras.Clear(); previousListeners.Clear();
            if (!Directory.Exists(saveDirectory)) yield break;
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string resolved = Path.GetFullPath(saveDirectory);
            if (!resolved.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Path.GetFileName(resolved), temporaryLeaf, StringComparison.Ordinal)
                || !string.Equals(resolved, Path.Combine(allowed, temporaryLeaf), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to delete an unverified wild-grass test directory.");
            Directory.Delete(resolved, true);
        }

        private Vector2 Point(float x, float y) => DesignPackCatalog.GetMap(node.MapId).Origin + new Vector2(x, y);

        private IEnumerator PlaceAt(Vector2 point, bool expectedContact)
        {
            player.linearVelocity = Vector2.zero;
            player.position = point; session.PlayerTransform.position = point;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(zone.GetComponent<BoxCollider2D>().IsTouching(session.PlayerTransform.GetComponent<Collider2D>()),
                Is.EqualTo(expectedContact), "The test did not enter/leave the real authored trigger.");
        }

        private IEnumerator Walk(Vector2 direction, float seconds, bool stopAtBattle = false)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && (!stopAtBattle || session.Panel != GamePanel.Battle))
            {
                player.linearVelocity = direction.normalized * 4.2f;
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator InstallationUsesOnlyAuthoredRectangularWildZonesAndIsIdempotent()
        {
            var first = DesignPackEncounterZone.Install(session, root.transform);
            var second = DesignPackEncounterZone.Install(session, root.transform);
            CollectionAssert.AreEquivalent(new[] { "M01_ENCOUNTER_GRASS", "M02_FIREFLY_MEADOW", "M03_CRYSTAL_ENCOUNTER", "M03_TIDE_ENCOUNTER" }, first.Select(value => value.NodeId));
            CollectionAssert.AreEquivalent(first, second);
            Assert.That(root.GetComponentsInChildren<DesignPackEncounterZone>().Length, Is.EqualTo(4));
            Assert.That(zone.WorldBounds, Is.EqualTo(new Rect(256f + 24f, 37f, 9f, 7f)));
            Assert.That(zone.GetComponent<BoxCollider2D>().size, Is.EqualTo(new Vector2(9f, 7f)));
            Assert.That(zone.GetComponent<BoxCollider2D>().isTrigger, Is.True);
            Assert.That(first.Any(value => value.NodeId == "tutorial-coast-crab"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealWalkingStartsAWildBattleFromTheAuthoredSpeciesAndLevelPool()
        {
            zone.Configure(session, node, new EncounterZoneSettings(.6f, 1f, 2f, 0f), () => 0f);
            yield return PlaceAt(Point(26f, 41f), true);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(session.Battle, Is.Null, "Standing in grass rolled an encounter.");
            Vector2 start = player.position;
            yield return Walk(Vector2.right, .6f, true);
            Assert.That(Vector2.Distance(start, player.position), Is.GreaterThanOrEqualTo(.55f));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
            Assert.That(node.EncounterSpeciesIds, Does.Contain(session.Battle.Wild.speciesId));
            Assert.That(session.Battle.Wild.level, Is.InRange(node.MinLevel, node.MaxLevel));
            Assert.That(session.Battle.IsCaptureLesson, Is.False);
        }

        [UnityTest]
        public IEnumerator StandingMenusAndUnfinishedTutorialNeverRequestAutomaticEncounters()
        {
            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(.25f, 1f, 0f, 0f), () => { rolls++; return 0f; });
            yield return PlaceAt(Point(26f, 41f), true);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(rolls, Is.Zero);
            session.SetPanel(GamePanel.Party);
            yield return Walk(Vector2.right, .25f);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Party));
            Assert.That(rolls, Is.Zero, "A menu allowed walking encounters while physics displaced the traveler.");
            session.SetPanel(GamePanel.Explore);
            session.Progress.openingStage = (int)OpeningStage.FollowGuide;
            yield return Walk(Vector2.left, .25f);
            Assert.That(rolls, Is.Zero, "The authored first capture lesson was interrupted by random grass encounters.");
            Assert.That(session.Battle, Is.Null);
        }

        [UnityTest]
        public IEnumerator TeleportAndReentryCannotTurnPartialStepsIntoAnImmediateEncounter()
        {
            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(2f, 1f, 3f, 0f), () => { rolls++; return 0f; });
            yield return PlaceAt(Point(25f, 41f), true);
            yield return Walk(Vector2.right, .2f);
            yield return PlaceAt(Point(31f, 41f), true);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(rolls, Is.Zero, "Teleport distance was counted as walking.");
            yield return PlaceAt(Point(35f, 41f), false);
            yield return PlaceAt(Point(26f, 41f), true);
            yield return Walk(Vector2.right, .2f);
            Assert.That(rolls, Is.Zero, "Leaving/re-entering carried the previous visit's incomplete steps.");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        [UnityTest]
        public IEnumerator ADepletedNodeStaysQuietUntilItsSavedRefreshDeadline()
        {
            zone.Configure(session, node, new EncounterZoneSettings(.3f, 1f, 2f, 0f), () => 0f);
            var state = new NodeRefreshState { id = node.Id, availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 120 };
            session.Progress.nodeRefreshStates.Add(state);
            yield return PlaceAt(Point(26f, 41f), true);
            yield return Walk(Vector2.right, .3f);
            Assert.That(session.Battle, Is.Null, "Walking bypassed the node's persisted cooldown.");
            state.availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            yield return Walk(Vector2.left, .3f, true);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle), "A refreshed node remained permanently suppressed.");
            Assert.That(node.EncounterSpeciesIds, Does.Contain(session.Battle.Wild.speciesId));
        }

        [UnityTest]
        public IEnumerator FailedRollKeepsItsIntervalAcrossReentryAndWaitingDoesNotRoll()
        {
            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(.25f, .5f, 2.5f, 0f), () => ++rolls == 1 ? 1f : 0f);
            yield return PlaceAt(Point(26f, 41f), true);
            yield return Walk(Vector2.right, .3f);
            Assert.That(rolls, Is.EqualTo(1));
            Assert.That(session.Battle, Is.Null);
            yield return PlaceAt(Point(35f, 41f), false);
            yield return PlaceAt(Point(26f, 41f), true);
            yield return Walk(Vector2.right, .3f);
            Assert.That(rolls, Is.EqualTo(1), "Re-entry bypassed the failed roll interval.");
            yield return new WaitForSecondsRealtime(2.6f);
            Assert.That(rolls, Is.EqualTo(1), "Waiting after a failed roll caused an idle encounter.");
            yield return Walk(Vector2.left, .3f, true);
            Assert.That(rolls, Is.EqualTo(2));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
        }

        [UnityTest]
        public IEnumerator BridgeForkWalksToBothExitsWithTheSignFootAndOptionalShortcutsStillSolid()
        {
            var post = root.GetComponentsInChildren<BoxCollider2D>()
                .Single(value => value.name == "Foundation-Bridge fork signpost");
            yield return PlaceAt(Point(43.72f, 30.86f), false);
            yield return Walk(Vector2.up, .57f);
            Assert.That(session.PlayerTransform.GetComponent<Collider2D>().IsTouching(post), Is.True,
                "Only the actual post must stop the traveler at the fork.");

            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            yield return PlaceAt(Point(35.5f, 30f), false);
            var fork = new Vector2(41.86f, 30.34f);
            var forest = new[] { fork, new Vector2(41.62f, 32.35f), new Vector2(40.67f, 35.18f),
                new Vector2(39.70f, 38f), new Vector2(39.88f, 41.70f), new Vector2(40f, 45f), new Vector2(40f, 51f) };
            foreach (Vector2 waypoint in forest)
                yield return WalkTo(origin + waypoint);
            for (int step = 0; step < 60 && session.Progress.roomId == "coast-0"; ++step)
            {
                player.linearVelocity = Vector2.up * 4.2f;
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity = Vector2.zero;
            Assert.That(session.Progress.roomId, Is.EqualTo("glowglade-0"), "The fork's riverbank path did not reach the forest exit.");

            Assert.That(session.ChangeRoom("coast-0", false, "glowglade-0"), Is.True);
            yield return PlaceAt(origin + fork, false);
            var ruins = new[] { new Vector2(43.03f, 29.65f), new Vector2(43.81f, 27.24f), new Vector2(47.18f, 26.85f),
                new Vector2(51f, 28f), new Vector2(56.70f, 29.32f), new Vector2(61f, 30f),
                new Vector2(70.40f, 28.90f), new Vector2(77f, 28f) };
            foreach (Vector2 waypoint in ruins)
                yield return WalkTo(origin + waypoint);
            for (int step = 0; step < 42 && session.Progress.roomId == "coast-0"; ++step)
            {
                player.linearVelocity = Vector2.right * 4.2f;
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity = Vector2.zero;
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"), "The same ford-independent departure did not reach the ruins exit.");
            Assert.That(session.World.IsFieldOpen("M01_VINE_SHORTCUT"), Is.False);
            Assert.That(session.World.IsFieldOpen("M01_ROCK_SHORTCUT"), Is.False);
        }

        [UnityTest]
        public IEnumerator TidewindMeadowLoopStaysWalkableWithTheVinesClosedAndTheLivingPartnerOpensTheStair()
        {
            const string gateId = "M01_VINE_SHORTCUT";
            const string seedNodeId = "M01_MEADOW_GRASS_SEED";
            const string seedItemId = "tidewind-grass-seed";
            var feet = player.GetComponent<CapsuleCollider2D>();
            var vines = root.GetComponentsInChildren<BoxCollider2D>().Single(solid => solid.name == "FieldBarrier-" + gateId);
            session.Party.Members.Single().currentHp = 0;
            Assert.That(session.Party.TryAdd(new CreatureInstance(session.Catalog["moatail"], 3, false)), Is.True);
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            var bypass = new[] {
                new Vector2(12f, 28f), new Vector2(12f, 23f), new Vector2(15f, 19f),
                new Vector2(21f, 18f), new Vector2(27f, 21f), new Vector2(27f, 24f),
                new Vector2(26.48f, 24.38f), new Vector2(26.48f, 25.55f), new Vector2(25.65f, 26.1f),
                new Vector2(25.65f, 29f), new Vector2(28f, 34f)
            };
            yield return PlaceAt(origin + bypass[0], false);
            foreach (var waypoint in bypass.Skip(1).Take(2)) yield return WalkTo(origin + waypoint);
            yield return WalkTo(Point(16f, 16.4f));
            yield return WalkTo(Point(18.85f, 15.66f));
            yield return WalkTo(Point(21.65f, 16.22f));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M01_MEADOW_TRAIL_SIGN"));
            Assert.That(session.World.IsFieldOpen(gateId), Is.False);
            long beforeGather = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            yield return TapNearby(seedNodeId);
            Assert.That(session.Inventory.GetCount(seedItemId), Is.EqualTo(1));
            Assert.That(session.NodeAvailable(seedNodeId), Is.False);
            Assert.That(session.NodeAvailable("berry-coast-0-0") && session.NodeAvailable("dew-coast-0-1"), Is.True);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var gathered, out var reason), Is.True, reason);
            int seedSlot = gathered.inventoryItemIds.IndexOf(seedItemId);
            Assert.That(seedSlot, Is.GreaterThanOrEqualTo(0));
            Assert.That(gathered.inventoryCounts[seedSlot], Is.EqualTo(1));
            long seedReady = gathered.nodeRefreshStates.Single(state => state.id == seedNodeId).availableAtUtc;
            Assert.That(seedReady, Is.InRange(beforeGather + 150, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 150));

            foreach (var waypoint in bypass.Skip(3)) yield return WalkTo(origin + waypoint);
            yield return WalkTo(Point(19, 32));
            yield return WalkTo(origin + bypass[0]);
            Assert.That(session.World.IsFieldOpen(gateId), Is.False);

            yield return WalkTo(Point(19, 32));
            yield return WalkTo(Point(20, 28));
            yield return WalkTo(Point(20, 25.05f));
            yield return Walk(Vector2.down, .42f);
            Assert.That(feet.IsTouching(vines), Is.True, "The closed stair must stop the traveler's capsule.");
            yield return WalkTo(Point(20, 25.05f));
            yield return TapNearby(gateId);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(gateId), Is.False);
            Assert.That(session.Party.TryAdd(new CreatureInstance(session.Catalog["wild-01"], 3, false)), Is.True);
            yield return TapNearby(gateId);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(gateId), Is.True);
            yield return WalkTo(Point(20, 24));
            yield return WalkTo(Point(20, 18));
            yield return WalkTo(Point(21.65f, 16.22f));
            Assert.That(session.NodeAvailable(seedNodeId), Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == seedNodeId).availableAtUtc,
                Is.EqualTo(seedReady));
            yield return WalkTo(Point(20, 18));
            yield return WalkTo(Point(20, 24));
            yield return WalkTo(Point(20, 28));
        }

        [UnityTest]
        public IEnumerator TidewindWestFordAdmitsTheTravelerWhileTheNextWetCellStopsTheCapsule()
        {
            var map = DesignPackCatalog.GetMap("M01");
            var mapRoot = root.transform.Find("DesignPackWorld/" + map.Id + " — " + map.Name);
            var water = mapRoot.Find("Water").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var collision = mapRoot.Find("Collision").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var near = new Vector3Int(29, 17, 0);
            var deep = new Vector3Int(30, 17, 0);
            Assert.That(water.HasTile(near) && water.HasTile(deep), Is.True);
            Assert.That(collision.HasTile(near), Is.False);
            Assert.That(collision.HasTile(deep), Is.True);
            var creek = mapRoot.GetComponentsInChildren<MeshRenderer>(true)
                .Single(layer => layer.name == "Flowing creek and wadeable margins").sharedMaterial;
            Assert.That(creek.GetFloat("_TidewindFordMask"), Is.EqualTo(1f));
            yield return PlaceAt(Point(23, 18), false);
            yield return WalkTo(Point(25.48f, 17.95f));
            yield return WalkTo(Point(27.4f, 17.5f));
            yield return WalkTo(Point(29.5f, 17.5f));
            yield return Walk(Vector2.right, .50f);
            Assert.That(player.GetComponent<CapsuleCollider2D>().IsTouching(collision.GetComponent<CompositeCollider2D>()), Is.True);
            Assert.That(player.position.x - map.Origin.x, Is.InRange(29.62f, 29.82f));
            yield return WalkTo(Point(27.4f, 17.5f));
        }

        [UnityTest]
        public IEnumerator TheForestArrivalKeepsThePollenSafeAndTheMeadowEncounterOptional()
        {
            yield return PlaceAt(Point(40f, 51.8f), false);
            for (int step = 0; step < 55 && session.Progress.roomId == "coast-0"; step++)
            {
                player.linearVelocity = Vector2.up * 4.2f;
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity = Vector2.zero;
            Assert.That(session.Progress.roomId, Is.EqualTo("glowglade-0"), "The real north path did not enter the forest.");
            BindEncounterSession("M02_FIREFLY_MEADOW");
            Assert.That(Vector2.Distance(player.position, Point(47f, 3f)), Is.LessThan(.3f));
            Assert.That(session.Progress.visitedMapIds, Does.Contain("glowglade-0"));

            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(3f, .5f, 0f, 0f), () => { rolls++; return 0f; });
            Assert.That(zone.WorldBounds, Is.EqualTo(new Rect(512f + 14.5f, 16.5f, 7.5f, 6f)));

            yield return WalkTo(Point(47f, 6.45f));
            yield return WalkTo(Point(44.85f, 6.45f));
            yield return TapNearby("M02_SOUTH_ENTRY");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M02_SOUTH_ENTRY"));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("M02_SOUTH_ENTRY"), "The completed arrival note did not update the chart condition.");

            yield return WalkTo(Point(47f, 6.45f));
            yield return WalkTo(Point(47f, 12f));
            yield return WalkTo(Point(39f, 19f));
            yield return WalkTo(Point(33f, 21.2f));
            yield return WalkTo(Point(26.4f, 23.2f));
            yield return WalkTo(Point(24f, 23.8f));
            int pollen = session.Inventory.GetCount("pollen");
            var glow = GameObject.Find("M02_POLLEN_Pickup")?.transform.Find("Gatherable firefly pollen light");
            Assert.That(glow, Is.Not.Null, "The harvested pollen needs a visible local light.");
            yield return TapNearby("M02_POLLEN");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2));
            Assert.That(glow.gameObject.activeInHierarchy, Is.False, "The harvested light stayed visible during cooldown.");
            Assert.That(session.Progress.nodeRefreshStates.Any(value => value.id == "M02_POLLEN"), Is.True);
            Assert.That(rolls, Is.Zero, "The main path or visible public flower patch rolled a wild encounter.");
            Assert.That(session.Battle, Is.Null);

            yield return WalkTo(Point(25.1f, 25f));
            yield return WalkTo(Point(19f, 25f));
            yield return WalkTo(Point(19f, 23.1f));
            Assert.That(rolls, Is.Zero);
            yield return WalkTo(Point(19f, 18.2f), stopAtBattle: true);
            Assert.That(rolls, Is.EqualTo(1));
            Assert.That(zone.WorldBounds.Contains(player.position), Is.True);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
            CollectionAssert.Contains(new[] { "wild-04", "wild-05", "wild-06" }, session.Battle.Wild.speciesId);
            Assert.That(session.Battle.Wild.level, Is.InRange(3, 6));
            Assert.That(session.Battle.IsCaptureLesson, Is.False);
        }

        private IEnumerator TapNearby(string id)
        {
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            var target = session.World.Interactions.Single(value => value.Id == id);
            Assert.That(sensor.Current, Is.SameAs(target), "The real traveler could not use " + id + " from the walked route.");
            Assert.That(sensor.TryInteractCurrent(), Is.True, id);
        }

        [UnityTest]
        public IEnumerator CrystalHabitatKeepsTheNorthernMainRoadOptionalAndBothSideEntrancesReallyWalkable()
        {
            yield return UseRuinsHabitat(new Vector2(93.8f,34f));
            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(3f,.5f,0f,0f), () => { rolls++; return 1f; });
            Assert.That(zone.WorldBounds, Is.EqualTo(new Rect(768f+95f,27f,7f,5.5f)));
            var manual = session.World.Interactions.Single(value => value.Id == node.Id);
            Assert.That(manual.GetComponent<CircleCollider2D>().radius, Is.EqualTo(.6f));
            Assert.That((Vector2)manual.transform.position, Is.EqualTo(Point(98f,30f)), "The old E interaction moved away from its saved point.");

            yield return WalkTo(Point(103.3f,34f));
            yield return WalkTo(Point(93.8f,34f));
            Assert.That(rolls, Is.Zero, "The mandatory archive/conduit road entered the optional habitat.");
            Assert.That(zone.GetComponent<BoxCollider2D>().IsTouching(session.PlayerTransform.GetComponent<Collider2D>()), Is.False);
            yield return WalkTo(Point(93.8f,29.6f));
            yield return WalkTo(Point(103.3f,29.6f));
            Assert.That(rolls, Is.GreaterThan(0), "A real west-to-east crossing never entered the habitat's trigger.");
            int westToEast = rolls;
            yield return WalkTo(Point(93.8f,29.6f));
            Assert.That(rolls, Is.GreaterThan(westToEast), "The east entrance was only decorative or kept old step state.");
            Assert.That(session.Battle, Is.Null, "A deliberately failed roll started a battle.");
            Assert.That(session.World.IsFieldOpen("M03_WATER_CHANNEL") || session.World.IsFieldOpen("M03_CONDUIT")
                || session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(session.Progress.seals.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator CrystalFootstepsUseTheOriginalPoolAndEscapeCannotImmediatelyRollAgain()
        {
            yield return UseRuinsHabitat(new Vector2(93.8f,29.6f));
            int rolls = 0;
            zone.Configure(session, node, new EncounterZoneSettings(3f,1f,.2f,0f,1.5f,8f), () => { rolls++; return 0f; });
            CollectionAssert.AreEquivalent(new[] { "wild-10", "wild-11", "wild-12" }, node.EncounterSpeciesIds);
            Assert.That(node.MinLevel, Is.EqualTo(6)); Assert.That(node.MaxLevel, Is.EqualTo(9));
            Assert.That(node.RespawnSeconds, Is.EqualTo(120));
            yield return WalkTo(Point(95.4f,29.6f));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(rolls, Is.Zero, "Entry or idle standing was counted as three steps.");
            yield return WalkTo(Point(97f,29.6f));
            Assert.That(rolls, Is.Zero, "Less than the authored three-unit walk started an encounter.");
            yield return WalkTo(Point(100.4f,29.6f), true);
            Assert.That(rolls, Is.EqualTo(1));
            Assert.That(player.position.x-zone.WorldBounds.xMin, Is.GreaterThanOrEqualTo(2.8f));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
            Assert.That(node.EncounterSpeciesIds, Does.Contain(session.Battle.Wild.speciesId));
            Assert.That(session.Battle.Wild.level, Is.InRange(6,9));
            Assert.That(session.Battle.IsCaptureLesson, Is.False);

            session.Act(BattleAction.Flee);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Escaped));
            session.LeaveBattle();
            Assert.That(session.NodeAvailable(node.Id), Is.True, "Escape incorrectly depleted the old encounter node.");
            Assert.That(session.Progress.nodeRefreshStates.Any(state => state.id == node.Id), Is.False);
            Assert.That(session.Progress.collectedNodeIds, Does.Not.Contain(node.Id));
            yield return WalkTo(Point(100.6f,29.6f));
            yield return WalkTo(Point(95.4f,29.6f));
            yield return WalkTo(Point(93.8f,29.6f));
            yield return WalkTo(Point(97f,29.6f));
            Assert.That(session.Battle, Is.Null, "Leaving and re-entering bypassed the native eight-second escape grace.");
            Assert.That(rolls, Is.EqualTo(1), "The escape grace permitted another random roll after a full real walk.");
        }

        [UnityTest]
        public IEnumerator AnOldCrystalPointDeadlineStillSuppressesBothEntryModesAfterSaveAndSessionRecreation()
        {
            yield return UseRuinsHabitat(new Vector2(96f,29.6f));
            string companionId = session.Party.Members[0].instanceId;
            long deadline = DateTimeOffset.UtcNow.ToUnixTimeSeconds()+120;
            // This is the existing schema4 manual-point payload: the map rectangle
            // belongs to content, so the saved stable id and UTC deadline stay identical.
            session.Progress.collectedNodeIds.Add(node.Id);
            session.Progress.nodeRefreshStates.Add(new NodeRefreshState { id=node.Id, availableAtUtc=deadline });
            session.Save(false);
            yield return RecreateCrystalSession();
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id==node.Id).availableAtUtc, Is.EqualTo(deadline));
            Assert.That(session.Party.Members[0].instanceId, Is.EqualTo(companionId));
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            int rolls = 0;
            zone.Configure(session,node,new EncounterZoneSettings(.6f,1f,.2f,0f),()=> { rolls++; return 0f; });
            // Configure clears contact tracking; exit and enter through real physics.
            yield return WalkTo(Point(93.8f,29.6f));
            yield return WalkTo(Point(100.5f,29.6f));
            var manual = session.World.Interactions.Single(value=>value.Id==node.Id);
            Assert.That(session.NodeAvailable(node.Id), Is.False);
            Assert.That(manual.CanInteract, Is.False);
            manual.Interact();
            Assert.That(session.Battle, Is.Null, "The retained E point bypassed its saved deadline.");
            Assert.That(rolls, Is.Zero, "Walking bypassed the old manual-point deadline.");
            session.Recover(false);
            Assert.That(session.Progress.nodeRefreshStates.Single(state=>state.id==node.Id).availableAtUtc, Is.EqualTo(deadline));

            // Advance only the saved clock fixture; production refresh and real steps
            // must reactivate both paths without a new id or a new save schema.
            session.Progress.nodeRefreshStates.Single(state=>state.id==node.Id).availableAtUtc=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-1;
            yield return new WaitForSecondsRealtime(1.15f);
            Assert.That(manual.CanInteract, Is.True);
            yield return WalkTo(Point(98.6f,29.6f),true);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle), "A refreshed old point remained permanently silent as a walking habitat.");
            Assert.That(rolls, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ThePoweredCrystalCourtJoinsTheSouthBridgeThePrismAndTheWestLanding()
        {
            const string conduit = "M03_CONDUIT";
            const string twinCrossing = "M03_TWIN_SEAL_CROSSING";
            yield return UseRuinsHabitat(new Vector2(91f, 43.75f));
            var sprites = root.GetComponentInChildren<DesignPackRuinsComposition>().GetComponentsInChildren<SpriteRenderer>();
            foreach (string asset in new[] { "RuinsCrystalCourtV1", "RuinsCrystalCourtCliffsV1" })
            {
                var art = Resources.Load<Sprite>("Art/MapDesignAdditions/" + asset);
                Assert.That(art, Is.Not.Null);
                Assert.That(sprites.Any(renderer => renderer.sprite == art), Is.True, asset + " is missing from the actual ruins scene.");
            }
            Assert.That(session.World.IsFieldOpen(conduit), Is.False);
            for (int step = 0; step < 36; ++step)
            {
                player.linearVelocity = Vector2.up * 4.2f;
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity = Vector2.zero;
            Assert.That(player.position.y - Point(0f, 0f).y, Is.InRange(44.30f, 44.95f),
                "The stone abutment must still stop real feet at the deep canal before the conduit is restored.");

            session.Progress.completedFieldIds.Add(conduit);
            Assert.That(session.World.OpenField(conduit), Is.True);
            yield return WalkTo(Point(91f, 48.65f));
            yield return WalkTo(Point(91f, 53.35f));
            var prism = session.World.Interactions.Single(target => target.Id == "M03_CRYSTAL_RESTORED_PRISM");
            Assert.That((Vector2)prism.transform.position, Is.EqualTo(Point(95f, 53.75f)));
            yield return WalkTo(Point(93.65f, 53.40f));
            yield return WalkTo(Point(95f, 53.75f));
            Assert.That(prism.CanInteract, Is.False, "Arriving at the physical landing must not award the guardian's prism early.");

            Assert.That(session.World.IsFieldOpen(twinCrossing), Is.False);
            Assert.That(session.World.OpenField(twinCrossing), Is.True);
            yield return WalkTo(Point(91f, 53.90f));
            yield return WalkTo(Point(87.1f, 53.69f));
            yield return WalkTo(Point(85.8f, 53.35f));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
        }

        [UnityTest]
        public IEnumerator TideShallowsCarryRealFeetAndOnlyTheirOptionalBayWalkStartsTheOriginalWildPool()
        {
            yield return UseRuinsHabitat(new Vector2(28.5f,48.6f),"M03_TIDE_ENCOUNTER");
            int rolls=0;
            zone.Configure(session,node,new EncounterZoneSettings(3f,1f,.2f,0f),()=> { rolls++; return 0f; });
            Assert.That(zone.WorldBounds,Is.EqualTo(new Rect(768f+23.75f,49.25f,2.75f,6.5f)));
            CollectionAssert.AreEquivalent(new[] { "wild-07","wild-08","wild-09" },node.EncounterSpeciesIds);
            Assert.That(node.MinLevel,Is.EqualTo(5)); Assert.That(node.MaxLevel,Is.EqualTo(8));
            Assert.That(node.RespawnSeconds,Is.EqualTo(120));
            var manual=session.World.Interactions.Single(value=>value.Id==node.Id);
            Assert.That((Vector2)manual.transform.position,Is.EqualTo(Point(26f,52f)),"The old manual point moved away from its stable anchor.");
            Assert.That(manual.GetComponent<CircleCollider2D>().radius,Is.EqualTo(.6f));
            var map=DesignPackCatalog.GetMap("M03");
            var mapRoot=root.transform.Find("DesignPackWorld/"+map.Id+" — "+map.Name);
            var canal = mapRoot.GetComponentsInChildren<MeshRenderer>(true)
                .Single(layer => layer.name == "Continuous flowing canal and pools").sharedMaterial;
            Assert.That(canal.GetFloat("_TidewindFordMask"), Is.Zero, "The ruins canal must keep its own shallow-water mask.");
            var water=mapRoot.Find("Water").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var collision=mapRoot.Find("Collision").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var bayCell=new Vector3Int(24,52,0);
            Assert.That(water.HasTile(bayCell),Is.True,"The shallow encounter bay was painted as dry ground.");
            Assert.That(collision.HasTile(bayCell),Is.False,"Visible shallow water still blocks the real traveler.");
            var roadCell=new Vector3Int(28,52,0);
            Assert.That(water.HasTile(roadCell),Is.False,"The temple's optional bypass was flooded.");
            Assert.That(collision.HasTile(roadCell),Is.False);
            var offshore=new Vector3Int(20,52,0);
            Assert.That(water.HasTile(offshore),Is.True,"The new western rock joins belong to the deep shore.");
            Assert.That(collision.HasTile(offshore),Is.True,"Dressing the deep shore must not open a second crossing.");

            var feet=player.GetComponent<CapsuleCollider2D>();
            var hits=new RaycastHit2D[8];
            var solids=new ContactFilter2D { useTriggers=false };
            yield return WalkTo(Point(28.5f,50.95f));
            int hitCount=feet.Cast(Vector2.left,solids,hits,2f);
            Assert.That(hits.Take(hitCount).Any(hit=>hit.collider.name=="Tide Temple south processional stair west cheek"),Is.True,
                "The visible lower stair cheek must stop the real capsule sliding off the tread.");
            yield return WalkTo(Point(28.5f,56.15f));
            yield return WalkTo(Point(28.5f,59.13f));
            hitCount=feet.Cast(Vector2.right,solids,hits,2f);
            Assert.That(hits.Take(hitCount).Any(hit=>hit.collider.name=="Tide Temple upper stair east cheek"),Is.True,
                "The upper stair must also stop a lateral step through its visible stone cheek.");
            yield return null;
            Assert.That(session.PlayerTransform.GetComponent<PlayerInteractionSensor>().Current,
                Is.SameAs(session.World.Interactions.Single(target=>target.Id=="M03_CISTERN_DOOR")),
                "The intact stairs must lead to the real temple door.");
            // The current sluice has a solid valve pedestal. Approach it from the south apron.
            yield return WalkTo(Point(28.5f,56.15f));
            yield return WalkTo(Point(28.5f,49.6f));
            yield return WalkTo(Point(35.1f,49.6f));
            yield return WalkTo(Point(35.1f,50f));
            yield return WalkTo(Point(35.1f,49.6f));
            yield return WalkTo(Point(28.5f,49.6f));
            yield return WalkTo(Point(28.5f,48.6f));
            Assert.That(rolls,Is.Zero,"The normal temple or sluice approach was forced into the optional wild bay.");
            Assert.That(session.Battle,Is.Null);
            yield return WalkTo(Point(24.8f,48.6f));
            yield return WalkTo(Point(24.8f,49.65f));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(rolls,Is.Zero,"Entering the shallows or standing still counted as a full walk.");
            yield return WalkTo(Point(24.8f,51.5f));
            Assert.That(rolls,Is.Zero,"Less than three units inside the bay triggered a battle.");
            yield return WalkTo(Point(24.8f,55.2f),true);
            Assert.That(rolls,Is.EqualTo(1));
            Assert.That(player.position.y-zone.WorldBounds.yMin,Is.GreaterThanOrEqualTo(2.8f));
            Assert.That(water.HasTile(Vector3Int.FloorToInt((Vector3)(player.position-map.Origin))),Is.True,
                "The real encounter happened off the authored wading surface.");
            Assert.That(session.Panel,Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.Kind,Is.EqualTo(BattleKind.Wild));
            Assert.That(node.EncounterSpeciesIds,Does.Contain(session.Battle.Wild.speciesId));
            Assert.That(session.Battle.Wild.level,Is.InRange(5,8));
            Assert.That(session.Battle.IsCaptureLesson,Is.False);
            Assert.That(session.World.IsFieldOpen("M03_WATER_CHANNEL") || session.World.IsFieldOpen("M03_CONDUIT")
                || session.World.IsFieldOpen("C03_04"),Is.False,"Walking in the bay bypassed a guardian or machinery gate.");
            Assert.That(session.Progress.seals.Count,Is.Zero);
            session.Act(BattleAction.Flee);
            session.LeaveBattle();
            Assert.That(session.NodeAvailable(node.Id),Is.True,"A safe retreat spent the old point's 120-second victory/capture cooldown.");
            Assert.That(session.Progress.nodeRefreshStates.Any(state=>state.id==node.Id),Is.False);
            zone.Configure(session,node,new EncounterZoneSettings(3f,0f,.2f,0f),()=>1f);
            yield return WalkTo(Point(24.8f,57.31f));
            Assert.That(water.HasTile(Vector3Int.FloorToInt((Vector3)(player.position-map.Origin))),Is.False,
                "The shallow bay stairs must reach the dry north landing.");
        }

        private IEnumerator UseRuinsHabitat(Vector2 localFoot,string encounterId="M03_CRYSTAL_ENCOUNTER")
        {
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog,out var data,out var reason),Is.True,reason);
            data.roomId="tidal-0"; data.hasPosition=true;
            Vector2 foot=DesignPackCatalog.GetMap("M03").Origin+localFoot;
            data.playerX=foot.x; data.playerY=foot.y;
            Assert.That(session.Saves.Save(data,out reason),Is.True,reason);
            session.ContinueJourney();
            BindEncounterSession(encounterId);
            yield return new WaitForFixedUpdate();
            Assert.That(Vector2.Distance(player.position,foot),Is.LessThan(.05f),"The habitat's intended dry approach was unsafe.");
        }

        private void BindEncounterSession(string encounterId="M03_CRYSTAL_ENCOUNTER")
        {
            session.GetComponent<OpeningDirector>().enabled=false;
            player=session.PlayerTransform.GetComponent<Rigidbody2D>();
            session.PlayerTransform.GetComponent<TopDownPlayerMotor>().enabled=false;
            Assert.That(DesignPackCatalog.TryGetInteraction(encounterId,out node),Is.True);
            DesignPackEncounterZone.Install(session,root.transform);
            zone=root.GetComponentsInChildren<DesignPackEncounterZone>().Single(value=>value.NodeId==node.Id);
            Assert.That(session.Panel,Is.EqualTo(GamePanel.Explore));
        }

        private IEnumerator RecreateCrystalSession()
        {
            if(player!=null)player.linearVelocity=Vector2.zero;
            Object.Destroy(root);
            foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if(!previousCameras.ContainsKey(camera))Object.Destroy(camera.gameObject);
            yield return null;
            root=new GameObject("RecreatedCrystalHabitatSession");
            session=root.AddComponent<GameSession>();session.SaveDirectoryOverride=saveDirectory;
            yield return null;
            session.ContinueJourney();
            BindEncounterSession();
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator WalkTo(Vector2 target,bool stopAtBattle=false)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(player.position,target)/(4.2f*Time.fixedDeltaTime))+35;
            for(int index=0;index<steps && Vector2.Distance(player.position,target)>.045f;index++)
            {
                if(stopAtBattle && session.Panel==GamePanel.Battle)break;
                Vector2 delta=target-player.position;
                player.linearVelocity=delta.normalized*Mathf.Min(4.2f,delta.magnitude/Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            player.linearVelocity=Vector2.zero;
            yield return new WaitForFixedUpdate();
            if(stopAtBattle && session.Panel==GamePanel.Battle)yield break;
            Assert.That(Vector2.Distance(player.position,target),Is.LessThan(.1f),"A real habitat approach stopped at "+player.position+" before "+target);
        }
    }
}

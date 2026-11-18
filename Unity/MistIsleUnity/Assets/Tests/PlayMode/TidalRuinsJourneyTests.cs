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
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class TidalRuinsJourneyTests
    {
        private const string WaterGate = "M03_WATER_CHANNEL";
        private const string Conduit = "M03_CONDUIT";
        private const string WestPier = "M03_FLOATING_PLATFORMS";
        private const string EastPier = "M03_FLOATING_PLATFORMS_EAST";
        private const string Shells = "M03_TIDE_RESTORED_SHELLS";
        private const string Prism = "M03_CRYSTAL_RESTORED_PRISM";
        private GameObject root;
        private GameSession session;
        private Transform ruins;
        private Vector2 origin;
        private string saveDirectory;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "MistIsle-RuinsJourney-" + Guid.NewGuid().ToString("N"));
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { cameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { listeners.Add(listener, listener.enabled); listener.enabled = false; }
            yield return CreateSession();
            var save = new WorldSaveData
            {
                roomId = "tidal-0", openingStage = (int)OpeningStage.Complete,
                captureTutorialCompleted = true, selectedStarterSpeciesId = "moatail"
            };
            foreach (string id in new[] { "moatail", "crystal-gecko" })
            {
                var companion = new CreatureInstance(session.Catalog[id], 20, id == "moatail");
                save.roster.Add(companion);
                save.deployedIds.Add(companion.instanceId);
            }
            Assert.That(session.Saves.Save(save, out var error), Is.True, error);
            session.ContinueJourney();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RemoveSession();
            yield return null;
            foreach (var pair in cameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in listeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            cameras.Clear(); listeners.Clear();
            string full = Path.GetFullPath(saveDirectory);
            string parent = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
            Assert.That(full.StartsWith(parent + Path.DirectorySeparatorChar + "MistIsle-RuinsJourney-", StringComparison.Ordinal));
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }

        [UnityTest]
        public IEnumerator RuinsBranchesAreReachableInEitherOrderAndTheCrystalBridgeSurvivesReload()
        {
            var walkable = ReachableFromArrival();
            foreach (string id in new[] { "M03_TIDE_TEMPLE", WaterGate, WestPier, "M03_CRYSTAL_ARCHIVE", Conduit, "M03_CAUSEWAY_CACHE" })
                Assert.That(walkable, Does.Contain(Cell((Vector2)Target(id).transform.position - origin)), "No dry foot route to " + id);
            Assert.That(walkable.Contains(new Vector2Int(66, 43)), Is.False, "The tide island can be entered around the ferry.");
            Assert.That(walkable.Contains(new Vector2Int(91, 54)), Is.False, "The crystal island can be entered across the unpowered gap.");

            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(Conduit), Is.True);
            Assert.That(session.World.IsFieldOpen(WaterGate), Is.False);
            var bridge = new Vector3Int(91, 48, 0);
            Assert.That(ruins.Find("Water").GetComponent<Tilemap>().HasTile(bridge), Is.True);
            Assert.That(ruins.Find("Collision").GetComponent<Tilemap>().HasTile(bridge), Is.False);
            Assert.That(ReachableFromArrival(), Does.Contain(new Vector2Int(91, 54)));

            Vector2 savedOnBridge = origin + new Vector2(91.5f, 48.5f);
            Move(savedOnBridge);
            session.Save(false);
            yield return Restart();
            Assert.That(session.World.IsFieldOpen(Conduit), Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedOnBridge), Is.LessThan(.01f));
            Assert.That(ruins.GetComponentsInChildren<MeshRenderer>().Any(mesh => mesh.name == "Raised crystal causeway"), Is.True);
        }

        [UnityTest]
        public IEnumerator SluiceUnlocksARealRoundTripFerryAndMidTripSaveUsesDryBank()
        {
            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            yield return Interact(WestPier);
            Assert.That(ferry.IsMoving, Is.False);
            Assert.That(session.Toast, Does.Contain("搁浅"));
            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(WaterGate), Is.True);
            Assert.That(session.World.IsFieldOpen(Conduit), Is.False);

            Vector2 departure = (Vector2)Target(WestPier).transform.position + Vector2.down * .8f;
            yield return Interact(WestPier);
            Assert.That(ferry.IsRiding, Is.True);
            yield return new WaitForSeconds(1.45f);
            Vector2 aboard = session.PlayerTransform.position;
            Assert.That(aboard.x - origin.x, Is.InRange(50f, 59.5f));
            Assert.That(Vector2.Distance(aboard, ferry.transform.position), Is.LessThan(.04f));
            Assert.That(session.PlayerTransform.GetComponent<Rigidbody2D>().simulated, Is.False);
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var midway, out var error), Is.True, error);
            Assert.That(Vector2.Distance(departure, new Vector2(midway.playerX, midway.playerY)), Is.LessThan(.01f));
            yield return WaitForDock(ferry);
            Assert.That(session.PlayerTransform.GetComponent<Rigidbody2D>().simulated, Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, Target(EastPier).transform.position), Is.LessThan(.025f));
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.True);

            yield return Restart();
            ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            Assert.That(Target(EastPier).Prompt, Does.Contain("召回"));
            yield return Interact(EastPier);
            Assert.That(ferry.IsMoving, Is.True);
            Assert.That(ferry.IsRiding, Is.False);
            yield return WaitForDock(ferry);
            yield return Interact(EastPier);
            Assert.That(ferry.IsRiding, Is.True);
            yield return WaitForDock(ferry);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, Target(WestPier).transform.position), Is.LessThan(.025f));
        }

        [UnityTest]
        public IEnumerator WinningEachGuardianUnlocksOnlyItsOwnVisibleRecoveryAndHarvest()
        {
            var composition = root.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(Target(Shells).CanInteract || Target(Prism).CanInteract, Is.False);
            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("crystal-warden");
            Assert.That(composition.CrystalRecovered, Is.True);
            Assert.That(composition.TideRecovered, Is.False);
            Assert.That(Target(Prism).CanInteract, Is.True);
            Assert.That(Target(Shells).CanInteract, Is.False);
            yield return Interact(Prism);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(3));
            Assert.That(Target(Prism).CanInteract, Is.False);

            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("tidal-warden");
            Assert.That(composition.TideRecovered, Is.True);
            yield return Interact(Shells);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(3));
            yield return Restart();
            composition = root.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(composition.TideRecovered && composition.CrystalRecovered, Is.True);
            Assert.That(Target(Shells).CanInteract || Target(Prism).CanInteract, Is.False);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(3));
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(3));
            Assert.That(session.Party.Count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TheTideTrialCanBeClearedFirstAndDoesNotUnlockTheCrystalWingOrTheLighthouse()
        {
            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("tidal-warden");
            Assert.That(session.Progress.seals.HasSeal("tidal-warden"), Is.True);
            Assert.That(session.Progress.seals.HasSeal("crystal-warden"), Is.False);
            Assert.That(session.World.IsFieldOpen(Conduit), Is.False);
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(Target(Shells).CanInteract, Is.True);
            Assert.That(Target(Prism).CanInteract, Is.False);
            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("crystal-warden");
            yield return Restart();
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(Target(Shells).CanInteract && Target(Prism).CanInteract, Is.True);
        }

        [UnityTest]
        public IEnumerator ChamberDoorsRevealTheRightChartsAndInteriorHarvestSurvivesReload()
        {
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("tidal-index"));
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("tidal-cistern"));
            yield return Interact("M03_INDEX_DOOR");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-index"));
            var index = session.World.GetBounds("tidal-index");
            Assert.That(index.Contains(session.PlayerTransform.position), Is.True);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (float stair in new[] { 8.9f, 21.25f })
                for (float y = 4.85f; y <= 16.3f; y += .25f)
                    Assert.That(PlayerFootprintSafety.IsClear(feet, index.min + new Vector2(stair, y), index),
                        Is.True, $"Furniture blocks stair at local {stair}, {y}.");
            var bookcases = root.GetComponentsInChildren<MeshFilter>()
                .Where(renderer => renderer.name == "Archive arched bookcase").ToArray();
            Assert.That(bookcases, Has.Length.EqualTo(8));
            var archiveWalls = root.GetComponentsInChildren<BoxCollider2D>()
                .Where(collider => collider.name == "Foundation-West lending wall"
                    || collider.name == "Foundation-East specimen wall"
                    || collider.name == "Foundation-North index wall").ToArray();
            Assert.That(archiveWalls, Has.Length.EqualTo(3));
            foreach (var shelf in bookcases)
            {
                Assert.That(shelf.sharedMesh.vertexCount, Is.GreaterThan(4));
                var position = (Vector2)shelf.transform.position;
                var wall = archiveWalls.Single(collider => collider.OverlapPoint(position));
                Assert.That(position.y - wall.bounds.min.y, Is.InRange(0f, .11f),
                    "The shelf should rest on the sill of a continuous masonry wall.");
            }
            foreach (var point in new[] { new Vector2(15f, 9.9f), new Vector2(5.7f, 9.9f),
                new Vector2(24.3f, 9.9f), new Vector2(10.65f, 15.4f), new Vector2(19.2f, 15.4f) })
                Assert.That(PlayerFootprintSafety.IsClear(feet, index.min + point, index), Is.True,
                    $"Archive approach {point} must remain clear.");
            Assert.That(session.Progress.visitedMapIds, Does.Contain("tidal-index"));
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("tidal-cistern"));
            foreach (string label in new[] { "M03_INDEX_READING_LEDGER", "M03_INDEX_SPECIMEN_LABEL" })
            {
                yield return Interact(label);
                Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
                yield return OpeningTestDriver.FinishDialogue(session);
                Assert.That(session.Progress.storyFlags, Does.Contain(label));
            }
            yield return Interact("M03_INDEX_RECORD");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_INDEX_RECORD"));
            yield return Interact("M03_INDEX_CRYSTAL");
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-index"));
            Assert.That(index.Contains(session.PlayerTransform.position), Is.True);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(2));
            Assert.That(Target("M03_INDEX_CRYSTAL").CanInteract, Is.False);

            yield return Interact("M03_INDEX_EXIT", Vector2.up * .8f);
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, origin + new Vector2(91f, 36.25f)), Is.LessThan(.2f));
            yield return Interact("M03_CISTERN_DOOR");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-cistern"));
            Assert.That(session.Progress.visitedMapIds, Does.Contain("tidal-cistern"));
            yield return Interact("M03_CISTERN_RECORD");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_CISTERN_RECORD"));
            yield return Interact("M03_CISTERN_POLLEN");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            yield return Interact("M03_CISTERN_EXIT", Vector2.up * .8f);
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(session.World.IsFieldOpen(WaterGate) || session.World.IsFieldOpen(Conduit), Is.False);
        }

        [UnityTest]
        public IEnumerator TideCourtColonnadeHasDryGroundFootprintsAndTheNorthGateFollowsTheThreeSeals()
        {
            var water = ruins.Find("Water").GetComponent<Tilemap>();
            var sprites = ruins.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.That(sprites.Any(sprite => sprite.name == "Waterlogged pier remnant"), Is.False);
            var pillars = sprites.Where(sprite => sprite.name == "Tide arena load-bearing outer pillar").ToArray();
            Assert.That(pillars, Has.Length.EqualTo(4));
            foreach (var column in pillars)
            {
                var foot = new Vector2(column.bounds.center.x, column.bounds.min.y) - origin;
                Assert.That(water.HasTile(Vector3Int.FloorToInt(foot)), Is.False);
                Assert.That(column.bounds.size.y, Is.GreaterThan(5));
            }
            var gate = ruins.Find("North three-seal pass");
            var shutter = gate.Find("West sliding bronze seal shutter");
            Assert.That(shutter.gameObject.activeSelf, Is.True);
            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.Progress.seals.RecordGuardianVictory("crystal-warden");
            yield return new WaitForSecondsRealtime(1.08f);
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(shutter.gameObject.activeSelf, Is.True);
            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            float deadline = Time.realtimeSinceStartup + 3f;
            while (shutter.gameObject.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.True);
            Assert.That(shutter.gameObject.activeSelf, Is.False);
        }

        private IEnumerator WinGuardian(string id)
        {
            yield return Interact(id);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            for (int i = 0; i < 80 && session.Battle.Outcome == BattleOutcome.Ongoing; i++) session.Act(BattleAction.Attack);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory));
            session.LeaveBattle();
            yield return OpeningTestDriver.FinishDialogue(session);
        }

        private static IEnumerator WaitForDock(DesignPackTideFerry ferry)
        {
            float timeout = Time.realtimeSinceStartup + 7f;
            while (ferry.IsMoving && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(ferry.IsMoving, Is.False, "The real floating deck failed to dock.");
        }

        private IEnumerator Interact(string id, Vector2? approach = null)
        {
            var target = Target(id);
            Assert.That(target.CanInteract, Is.True, id);
            Vector2 offset = approach ?? Vector2.down * .8f;
            Move((Vector2)target.transform.position + offset);
            if (approach.HasValue) session.PlayerTransform.GetComponent<TopDownPlayerMotor>().SetFacing(-offset);
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(target), "Real interaction sensor cannot reach " + id);
            Assert.That(sensor.TryInteractCurrent(), Is.True);
        }

        private void Move(Vector2 point)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = point;
            body.transform.position = point;
            Physics2D.SyncTransforms();
        }

        private IEnumerator CreateSession()
        {
            root = new GameObject("Isolated Tidal Ruins journey");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;
            var map = DesignPackCatalog.GetMap("M03");
            origin = map.Origin;
            ruins = root.transform.Find("DesignPackWorld/" + map.Id + " — " + map.Name);
        }

        private IEnumerator Restart()
        {
            RemoveSession();
            yield return null;
            yield return CreateSession();
            session.ContinueJourney();
            yield return null;
        }

        private void RemoveSession()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!cameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
        }

        private WorldInteraction Target(string id) => session.World.Interactions.Single(interaction => interaction.Id == id);
        private static Vector2Int Cell(Vector2 point) => Vector2Int.FloorToInt(point);

        private HashSet<Vector2Int> ReachableFromArrival()
        {
            var map = DesignPackCatalog.GetMap("M03");
            var tiles = ruins.Find("Collision").GetComponent<Tilemap>();
            var boxes = ruins.GetComponentsInChildren<BoxCollider2D>().Where(box => !box.isTrigger).ToArray();
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            var pending = new Queue<Vector2Int>();
            var reachable = new HashSet<Vector2Int>();
            var start = Cell(session.World.GetSpawn("tidal-0") - origin);
            pending.Enqueue(start); reachable.Add(start);
            while (pending.Count > 0)
            {
                Vector2Int from = pending.Dequeue();
                foreach (var direction in directions)
                {
                    var next = from + direction;
                    if (next.x < 0 || next.y < 0 || next.x >= map.Width || next.y >= map.Height || reachable.Contains(next)) continue;
                    if (tiles.HasTile(new Vector3Int(next.x, next.y, 0))) continue;
                    Vector2 centre = origin + (Vector2)next + new Vector2(.5f, .67f);
                    if (boxes.Any(box => box.OverlapPoint(centre))) continue;
                    reachable.Add(next); pending.Enqueue(next);
                }
            }
            return reachable;
        }
    }
}

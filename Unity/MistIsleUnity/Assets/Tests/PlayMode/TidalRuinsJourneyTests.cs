using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.Player;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class TidalRuinsJourneyTests
    {
        private const string WaterGate = "M03_WATER_CHANNEL";
        private const string Conduit = "M03_CONDUIT";
        private const string ArchiveConduitTrial = "M03_CONDUIT_ARCHIVE_TEST";
        private const string TideConduitTrial = "M03_CONDUIT_TIDE_TEST";
        private const string ConduitShards = "M03_CONDUIT_SHARDS";
        private const string WestPier = "M03_FLOATING_PLATFORMS";
        private const string EastPier = "M03_FLOATING_PLATFORMS_EAST";
        private const string Shells = "M03_TIDE_RESTORED_SHELLS";
        private const string SluiceShells = "M03_SLUICE_SHELLS";
        private const string WestSluiceValve = "M03_SLUICE_WEST_VALVE";
        private const string EastSluiceValve = "M03_SLUICE_EAST_VALVE";
        private const string Prism = "M03_CRYSTAL_RESTORED_PRISM";
        private const string TwinSealCrossing = "M03_TWIN_SEAL_CROSSING";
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
        public IEnumerator TheArrivalForkAndSouthCausewayCarryRealTravelerFeetAndTheOldCacheStaysClaimedAfterReload()
        {
            var archFeet = ruins.GetComponentsInChildren<BoxCollider2D>()
                .Where(value => value.name == "Foundation-West arrival ruin arch pillar foot").ToArray();
            Assert.That(archFeet, Has.Length.EqualTo(2), "The arrival arch needs two actual, separate ground feet.");
            foreach (var wall in archFeet)
            {
                Vector2 start = new Vector2(wall.bounds.center.x, wall.bounds.min.y - 1.1f);
                Move(start);
                var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
                var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
                bool enabled = motor.enabled;
                motor.enabled = false;
                try
                {
                    for (int step = 0; step < 30; step++)
                    { body.linearVelocity = Vector2.up * 4.2f; yield return new WaitForFixedUpdate(); }
                    body.linearVelocity = Vector2.zero;
                    Assert.That(session.PlayerTransform.GetComponent<CapsuleCollider2D>().IsTouching(wall), Is.True,
                        "The real traveler passed through the arrival arch's visible stone foot.");
                    Assert.That(body.position.y, Is.LessThan(wall.bounds.min.y), "The arch pillar only blocked its artwork.");
                }
                finally { body.linearVelocity = Vector2.zero; motor.enabled = enabled; }
            }

            // Only stage the initial west landing. Every following route leg uses the
            // actual session Rigidbody, its original capsule and the map's live solids.
            Move(origin + new Vector2(6.1f,39.8f));
            yield return WalkRealFeet(new Vector2(8.22f,39.8f), new Vector2(8.22f,42.7f),
                new Vector2(8.22f,39.8f), new Vector2(15f,39.05f));
            var arrival = Target("M03_WEST_ENTRY");
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(arrival), "The compass court lost its original readable route record.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            var atlasView = Camera.main.GetComponent<CoastalCamera>();
            Assert.That(atlasView.FocusPoint, Is.EqualTo(origin + new Vector2(19.4f, 41.27f)));
            Assert.That(session.DialogueText, Does.Contain("向北"));
            Assert.That(session.DialogueText, Does.Contain("潮汐神殿"));
            Assert.That(session.DialogueText, Does.Contain("南石桥"));
            Assert.That(session.DialogueText, Does.Contain("晶簇档案馆"));
            Assert.That(session.DialoguePageCount, Is.EqualTo(2));
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(atlasView.FocusPoint, Is.EqualTo(origin + new Vector2(24.2f, 36.95f)));
            Assert.That(session.DialogueText, Does.Contain("旧巡路补给箱"));
            Assert.That(session.DialogueText, Does.Contain("西桥头"));
            Assert.That(session.DialogueText, Does.Contain("断拱的门洞"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M03_WEST_ENTRY"),
                "The route record was saved before its actual second page finished.");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(atlasView.FocusPoint, Is.Null);
            Assert.That(Camera.main.orthographicSize, Is.EqualTo(5.6f).Within(.01f));

            // The north arm remains a normal walk, while the south arm reaches the
            // crystal wing without opening the unrelated sluice or either guardian.
            yield return WalkRealFeet(new Vector2(20.7f,41.4f), new Vector2(26.9f,43.4f),
                new Vector2(26.95f,46.7f), new Vector2(26.9f,43.4f),
                new Vector2(20.7f,41.4f), new Vector2(15f,39.05f),
                new Vector2(22f,36f), new Vector2(28f,35f), new Vector2(34f,31f),
                new Vector2(42f,30f), new Vector2(48f,27f), new Vector2(55f,27f));
            yield return DriveRealFeet(Vector2.up);
            Assert.That(session.PlayerTransform.position.y - origin.y, Is.InRange(28.15f, 29.05f),
                "The deck's north edge must stop the traveler before the deeper channel.");
            yield return WalkRealFeet(new Vector2(55f,27f), new Vector2(62f,27f), new Vector2(63f,27.35f), new Vector2(68.5f,28.1f),
                new Vector2(68.5f,30.7f), new Vector2(71f,31f), new Vector2(77f,36f),
                new Vector2(85f,33f), new Vector2(91f,32.0f));
            Assert.That(session.World.IsFieldOpen(WaterGate) || session.World.IsFieldOpen(Conduit), Is.False);
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(session.Progress.seals.Count, Is.Zero);
            var collision = ruins.Find("Collision").GetComponent<Tilemap>();
            foreach (var point in new[] { new Vector3Int(38,54,0), new Vector3Int(91,48,0), new Vector3Int(55,31,0) })
                Assert.That(collision.HasTile(point), Is.True, "The scenic route accidentally opened a puzzle gap or deep water at " + point);

            yield return WalkRealFeet(new Vector2(85f,33f), new Vector2(77f,36f), new Vector2(71f,31f),
                new Vector2(68.5f,30.7f), new Vector2(68.5f,28.1f), new Vector2(63f,27.35f),
                new Vector2(62f,27f), new Vector2(55f,27f), new Vector2(48f,27f),
                new Vector2(45.8f,27f), new Vector2(44.5f,24.5f), new Vector2(44f,20.2f));
            var cache = Target("M03_CAUSEWAY_CACHE");
            var cacheNode = DesignPackCatalog.GetMap("M03").Nodes.Single(value => value.Id == cache.Id);
            int crystals = session.Inventory.GetCount("crystal");
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(sensor.Current, Is.SameAs(cache), "The old cache is visible but cannot be reached from its south reading position.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            if (session.Panel == GamePanel.Dialogue) yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.openedChestIds.Count(id => id == cache.Id), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(crystals + 2));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins + cacheNode.RewardCoins));
            Assert.That(cache.CanInteract, Is.False);
            Vector2 savedFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();

            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedFoot), Is.LessThan(.05f));
            Assert.That(session.Progress.openedChestIds.Count(id => id == "M03_CAUSEWAY_CACHE"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(crystals + 2));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins + cacheNode.RewardCoins));
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_WEST_ENTRY"));
            Assert.That(session.World.IsFieldOpen(WaterGate) || session.World.IsFieldOpen(Conduit)
                || session.World.IsFieldOpen("C03_04"), Is.False);
            var restoredCache = Target("M03_CAUSEWAY_CACHE");
            Assert.That(restoredCache.CanInteract, Is.False);
            Assert.That(restoredCache.GetComponent<Collider2D>().enabled, Is.False);
            restoredCache.Interact();
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(crystals + 2), "Reload allowed a second claim of the old cache.");
        }

        [UnityTest]
        public IEnumerator ANewcomerCanTestTheConduitAndWalkThePoweredBridgeThenResumeAnOldFieldSave()
        {
            var walkable = ReachableFromArrival();
            foreach (string id in new[] { "M03_TIDE_TEMPLE", WaterGate, WestPier, "M03_CRYSTAL_ARCHIVE", Conduit, "M03_CAUSEWAY_CACHE" })
                Assert.That(walkable, Does.Contain(Cell((Vector2)Target(id).transform.position - origin)), "No dry foot route to " + id);
            Assert.That(walkable.Contains(new Vector2Int(66, 43)), Is.False, "The tide island can be entered around the ferry.");
            Assert.That(walkable.Contains(new Vector2Int(91, 54)), Is.False, "The crystal island can be entered across the unpowered gap.");

            AssertCrystalBridgeState(false);
            Assert.That(Target(ConduitShards).CanInteract || session.NodeAvailable(ConduitShards), Is.False);
            Move(origin + new Vector2(91f, 43.75f));
            yield return DriveRealFeet(Vector2.up);
            Assert.That(session.PlayerTransform.position.y - origin.y, Is.InRange(44.3f, 44.95f),
                "The south bank should stop the actual traveler capsule until the bridge rises.");

            var crystal = session.Party.Members.Single(member => member.speciesId == "crystal-gecko");
            Assert.That(session.Party.Remove(crystal.instanceId), Is.True);
            int initialCoins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            int initialCrystal = session.Inventory.GetCount("crystal");
            int[] initialBonds = session.Party.Members.Select(member => member.bond).Append(crystal.bond).ToArray();
            string[] initialFlags = session.Progress.storyFlags.ToArray();
            string pendingStory = session.Progress.pendingStoryId;
            const string pulsePath = "Archive conduit forecourt and east gallery/Moving crystal surge";
            const string eastRelayPath = "Archive conduit forecourt and east gallery/Powered east gallery relays";
            const string bridgeRelayPath = "Powered crystal bridge/Powered bridge landing relays";
            Transform Effect(string path) => ruins.GetComponentInChildren<DesignPackRuinsComposition>().transform.Find(path);
            var pulse = Effect(pulsePath);
            Move(origin + new Vector2(87.15f, 32.9f));
            yield return WalkRealFeet(new Vector2(87.15f, 33.6f));
            yield return TapNearby(ArchiveConduitTrial);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(pulse.gameObject.activeSelf, Is.True);
            Assert.That(pulse.position.x - origin.x, Is.LessThan(91f));
            string archiveFeedback = session.DialogueText;
            yield return OpeningTestDriver.FinishDialogue(session);
            AssertCrystalBridgeState(false);

            yield return WalkRealFeet(new Vector2(87.15f, 31.75f), new Vector2(94.85f, 31.75f), new Vector2(94.85f, 33.6f));
            yield return TapNearby(TideConduitTrial);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Is.Not.EqualTo(archiveFeedback));
            Assert.That(pulse.gameObject.activeSelf, Is.True);
            Assert.That(pulse.position.x - origin.x, Is.GreaterThan(91f));
            yield return OpeningTestDriver.FinishDialogue(session);
            AssertCrystalBridgeState(false);

            yield return WalkRealFeet(new Vector2(94.85f, 31.75f), new Vector2(91f, 31.8f));
            yield return TapNearby(Conduit);
            Assert.That(session.DialogueText, Does.Contain("晶角蜗牛").And.Contain("随身队伍"));
            yield return OpeningTestDriver.FinishDialogue(session);
            AssertCrystalBridgeState(false);
            Assert.That(Target(ConduitShards).CanInteract || session.NodeAvailable(ConduitShards), Is.False);
            Assert.That(session.Progress.completedFieldIds, Is.Empty);
            Assert.That(session.Progress.storyFlags, Is.EquivalentTo(initialFlags));
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo(pendingStory));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(initialCoins));
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(initialCrystal));

            Assert.That(session.Party.TryAdd(crystal), Is.True);
            Assert.That(session.Party.Members.Select(member => member.bond), Is.EqualTo(initialBonds));
            yield return TapNearby(Conduit);
            Assert.That(pulse.gameObject.activeSelf, Is.True);
            var eastRelays = Effect(eastRelayPath).gameObject;
            var bridgeRelays = Effect(bridgeRelayPath).gameObject;
            var groove = Effect("Archive conduit forecourt and east gallery/Dark inset silver channel around the east archive gallery")
                .GetComponent<MeshFilter>();
            Vector3[] grooveCorners = groove.sharedMesh.vertices;
            var litGroove = eastRelays.transform.Find("Lit inlay around the archive's east ground").GetComponent<MeshFilter>();
            Vector3[] litCorners = litGroove.sharedMesh.vertices;
            var stairCheek = ruins.Find("Collision").GetComponentsInChildren<EdgeCollider2D>()
                .Single(edge => edge.name == "West cheek of the archive relay stair");
            foreach (var corner in stairCheek.points)
            {
                Vector3 inlay = stairCheek.transform.TransformPoint(corner + stairCheek.offset + Vector2.right * .12f);
                Assert.That(DistanceToConduitGroove(groove.transform.InverseTransformPoint(inlay), grooveCorners), Is.LessThan(.08f),
                    "The dormant silver channel should follow the physical stair rail at every bend.");
                Assert.That(DistanceToConduitGroove(litGroove.transform.InverseTransformPoint(inlay), litCorners), Is.LessThan(.08f),
                    "The light should sit inside the same stone rail after power returns.");
            }
            Assert.That(DistanceToConduitGroove(new Vector2(100.60f, 37.54f), grooveCorners), Is.GreaterThan(.75f),
                "The conduit should leave the central stair treads free for the traveler.");
            Assert.That(eastRelays.activeSelf || bridgeRelays.activeSelf, Is.False,
                "The crossing is usable while the surge is still traveling toward its landing.");
            AssertCrystalBridgeState(true);
            float deadline = Time.realtimeSinceStartup + 5f;
            bool passedEastGallery = false;
            while (pulse.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
            {
                Vector2 point = groove.transform.InverseTransformPoint(pulse.position);
                bool onNorthSpan = point.y >= 44f && Mathf.Abs(point.x - 91f) < .025f;
                Assert.That(onNorthSpan || DistanceToConduitGroove(point, grooveCorners) < .025f, Is.True,
                    "The pulse left the east gallery's masonry groove or the raised bridge center at " + point);
                passedEastGallery |= point.x > 100f;
                if (bridgeRelays.activeSelf) Assert.That(eastRelays.activeSelf, Is.True);
                yield return null;
            }
            Assert.That(passedEastGallery, Is.True, "The pulse skipped the east gallery instead of rounding the archive.");
            Assert.That(pulse.gameObject.activeSelf, Is.False);
            Assert.That(pulse.position.y - origin.y, Is.GreaterThan(52f));
            Assert.That(bridgeRelays.activeSelf, Is.True);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { Conduit }));
            Assert.That(session.Progress.storyFlags.Except(initialFlags), Is.EquivalentTo(new[] { Conduit }));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(initialCoins + 12));
            Assert.That(Target(ConduitShards).CanInteract && session.NodeAvailable(ConduitShards), Is.True);
            Assert.That(ReachableFromArrival(), Does.Contain(new Vector2Int(91, 54)));

            var archiveFacade = Effect("M03_CRYSTAL_ARCHIVE_Art").GetComponent<SpriteRenderer>();
            Assert.That(archiveFacade.color.a, Is.EqualTo(1f).Within(.01f));
            yield return WalkRealFeet(new Vector2(93.3f, 31.8f), new Vector2(95.55f, 33.45f),
                new Vector2(99.15f, 35.25f), new Vector2(101.75f, 40f), new Vector2(99.2f, 43.8f),
                new Vector2(91f, 44f));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(archiveFacade.color.a, Is.LessThan(.4f), "The archive facade obscures the traveler at the south landing.");
            yield return WalkRealFeet(new Vector2(91f, 53.45f));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(archiveFacade.color.a, Is.EqualTo(1f).Within(.01f), "The archive facade stayed faded beyond the north landing.");
            yield return WalkRealFeet(new Vector2(91f, 48.5f));
            Vector2 savedOnBridge = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            AssertCrystalBridgeState(true);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedOnBridge), Is.LessThan(.01f));
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { Conduit }));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(initialCoins + 12));
            Assert.That(Effect(pulsePath).gameObject.activeSelf, Is.False, "Loading an already powered conduit should not replay the wake.");
            Assert.That(Effect(eastRelayPath).gameObject.activeSelf, Is.True);
            Assert.That(Effect(bridgeRelayPath).gameObject.activeSelf, Is.True);
            Assert.That(Target(ConduitShards).CanInteract, Is.True, "The old field ID should also expose the new harvest.");
            AssertShardGrowth(true);

            yield return WalkRealFeet(new Vector2(91f, 43.75f), new Vector2(94.7f, 43.0f));
            yield return TapNearby(ConduitShards);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(initialCrystal + 1));
            AssertShardGrowth(false);
            long readyAt = session.Progress.nodeRefreshStates.Single(state => state.id == ConduitShards).availableAtUtc;
            Assert.That(readyAt - DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Is.InRange(176L, 180L));
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(session.PlayerTransform.GetComponent<PlayerInteractionSensor>().TryInteractCurrent(), Is.False);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(initialCrystal + 1));
            yield return Restart();
            AssertCrystalBridgeState(true);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(initialCrystal + 1));
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == ConduitShards).availableAtUtc, Is.EqualTo(readyAt));
            Assert.That(Target(ConduitShards).CanInteract, Is.False);
            AssertShardGrowth(false);

            void AssertShardGrowth(bool mature)
            {
                var objects = ruins.Find("Objects");
                var growth = objects.Find(ConduitShards + "_Pickup").GetComponent<SpriteRenderer>();
                var spent = objects.Find(ConduitShards + "_Picked").GetComponent<SpriteRenderer>();
                Assert.That(growth.sprite.name, Is.EqualTo("ArchiveConduitGrowthV1"));
                Assert.That(spent.sprite.name, Is.EqualTo("ArchiveConduitSpentV1"));
                Assert.That(growth.gameObject.activeInHierarchy, Is.EqualTo(mature));
                Assert.That(spent.gameObject.activeInHierarchy, Is.EqualTo(!mature));
            }
        }

        private static float DistanceToConduitGroove(Vector2 point, Vector3[] corners)
        {
            float distance = float.PositiveInfinity;
            for (int i = 0; i < corners.Length; i += 4)
            {
                Vector2 start = (corners[i] + corners[i + 3]) * .5f;
                Vector2 end = (corners[i + 1] + corners[i + 2]) * .5f;
                Vector2 direction = end - start;
                float along = Mathf.Clamp01(Vector2.Dot(point - start, direction) / direction.sqrMagnitude);
                distance = Mathf.Min(distance, Vector2.Distance(point, start + direction * along));
            }
            return distance;
        }

        private void AssertCrystalBridgeState(bool powered)
        {
            Assert.That(session.World.IsFieldOpen(Conduit), Is.EqualTo(powered));
            Assert.That(session.World.IsFieldOpen(WaterGate) || session.World.IsFieldOpen(TwinSealCrossing)
                || session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(session.Progress.seals.Count, Is.Zero);
            Assert.That(ruins.GetComponentInChildren<DesignPackAtmosphere>().ConduitPowered, Is.EqualTo(powered));
            var composition = ruins.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(composition.transform.Find("Powered crystal bridge").gameObject.activeSelf, Is.EqualTo(powered));
            var water = ruins.Find("Water").GetComponent<Tilemap>();
            var collision = ruins.Find("Collision").GetComponent<Tilemap>();
            for (int y = 45; y < 52; y++)
            {
                var center = new Vector3Int(91, y, 0);
                Assert.That(water.HasTile(center), Is.True, $"The channel lost its water tile at {center}.");
                Assert.That(collision.HasTile(center), Is.EqualTo(!powered), $"Unexpected bridge collision at {center}.");
            }
            foreach (int x in new[] { 88, 93 })
            {
                var bank = new Vector3Int(x, 48, 0);
                Assert.That(water.HasTile(bank) && collision.HasTile(bank), Is.True, $"The bridge drained or unblocked adjacent water at {bank}.");
            }
        }

        [UnityTest]
        public IEnumerator SluiceUnlocksTheWalkedQuaysAndFerryRoundTripAndTheRestoredBedSurvivesReload()
        {
            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            AssertFerryDocking(ferry, west: true, powered: false);
            Assert.That(FerryLamp("West").intensity, Is.Zero);
            Assert.That(FerryLamp("East").intensity, Is.Zero);
            var stonework = ferry.GetComponentInChildren<SpriteRenderer>();
            Assert.That(stonework.color.grayscale, Is.LessThan(.8f), "The deck should read as grounded before repair.");
            var westFooting = new Vector3Int(45, 49, 0);
            Assert.That(ruins.Find("Collision").GetComponent<Tilemap>().HasTile(westFooting), Is.True);
            Assert.That(ruins.Find("TerrainBack").GetComponent<Tilemap>().HasTile(westFooting), Is.False,
                "The authored buttress should replace the checker tile while preserving its physical footprint.");
            Move(origin + new Vector2(44.126f, 50.005f));
            yield return WalkToWestQuay();
            Assert.That(Target(WestPier).Prompt, Does.Contain("水位过高"));
            yield return TapNearby(WestPier);
            Assert.That(ferry.IsMoving, Is.False);
            Assert.That(session.Toast, Does.Contain("搁浅").And.Contain("控水台").And.Contain("潮汐伙伴"));
            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(WaterGate), Is.True);
            Assert.That(session.World.IsFieldOpen(Conduit), Is.False);
            Assert.That(FerryLamp("West").intensity, Is.GreaterThan(.8f));
            Assert.That(FerryLamp("East").intensity, Is.InRange(.1f, .4f));
            Assert.That(stonework.color, Is.EqualTo(Color.white));
            AssertFerryDocking(ferry, west: true, powered: true);

            yield return WalkToWestQuay();
            var playerFeet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var stairCentre = new Vector2(46.52f, 44.44f);
            var southLanding = new Vector2(46.52f, 43.50f);
            yield return WalkRealFeet(southLanding, new Vector2(46.52f, 46.18f), stairCentre);
            foreach (var (side, direction) in new[] { ("left", Vector2.left), ("right", Vector2.right) })
            {
                var footing = ruins.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "Foundation-West quay entrance stair " + side + " footing");
                yield return DriveRealFeet(direction);
                Assert.That(playerFeet.IsTouching(footing), Is.True, "The traveler's capsule should touch the " + side + " stone footing.");
                yield return WalkRealFeet(stairCentre);
            }
            yield return WalkRealFeet(southLanding);
            yield return WalkRealFeet(new Vector2(48.9f, 43f));
            yield return DriveRealFeet(Vector2.up);
            var cheek = ruins.GetComponentsInChildren<BoxCollider2D>().Single(value => value.name == "Foundation-West quay north stair cheek");
            Assert.That(playerFeet.IsTouching(cheek), Is.True,
                "The flight's raised stone cheek must stop the traveler's real feet.");
            yield return WalkRealFeet(new Vector2(48.3f, 43f));
            yield return DriveRealFeet(Vector2.right);
            Assert.That(session.PlayerTransform.position.x - origin.x, Is.InRange(49.3f, 49.99f),
                "Opening the sluice must leave a genuine deep canal for the ferry to cross.");
            yield return WalkRealFeet(new Vector2(48.3f, 43f));
            Vector2 departure = session.PlayerTransform.position;
            yield return TapNearby(WestPier);
            Assert.That(ferry.IsRiding, Is.True);
            var firstBerth = (Vector2)ferry.transform.position;
            Assert.That(Vector2.Distance(departure, session.PlayerTransform.position), Is.LessThan(.55f),
                "Mounting at the pier must not teleport the traveler across the quay.");
            yield return new WaitForSeconds(.25f);
            Assert.That(Vector2.Distance(firstBerth, ferry.transform.position), Is.LessThan(.03f));
            Assert.That(session.PlayerTransform.position.x - departure.x, Is.InRange(.65f, 2.5f));
            Assert.That(session.PlayerTransform.GetComponent<SpriteFrameAnimator>().IsMoving, Is.True);
            yield return new WaitForSeconds(1.2f);
            Vector2 aboard = session.PlayerTransform.position;
            Assert.That(aboard.x - origin.x, Is.InRange(50f, 59.5f));
            Assert.That(Vector2.Distance(aboard, ferry.transform.position), Is.LessThan(.04f));
            Assert.That(session.PlayerTransform.GetComponent<Rigidbody2D>().simulated, Is.False);
            Assert.That(FerryLamp("West").intensity, Is.InRange(.37f, .73f));
            Assert.That(FerryLamp("East").intensity, Is.InRange(.37f, .73f));
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var midway, out var error), Is.True, error);
            Assert.That(Vector2.Distance(departure, new Vector2(midway.playerX, midway.playerY)), Is.LessThan(.01f));
            float landBy = Time.realtimeSinceStartup + 6f;
            while (ferry.IsMoving && session.PlayerTransform.position.x < origin.x + 59.7f && Time.realtimeSinceStartup < landBy)
                yield return null;
            Assert.That(ferry.IsRiding, Is.True, "The traveler should step from the stationary platform towards the dry pier before regaining control.");
            Assert.That(Vector2.Distance(ferry.transform.position, origin + new Vector2(58f, 42.45f)), Is.LessThan(.03f));
            Assert.That(session.PlayerTransform.position.x - origin.x, Is.InRange(59.7f, 61.40f));
            Assert.That(session.PlayerTransform.GetComponent<SpriteFrameAnimator>().IsMoving, Is.True);
            yield return WaitForDock(ferry);
            AssertFerryDocking(ferry, west: false, powered: true);
            Assert.That(session.PlayerTransform.GetComponent<Rigidbody2D>().simulated, Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, Target(EastPier).transform.position), Is.LessThan(.025f));
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.True);
            Assert.That(FerryLamp("West").intensity, Is.InRange(.1f, .4f));
            Assert.That(FerryLamp("East").intensity, Is.GreaterThan(.8f));

            Assert.That(Target(Shells).CanInteract, Is.False);
            yield return WalkRealFeet(new Vector2(62.65f, 42.55f), new Vector2(65.55f, 43.65f));
            yield return WinGuardian("tidal-warden", arrivedOnFoot: true);
            Assert.That(Target(Shells).CanInteract, Is.True);
            yield return WalkRealFeet(new Vector2(64.4f, 42.3f), new Vector2(64f, 41.8f));
            int initialShells = session.Inventory.GetCount("shell");
            yield return TapNearby(Shells);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(initialShells + 3));
            long ready = session.Progress.nodeRefreshStates.Single(value => value.id == Shells).availableAtUtc;
            yield return Restart();
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(initialShells + 3));
            Assert.That(Target(Shells).CanInteract, Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == Shells).availableAtUtc, Is.EqualTo(ready));
            ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            AssertFerryDocking(ferry, west: true, powered: true);
            Assert.That(Target(EastPier).Prompt, Does.Contain("召回"));
            Assert.That(FerryLamp("West").intensity, Is.GreaterThan(.8f));
            yield return WalkRealFeet(new Vector2(63.45f, 42.1f), new Vector2(62.15f, 42.6f));
            Vector2 waitingFoot = session.PlayerTransform.position;
            yield return TapNearby(EastPier);
            Assert.That(ferry.IsMoving, Is.True);
            Assert.That(ferry.IsRiding, Is.False);
            yield return new WaitForSeconds(.75f);
            ferry.enabled = false;
            ferry.enabled = true;
            AssertFerryDocking(ferry, west: true, powered: true);
            Assert.That(Target(EastPier).Prompt, Does.Contain("召回"));
            yield return TapNearby(EastPier);
            yield return WaitForDock(ferry);
            AssertFerryDocking(ferry, west: false, powered: true);
            Assert.That(Vector2.Distance(waitingFoot, session.PlayerTransform.position), Is.LessThan(.03f),
                "Summoning the empty platform must leave the traveler on the dry bank.");
            yield return TapNearby(EastPier);
            Assert.That(ferry.IsRiding, Is.True);
            yield return WaitForDock(ferry);
            AssertFerryDocking(ferry, west: true, powered: true);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, Target(WestPier).transform.position), Is.LessThan(.025f));
        }

        private void AssertFerryDocking(DesignPackTideFerry ferry, bool west, bool powered)
        {
            string bank = west ? "West" : "East";
            var dryFoot = (Vector2)Target(west ? WestPier : EastPier).transform.position;
            var berth = new Vector2(west ? 52f : 58f, 42.45f);
            Assert.That(Vector2.Distance(ferry.transform.position, origin + berth), Is.LessThan(.02f));
            Assert.That(Vector2.Distance(ferry.transform.position, dryFoot), Is.GreaterThan(3f));
            var collision = ruins.Find("Collision").GetComponent<Tilemap>();
            var water = ruins.Find("Water").GetComponent<Tilemap>();
            foreach (var layer in new[] { water, collision })
            {
                Assert.That(layer.HasTile(layer.WorldToCell(origin + berth)), Is.True);
                Assert.That(layer.HasTile(layer.WorldToCell(dryFoot)), Is.False);
            }

            var deck = ferry.GetComponentInChildren<SpriteRenderer>();
            float wetWidth = Mathf.Min(origin.x + 60f, deck.bounds.max.x) - Mathf.Max(origin.x + 50f, deck.bounds.min.x);
            Assert.That(wetWidth / deck.bounds.size.x, Is.GreaterThan(.90f), "Most of the moored deck should visibly float in the canal.");
            Transform stonework = ruins.GetComponentInChildren<DesignPackRuinsComposition>().transform;
            var stair = stonework.Find(bank + " ferry boarding stair").GetComponent<SpriteRenderer>();
            var high = stonework.Find("High tide over the boarding steps");
            var low = stonework.Find("Low water at the boarding steps");
            Assert.That(high.gameObject.activeSelf, Is.EqualTo(!powered));
            Assert.That(low.gameObject.activeSelf, Is.EqualTo(powered));
            var highWater = high.Find(bank + " foam at the high water mark").GetComponent<SpriteRenderer>();
            var lowWater = low.Find(bank + " wash at the exposed foot").GetComponent<SpriteRenderer>();
            Vector3 highMark = highWater.transform.TransformPoint(highWater.sprite.bounds.center);
            Vector3 lowMark = lowWater.transform.TransformPoint(lowWater.sprite.bounds.center);
            Assert.That((lowMark.x - highMark.x) * (west ? 1f : -1f), Is.InRange(.70f, 1.15f),
                "The waterline should visibly retreat along the flight towards the canal, mirrored on the two banks.");
            Assert.That(Mathf.Abs(lowMark.y - highMark.y), Is.LessThan(.45f));
            Assert.That(highWater.sortingOrder, Is.GreaterThan(stair.sortingOrder).And.LessThan(deck.sortingOrder));
            Assert.That(lowWater.sortingOrder, Is.GreaterThan(stair.sortingOrder).And.LessThan(deck.sortingOrder));
            var wetStone = high.Find(bank + " submerged treads").GetComponent<SpriteRenderer>();
            Assert.That(wetStone.sprite.texture, Is.SameAs(stair.sprite.texture));
            Assert.That(wetStone.sprite.rect.width, Is.GreaterThan(0f).And.LessThan(stair.sprite.rect.width));
            Assert.That(wetStone.sprite.rect.height, Is.EqualTo(stair.sprite.rect.height).Within(1f));
        }

        private Light2D FerryLamp(string bank) => ruins.GetComponentInChildren<DesignPackRuinsComposition>()
            .transform.Find(bank + " mooring signal").GetComponent<Light2D>();

        private IEnumerator WalkToWestQuay() => WalkRealFeet(new Vector2(42.25f, 50.2f), new Vector2(42.25f, 48.45f),
            new Vector2(44.15f, 47.1f), new Vector2(44.15f, 45.9f), new Vector2(46.2f, 45.9f),
            new Vector2(46.2f, 43.4f), new Vector2(48.3f, 43.4f));

        private IEnumerator DriveRealFeet(Vector2 direction, Collider2D stopAt = null)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            var feet = stopAt == null ? null : session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            string startingRoom = session.Progress.roomId;
            bool wasEnabled = motor.enabled;
            motor.enabled = false;
            try
            {
                int steps = Mathf.CeilToInt(1.1f / Time.fixedDeltaTime);
                for (int step = 0; step < steps && session.Progress.roomId == startingRoom; step++)
                {
                    if (feet != null && feet.IsTouching(stopAt)) break;
                    body.linearVelocity = direction * 4.2f;
                    yield return new WaitForFixedUpdate();
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = wasEnabled; }
        }

        [UnityTest]
        public IEnumerator TheSelectedCompanionBoardsWithItsOwnStepsAndAFarCompanionWaitsForTheOtherBank()
        {
            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            var selected = session.Party.Members.Single(creature => creature.speciesId == "crystal-gecko");
            session.OpenParty();
            session.SelectFollowingCompanion(selected.instanceId);
            session.ReturnFromParty();

            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            var follower = root.GetComponentInChildren<CompanionTrail>();
            var visual = follower.GetComponentInChildren<SpriteRenderer>();
            var animation = follower.GetComponent<SpriteFrameAnimator>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            Assert.That(follower.InstanceId, Is.EqualTo(selected.instanceId));
            Assert.That(root.GetComponentsInChildren<CompanionTrail>(), Has.Length.EqualTo(1));

            Move((Vector2)Target(WestPier).transform.position + Vector2.left * .24f);
            motor.SetFacing(Vector2.right);
            follower.Snap();
            yield return TapNearby(WestPier);
            Assert.That(ferry.IsRiding, Is.True);
            var boardingPoses = new HashSet<int>();
            float togetherUntil = Time.time + .45f;
            while (Time.time < togetherUntil)
            {
                if (animation.IsMoving) boardingPoses.Add(animation.CurrentFrameIndex);
                yield return null;
            }
            Assert.That(boardingPoses.Count, Is.GreaterThanOrEqualTo(2), "Boarding should use the selected companion's authored walk.");
            yield return new WaitForSeconds(1f);
            Vector2 aboardOffset = follower.transform.position - ferry.transform.position;
            Assert.That(aboardOffset.x, Is.InRange(-1.17f, -.96f));
            Assert.That(aboardOffset.y, Is.InRange(-.36f, -.24f));
            Assert.That(visual.forceRenderingOff, Is.False);
            Assert.That(animation.IsMoving, Is.False, "The deck carries the companion after its boarding steps.");
            yield return WaitForDock(ferry);
            yield return new WaitForSeconds(.45f);
            Vector2 east = Target(EastPier).transform.position;
            Assert.That(follower.transform.position.x, Is.GreaterThan(east.x + 1.2f));
            Assert.That(visual.forceRenderingOff, Is.False);

            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(sensor.Current, Is.SameAs(Target(EastPier)));
            Vector2 ashore = east + new Vector2(5.6f, -.80f);
            follower.transform.position = ashore;
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(ferry.IsRiding, Is.True);
            yield return new WaitForSeconds(1.45f);
            Assert.That(Vector2.Distance(follower.transform.position, ashore), Is.LessThan(.03f),
                "A companion outside boarding distance must not slide over the canal.");
            yield return WaitForDock(ferry);
            yield return new WaitForSeconds(.20f);
            Vector2 west = Target(WestPier).transform.position;
            Assert.That(Vector2.Distance(follower.transform.position, west), Is.InRange(1.1f, 2.1f));
            Assert.That(visual.forceRenderingOff, Is.False);
            Assert.That(follower.InstanceId, Is.EqualTo(selected.instanceId));
        }

        [UnityTest]
        public IEnumerator OpeningTheSluiceExposesHarvestsInTheRealDryBedAndTheSameDeadlineSurvivesReload()
        {
            var water = ruins.Find("Water").GetComponent<Tilemap>();
            var collision = ruins.Find("Collision").GetComponent<Tilemap>();
            var cell = new Vector3Int(39, 54, 0);
            int originalShells = session.Inventory.GetCount("shell");
            int originalCoins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            int[] originalBonds = session.Party.Members.Select(companion => companion.bond).ToArray();
            string originalPendingStory = session.Progress.pendingStoryId;
            string lockedFerryPrompt = Target(WestPier).Prompt;
            var composition = ruins.GetComponentInChildren<DesignPackRuinsComposition>();
            var trialReflection = composition.transform.Find("Moving reflection from the temporary sluice test");
            const string westRailName = "Foundation-West sluice stair inner cheek";
            const string eastRailName = "Foundation-East sluice stair inner cheek";
            EdgeCollider2D[] StairRails() => ruins.GetComponentsInChildren<EdgeCollider2D>(true)
                .Where(rail => rail.name == westRailName || rail.name == eastRailName).ToArray();
            var rails = StairRails();
            Assert.That(rails, Has.Length.EqualTo(2));
            Assert.That(rails.All(rail => !rail.gameObject.activeInHierarchy), Is.True);
            Assert.That(water.HasTile(cell) && collision.HasTile(cell), Is.True);
            Assert.That(Target(SluiceShells).CanInteract || session.NodeAvailable(SluiceShells), Is.False);
            session.HandleWorldAction("resource", SluiceShells);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(originalShells));

            var trials = new[] {
                (Id: WestSluiceValve, Foot: new Vector2(35.1f, 50f), WrongFlow: "贝床的刻线", RestoredFlow: "浅湾的缓水"),
                (Id: EastSluiceValve, Foot: new Vector2(40.9f, 50f), WrongFlow: "浮台的靠泊线", RestoredFlow: "浮台可以正常停靠")
            };
            Move(origin + new Vector2(35.1f, 49.6f));
            session.PlayerTransform.GetComponent<TopDownPlayerMotor>().SetFacing(Vector2.up);
            foreach (var trial in trials)
            {
                yield return WalkRealFeet(trial.Foot);
                yield return TapNearby(trial.Id);
                Assert.That(session.DialogueText, Does.Contain(trial.WrongFlow).And.Contain("试阀随即回位"));
                Assert.That(trialReflection.gameObject.activeSelf, Is.True);
                Assert.That(rails.All(rail => !rail.gameObject.activeInHierarchy), Is.True);
                yield return OpeningTestDriver.FinishDialogue(session);
                Assert.That(session.World.IsFieldOpen(WaterGate), Is.False);
                Assert.That(water.HasTile(cell) && collision.HasTile(cell), Is.True);
                Assert.That(Target(WestPier).Prompt, Is.EqualTo(lockedFerryPrompt));
                Assert.That(session.NodeAvailable(SluiceShells), Is.False);
                Assert.That(session.Progress.completedFieldIds, Is.Empty);
                Assert.That(session.Progress.storyFlags, Does.Not.Contain(trial.Id));
                Assert.That(session.Progress.pendingStoryId, Is.EqualTo(originalPendingStory));
                Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(originalCoins));
                Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(originalShells));
                Assert.That(session.Party.Members.Select(companion => companion.bond), Is.EqualTo(originalBonds));
            }

            yield return WalkRealFeet(new Vector2(38f, 49.95f));
            yield return TapNearby(WaterGate);
            var drain = composition.transform.Find("Moving waterline as the sluice drains");
            Assert.That(drain.gameObject.activeSelf, Is.True);
            Assert.That(trialReflection.gameObject.activeSelf, Is.False);
            Assert.That(water.HasTile(cell) || collision.HasTile(cell), Is.False);
            Assert.That(rails.All(rail => rail.gameObject.activeInHierarchy), Is.True);
            Assert.That(Target(SluiceShells).CanInteract && session.NodeAvailable(SluiceShells), Is.True);
            Assert.That(Target(WestPier).Prompt, Is.Not.EqualTo(lockedFerryPrompt));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(originalCoins + 12));
            yield return OpeningTestDriver.FinishDialogue(session);
            session.Save(false);
            yield return Restart();

            composition = ruins.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(composition.transform.Find("Moving waterline as the sluice drains").gameObject.activeSelf, Is.False);
            Assert.That(Target(SluiceShells).CanInteract, Is.True, "An old open sluice save needs no new flag for the harvest.");
            foreach (var trial in trials)
            {
                yield return Interact(trial.Id);
                Assert.That(session.DialogueText, Does.Contain("锁在关闭刻度").And.Contain(trial.RestoredFlow));
                yield return OpeningTestDriver.FinishDialogue(session);
                Assert.That(session.Progress.storyFlags, Does.Not.Contain(trial.Id));
                Assert.That(session.World.IsFieldOpen(WaterGate), Is.True);
            }
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { WaterGate }));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(originalCoins + 12));
            Move(origin + new Vector2(38f, 51.0f));
            rails = StairRails();
            var travelerBody = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var travelerFeet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var probe in new[] {
                (Y: 51.77f, WestStop: 37.11f, EastStop: 38.85f),
                (Y: 52.41f, WestStop: 37.35f, EastStop: 38.65f)
            })
            {
                Vector2 center = new Vector2(38f, probe.Y);
                foreach (var side in new[] {
                    (Name: westRailName, Direction: Vector2.left, Stop: probe.WestStop),
                    (Name: eastRailName, Direction: Vector2.right, Stop: probe.EastStop)
                })
                {
                    yield return WalkRealFeet(center);
                    var rail = rails.Single(candidate => candidate.name == side.Name);
                    yield return DriveRealFeet(side.Direction, rail);
                    Assert.That(travelerFeet.IsTouching(rail), Is.True, "The traveler should touch the stone at " + side.Name);
                    Assert.That(travelerBody.position.x - origin.x, Is.EqualTo(side.Stop).Within(.15f));
                }
                yield return WalkRealFeet(center);
            }
            yield return WalkRealFeet(new Vector2(38f, 53.8f), new Vector2(39.15f, 54.09f));
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(sensor.Current, Is.SameAs(Target(SluiceShells)));
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(originalShells + 2));
            var deadline = session.Progress.nodeRefreshStates.Single(state => state.id == SluiceShells).availableAtUtc;
            Assert.That(deadline - DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Is.InRange(146L, 150L));
            Assert.That(Target(SluiceShells).CanInteract, Is.False);

            yield return Restart();
            Assert.That(session.World.IsFieldOpen(WaterGate), Is.True);
            Assert.That(Target(SluiceShells).CanInteract, Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == SluiceShells).availableAtUtc, Is.EqualTo(deadline));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(originalShells + 2));
        }

        [UnityTest]
        public IEnumerator TheTideSealExposesTheBackwaterCoralShelfAndItsOwnHarvestDeadline()
        {
            const string coral = "M03_BACKWATER_CORAL";
            const string item = "backwater-coral";
            var stair = new Vector2(67.35f, 40.10f);
            var reef = new Vector2(67.35f, 38.72f);
            Move(origin + stair);
            AssertCoral(false, false);
            var flood = ruins.GetComponentsInChildren<BoxCollider2D>().Single(collider =>
                collider.name == "Deep water across the unrecovered reef");
            yield return DriveRealFeet(Vector2.down, flood);
            Assert.That(session.PlayerTransform.GetComponent<CapsuleCollider2D>().IsTouching(flood), Is.True);
            Assert.That(session.PlayerTransform.position.y - origin.y, Is.InRange(38.98f, 39.07f));
            Target(coral).Interact();
            Assert.That(session.Inventory.GetCount(item), Is.Zero);

            // An existing Tide Seal save already at the same stair has no field or story flag for this reef.
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var legacy, out var error), Is.True, error);
            legacy.seals.RecordGuardianVictory("tidal-warden");
            legacy.completedFieldIds.Add(WaterGate);
            legacy.playerX = origin.x + stair.x;
            legacy.playerY = origin.y + stair.y;
            Assert.That(session.Saves.Save(legacy, out error), Is.True, error);
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, origin + stair), Is.LessThan(.05f));
            AssertCoral(true, false);
            yield return WalkRealFeet(reef);
            var rim = ruins.Find("Collision/Foundation-Backwater reef seaward rim").GetComponent<EdgeCollider2D>();
            yield return DriveRealFeet(Vector2.down, rim);
            Assert.That(session.PlayerTransform.GetComponent<CapsuleCollider2D>().IsTouching(rim), Is.True);
            Assert.That(session.PlayerTransform.position.y - origin.y, Is.InRange(38.10f, 38.25f));
            yield return WalkRealFeet(reef);

            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var sideContacts = new List<Collider2D>();
            foreach (var side in new[] {
                (Direction: Vector2.left, StartX: 66.65f, MinX: 65.04f, MaxX: 65.60f, Cliff: "western"),
                (Direction: Vector2.right, StartX: reef.x, MinX: 68.39f, MaxX: 68.99f, Cliff: "eastern")
            })
            {
                yield return WalkRealFeet(new Vector2(side.StartX, reef.y));
                // Keep pushing after first contact: the old angled lip let the feet slide around its north end.
                yield return DriveRealFeet(side.Direction);
                yield return DriveRealFeet(side.Direction);
                Vector2 stopped = feet.attachedRigidbody.position - origin;
                Assert.That(stopped.x, Is.InRange(side.MinX, side.MaxX), "Slid off the lateral reef at " + stopped);
                Assert.That(stopped.y, Is.InRange(38.50f, 39.74f), "Slid beyond the shoulder of the low shelf at " + stopped);
                feet.GetContacts(new ContactFilter2D { useTriggers = false }, sideContacts);
                Assert.That(sideContacts.Any(hit => hit == rim || hit.name == "Foundation-Backwater " + side.Cliff + " cliff shoulder"), Is.True,
                    "Expected sustained contact with the solid reef edge at " + stopped);
                yield return WalkRealFeet(reef);
            }

            long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            yield return TapNearby(coral);
            Assert.That(session.Inventory.GetCount(item), Is.EqualTo(1));
            AssertCoral(false, true);
            long coralDeadline = Deadline(coral);
            Assert.That(coralDeadline, Is.InRange(before + 180, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 180));
            Assert.That(Target(Shells).CanInteract, Is.True);

            var bend = new Vector2(66.15f, 39.65f);
            var apron = new Vector2(65.25f, 40.55f);
            yield return WalkRealFeet(bend, apron, new Vector2(64f, 41f));
            yield return TapNearby(Shells);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(3));
            long shellDeadline = Deadline(Shells);
            Assert.That(Deadline(coral), Is.EqualTo(coralDeadline));
            yield return WalkRealFeet(apron, bend, reef);
            Vector2 savedFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedFoot), Is.LessThan(.05f));
            AssertCoral(false, true);
            Assert.That(Target(Shells).CanInteract, Is.False);
            Assert.That(Deadline(coral), Is.EqualTo(coralDeadline));
            Assert.That(Deadline(Shells), Is.EqualTo(shellDeadline));
            Target(coral).Interact();
            Assert.That(session.Inventory.GetCount(item), Is.EqualTo(1));
            session.Progress.nodeRefreshStates.Single(state => state.id == coral).availableAtUtc =
                DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            session.Save(false);
            yield return Restart();
            AssertCoral(true, false);
            Assert.That(Deadline(Shells), Is.EqualTo(shellDeadline));
            Assert.That(Target(Shells).CanInteract, Is.False);
            yield return TapNearby(coral);
            Assert.That(session.Inventory.GetCount(item), Is.EqualTo(2));

            // A save made at either cliff shoulder before it had collision must resume at the nearby stair.
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var cliffSave, out error), Is.True, error);
            foreach (var oldFoot in new[] { new Vector2(64.3458f, 39.0949f), new Vector2(69.4178f, 39.0968f) })
            {
                cliffSave.playerX = origin.x + oldFoot.x;
                cliffSave.playerY = origin.y + oldFoot.y;
                Assert.That(session.Saves.Save(cliffSave, out error), Is.True, error);
                yield return Restart();
                Assert.That(Vector2.Distance(session.PlayerTransform.position, origin + new Vector2(67.35f, 39.68f)), Is.LessThan(.05f));
                Assert.That(session.Inventory.GetCount(item), Is.EqualTo(2));
                Assert.That(session.Progress.seals.HasSeal("tidal-warden"), Is.True);
            }

            long Deadline(string id) => session.Progress.nodeRefreshStates.Single(state => state.id == id).availableAtUtc;
            void AssertCoral(bool ready, bool picked)
            {
                var art = ruins.Find("Objects/" + coral);
                var standing = art.Find(coral + "_Pickup").GetComponent<SpriteRenderer>();
                var spent = art.Find(coral + "_Picked").GetComponent<SpriteRenderer>();
                Assert.That(standing.sprite.name, Is.EqualTo("BackwaterCoralReadyV1"));
                Assert.That(spent.sprite.name, Is.EqualTo("BackwaterCoralPickedV1"));
                Assert.That(standing.gameObject.activeInHierarchy, Is.EqualTo(ready));
                Assert.That(spent.gameObject.activeInHierarchy, Is.EqualTo(picked));
                Assert.That(Target(coral).CanInteract, Is.EqualTo(ready));
            }
        }

        [UnityTest]
        public IEnumerator WinningEachGuardianUnlocksOnlyItsOwnVisibleRecoveryAndHarvest()
        {
            var composition = root.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(Target(Shells).CanInteract || Target(Prism).CanInteract, Is.False);
            Assert.That(session.NodeAvailable(Prism), Is.False);
            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("crystal-warden");
            Assert.That(composition.CrystalRecovered, Is.True);
            Assert.That(composition.TideRecovered, Is.False);
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.False, "The Crystal Seal alone cannot connect the courts.");
            AssertTwinBridgeClosed();
            Assert.That(Target(Prism).CanInteract, Is.True);
            Assert.That(session.NodeAvailable(Prism), Is.True);
            Assert.That(Target(Shells).CanInteract, Is.False);
            yield return Interact("crystal-warden");
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("圆庭东侧").And.Contain("复明棱晶").And.Contain("晶尘").And.Contain("棱镜协练"));
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return Interact(Prism);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(3));
            Assert.That(Target(Prism).CanInteract, Is.False);
            Assert.That(session.NodeAvailable(Prism), Is.False);

            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("tidal-warden", reportsTwinCrossing: true);
            Assert.That(composition.TideRecovered, Is.True);
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            yield return Interact(Shells);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(3));
            yield return Restart();
            composition = root.GetComponentInChildren<DesignPackRuinsComposition>();
            Assert.That(composition.TideRecovered && composition.CrystalRecovered, Is.True);
            Assert.That(Target(Shells).CanInteract || Target(Prism).CanInteract, Is.False);
            Assert.That(session.NodeAvailable(Prism), Is.False);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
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
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.False, "The Tide Seal alone cannot connect the courts.");
            AssertTwinBridgeClosed();
            Assert.That(Target(Shells).CanInteract, Is.True);
            Assert.That(Target(Prism).CanInteract, Is.False);
            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WinGuardian("crystal-warden", reportsTwinCrossing: true, waitForBridge: true);
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            yield return Restart();
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            Assert.That(Target(Shells).CanInteract && Target(Prism).CanInteract, Is.True);
        }

        [UnityTest]
        public IEnumerator AnOldTwoSealSaveWalksTheTwoCourtsBothWaysAndStillNeedsTheForestSeal()
        {
            var midspan = new Vector2(78.05f, 50.15f);
            var bounds = session.World.GetBounds("tidal-0");
            var waterCell = Vector3Int.FloorToInt(midspan);
            Assert.That(ruins.Find("Water").GetComponent<Tilemap>().HasTile(waterCell), Is.True);
            var footprint = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(footprint, origin + midspan, bounds), Is.False,
                "An unsafe saved foot in the closed channel needs to fall back onto dry ground.");

            session.Progress.openingStage = (int)OpeningStage.None;
            session.Progress.completedFieldIds.AddRange(new[] { WaterGate, Conduit });
            session.Progress.seals.RecordGuardianVictory("crystal-warden");
            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.Save(false);

            yield return Restart();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.None));
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            AssertTwinBridgeBuilt();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(Camera.main.GetComponent<CoastalCamera>().FocusPoint, Is.Null);
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { WaterGate, Conduit }));
            Assert.That(session.HasThreeSeals, Is.False);
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            Assert.That(ruins.Find("Water").GetComponent<Tilemap>().HasTile(waterCell), Is.True,
                "Restoring the deck should keep the flowing water underneath it.");

            Vector2[] route = {
                new Vector2(70.6f, 46.8f), new Vector2(72f, 47.28f), new Vector2(75.3f, 48.83f),
                new Vector2(78.05f, 50.15f), new Vector2(81.18f, 51.54f), new Vector2(84.18f, 53f),
                new Vector2(85.65f, 53.16f), new Vector2(87.1f, 53.69f), new Vector2(91f, 54f)
            };
            Move(origin + route[0]);
            yield return WalkRealFeet(route.Skip(1).ToArray());
            yield return WalkRealFeet(route.Reverse().Skip(1).ToArray());
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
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
            var bookcases = root.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.sprite != null && (renderer.sprite.texture.name == "ArchiveUpperRecessV1"
                    || renderer.sprite.texture.name == "ArchiveLowerLendingV1")).ToArray();
            Assert.That(bookcases.Count(renderer => renderer.sprite.texture.name == "ArchiveUpperRecessV1"), Is.EqualTo(4));
            Assert.That(bookcases.Count(renderer => renderer.sprite.texture.name == "ArchiveLowerLendingV1"), Is.EqualTo(2));
            var archiveWalls = root.GetComponentsInChildren<BoxCollider2D>()
                .Where(collider => collider.name == "Foundation-West lending wall"
                    || collider.name == "Foundation-East specimen wall"
                    || collider.name == "Foundation-North index wall").ToArray();
            Assert.That(archiveWalls, Has.Length.EqualTo(3));
            foreach (var shelf in bookcases)
            {
                var slot = shelf.bounds;
                var position = new Vector2(slot.center.x, slot.min.y);
                var wall = archiveWalls.Single(collider => collider.OverlapPoint(position));
                Assert.That(position.y - wall.bounds.min.y, Is.InRange(0f, .11f),
                    "The shelf should rest on the sill of a continuous masonry wall.");
                Assert.That(slot.min.x, Is.GreaterThanOrEqualTo(wall.bounds.min.x));
                Assert.That(slot.max.x, Is.LessThanOrEqualTo(wall.bounds.max.x));
                Assert.That(slot.max.y, Is.LessThan(wall.bounds.max.y), "The books should sit below the continuous cornice.");
                Assert.That(slot.size.y, Is.GreaterThan(wall.size.y * .86f));
            }
            foreach (var wall in archiveWalls)
            {
                var builtInBays = bookcases.Where(shelf => wall.OverlapPoint(new Vector2(shelf.bounds.center.x, shelf.bounds.min.y))).ToArray();
                bool upperGallery = wall.name == "Foundation-North index wall";
                Assert.That(builtInBays, Has.Length.EqualTo(upperGallery ? 4 : 1));
                Assert.That(builtInBays.Sum(shelf => shelf.bounds.size.x) / wall.size.x,
                    Is.GreaterThan(upperGallery ? .69f : .95f), "Painted masonry bridges the books to the wall.");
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
            var exteriorStair = root.GetComponentsInChildren<SpriteRenderer>()
                .Single(renderer => renderer.name == "Wide cut-stone steps from the conduit to the archive");
            Assert.That(exteriorStair.bounds.size.x, Is.GreaterThan(5f));
            Assert.That(exteriorStair.bounds.size.y, Is.GreaterThan(2f));
            var ruins = session.World.GetBounds("tidal-0");
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            for (float y = 35.5f; y <= 37.05f; y += .2f)
                Assert.That(PlayerFootprintSafety.IsClear(feet, origin + new Vector2(91f, y), ruins),
                    Is.True, $"The monumental exterior steps block the real arch approach at {y}.");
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
        public IEnumerator ArchiveSpecimenWalkUnlocksPrismRelayUsingInteriorCrystalAndPersists()
        {
            const string specimen = "M03_INDEX_SPECIMEN_LABEL";
            const string crystallight = "M03_INDEX_CRYSTAL";
            const string trainer = "M00_CENTER_TRAINING";
            Assert.That(session.PrismRelayTrainingUnlocked, Is.False);
            Assert.That(session.World.IsFieldOpen(Conduit), Is.False);
            Move(origin + new Vector2(88f, 34.6f));
            yield return WalkRealFeet(new Vector2(88f, 36.23f), new Vector2(91f, 36.23f));
            yield return TapNearby("M03_INDEX_DOOR");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-index"));
            Assert.That(session.PrismRelayTrainingUnlocked, Is.False, "Entering the archive must leave its specimens unread.");

            yield return WalkRealFeet(new Vector2(15f, 5.2f), new Vector2(21.25f, 5.2f),
                new Vector2(21.25f, 6.55f), new Vector2(24.93f, 6.55f));
            yield return TapNearby(specimen);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.PrismRelayTrainingUnlocked, Is.False, "The lesson is earned after reading its pages.");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.PrismRelayTrainingUnlocked, Is.True);

            yield return WalkRealFeet(new Vector2(21.25f, 6.55f), new Vector2(21.25f, 15.5f),
                new Vector2(24.08f, 16.02f));
            yield return TapNearby(crystallight);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(2));
            long readyAt = session.Progress.nodeRefreshStates.Single(state => state.id == crystallight).availableAtUtc;
            yield return WalkRealFeet(new Vector2(21.25f, 15.5f), new Vector2(21.25f, 5.2f),
                new Vector2(15f, 5.2f), new Vector2(15f, 3.08f));
            yield return TapNearby("M03_INDEX_EXIT");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, origin + new Vector2(91, 36.23f)), Is.LessThan(.2f));
            Assert.That(session.World.IsFieldOpen(Conduit), Is.False, "The optional material path must leave the field switch independent.");

            Assert.That(session.ChangeRoom("camp-0", false, "tidal-0"), Is.True);
            yield return Interact("M00_STORAGE");
            session.FinishCenterReveal();
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-companion-center"));
            yield return WalkRealFeet(new Vector2(16f, 12.65f), new Vector2(23.32f, 12.65f));
            yield return TapNearby(trainer);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterTraining));
            var learner = session.Party.Members.Single(member => member.isStarter);
            string learnerId = learner.instanceId;
            Assert.That(session.PrismRelayRequirement(learner), Is.Null);
            session.TeachPrismRelay(learnerId);
            session.TeachPrismRelay(learnerId);
            Assert.That(learner.knowsPrismRelay, Is.True);
            Assert.That(session.Party.Members.Where(member => !member.isStarter).Any(member => member.knowsPrismRelay), Is.False);
            Assert.That(session.Inventory.GetCount("crystal"), Is.Zero);

            yield return Restart();
            Assert.That(session.PrismRelayTrainingUnlocked, Is.True);
            Assert.That(session.Party.Members.Single(member => member.instanceId == learnerId).knowsPrismRelay, Is.True);
            Assert.That(session.Inventory.GetCount("crystal"), Is.Zero);
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == crystallight).availableAtUtc, Is.EqualTo(readyAt));
        }

        [UnityTest]
        public IEnumerator TideCourtColonnadeHasDryGroundFootprints()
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
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArchiveTerraceWallsStopTheTravelerWhileBothStairsCarryTheTour()
        {
            var walls = ruins.Find("Collision").GetComponentsInChildren<EdgeCollider2D>();
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            IEnumerator PressStone(string wallName, Vector2 direction)
            {
                var wall = walls.Single(edge => edge.name == wallName);
                motor.enabled = false;
                try
                {
                    for (int step = 0; step < 36 && !feet.IsTouching(wall); step++)
                    {
                        body.linearVelocity = direction * 4.2f;
                        yield return new WaitForFixedUpdate();
                    }
                    Assert.That(feet.IsTouching(wall), Is.True, "The traveler should physically touch the stone at " + wallName);
                }
                finally { body.linearVelocity = Vector2.zero; motor.enabled = true; }
            }
            foreach (var probe in new[] { (85.4f, "Archive west terrace wall"), (96.55f, "Archive east terrace wall") })
            {
                Move(origin + new Vector2(probe.Item1, 35.55f));
                yield return PressStone(probe.Item2, Vector2.up);
                Assert.That((body.position - origin).y, Is.LessThan(37f));
            }

            Move(origin + new Vector2(91f, 35.55f));
            var stairCentre = new Vector2(100.60f, 37.54f);
            yield return WalkRealFeet(new Vector2(91f, 37.8f), new Vector2(91f, 35.8f),
                new Vector2(95.55f, 34.15f), new Vector2(99.15f, 35.25f), stairCentre);
            foreach (var (side, direction) in new[] { ("West", Vector2.left), ("East", Vector2.right) })
            {
                yield return PressStone(side + " cheek of the archive relay stair", direction);
                yield return WalkRealFeet(stairCentre);
            }
            yield return WalkRealFeet(new Vector2(100.91f, 38.41f), new Vector2(101.75f, 40f),
                new Vector2(99.2f, 43.8f), new Vector2(91f, 44f));
            yield return WalkRealFeet(new Vector2(99.2f, 43.8f), new Vector2(101.75f, 40f),
                stairCentre, new Vector2(99.15f, 35.25f));

            yield return Interact("M03_INDEX_DOOR");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-index"));
            var record = Target("M03_INDEX_RECORD");
            Transform archive = record.transform.parent;
            SpriteRenderer Art(string name, string asset)
            {
                var renderer = archive.Find(name).GetComponent<SpriteRenderer>();
                Assert.That(renderer.enabled && renderer.gameObject.activeInHierarchy, Is.True, name);
                Assert.That(renderer.sprite, Is.SameAs(Resources.Load<Sprite>("Art/MapDesignAdditions/" + asset)), name);
                return renderer;
            }

            var relief = Art("Carved conduit bulkhead between the archive stairs", "ArchiveConduitBulkheadV1");
            var bulkhead = archive.Find("Foundation-Central terrace bulkhead").GetComponent<BoxCollider2D>().bounds;
            Vector2 originalCenter = (Vector2)archive.position + new Vector2(15.075f, 12.505f);
            Assert.That(Vector2.Distance(bulkhead.center, originalCenter), Is.LessThan(.015f));
            Assert.That(relief.bounds.min.x, Is.EqualTo(bulkhead.min.x).Within(.02f));
            Assert.That(relief.bounds.max.x, Is.EqualTo(bulkhead.max.x).Within(.02f));
            Assert.That(relief.bounds.max.y, Is.EqualTo(bulkhead.max.y).Within(.02f));

            var footings = archive.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name == "Continuous book-bay footing beside the stair").OrderBy(r => r.bounds.center.x).ToArray();
            var copings = archive.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name == "Book-bay coping meets the landing").OrderBy(r => r.bounds.center.x).ToArray();
            Assert.That(footings, Has.Length.EqualTo(2));
            Assert.That(copings, Has.Length.EqualTo(2));
            string[] sideWalls = { "Foundation-West lending wall", "Foundation-East specimen wall" };
            for (int side = 0; side < footings.Length; side++)
            {
                var sill = footings[side];
                Bounds wall = archive.Find(sideWalls[side]).GetComponent<BoxCollider2D>().bounds;
                Assert.That(sill.enabled, Is.True);
                Assert.That(sill.sharedMaterial.GetTexture("_Stone").name, Is.EqualTo("ArchiveLowerLendingV1"));
                Assert.That(sill.bounds.min.x, Is.EqualTo(wall.min.x).Within(.02f));
                Assert.That(sill.bounds.max.x, Is.EqualTo(wall.max.x).Within(.02f));
                Assert.That(sill.bounds.min.y, Is.EqualTo(relief.bounds.min.y).Within(.02f));
                Assert.That(sill.bounds.max.y, Is.GreaterThan(wall.min.y));
                var coping = copings[side];
                Assert.That(coping.bounds.min.x, Is.EqualTo(wall.min.x).Within(.02f));
                Assert.That(coping.bounds.max.x, Is.EqualTo(wall.max.x).Within(.02f));
                Assert.That(coping.bounds.max.y, Is.EqualTo(relief.bounds.max.y).Within(.02f));
            }

            var niche = Art("Recessed ashlar bay behind the relay crystal", "ArchiveCrystalRelayRecessV1");
            var crystal = archive.Find("Archive — central relay crystal").GetComponent<SpriteRenderer>();
            Assert.That(niche.bounds.center.x, Is.EqualTo(crystal.bounds.center.x).Within(.15f));
            Assert.That(niche.sortingOrder, Is.LessThan(crystal.sortingOrder));
            var compass = Art("Etched archive floor compass", "ArchiveEtchedCompassV1");
            Assert.That(compass.bounds.Contains(record.transform.position), Is.True);
            Assert.That(compass.sortingOrder, Is.LessThan(relief.sortingOrder));

            yield return WalkRealFeet(new Vector2(8.9f, 4.85f), new Vector2(8.9f, 15.4f),
                new Vector2(15f, 15.4f), new Vector2(15f, 15.92f));
            yield return TapNearby("M03_INDEX_RECORD");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_INDEX_RECORD"));
            yield return WalkRealFeet(new Vector2(15f, 15.4f), new Vector2(21.25f, 15.4f), new Vector2(21.25f, 9.9f));
        }

        [UnityTest]
        public IEnumerator ArchiveEastShoreFollowsDeepWaterAndKeepsTheOldRelayStairWalkable()
        {
            var water = ruins.Find("Water").GetComponent<Tilemap>();
            var solids = ruins.Find("Collision").GetComponent<CompositeCollider2D>();
            var bank = ruins.GetComponentsInChildren<MeshFilter>().Single(item => item.name == "Joined east foundation of the archive island");
            var model = bank.sharedMesh;
            Assert.That(model.bounds.max.y, Is.LessThan(45f), "The archive shore should stop at the main channel.");
            var vertices = model.vertices;
            for (int section = 0; section < vertices.Length; section += 4)
            {
                Vector2 crown = vertices[section + 2];
                int x = Mathf.FloorToInt(crown.x), y = Mathf.FloorToInt(crown.y);
                Assert.That(Enumerable.Range(x - 1, 4).Any(edge =>
                    !water.HasTile(new Vector3Int(edge - 1, y, 0)) && water.HasTile(new Vector3Int(edge, y, 0))),
                    Is.True, "The cliff overshot its local dry-to-deep transition near " + crown);
            }

            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            Vector2 oldStairFoot = origin + new Vector2(100.50165f, 37.49976f);
            Vector2 oldGalleryFoot = origin + new Vector2(101.74512f, 40.10638f);
            Assert.That(PlayerFootprintSafety.IsClear(feet, oldStairFoot, session.World.GetBounds("tidal-0")), Is.True);
            Assert.That(PlayerFootprintSafety.IsClear(feet, oldGalleryFoot, session.World.GetBounds("tidal-0")), Is.True);

            Move(origin + new Vector2(100.5f, 34.8f));
            yield return WalkRealFeet(new Vector2(104.6f, 34.3f));
            motor.enabled = false;
            try
            {
                for (int step = 0; step < 38 && !feet.IsTouching(solids); step++)
                {
                    body.linearVelocity = Vector2.right * 4.2f;
                    yield return new WaitForFixedUpdate();
                }
                Assert.That(feet.IsTouching(solids), Is.True);
                Assert.That((body.position - origin).x, Is.InRange(106.35f, 107f));
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = true; }
            yield return WalkRealFeet(new Vector2(104.6f, 34.3f), new Vector2(100.5f, 34.8f),
                oldStairFoot - origin, new Vector2(100.91f, 37.65f), new Vector2(100.91f, 38.41f),
                new Vector2(101.62f, 39.02f), oldGalleryFoot - origin);

            // Older journeys can resume on these steps with only the original conduit ID.
            Assert.That(session.Saves.TryLoad(session.Catalog, out var legacy, out var error), Is.True, error);
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            legacy.hasPosition = true;
            legacy.playerX = oldStairFoot.x;
            legacy.playerY = oldStairFoot.y;
            legacy.completedFieldIds.Add(Conduit);
            Assert.That(session.Saves.Save(legacy, out error), Is.True, error);
            yield return Restart();
            AssertCrystalBridgeState(true);
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { Conduit }));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, oldStairFoot), Is.LessThan(.01f));
            var gallery = ruins.GetComponentInChildren<DesignPackRuinsComposition>().transform.Find("Archive conduit forecourt and east gallery");
            Assert.That(gallery.Find("Powered east gallery relays").gameObject.activeSelf, Is.True);
            Assert.That(gallery.Find("Moving crystal surge").gameObject.activeSelf, Is.False);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins));
            yield return WalkRealFeet(new Vector2(100.91f, 38.41f), new Vector2(101.62f, 39.02f), oldGalleryFoot - origin);
        }

        [UnityTest]
        public IEnumerator ShallowKelpRegrowsAtItsSavedDeadlineAndKeepsTheOriginalTempleInteractions()
        {
            const string kelp = "M03_TIDE_KELP";
            var bed = new Vector2(24.78f, 54.98f);
            var approach = new Vector2(24.78f, 54.32f);
            Assert.That(DesignPackCatalog.TryGetInteraction(kelp, out var node), Is.True);
            Assert.That(Vector2.Distance(node.Position - origin, bed), Is.LessThan(.001f));
            Assert.That(node.ItemId, Is.EqualTo(GameCatalog.TideKelpId));
            var cell = Vector3Int.FloorToInt(bed);
            Assert.That(ruins.Find("Water").GetComponent<Tilemap>().HasTile(cell), Is.True);
            Assert.That(ruins.Find("Collision").GetComponent<Tilemap>().HasTile(cell), Is.False);
            yield return Interact("M03_TIDE_TEMPLE", Vector2.down * .55f);
            yield return FinishRoutePlaque("潮藻", "同行伙伴", "试阀");

            Move(origin + new Vector2(24.78f, 53.55f));
            yield return WalkRealFeet(approach);
            AssertBed(true);
            session.Inventory.Add(GameCatalog.TideKelpId, int.MaxValue - 1);
            yield return TapNearby(kelp);
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(int.MaxValue - 1));
            Assert.That(session.Progress.nodeRefreshStates.Any(state => state.id == kelp), Is.False);
            AssertBed(true);
            Assert.That(session.Inventory.TryConsume(GameCatalog.TideKelpId, int.MaxValue - 1), Is.True);
            long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            yield return TapNearby(kelp);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(2));
            AssertBed(false);
            Assert.That(session.NodeAvailable("M03_TIDE_ENCOUNTER"), Is.True);
            long deadline = session.Progress.nodeRefreshStates.Single(state => state.id == kelp).availableAtUtc;
            Assert.That(deadline, Is.InRange(before + 165, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 165));
            yield return Restart();
            AssertBed(false);
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(2));
            var saved = session.Progress.nodeRefreshStates.Single(state => state.id == kelp);
            Assert.That(saved.availableAtUtc, Is.EqualTo(deadline));
            saved.availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            session.Save(false);
            yield return Restart();
            AssertBed(true);
            yield return TapNearby(kelp);
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(4));
            Assert.That(session.Progress.nodeRefreshStates.Count(state => state.id == kelp), Is.EqualTo(1));

            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            foreach (var stop in new[] {
                (WestSluiceValve, new Vector2(35.1f, 50f)),
                ("M03_CISTERN_DOOR", new Vector2(28.5f, 59.13f))
            })
            {
                Move(origin + stop.Item2);
                yield return new WaitForSecondsRealtime(.24f);
                Assert.That(sensor.Current, Is.SameAs(Target(stop.Item1)));
            }
            yield return Interact("M03_TIDE_ENCOUNTER", Vector2.down * .45f);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
            Assert.That(session.Progress.completedFieldIds, Is.Empty);

            void AssertBed(bool ready)
            {
                var objects = ruins.Find("Objects");
                var standing = objects.Find(kelp + "_Pickup").GetComponent<SpriteRenderer>();
                var cut = objects.Find(kelp + "_Picked").GetComponent<SpriteRenderer>();
                Assert.That(standing.sprite.name, Is.EqualTo("TideKelpBedReadyV1"));
                Assert.That(cut.sprite.name, Is.EqualTo("TideKelpBedCutV1"));
                Assert.That(standing.gameObject.activeInHierarchy, Is.EqualTo(ready));
                Assert.That(cut.gameObject.activeInHierarchy, Is.EqualTo(!ready));
                Assert.That(Target(kelp).CanInteract, Is.EqualTo(ready));
            }
        }

        [UnityTest]
        public IEnumerator TheTideTempleKeepsItsStoneStepsOpenAndItsColonnadeFeetSolid()
        {
            Move(origin + new Vector2(28.5f, 57.8f));
            yield return WalkRealFeet(new Vector2(28.5f, 59.68f));
            var plinths = ruins.Find("Collision").GetComponentsInChildren<BoxCollider2D>()
                .Where(body => body.name.StartsWith("Foundation-Tide temple", StringComparison.Ordinal)).ToArray();
            Assert.That(plinths, Has.Length.EqualTo(4));
            Assert.That(plinths.All(body => body.enabled && !body.isTrigger), Is.True);
        }

        [UnityTest]
        [Timeout(110000)]
        public IEnumerator ThreeSealsGuideTheWestboundFerryAndTheLegacyConduitRouteToTheNorthPass()
        {
            yield return Interact(Conduit);
            yield return OpeningTestDriver.FinishDialogue(session);
            foreach (string guardian in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" })
                session.Progress.seals.RecordGuardianVictory(guardian);
            session.RefreshDesignWorldConsequences();
            Assert.That(session.World.IsFieldOpen(WaterGate), Is.False);
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);

            Move(origin + new Vector2(91f, 53.45f));
            Assert.That(session.Objective, Does.Contain("浮台停运").And.Contain("晶桥").And.Contain("南石桥").And.Contain("西岸"));
            yield return WalkRealFeet(new Vector2(91f, 44f), new Vector2(99.2f, 43.8f), new Vector2(101.75f, 40f),
                new Vector2(99.15f, 35.25f), new Vector2(95.55f, 33.45f), new Vector2(93.3f, 31.8f));
            Assert.That(session.Objective, Does.Contain("档案馆侧").And.Contain("南石桥").And.Contain("神殿东侧"));

            yield return Interact(WaterGate);
            yield return OpeningTestDriver.FinishDialogue(session);
            Move(origin + new Vector2(91f, 53.45f));
            Assert.That(session.Objective, Does.Contain("两印石桥").And.Contain("东码头").And.Contain("向西"));
            yield return WalkRealFeet(new Vector2(91f, 54f), new Vector2(87.1f, 53.69f), new Vector2(85.65f, 53.16f),
                new Vector2(84.18f, 53f), new Vector2(81.18f, 51.54f), new Vector2(78.05f, 50.15f),
                new Vector2(75.3f, 48.83f), new Vector2(72f, 47.28f), new Vector2(70.6f, 46.8f),
                new Vector2(70.6f, 44.45f), new Vector2(68.9f, 43.4f), new Vector2(65.55f, 43.65f),
                new Vector2(62.65f, 42.55f), new Vector2(62.15f, 42.6f));
            Assert.That(session.Objective, Does.Contain("东码头").And.Contain("召回").And.Contain("西岸"));

            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            yield return TapNearby(EastPier);
            yield return WaitForDock(ferry);
            Assert.That(session.Objective, Does.Contain("东码头").And.Contain("向西"));
            yield return TapNearby(EastPier);
            Assert.That(ferry.IsRiding, Is.True);
            Assert.That(session.Objective, Does.Contain("驶向西岸"));
            yield return WaitForDock(ferry);
            Assert.That(session.Objective, Does.Contain("已到西岸").And.Contain("神殿东侧"));

            yield return WalkRealFeet(new Vector2(48.3f, 43.4f), new Vector2(46.2f, 43.4f), new Vector2(46.2f, 45.9f),
                new Vector2(44.15f, 45.9f), new Vector2(44.15f, 47.1f), new Vector2(42.25f, 48.45f),
                new Vector2(42.25f, 50.2f), new Vector2(43.35f, 51.85f), new Vector2(44.55f, 53.70f), new Vector2(44.55f, 57.75f),
                new Vector2(40.2f, 59.75f), new Vector2(40f, 64f), new Vector2(52f, 66f), new Vector2(56f, 70f));
            Assert.That(session.Objective, Does.Contain("北岸大石阶").And.Contain("遗迹北门"));
        }

        [UnityTest]
        public IEnumerator NorthPassRequiresThreeEarnedSealsAndWalksToTheSouthLandingAndBack()
        {
            const string northExit = "C03_04";
            const string northPlaque = "M03_NORTH_EXIT";
            const string landingPlaque = "M04_SOUTH_ENTRY";
            var lighthouse = DesignPackCatalog.GetMap("M04");
            var outward = DesignPackCatalog.GetExit("tidal-0", "lighthouse-0");
            var returnExit = DesignPackCatalog.GetExit("lighthouse-0", "tidal-0");
            Assert.That(outward.Id, Is.EqualTo(northExit));
            Assert.That(outward.SourceExitId, Is.EqualTo("NORTH_01"));
            Assert.That(outward.TargetEntryId, Is.EqualTo("SOUTH_01"));
            Assert.That(outward.Requires, Is.EquivalentTo(new[] { "forest_seal", "tide_seal", "crystal_seal" }));
            Assert.That(outward.Spawn - lighthouse.Origin, Is.EqualTo(new Vector2(39f, 3f)));
            Assert.That(returnExit.Spawn - origin, Is.EqualTo(new Vector2(56f, 74f)));
            Assert.That(returnExit.Requires, Is.Empty);

            session.Progress.openingStage = (int)OpeningStage.None;
            session.Progress.completedFieldIds.AddRange(new[] { WaterGate, Conduit });
            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.Progress.seals.RecordGuardianVictory("crystal-warden");
            session.RefreshDesignWorldConsequences();
            foreach (float side in new[] { -1f, 1f })
            {
                Move(origin + new Vector2(56f, 73.53f));
                yield return DriveRealFeet(Vector2.right * side);
                float displacement = (session.PlayerTransform.position.x - origin.x - 56f) * side;
                Assert.That(displacement, Is.InRange(1.1f, 2.05f), "The north stairs must stop a real lateral step at the cheek.");
            }
            Move(origin + new Vector2(40f, 64f));
            yield return WalkRealFeet(new Vector2(52f, 66f), new Vector2(56f, 70f), new Vector2(56f, 77.3f));
            Vector2 oldGateFoot = session.PlayerTransform.position;
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, origin + new Vector2(56f, 77.3f), session.World.GetBounds("tidal-0")),
                Is.True, "Closing the new mouth must leave the original near-gate save position usable.");
            session.Save(false);
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, oldGateFoot), Is.LessThan(.01f));
            Assert.That(session.World.IsFieldOpen(TwinSealCrossing), Is.True);
            Assert.That(session.World.IsFieldOpen(northExit), Is.False);
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("lighthouse-0"));
            var shutter = ruins.Find("North three-seal pass/West sliding bronze seal shutter").gameObject;
            Assert.That(shutter.activeSelf, Is.True);

            yield return DriveRealFeet(Vector2.up);
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var foot = (Vector2)session.PlayerTransform.position;
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore), "The closed shutter let the traveler touch the transition trigger.");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(PlayerFootprintSafety.BoundsAt(feet, foot).yMax, Is.LessThan(outward.TriggerRect.yMin));
            Assert.That(foot.y - origin.y, Is.InRange(76.55f, 77.6f));
            Assert.That(session.Progress.mapReturnPoints, Is.Empty);
            yield return WalkRealFeet((Vector2)Target(northPlaque).transform.position - origin);
            yield return TapNearby(northPlaque);
            yield return FinishRoutePlaque("北门还缺森印。", "核验", "共鸣广场");
            Assert.That(session.World.IsFieldOpen(northExit), Is.False);

            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            session.RefreshDesignWorldConsequences();
            float deadline = Time.realtimeSinceStartup + 4f;
            while (shutter.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(session.World.IsFieldOpen(northExit), Is.True);
            Assert.That(shutter.activeSelf, Is.False);

            yield return WalkRealFeet(new Vector2(56f, 76.4f));
            yield return DriveRealFeet(Vector2.up);
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, outward.Spawn), Is.LessThan(.01f));
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(Vector2.up));
            Assert.That(session.Progress.visitedMapIds, Does.Contain("lighthouse-0"));
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False,
                "The ruins pass must leave the actual seal sockets in the lighthouse plaza.");
            Assert.That(session.Progress.storyFlags.Any(flag => flag.StartsWith("lighthouse-socket:", StringComparison.Ordinal)), Is.False);
            var landingArch = root.GetComponentsInChildren<SpriteRenderer>()
                .Single(renderer => renderer.name == "South landing passage arch");
            Assert.That(landingArch.bounds.size.y, Is.GreaterThan(5f));
            var departure = session.Progress.mapReturnPoints.Single(point => point.sourceExitId == "NORTH_01");
            Assert.That(departure.roomId, Is.EqualTo("tidal-0"));

            yield return WalkRealFeet(new Vector2(39f, 8.1f), new Vector2(36.45f, 8.1f));
            yield return TapNearby(landingPlaque);
            yield return FinishRoutePlaque("南门旧拱", "半山营地", "插印");
            yield return WalkRealFeet(new Vector2(39f, 9.5f), new Vector2(39f, 12f), new Vector2(36.65f, 17.5f));
            Vector2 savedAscentFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedAscentFoot), Is.LessThan(.01f));
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { WaterGate, Conduit }));
            Assert.That(session.Progress.storyFlags, Does.Contain(landingPlaque));
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False);

            yield return WalkRealFeet(new Vector2(39f, 12f), new Vector2(39f, 8.1f), new Vector2(39f, 3f));
            yield return DriveRealFeet(Vector2.down);
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(Vector2.down));
            Vector2 returned = session.PlayerTransform.position;
            Assert.That(returned.x - origin.x, Is.EqualTo(departure.localX).Within(.05f));
            Assert.That(returned.y - origin.y, Is.InRange(76f, 77.7f));
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, returned, session.World.GetBounds("tidal-0")), Is.True);
            Assert.That(PlayerFootprintSafety.BoundsAt(feet, returned).Overlaps(outward.TriggerRect), Is.False,
                "Return must land clear of the automatic return trigger.");
            yield return WalkRealFeet(new Vector2(56f, 74f));
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));
            Assert.That(session.World.IsFieldOpen(northExit), Is.True);
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False);
        }

        private IEnumerator FinishRoutePlaque(params string[] phrases)
        {
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            string dialogue = string.Empty;
            for (int page = 0; page < 10 && session.Panel == GamePanel.Dialogue; page++)
            {
                dialogue += session.DialogueText + "\n";
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            foreach (string phrase in phrases) Assert.That(dialogue, Does.Contain(phrase));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        private IEnumerator WalkRealFeet(params Vector2[] localPoints)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool enabled = motor.enabled;
            motor.enabled = false;
            Rect bounds = session.World.GetBounds(session.Progress.roomId);
            Vector2 areaOrigin = bounds.min;
            var collision = session.Progress.roomId == "tidal-0" ? ruins.Find("Collision").GetComponent<Tilemap>() : null;
            try
            {
                foreach (var point in localPoints)
                {
                    Vector2 target = areaOrigin + point;
                    Vector2 start = body.position;
                    int steps = Mathf.CeilToInt(Vector2.Distance(start,target)/(4.2f*Time.fixedDeltaTime)) + 35;
                    for (int step = 0; step < steps && Vector2.Distance(body.position,target) > .045f; step++)
                    {
                        Vector2 delta = target - body.position;
                        body.linearVelocity = delta.normalized * Mathf.Min(4.2f,delta.magnitude/Time.fixedDeltaTime);
                        yield return new WaitForFixedUpdate();
                        Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore), "A route crossed an unintended interaction or encounter.");
                        Assert.That(bounds.Contains(body.position), Is.True);
                        if (collision != null)
                        {
                            var cell = Vector3Int.FloorToInt((Vector3)((Vector2)body.worldCenterOfMass - areaOrigin));
                            Assert.That(collision.HasTile(cell), Is.False, "The traveler crossed a live solid/deep-water tile at " + cell);
                        }
                    }
                    body.linearVelocity = Vector2.zero;
                    Assert.That(Vector2.Distance(body.position,target), Is.LessThan(.1f),
                        "Real capsule stopped before " + point + " from " + (start-areaOrigin) + "; actual foot " + (body.position-areaOrigin));
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = enabled; }
        }

        private Transform TwinBridge => ruins.Find("Sea wall and raised causeway between the two Seal courts");

        private SpriteRenderer TwinBridgeDeck() => TwinBridge
            .Find("Raised Twin Seal causeway/Dressed masonry causeway on four sea piers").GetComponent<SpriteRenderer>();

        private SpriteRenderer[] TwinBridgeRisingSpans() => TwinBridge.Find("Rising causeway arches")
            .GetComponentsInChildren<SpriteRenderer>(true);

        private static bool IsVisible(SpriteRenderer sprite)
            => sprite.enabled && !sprite.forceRenderingOff && sprite.gameObject.activeInHierarchy && sprite.color.a > .12f;

        private void AssertTwinBridgePiersPresent()
        {
            var foundations = TwinBridge.Find("Fixed waterline foundations");
            foreach (string name in new[] { "West footing", "West-middle footing", "East-middle footing", "East footing" })
                Assert.That(IsVisible(foundations.Find(name).GetComponent<SpriteRenderer>()), Is.True,
                    name + " should remain visible independently of the deck.");
        }

        private void AssertTwinBridgeMidspanIsWalkable(bool walkable)
        {
            Physics2D.SyncTransforms();
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, origin + new Vector2(78.05f, 50.15f),
                session.World.GetBounds("tidal-0")), Is.EqualTo(walkable),
                "The midspan foot should be clear only after the stone deck is fully in place.");
        }

        private void AssertTwinBridgeClosed()
        {
            AssertTwinBridgePiersPresent();
            Assert.That(IsVisible(TwinBridgeDeck()) || TwinBridgeRisingSpans().Any(IsVisible), Is.False);
            AssertTwinBridgeMidspanIsWalkable(false);
        }

        private void AssertTwinBridgeBuilt()
        {
            AssertTwinBridgePiersPresent();
            Assert.That(IsVisible(TwinBridgeDeck()), Is.True, "The finished bridge should show the canonical stone deck.");
            Assert.That(TwinBridgeRisingSpans().Any(IsVisible), Is.False, "Temporary arches should not outlive the reveal.");
            AssertTwinBridgeMidspanIsWalkable(true);
        }

        private IEnumerator WinGuardian(string id, bool arrivedOnFoot = false, bool reportsTwinCrossing = false,
            bool waitForBridge = false)
        {
            if (arrivedOnFoot) yield return TapNearby(id);
            else yield return Interact(id);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            for (int i = 0; i < 80 && session.Battle.Outcome == BattleOutcome.Ongoing; i++) session.Act(BattleAction.Attack);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Vector2 battleFoot = session.PlayerTransform.position;
            session.LeaveBattle();
            CoastalCamera crossingCamera = null;
            if (reportsTwinCrossing)
            {
                Assert.That(session.DialogueText, Does.Contain("两座圆庭之间的石桥"));
                Assert.That(session.DialoguePageCount, Is.EqualTo(3));
                AssertTwinBridgePiersPresent();
                var deck = TwinBridgeDeck();
                var spans = TwinBridgeRisingSpans();
                Assert.That(spans, Has.Length.EqualTo(5));
                Assert.That(IsVisible(deck) || spans.Any(IsVisible), Is.False, "The bridge should wait for its reveal page.");
                AssertTwinBridgeMidspanIsWalkable(false);
                crossingCamera = Camera.main.GetComponent<CoastalCamera>();
                Vector2 firstFocus = crossingCamera.FocusPoint.Value;
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
                Assert.That(session.DialoguePageIndex, Is.EqualTo(1));
                Assert.That(Vector2.Distance(crossingCamera.FocusPoint.Value, firstFocus), Is.LessThan(.2f));
                Assert.That(IsVisible(deck) || spans.Any(IsVisible), Is.False);
                AssertTwinBridgeMidspanIsWalkable(false);
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
                Assert.That(session.DialoguePageIndex, Is.EqualTo(2));
                Assert.That(crossingCamera.FocusSize, Is.EqualTo(8.20f).Within(.02f));
                Assert.That(Vector2.Distance(crossingCamera.FocusPoint.Value, origin + new Vector2(78.55f, 48.90f)), Is.LessThan(.06f));
                Assert.That(Vector2.Distance(crossingCamera.FocusPoint.Value, firstFocus), Is.GreaterThan(6f));
                var fromSource = id == "tidal-warden" ? spans : spans.Reverse().ToArray();
                float growthDeadline = Time.realtimeSinceStartup + 1.7f;
                while ((!IsVisible(fromSource[0]) || !IsVisible(fromSource[1])) && Time.realtimeSinceStartup < growthDeadline)
                    yield return null;
                Assert.That(fromSource.Take(2).All(IsVisible), Is.True, "The first two spans should rise from the just-won court.");
                Assert.That(IsVisible(fromSource[4]) || IsVisible(deck), Is.False, "The far bank should still be unbuilt.");
                AssertTwinBridgeMidspanIsWalkable(false);
                Assert.That(Vector2.Distance(session.PlayerTransform.position, battleFoot), Is.LessThan(.05f));
                Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.False);
                if (waitForBridge)
                {
                    float finishDeadline = Time.realtimeSinceStartup + 4f;
                    while (!IsVisible(fromSource[4]) && !IsVisible(deck) && Time.realtimeSinceStartup < finishDeadline)
                        yield return null;
                    Assert.That(IsVisible(fromSource[4]), Is.True, "The remaining arch should rise at the far bank.");
                    while (!IsVisible(deck) && Time.realtimeSinceStartup < finishDeadline) yield return null;
                    AssertTwinBridgeBuilt();
                    Assert.That(session.DialoguePageIndex, Is.EqualTo(2));
                    Assert.That(crossingCamera.FocusSize, Is.EqualTo(8.20f).Within(.02f));
                    Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.False);
                }
            }
            yield return OpeningTestDriver.FinishDialogue(session);
            if (crossingCamera != null)
            {
                Assert.That(crossingCamera.FocusPoint, Is.Null);
                Assert.That(crossingCamera.FocusSize, Is.Null);
                Assert.That(Vector2.Distance(session.PlayerTransform.position, battleFoot), Is.LessThan(.05f));
                AssertTwinBridgeBuilt();
            }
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
            Vector2 offset = approach ?? Vector2.down * .8f;
            Move((Vector2)target.transform.position + offset);
            if (approach.HasValue) session.PlayerTransform.GetComponent<TopDownPlayerMotor>().SetFacing(-offset);
            yield return TapNearby(id);
        }

        private IEnumerator TapNearby(string id)
        {
            var target = Target(id);
            Assert.That(target.CanInteract, Is.True, id);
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

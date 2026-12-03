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
    public sealed class DesignPackStoryConsequencesTests
    {
        private GameObject root;
        private GameSession session;
        private string saveDirectory;
        private string saveLeaf;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            saveLeaf = "MistIsle-StoryConsequences-" + Guid.NewGuid().ToString("N");
            saveDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), saveLeaf));
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { cameras[camera] = camera.enabled; camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { listeners[listener] = listener.enabled; listener.enabled = false; }
            yield return CreateSession();
        }

        private IEnumerator CreateSession()
        {
            root = new GameObject("IsolatedStoryConsequences");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(saveDirectory, "chapter-01.json")));
        }

        private void DestroySession()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!cameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
        }

        private IEnumerator Restart()
        {
            DestroySession(); yield return null;
            yield return CreateSession();
            session.ContinueJourney(); yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DestroySession(); yield return null;
            foreach (var entry in cameras) if (entry.Key != null) entry.Key.enabled = entry.Value;
            foreach (var entry in listeners) if (entry.Key != null) entry.Key.enabled = entry.Value;
            cameras.Clear(); listeners.Clear();
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(saveDirectory);
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Path.GetFileName(full), saveLeaf, StringComparison.Ordinal)
                || !string.Equals(full, Path.Combine(allowed, saveLeaf), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing deletion outside the isolated story test save.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }

        private void Resume(string starter = "crystal-gecko", string room = "camp-0", bool threeSeals = false, bool rootBridge = false)
        {
            var data = new WorldSaveData {
                roomId = room, selectedStarterSpeciesId = starter, captureTutorialCompleted = true,
                openingStage = (int)OpeningStage.Complete, hasPosition = false
            };
            var companion = new CreatureInstance(session.Catalog[starter], 20, true);
            data.roster.Add(companion); data.deployedIds.Add(companion.instanceId);
            if (threeSeals)
                foreach (string id in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" }) data.seals.RecordGuardianVictory(id);
            if (rootBridge) data.completedFieldIds.Add("M02_ROOT_BRIDGE");
            Assert.That(session.Saves.Save(data, out var error), Is.True, error);
            session.ContinueJourney();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        private WorldInteraction Target(string id) => session.World.Interactions.Single(value => value.Id == id);

        private IEnumerator Interact(string id)
        {
            var target = Target(id);
            Vector2 point = (Vector2)target.transform.position + Vector2.down * .8f;
            MovePlayer(point);
            yield return InteractNearby(id);
        }

        private void MovePlayer(Vector2 point)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero; body.position = point; session.PlayerTransform.position = point;
            Physics2D.SyncTransforms();
        }

        private IEnumerator InteractNearby(string id)
        {
            var target = Target(id);
            Assert.That(target.CanInteract, Is.True, id);
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(target), "The real sensor cannot read " + id);
            Assert.That(sensor.TryInteractCurrent(), Is.True);
        }

        private IEnumerator ReadDialogue()
        {
            int remaining = 32;
            while (session.Panel == GamePanel.Dialogue && remaining-- > 0)
            { yield return new WaitForSecondsRealtime(.18f); session.AdvanceDialogue(); }
            Assert.That(remaining, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ReadingTheBridgeForkRecordsBothDestinationsOnlyAfterFinishingTheSign()
        {
            const string sign = "M01_BRIDGE_FORK_SIGN";
            Resume(room: "coast-0");
            Assert.That(DesignPackCatalog.TryGetInteraction(sign, out var node), Is.True);
            MovePlayer(node.ApproachPosition);
            yield return InteractNearby(sign);
            Assert.That(session.DialogueText, Does.Contain("北林门").And.Contain("潮汐遗迹"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(sign));
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo(sign));
            yield return Restart();
            Assert.That(session.DialogueText, Does.Contain("北林门"));
            yield return ReadDialogue();
            Assert.That(session.Progress.storyFlags, Does.Contain(sign));
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Progress.completedFieldIds, Is.Empty);
            yield return Restart();
            Assert.That(session.Progress.storyFlags, Does.Contain(sign));
        }

        [UnityTest]
        public IEnumerator VisibleArchiveAndTowerRecordsCanBeReadAndAnInterruptedArchiveResumes()
        {
            Resume(threeSeals: true);
            foreach (string id in new[] { "M03_CRYSTAL_ARCHIVE", "M04_ASCENT", "M04_FORECOURT" })
            {
                Assert.That(DesignPackCatalog.TryGetInteraction(id, out var node), Is.True);
                Assert.That(session.ChangeRoom(node.RoomId, false), Is.True);
                var record = Target(id).transform.Find("Readable world record");
                Assert.That(record, Is.Not.Null, "Authored dialogue must have a visible reading point.");
                Assert.That(record.GetComponentsInChildren<SpriteRenderer>().All(renderer => renderer.sprite != null && renderer.enabled), Is.True);
                yield return Interact(id);
                Assert.That(session.DialogueText, Is.EqualTo(DesignPackNarrative.Observe(id)[0].text));
                if (id == "M03_CRYSTAL_ARCHIVE")
                {
                    Assert.That(node.Position - DesignPackCatalog.GetMap("M03").Origin, Is.EqualTo(new Vector2(91f, 33f)), "The source anchor was moved.");
                    session.Save(false);
                    yield return Restart();
                    Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
                    Assert.That(session.DialogueText, Is.EqualTo(DesignPackNarrative.Observe(id)[0].text));
                }
                yield return ReadDialogue();
                Assert.That(session.Progress.storyFlags, Does.Contain(id));
            }
        }

        [UnityTest]
        public IEnumerator GroveExplainsItsRootsBeforeTheAbilityAndStillRequiresALivingPartner()
        {
            Resume(room: "glowglade-0");
            yield return Interact("M02_ANCIENT_GROVE");
            Assert.That(session.DialogueText, Is.EqualTo(DesignPackNarrative.Observe("M02_ANCIENT_GROVE")[0].text));
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False);
            yield return ReadDialogue();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False, "Reading a clue granted an unavailable ability.");
            var helper = new CreatureInstance(session.Catalog["wild-01"], 3, false) { currentHp = 0 };
            Assert.That(session.Party.TryAdd(helper), Is.True);
            yield return Interact("M02_ANCIENT_GROVE"); yield return ReadDialogue();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False, "A fainted helper activated the bridge.");
            helper.currentHp = 1;
            yield return Interact("M02_ANCIENT_GROVE");
            var camera = Object.FindObjectsByType<CoastalCamera>(FindObjectsSortMode.None)
                .Single(item => item.Target == session.PlayerTransform);
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            Vector2 groveFoot = session.PlayerTransform.position;
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo("M02_ROOT_BRIDGE"));
            Assert.That(motor.InputEnabled || sensor.InputEnabled, Is.False);
            Assert.That(session.Toast ?? "", Does.Not.Contain("根桥已恢复"));
            var deck = root.GetComponentsInChildren<SpriteRenderer>()
                .Single(renderer => renderer.name == "OpenGate-M02_ROOT_BRIDGE");
            Assert.That(deck.sharedMaterial.shader.name, Is.EqualTo("MistIsle/2D/Root Bridge Growth"));
            Assert.That(camera.FocusPoint.HasValue, Is.True);
            Assert.That(Vector2.Distance(camera.FocusPoint.Value, origin + new Vector2(60, 35.60f)), Is.LessThan(.30f));
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialoguePageIndex, Is.EqualTo(1));
            Assert.That(camera.FocusPoint.HasValue, Is.True);
            Assert.That(Vector2.Distance(camera.FocusPoint.Value, origin + new Vector2(63.55f, 35.41f)), Is.LessThan(.30f),
                "From the distant grove the repaired bridge must appear in the camera's close-up.");
            Assert.That(camera.FocusSize, Is.Null, "Repairing the crossing should keep the normal exploration scale.");
            yield return ReadDialogue();
            Assert.That(camera.FocusPoint, Is.Null);
            Assert.That(deck.sharedMaterial, Is.SameAs(Resources.Load<Material>("Settings/MistIsleSpriteLit")),
                "Fast-forward left a partially grown root visible after returning control.");
            Assert.That(motor.InputEnabled && sensor.InputEnabled, Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, groveFoot), Is.LessThan(.1f));
            Assert.That(session.Toast, Does.Contain("根桥已恢复").And.Contain("共鸣贝 ×12"));
            Assert.That(session.ToastPanel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            Assert.That(session.Progress.completedFieldIds, Does.Contain("M02_ROOT_BRIDGE"));
            yield return Restart();
            Assert.That(session.Progress.storyFlags, Does.Contain("M02_ANCIENT_GROVE"));
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
        }

        [UnityTest]
        public IEnumerator TheRootBridgeReopensTheWaterfallShortcutWhileTheOriginalStairsAndHarvestStillWork()
        {
            const string shortcutId = "M02_LOOKOUT_SHORTCUT";
            const string lookoutId = "M02_WATERFALL_LOOKOUT";
            const string sporesId = "M02_LOOKOUT_SPORES";
            Resume("moss-lumi", "glowglade-0");
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            Rect bounds = session.World.GetBounds("glowglade-0");
            var footprint = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            bool Clear(float x, float y) => PlayerFootprintSafety.IsClear(footprint, origin + new Vector2(x, y), bounds);
            foreach (float y in new[] { 37.2f, 39.5f, 41.9f, 42f })
                Assert.That(Clear(47.1f, y), Is.True, "The grove stair is blocked at Y=" + y);
            Assert.That(Clear(42f, 39.5f), Is.False, "The west terrace face must have a solid footprint.");
            Assert.That(Clear(52f, 39.5f), Is.False, "The east terrace face must have a solid footprint.");
            Assert.That(Clear(37.5f, 39.5f), Is.True, "The existing west approach must remain open.");
            Assert.That(Clear(42.2f, 35.2f), Is.True, "The existing waypoint footing must remain safe.");
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.False);
            Assert.That(Clear(32.6f, 55f), Is.False, "An old saved foot inside the closed ravine needs a safe fallback.");

            Vector2 eastLanding = new Vector2(35.4f, 55f);
            MovePlayer(origin + eastLanding);
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool motorWasEnabled = motor.enabled;
            motor.enabled = false;
            try
            {
                // At walking speed this input reaches the west landing if the crossing is open.
                int steps = Mathf.CeilToInt(1.3f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    body.linearVelocity = Vector2.left * 4.2f;
                    yield return new WaitForFixedUpdate();
                }
                Assert.That(body.position.x - origin.x, Is.InRange(34.9f, eastLanding.x - .08f),
                    "The traveler should reach the eastern lip and stop at the closed ravine.");
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = motorWasEnabled; }

            Vector2 lookoutApproach = new Vector2(24f, 57.2f);
            MovePlayer(origin + new Vector2(19f, 45f));
            yield return WalkForestRoute(new Vector2(17f, 50f), new Vector2(18f, 54f), new Vector2(21f, 56f), lookoutApproach);
            yield return InteractNearby(lookoutId);
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("西崖石阶").And.Contain("两份花粉").And.Contain("一份露水"));
            yield return ReadDialogue();
            Assert.That(session.NodeAvailable(sporesId), Is.True);

            yield return Interact("M02_ANCIENT_GROVE");
            yield return ReadDialogue();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.True);
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False);
            Assert.That(session.World.IsFieldOpen("M02_SANCTUARY_RETURN"), Is.False);

            Vector2 westLanding = new Vector2(30.15f, 55f);
            Vector2 ridge = new Vector2(28.35f, 56.5f);
            Vector2 lookoutRamp = new Vector2(26.75f, 57.1f);
            MovePlayer(origin + eastLanding);
            yield return WalkForestRoute(westLanding, ridge, lookoutRamp, lookoutApproach);
            yield return InteractNearby(lookoutId);
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("新根径"));
            yield return ReadDialogue();
            int pollen = session.Inventory.GetCount("pollen");
            yield return Interact(sporesId);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2));
            var deadline = session.Progress.nodeRefreshStates.Single(state => state.id == sporesId).availableAtUtc;
            yield return WalkForestRoute(lookoutRamp, ridge, westLanding, eastLanding);
            session.Save(false);

            yield return Restart();
            Assert.That(session.Progress.completedFieldIds, Does.Contain("M02_ROOT_BRIDGE").And.Not.Contain(shortcutId));
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, origin + eastLanding), Is.LessThan(.18f),
                "Restoring the old bridge flag should keep the valid eastern foot position.");
            yield return WalkForestRoute(westLanding, eastLanding);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2));
            Assert.That(session.NodeAvailable(sporesId), Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == sporesId).availableAtUtc, Is.EqualTo(deadline));
        }

        [UnityTest]
        public IEnumerator TheEastSpringPaysOnceAndTheSouthStairChangesRealPassageOnlyAfterTheSeal()
        {
            const string springId = "M02_EAST_SPRING_DEW";
            const string returnId = "M02_SANCTUARY_RETURN";
            Resume(room: "glowglade-0", rootBridge: true);
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.position = origin + new Vector2(65.33f, 37.12f);
            session.PlayerTransform.position = body.position;
            Physics2D.SyncTransforms();

            yield return WalkForestRoute(new Vector2(68f, 31f), new Vector2(74f, 28.9f),
                new Vector2(77.1f, 28.45f), new Vector2(78.8f, 28.45f));
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            var spring = Target(springId);
            Assert.That(sensor.Current, Is.SameAs(spring));
            int initialDew = session.Inventory.GetCount("dew");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(initialDew + 1));
            Assert.That(spring.CanInteract, Is.False);
            long ready = session.Progress.nodeRefreshStates.Single(value => value.id == springId).availableAtUtc;
            Assert.That(ready, Is.GreaterThan(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            spring.Interact();
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(initialDew + 1));

            yield return Restart();
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(initialDew + 1));
            Assert.That(Target(springId).CanInteract, Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == springId).availableAtUtc, Is.EqualTo(ready));
            Assert.That(session.World.IsFieldOpen(returnId), Is.False);
            yield return WalkForestRoute(new Vector2(80f, 27f), new Vector2(80f, 30.15f), new Vector2(86f, 33f),
                new Vector2(84.5f, 37.4f), new Vector2(83f, 42.55f));
            yield return HoldNorthAtForestReturn();
            Assert.That(session.PlayerTransform.position.y, Is.InRange(42.9f, 43.55f),
                "The repaired root bridge did not preserve the actual locked stair before the Forest Seal.");

            // Reopen the same foothold with the one-seal state saved by older versions after the trial.
            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            session.Save(false);
            yield return Restart();
            Assert.That(session.World.IsFieldOpen(returnId), Is.True);
            yield return WalkForestRoute(new Vector2(83f, 46.4f), new Vector2(83f, 42.45f));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(initialDew + 1));
        }

        [UnityTest]
        public IEnumerator DefeatedForestGuardianRevealsTheRestoredFootAndReturnsToFullOpacityForDialogue()
        {
            const string guardianId = "glowglade-warden";
            Resume(room: "glowglade-0", rootBridge: true);
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            Vector2 legacyFoot = origin + new Vector2(79.08203f, 51.354996f);
            var guardian = session.World.GetActor(guardianId).GetComponentInChildren<SpriteRenderer>();
            Color original = guardian.color;
            MovePlayer(legacyFoot);
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color, Is.EqualTo(original), "The trial's first view should retain the whole guardian.");

            session.Progress.seals.RecordGuardianVictory(guardianId);
            session.RefreshDesignWorldConsequences();
            session.Save(false);
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, legacyFoot), Is.LessThan(.05f));
            guardian = session.World.GetActor(guardianId).GetComponentInChildren<SpriteRenderer>();
            var traveler = session.PlayerTransform.GetComponentInChildren<SpriteRenderer>();
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.sortingOrder, Is.GreaterThan(traveler.sortingOrder));
            Assert.That(guardian.color, Is.EqualTo(new Color(original.r, original.g, original.b, original.a * .30f)));

            yield return InteractNearby(guardianId);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            yield return null;
            Assert.That(guardian.color, Is.EqualTo(original), "The post-trial conversation should show the guardian at full opacity.");
            yield return ReadDialogue();
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color.a, Is.EqualTo(original.a * .30f));

            MovePlayer(origin + new Vector2(85.72f, 51.35f));
            yield return new WaitForSecondsRealtime(.22f);
            Assert.That(guardian.color, Is.EqualTo(original), "Leaving the guardian's silhouette should restore the original image.");
        }

        private IEnumerator WalkForestRoute(params Vector2[] localPoints)
        {
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool wasEnabled = motor.enabled;
            motor.enabled = false;
            try
            {
                foreach (Vector2 local in localPoints)
                {
                    Vector2 target = origin + local;
                    int steps = Mathf.CeilToInt(Vector2.Distance(body.position, target) / (4.2f * Time.fixedDeltaTime)) + 35;
                    for (int step = 0; step < steps && Vector2.Distance(body.position, target) > .06f; step++)
                    {
                        Vector2 delta = target - body.position;
                        body.linearVelocity = delta.normalized * Mathf.Min(4.2f, delta.magnitude / Time.fixedDeltaTime);
                        yield return new WaitForFixedUpdate();
                        Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
                    }
                    body.linearVelocity = Vector2.zero;
                    Assert.That(Vector2.Distance(body.position, target), Is.LessThan(.12f),
                        "The traveler stopped at " + (body.position - origin) + " on the route to " + local);
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = wasEnabled; }
        }

        private IEnumerator HoldNorthAtForestReturn()
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool wasEnabled = motor.enabled;
            motor.enabled = false;
            try
            {
                int steps = Mathf.CeilToInt(1.1f / Time.fixedDeltaTime);
                for (int step = 0; step < steps; step++)
                {
                    body.linearVelocity = Vector2.up * 4.2f;
                    yield return new WaitForFixedUpdate();
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = wasEnabled; }
        }

        [UnityTest]
        public IEnumerator DefeatAtTheForestTrialKeepsTheReturnRootsClosedAndPaysNoReward()
        {
            const string guardianId = "glowglade-warden";
            Resume(room: "glowglade-0", rootBridge: true);
            session.Party.Members.Single().currentHp = 1;
            yield return Interact(guardianId); yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            int tokens = session.Inventory.GetCount("camp-token");
            for (int i = 0; i < 30 && session.Battle.Outcome == BattleOutcome.Ongoing; i++) session.Act(BattleAction.Defend);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            session.LeaveBattle();
            Assert.That(session.Progress.seals.HasSeal(guardianId), Is.False);
            Assert.That(session.World.IsFieldOpen("M02_SANCTUARY_RETURN"), Is.False);
            Assert.That(session.Progress.pendingStoryId, Is.Not.EqualTo("after:" + guardianId));
            Assert.That(session.Inventory.GetCount("camp-token"), Is.EqualTo(tokens));
            var roots = root.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(sprite => sprite.name == "Retreating roots at the forest return stair");
            Assert.That(roots.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator GuardianVictoryRestoresTheGroveAndHerbsKeepTheirHealingAndCooldownAfterReload()
        {
            const string guardianId = "glowglade-warden";
            const string returnId = "M02_SANCTUARY_RETURN";
            const string retreatingRoots = "Retreating roots at the forest return stair";
            Resume(room: "glowglade-0", rootBridge: true);
            var consequence = root.GetComponentInChildren<DesignPackWorldConsequences>(true);
            Assert.That(consequence, Is.Not.Null);
            Assert.That(consequence.ForestRestored, Is.False);
            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Any(sprite => sprite.transform.parent != null
                && sprite.transform.parent.name == "West glade in bloom after the Forest Seal"), Is.False);
            Assert.That(session.ForestNurseryUnlocked, Is.False);
            Assert.That(consequence.GetComponentsInChildren<SpriteRenderer>(), Is.Empty);
            Assert.That(Target("M02_RECOVERY_HERBS").CanInteract, Is.False);
            Assert.That(session.World.IsFieldOpen("M02_SEAL_GATE"), Is.True,
                "An already repaired root bridge did not open the north seal when loading.");
            Assert.That(session.World.IsFieldOpen(returnId), Is.False);
            var returnBarrier = root.GetComponentsInChildren<BoxCollider2D>(true)
                .Single(body => body.name == "FieldBarrier-" + returnId);
            var closedRoots = returnBarrier.GetComponentsInChildren<SpriteRenderer>(true)
                .Single(sprite => sprite.name == "Closed roots across the forest return stair");
            var roots = root.GetComponentsInChildren<SpriteRenderer>(true).Single(sprite => sprite.name == retreatingRoots);
            Assert.That(closedRoots.gameObject.activeInHierarchy, Is.True);
            Assert.That(roots.gameObject.activeInHierarchy, Is.False);
            var lanterns = root.GetComponentsInChildren<Light2D>(true).Where(light =>
                light.name is "Return stair west lantern light" or "Return stair east lantern light").ToArray();
            Assert.That(lanterns, Has.Length.EqualTo(2));
            Assert.That(lanterns.All(light => !light.isActiveAndEnabled || light.intensity <= 0f), Is.True);
            session.HandleWorldAction("resource", "M02_RECOVERY_HERBS");
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero, "A locked harvest paid out.");
            yield return Interact(guardianId); yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            var guardianSprite = session.World.GetActor(guardianId).GetComponentInChildren<SpriteRenderer>();
            Assert.That(guardianSprite.forceRenderingOff, Is.True);
            Assert.That(session.World.IsFieldOpen("M02_SEAL_GATE"), Is.False, "The threshold stayed open during the trial.");
            var threshold = root.GetComponentsInChildren<BoxCollider2D>().Single(body => body.name == "FieldBarrier-M02_SEAL_GATE");
            Assert.That(threshold, Is.Not.Null);
            for (int i = 0; i < 80 && session.Battle.Outcome == BattleOutcome.Ongoing; i++) session.Act(BattleAction.Attack);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Vector2 trialFoot = session.PlayerTransform.position;
            int capsules = session.Inventory.GetCount("resonance-capsule") + 3;
            int treats = session.Inventory.GetCount("berry-treat") + 2;
            int tokens = session.Inventory.GetCount("camp-token") + 25;
            session.LeaveBattle();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(guardianSprite.forceRenderingOff, Is.False);
            Assert.That(threshold.gameObject.activeSelf, Is.False, "The seal did not lift after the trial.");
            Assert.That(session.World.IsFieldOpen(returnId), Is.True);
            Assert.That(returnBarrier.gameObject.activeInHierarchy || closedRoots.gameObject.activeInHierarchy, Is.False);
            Assert.That(roots.gameObject.activeInHierarchy, Is.True);
            Assert.That(roots.sharedMaterial.GetFloat("_BridgeGrowth"), Is.GreaterThanOrEqualTo(.95f));
            Assert.That(consequence.ForestRestored, Is.True, "The real victory path did not update the world.");
            Assert.That(consequence.GetComponentsInChildren<SpriteRenderer>(), Is.Not.Empty);
            Assert.That(Target("M02_RECOVERY_HERBS").CanInteract, Is.True);
            var camera = Object.FindObjectsByType<CoastalCamera>(FindObjectsSortMode.None)
                .Single(item => item.Target == session.PlayerTransform);
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            var views = new[] { new Vector2(83f, 43.10f), new Vector2(85.9f, 36.50f), new Vector2(81.15f, 26.80f) };
            for (int page = 0; page < views.Length; page++)
            {
                Assert.That(session.DialoguePageIndex, Is.EqualTo(page));
                Assert.That(camera.FocusPoint, Is.EqualTo(origin + views[page]));
                Assert.That(Vector2.Distance(session.PlayerTransform.position, trialFoot), Is.LessThan(.05f));
                Assert.That(motor.InputEnabled || sensor.InputEnabled, Is.False);
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(camera.FocusPoint, Is.Null);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, trialFoot), Is.LessThan(.05f));
            Assert.That(motor.InputEnabled && sensor.InputEnabled, Is.True);
            Assert.That(roots.gameObject.activeInHierarchy, Is.False, "Fast-forward left the retreating roots on the open stairs.");
            Assert.That(lanterns.All(light => light.isActiveAndEnabled && light.intensity > 0f), Is.True);
            var companion = session.Party.Members.First();
            companion.currentHp = CreatureInstance.MaxHp(session.Catalog[companion.speciesId], companion.level) - 10;
            int beforeHp = companion.currentHp;
            yield return Interact("M02_RECOVERY_HERBS");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            Assert.That(companion.currentHp, Is.EqualTo(beforeHp + 4));
            Assert.That(Target("M02_RECOVERY_HERBS").CanInteract, Is.False);
            long deadline = session.Progress.nodeRefreshStates.Single(state => state.id == "M02_RECOVERY_HERBS").availableAtUtc;
            Assert.That(deadline - DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Is.InRange(110, 120));
            yield return Restart();
            Assert.That(session.World.IsFieldOpen("M02_SEAL_GATE") && session.World.IsFieldOpen("M02_SANCTUARY_RETURN"), Is.True);
            consequence = root.GetComponentInChildren<DesignPackWorldConsequences>(true);
            Assert.That(consequence.ForestRestored, Is.True);
            Assert.That(Target("M02_RECOVERY_HERBS").CanInteract, Is.False);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            Assert.That(session.Party.Members.First().currentHp, Is.EqualTo(beforeHp + 4));
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == "M02_RECOVERY_HERBS").availableAtUtc, Is.EqualTo(deadline));
            roots = root.GetComponentsInChildren<SpriteRenderer>(true).Single(sprite => sprite.name == retreatingRoots);
            Assert.That(roots.gameObject.activeInHierarchy, Is.False, "An earned seal restarted the scene after loading.");
            yield return Interact(guardianId); yield return ReadDialogue();
            Assert.That(roots.gameObject.activeInHierarchy, Is.False, "Talking to the guardian replayed the victory scene.");
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(capsules));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(treats));
            Assert.That(session.Inventory.GetCount("camp-token"), Is.EqualTo(tokens));
            session.HandleWorldAction("resource", "M02_RECOVERY_HERBS");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2), "A saved cooldown was bypassed.");

            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Any(sprite => sprite.transform.parent != null
                && sprite.transform.parent.name == "West glade in bloom after the Forest Seal"), Is.True);
            Assert.That(session.ForestNurseryUnlocked, Is.False, "Winning the trial did not discover the nursery technique on its own.");
            yield return WalkIntoHiddenClearing();
            yield return InteractNearby("M02_HIDDEN_CLEARING");
            Assert.That(session.DialogueText, Does.Contain("已经返青"));
            yield return ReadDialogue();
            Assert.That(session.ForestNurseryUnlocked, Is.True);

            Assert.That(session.ChangeRoom("coast-0", false, "glowglade-0"), Is.True);
            yield return Interact("dew-coast-0-1");
            Assert.That(session.ChangeRoom("camp-0", false, "coast-0"), Is.True);
            yield return Interact("M00_NOTICE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.CampNoticeNursery, Does.Contain("伙伴中心"));
            Assert.That(session.CampNoticeNursery, Does.Not.Contain("成熟"));
            session.ClosePanel();
            yield return Interact("M00_STORAGE");
            session.FinishCenterReveal();
            yield return Interact("M00_CENTER_PLOT_A");
            session.PlantForestNurseryPlot();
            CompanionNurseryPlot plot = session.GetNurseryPlot(0);
            Assert.That(plot.forestHerbs, Is.True);
            Assert.That(session.NurseryRemaining(plot), Is.InRange(165, GameSession.ForestNurserySeconds));
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));

            var apprentice = new CreatureInstance(session.Catalog["wild-01"], 3, false) { experience = 2, bond = 2 };
            Assert.That(session.Party.TryAdd(apprentice), Is.True);
            string apprenticeId = apprentice.instanceId;
            session.TendCompanionWithForestHerbs(apprenticeId);
            Assert.That(apprentice.level, Is.EqualTo(3));
            plot.readyAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            session.Save(false);
            yield return Restart();
            Assert.That(session.GetNurseryPlot(0).forestHerbs, Is.True);
            Assert.That(session.NurseryRemaining(session.GetNurseryPlot(0)), Is.Zero);
            Assert.That(session.ChangeRoom("camp-0", false), Is.True);
            yield return Interact("M00_NOTICE");
            Assert.That(session.CampNoticeNursery, Does.Contain("成熟").And.Contain("伙伴中心"));
            Assert.That(session.GetNurseryPlot(0), Is.Not.Null, "Reading the board must not harvest a ripe crop.");
            session.ClosePanel();
            Assert.That(session.ChangeRoom("camp-companion-center", false), Is.True);
            yield return Interact("M00_CENTER_PLOT_A");
            session.HarvestNurseryPlot();
            session.TendCompanionWithForestHerbs("unknown");
            Assert.That(session.GetNurseryPlot(0), Is.Not.Null);
            session.TendCompanionWithForestHerbs(apprenticeId);
            session.TendCompanionWithForestHerbs(apprenticeId);
            Assert.That(session.GetNurseryPlot(0), Is.Null);
            apprentice = session.Party.Members.Single(member => member.instanceId == apprenticeId);
            Assert.That(apprentice.level, Is.EqualTo(4));
            Assert.That(apprentice.experience, Is.EqualTo(2));
            Assert.That(apprentice.bond, Is.EqualTo(8));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(1), "Care returns one seed only from the spent crop.");
            yield return Restart();
            Assert.That(session.Party.Members.Single(member => member.instanceId == apprenticeId).bond, Is.EqualTo(8));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(1));
            Assert.That(session.GetNurseryPlot(0), Is.Null);
        }

        [UnityTest]
        public IEnumerator TheHiddenClearingRewardCanBeFoundBeforeTheRootAndOnlyTakenOnce()
        {
            Resume(room: "glowglade-0");
            Assert.That(session.World.IsFieldOpen("M02_SEAL_GATE"), Is.False);
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M02_HIDDEN_CLEARING"));
            yield return WalkIntoHiddenClearing();
            yield return InteractNearby("M02_HIDDEN_CLEARING");
            Assert.That(session.DialogueText, Does.Contain("花圃"));
            yield return ReadDialogue();
            Assert.That(session.Progress.storyFlags, Does.Contain("M02_HIDDEN_CLEARING"));
            Assert.That(session.ForestNurseryUnlocked, Is.False);
            yield return WalkForestRoute(new Vector2(14.55f, 44.65f));
            yield return InteractNearby("M02_HIDDEN_CACHE");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            yield return ReadDialogue();
            yield return Restart();
            Assert.That(Target("M02_HIDDEN_CACHE").CanInteract, Is.False);
            Assert.That(session.World.IsFieldOpen("M02_SEAL_GATE"), Is.False);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            Assert.That(session.Progress.storyFlags, Does.Contain("M02_HIDDEN_CLEARING"));
            Assert.That(session.ForestNurseryUnlocked, Is.False);
        }

        private IEnumerator WalkIntoHiddenClearing()
        {
            MovePlayer(DesignPackCatalog.GetMap("M02").Origin + new Vector2(25.5f, 24.65f));
            return WalkForestRoute(new Vector2(19.8f, 24.65f), new Vector2(19.8f, 29f), new Vector2(17.4f, 33.9f),
                new Vector2(15.2f, 35.8f), new Vector2(14f, 37.7f), new Vector2(12.6f, 40.75f),
                new Vector2(12.6f, 42.45f), new Vector2(15.7f, 43.1f));
        }

        [UnityTest]
        public IEnumerator LookoutSporesKeepTheirSavedCooldownAndRelightOnlyWhenTheExistingNodeRefreshes()
        {
            const string id = "M02_LOOKOUT_SPORES";
            Resume(room: "glowglade-0");
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False);
            var cluster = root.GetComponentsInChildren<DesignPackForestSporeCluster>(true).Single();
            var lamp = cluster.GetComponentInChildren<Light2D>(true);
            Assert.That(Target(id).CanInteract && lamp.isActiveAndEnabled, Is.True,
                "The optional overlook harvest was locked behind the Forest Seal.");
            int pollen = session.Inventory.GetCount("pollen");
            int spores = session.Inventory.GetCount(GameCatalog.MistSporesId);
            yield return Interact(id);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(spores + 1));
            Assert.That(Target(id).CanInteract || cluster.gameObject.activeSelf || lamp.isActiveAndEnabled, Is.False);
            long ready = session.Progress.nodeRefreshStates.Single(value => value.id == id).availableAtUtc;
            Assert.That(ready - DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Is.InRange(158L, 160L));
            session.Recover(false);
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == id).availableAtUtc, Is.EqualTo(ready));
            Assert.That(Target(id).CanInteract || lamp.isActiveAndEnabled, Is.False, "Free care refreshed the harvested cluster.");

            // The artwork introduces no save fields: the pre-existing stable id and refresh deadline own its state.
            yield return Restart();
            cluster = root.GetComponentsInChildren<DesignPackForestSporeCluster>(true).Single();
            lamp = cluster.GetComponentInChildren<Light2D>(true);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(spores + 1));
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == id).availableAtUtc, Is.EqualTo(ready));
            Assert.That(Target(id).CanInteract || cluster.gameObject.activeSelf || lamp.isActiveAndEnabled, Is.False,
                "Restoring the saved harvest respawned its new artwork or light.");
            session.Progress.nodeRefreshStates.Single(value => value.id == id).availableAtUtc
                = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            yield return new WaitForSecondsRealtime(1.15f);
            Assert.That(Target(id).CanInteract && cluster.gameObject.activeSelf && lamp.isActiveAndEnabled, Is.True);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 2), "Relighting paid out a duplicate harvest.");
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(spores + 1));
            yield return Interact(id);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(pollen + 4));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(spores + 2));
            Assert.That(cluster.gameObject.activeSelf || lamp.isActiveAndEnabled, Is.False);
        }

        [UnityTest]
        public IEnumerator CampReportsSpecificCompletedRoutesAndRepeatWatcherVisitsOpenCareDirectly()
        {
            Resume();
            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            yield return Interact("M00_NOTICE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            session.ReadCampNoticeNotes();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Does.Contain("森息药草重新开花"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_NOTICE"));
            session.ClosePanel();
            yield return Interact("watcher");
            Assert.That(session.DialogueSpeakerId, Is.EqualTo("watcher"));
            Assert.That(session.DialogueText, Does.Contain("森印"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher));
            session.ClosePanel();
            yield return Interact("watcher");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher), "Unchanged progress blocked repeat care behind the same speech.");
            session.ClosePanel();
            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.Progress.seals.RecordGuardianVictory("crystal-warden");
            yield return Interact("M00_NOTICE");
            Assert.That(session.CampNoticeRoute, Does.Contain("遗迹").And.Contain("北口"));
            session.ClosePanel();
            session.Progress.chapterCompleted = true;
            yield return Interact("M00_NOTICE");
            Assert.That(session.CampNoticeRoute, Does.Contain("旅人小屋").And.Contain("回执"));
            session.ReadCampNoticeNotes();
            Assert.That(session.DialogueText, Does.Contain("回执"));
            Assert.That(session.DialogueText, Does.Contain("可以接收补给"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            session.ClosePanel();
            yield return Interact("shiguang");
            Assert.That(session.DialogueText, Does.Contain("第一段路"));
            yield return ReadDialogue();
            session.Save(false);
            yield return Restart();
            yield return Interact("watcher");
            Assert.That(session.DialogueText, Does.Contain("回执"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher));
        }

        [UnityTest]
        public IEnumerator TheLighthouseReplyIsSentFromTheHutOnceAndResumesAcrossSaves()
        {
            const string reply = "chapter:reply-sent";
            Resume(threeSeals: true);
            yield return Interact("M00_TRAVELER_HUT");
            yield return Interact("M00_HUT_JOURNAL");
            yield return ReadDialogue();
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_HUT_JOURNAL"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(reply));

            // An earlier build could record victory and Watcher's visit without a recorded reply.
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.chapterCompleted = true;
            session.Progress.storyFlags.Add("camp-return:watcher:ftcl:home");
            Assert.That(session.ChangeRoom("camp-0", true), Is.True);
            yield return Restart();
            Assert.That(session.Objective, Does.Contain("旅人小屋"));
            yield return Interact("M00_NOTICE");
            Assert.That(session.CampNoticeRoute, Does.Contain("旅人小屋").And.Contain("回执"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(reply));
            session.ClosePanel();
            yield return Interact("watcher");
            Assert.That(session.DialogueText, Does.Contain("待寄"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher));
            session.ClosePanel();

            yield return Interact("M00_TRAVELER_HUT");
            yield return Interact("M00_HUT_JOURNAL");
            string firstPage = session.DialogueText;
            Assert.That(firstPage, Does.Contain("回执一栏空着"));
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo(reply));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(reply));
            yield return Restart();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Is.EqualTo(firstPage));
            yield return ReadDialogue();
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Progress.storyFlags.Count(flag => flag == reply), Is.EqualTo(1));
            Assert.That(session.Objective, Does.Contain("已收到回执"));

            yield return Restart();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            yield return Interact("M00_HUT_JOURNAL");
            Assert.That(session.DialogueText, Does.Contain("收讫"));
            yield return ReadDialogue();
            Assert.That(session.Progress.storyFlags.Count(flag => flag == reply), Is.EqualTo(1));
            Assert.That(session.ChangeRoom("camp-0", false), Is.True);
            yield return Interact("M00_NOTICE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.CampNoticeRoute, Does.Contain("外海").And.Contain("回执"));
            session.ClosePanel();
            yield return Interact("watcher");
            Assert.That(session.DialogueText, Does.Contain("已经收到回执"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher));
        }
    }
}

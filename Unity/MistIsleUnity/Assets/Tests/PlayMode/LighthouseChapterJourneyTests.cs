using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    public sealed class LighthouseChapterJourneyTests
    {
        private const string Gate = "M04_THREE_SEAL_GATE";
        private const string Plaza = "M04_RESONANCE_PLAZA";
        private const string SummitThreshold = "M04_FINAL_THRESHOLD";
        private const string Return = "M04_RETURN_STAIRS";
        private const string HalfwayCamp = "M04_CAMP";
        private const string EastLookout = "M04_EAST_LOOKOUT";
        private const string EastCache = "M04_EAST_LOOKOUT_CACHE";
        private const string Forecourt = "M04_LIGHTHOUSE_FORECOURT";
        private const string UpperCache = "M04_UPPER_CACHE";
        private const string WestRelay = "M04_WEST_RELAY";
        private const string WestRelayFlag = "lighthouse:west-relay-restored";
        private GameObject root;
        private GameSession session;
        private DesignPackLighthouseScene stage;
        private string directory;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "MistIsle-LighthouseJourney-" + Guid.NewGuid().ToString("N"));
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { cameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { listeners.Add(listener, listener.enabled); listener.enabled = false; }
            yield return CreateSession();
            var save = new WorldSaveData
            {
                roomId = "lighthouse-0", selectedStarterSpeciesId = "moss-lumi",
                openingStage = (int)OpeningStage.Complete, captureTutorialCompleted = true
            };
            foreach (string id in new[] { "moss-lumi", "moatail", "crystal-gecko" })
            {
                var creature = new CreatureInstance(session.Catalog[id], 19, id == "moss-lumi");
                creature.bond = 32;
                save.roster.Add(creature);
                save.deployedIds.Add(creature.instanceId);
            }
            foreach (var seal in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" })
                save.seals.RecordGuardianVictory(seal);
            Assert.That(session.Saves.Save(save, out var reason), Is.True, reason);
            session.ContinueJourney();
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RemoveSession();
            yield return null;
            foreach (var entry in cameras) if (entry.Key != null) entry.Key.enabled = entry.Value;
            foreach (var entry in listeners) if (entry.Key != null) entry.Key.enabled = entry.Value;
            cameras.Clear();
            listeners.Clear();
            string safePrefix = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)
                + Path.DirectorySeparatorChar + "MistIsle-LighthouseJourney-";
            Assert.That(Path.GetFullPath(directory).StartsWith(safePrefix, StringComparison.Ordinal));
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator FirstArrivalOffersHalfwayRestWithoutRequiringItToPlaceASeal()
        {
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(session.LighthouseCampPrepared, Is.False);
            Assert.That(session.Objective, Does.Contain("共鸣广场").And.Contain("0/3"));
            Assert.That(session.Objective, Does.Not.Contain("休息"));

            var injured = session.Party.Deployed[0];
            injured.currentHp = 1;
            session.Party.Deployed[1].currentHp = 0;
            Assert.That(session.Objective, Does.Contain("带伤").And.Contain("西侧半山篝火")
                .And.Contain("回返点").And.Contain("也可继续上共鸣广场"));
            MoveTo(LighthousePoint(new Vector2(36.45f, 8.1f)));
            yield return TapNearby("M04_SOUTH_ENTRY");
            Assert.That(session.DialogueText, Does.Contain("岔口向西").And.Contain("半山营地"));
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("败退时的落点").And.Contain("直去"));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("M04_SOUTH_ENTRY"));
            Assert.That(session.LighthouseCampPrepared, Is.False);

            yield return InsertRemainingSeals(1);
            Assert.That(session.LighthouseCampPrepared, Is.False);
            Assert.That(injured.currentHp, Is.EqualTo(1));
            Assert.That(session.Objective, Does.Contain("1/3"));
            Assert.That(session.Objective, Does.Not.Contain("休息"));

            yield return TapWorld(HalfwayCamp);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            Assert.That(session.LighthouseCampPrepared, Is.False);
            session.Recover();
            session.ClosePanel();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(injured.currentHp, Is.EqualTo(CreatureInstance.MaxHp(session.Catalog[injured.speciesId], injured.level)));
            yield return Restart();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(session.Objective, Does.Contain("1/3"));
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);
        }

        [UnityTest]
        public IEnumerator TheWalkFromHalfwayCampThroughTheThreeSealRitualAndGateSurvivesRestarts()
        {
            const string movingLight = "Ritual light moving along the grooves";
            Transform Circuit() => stage.transform.Find("M04 seal circuit");
            WorldInteraction Interaction(string id) => session.World.Interactions.Single(item => item.Id == id);
            void CheckSeals(int inserted)
            {
                for (int index = 0; index < 3; index++)
                    Assert.That(stage.transform.Find("Placed seal " + index).gameObject.activeSelf, Is.EqualTo(index < inserted));
                CheckSealInlays(Circuit(), inserted);
            }

            Assert.That(stage.BeaconRelit, Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);
            Assert.That(Interaction(Plaza).Prompt, Does.Contain("放入森印"));
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.False);
            var paving = stage.transform.Find("Salt-worn paving from the stair turn to the halfway camp and upper road").GetComponent<Renderer>();
            var terrace = stage.transform.Find("Dressed oval resonance terrace with a load-bearing foundation").GetComponent<SpriteRenderer>();
            var stair = stage.transform.Find("Short diagonal flight into the south resonance opening").GetComponent<SpriteRenderer>();
            Assert.That(paving.sortingOrder, Is.LessThan(terrace.sortingOrder), "The path must not wash across the plaza's masonry.");
            Assert.That(paving.sortingOrder, Is.LessThan(stair.sortingOrder), "The lower path is behind the stair's step faces.");
            CheckSeals(0);
            foreach (var pillar in new[] { new Vector2(36.82f, 36.37f), new Vector2(40, 38.54f), new Vector2(43.18f, 36.37f) })
                Assert.That(IsSolid(pillar), Is.True, "The ritual pillar needs a solid foot.");
            foreach (float aisle in new[] { 38.55f, 41.45f })
                for (float y = 34.6f; y < 40f; y += .3f)
                    Assert.That(IsSolid(new Vector2(aisle, y)), Is.False, "The plaza stair needs two clear approaches.");
            Assert.That(IsSolid(new Vector2(40, 49)), Is.True);
            Assert.That(IsSolid(new Vector2(58.5f, 49)), Is.True);
            yield return TapWorld(Gate);
            Assert.That(session.DialogueText, Does.Contain("共鸣广场"));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);

            MoveTo(LighthousePoint(new Vector2(19.1f, 27.72f)));
            yield return TapNearby(HalfwayCamp);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Recover();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            session.ClosePanel();
            yield return WalkLocal(new Vector2(21.5f, 28.3f), new Vector2(22.1f, 32.15f),
                new Vector2(30.3f, 33.1f), new Vector2(39.2f, 33.65f));
            Vector2 savedAltarFoot = session.PlayerTransform.position;
            yield return TapNearby(Plaza);
            Assert.That(session.DialogueText, Does.Contain("森印"));
            CheckSeals(1);
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.True);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return Restart();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedAltarFoot), Is.LessThan(.01f));
            CheckSeals(1);
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.False, "Restoring an insertion must settle its circuit immediately.");
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero,
                "The altar awarded its quest item before the third seal was inserted.");
            Assert.That(Interaction(Plaza).Prompt, Does.Contain("放入潮印"));
            yield return TapNearby(Plaza);
            CheckSeals(2);
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return Restart();
            CheckSeals(2);
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.False);
            Assert.That(Interaction(Plaza).Prompt, Does.Contain("放入晶印"));
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var lighthouseBounds = session.World.GetBounds("lighthouse-0");
            for (float x = 31.25f; x < 63f; x += .5f)
            {
                var seam = new Vector2(x, 48.8f);
                Assert.That(PlayerFootprintSafety.IsClear(feet, LighthousePoint(seam), lighthouseBounds), Is.False,
                    "The closed upper tier needs to block a traveler's capsule at " + seam + ".");
            }
            yield return WalkLocal(new Vector2(38.55f, 34.1f), new Vector2(38.55f, 40f), new Vector2(40f, 42f),
                new Vector2(40f, 47.50f));
            yield return TapNearby(Gate);
            Assert.That(session.DialogueText, Does.Contain("共鸣广场"));
            Assert.That(session.World.IsFieldOpen(Gate) || stage.IsGateOpening, Is.False,
                "Two inserted seals must not open the door when the traveler responds.");
            yield return OpeningTestDriver.FinishDialogue(session);

            var legacyStairFoot = LighthousePoint(new Vector2(37.18f, 44.57f));
            Assert.That(PlayerFootprintSafety.IsClear(feet, legacyStairFoot, lighthouseBounds), Is.False,
                "The old save point now overlaps the solid west rail.");
            session.Progress.playerX = legacyStairFoot.x;
            session.Progress.playerY = legacyStairFoot.y;
            session.Progress.hasPosition = true;
            Assert.That(session.Saves.Save(session.Progress, out var saveError), Is.True, saveError);
            yield return Restart();
            Vector2 restoredStairFoot = session.PlayerTransform.position;
            Assert.That(Vector2.Distance(restoredStairFoot, LighthousePoint(new Vector2(40f, 44.57f))), Is.LessThan(.08f));
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, restoredStairFoot, session.World.GetBounds("lighthouse-0")), Is.True);
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);
            CheckSeals(2);

            yield return WalkLocal(new Vector2(40f, 42f), new Vector2(38.55f, 40f), new Vector2(38.55f, 34.1f),
                new Vector2(39.2f, 33.65f));
            yield return TapNearby(Plaza);
            CheckSeals(3);
            var lastPulse = Circuit().Find(movingLight).GetComponent<Light2D>();
            Assert.That(lastPulse.isActiveAndEnabled, Is.True, "The third seal must send a live pulse to the approach.");
            Assert.That(lastPulse.transform.localPosition.y, Is.LessThan(40f), "The pulse should start on the plaza.");
            Assert.That(Interaction(Gate).Prompt, Does.Contain("回应三印之门"));
            Assert.That(session.World.IsFieldOpen(Gate), Is.False, "Lighting the approach must leave the door shut until the traveler responds.");
            float deadline = Time.realtimeSinceStartup + 6f;
            while (lastPulse.isActiveAndEnabled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(lastPulse.isActiveAndEnabled, Is.False);
            Assert.That(Vector2.Distance(lastPulse.transform.localPosition, new Vector2(40f, 48.18f)), Is.LessThan(.04f),
                "The final pulse should finish on the last marked tread at the door.");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1));
            yield return Restart();
            CheckSeals(3);
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1),
                "The actual altar reward did not survive a session restart.");
            yield return TapNearby(Plaza);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1),
                "Revisiting the completed altar duplicated the quest item.");
            Assert.That(session.Progress.storyFlags.Count(flag => flag == "lighthouse:unlit-wick-recovered"), Is.EqualTo(1));

            // Take the original lookout branch out of the plaza, then turn toward the gate above the east stair.
            yield return WalkLocal(new Vector2(42.2f, 34.4f), new Vector2(48f, 35.50f), new Vector2(53.6f, 37.15f),
                new Vector2(53.6f, 38.7f), new Vector2(51.90f, 39.25f), new Vector2(48.65f, 39.85f),
                new Vector2(48.10f, 42.75f), new Vector2(48.04f, 44.04f), new Vector2(46.20f, 44.55f));
            var switchback = new Vector2(45f, 45f);
            yield return WalkLocal(switchback);
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var collision = stage.transform.parent.Find("Collision");
            foreach (var (side, direction) in new[] { ("upper", Vector2.up), ("lower", Vector2.down) })
            {
                var rim = collision.Find("East gate switchback " + side + " stone rim");
                Assert.That(rim, Is.Not.Null, side + " switchback rim is missing.");
                var body = rim.GetComponent<EdgeCollider2D>();
                Assert.That(body != null && body.enabled && !body.isTrigger, Is.True);
                Vector2 start = feet.attachedRigidbody.position;
                yield return PressDirection(direction, .45f);
                Assert.That(feet.IsTouching(body), Is.True, "The traveler should meet the " + side + " rim at the bend.");
                float travel = Vector2.Dot(feet.attachedRigidbody.position - start, direction);
                Assert.That(travel, Is.InRange(.10f, 1.65f), "The traveler should stay between the walls of the switchback.");
                yield return WalkLocal(switchback);
            }
            yield return WalkLocal(new Vector2(44.35f, 45.25f), new Vector2(42.45f, 46.10f), new Vector2(40f, 46.10f),
                new Vector2(40f, 47.50f));
            yield return PressNorth();
            float gateFoot = session.PlayerTransform.position.y - LighthousePoint(Vector2.zero).y;
            Assert.That(gateFoot, Is.InRange(47.55f, 48.4f), "The closed three-seal gate must stop actual feet.");
            var mainBarrier = stage.transform.parent.Find("Objects/FieldBarrier-" + Gate).GetComponent<BoxCollider2D>();
            Assert.That(feet.IsTouching(mainBarrier), Is.True);
            Assert.That(session.World.IsFieldOpen(Gate) || stage.IsGateOpening, Is.False);
            yield return TapNearby(Gate);
            Assert.That(stage.IsGateOpening, Is.True);
            Assert.That(IsSolid(new Vector2(40, 49)), Is.True);
            yield return new WaitForSeconds(.27f);
            Assert.That(stage.IsGateOpening, Is.True);
            Assert.That(IsSolid(new Vector2(40, 49)), Is.True);
            yield return WaitForOpen();
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(mainBarrier.gameObject.activeInHierarchy, Is.False);
            Assert.That(IsSolid(new Vector2(40, 49)), Is.False);
            Assert.That(IsSolid(new Vector2(34.9f, 49)), Is.True);
            Assert.That(IsSolid(new Vector2(45.1f, 49)), Is.True);
            Assert.That(IsSolid(new Vector2(48.05f, 48.8f)), Is.True, "Opening the door must keep the wall above the east bend intact.");
            Assert.That(IsSolid(new Vector2(58.5f, 49)), Is.True);
            yield return Restart();
            Assert.That(session.World.IsFieldOpen(Gate), Is.True);
            Assert.That(stage.transform.Find("West bronze tide shutter").gameObject.activeSelf, Is.False);
            CheckSeals(3);
            Assert.That(Circuit().Find(movingLight).gameObject.activeSelf, Is.False);
            yield return WalkLocal(new Vector2(40f, 53f));
            yield return new WaitForSeconds(.37f);
            Assert.That(stage.transform.Find("Three seals permanent stone arch").GetComponent<SpriteRenderer>().color.a, Is.LessThan(.55f));
            Assert.That(IsSolid(new Vector2(40f, 57.5f)), Is.True, "The gate must leave the fourth trial's separate threshold shut.");
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.False);
            yield return WalkLocal(new Vector2(40f, 54.2f));
            yield return TapNearby("lighthouse-warden");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Guardian));
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator TheSouthLandingStairKeepsBothCliffWingsSolidAndCarriesTheReturnJourney()
        {
            var lowerLanding = new Vector2(36.65f, 12.8f);
            var stairMiddle = new Vector2(36.65f, 15.6f);
            var upperLanding = new Vector2(36.65f, 17.7f);
            var junction = new Vector2(32f, 19.25f);
            var campApproach = new[] {
                junction, new Vector2(29.62f, 21.9f), new Vector2(26f, 22f),
                new Vector2(20.7f, 26.8f), new Vector2(19.1f, 27.72f)
            };
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var collision = stage.transform.parent.Find("Collision");
            var cliff = collision.GetComponent<CompositeCollider2D>();
            var origin = LighthousePoint(Vector2.zero);

            yield return WalkLocal(new Vector2(39f, 8.05f), new Vector2(39f, 12f));
            foreach (float side in new[] { 32.65f, 42.5f })
            {
                var wallApproach = new Vector2(side, 12f);
                yield return WalkLocal(wallApproach);
                yield return PressNorth();
                Assert.That(feet.IsTouching(cliff), Is.True, "The traveler should meet the cliff face at x=" + side + ".");
                float stop = feet.attachedRigidbody.position.y - origin.y;
                Assert.That(stop, Is.InRange(14.20f, 14.95f), "The stone wing must hold the traveler below the first tier.");
                yield return WalkLocal(wallApproach);
            }

            yield return WalkLocal(lowerLanding, stairMiddle);
            foreach (var (side, direction, min, max) in new[] {
                ("west", Vector2.left, 34f, 35.3f), ("east", Vector2.right, 38f, 39.4f)
            })
            {
                var rail = collision.Find("Lower ascent " + side + " stair rim");
                Assert.That(rail, Is.Not.Null, side + " stair rim is missing.");
                yield return PressDirection(direction, .90f);
                Assert.That(feet.IsTouching(rail.GetComponent<EdgeCollider2D>()), Is.True,
                    "The traveler should meet the " + side + " edge of the staircase before the cliff.");
                float stop = feet.attachedRigidbody.position.x - origin.x;
                Assert.That(stop, Is.InRange(min, max), "The traveler must stop on the stone treads.");
                yield return WalkLocal(stairMiddle);
            }

            var capOpening = new Vector2(32.65f, 20.55f);
            var plazaTrail = new Vector2(34.25f, 23.62f);
            yield return WalkLocal(upperLanding, junction, capOpening, plazaTrail);
            yield return WalkLocal(capOpening, junction);
            yield return WalkLocal(campApproach);
            yield return TapNearby(HalfwayCamp);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Recover();
            session.ClosePanel();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            yield return WalkLocal(campApproach.Reverse().ToArray());
            yield return WalkLocal(upperLanding);

            var returnBend = new Vector2(43f, 19f);
            yield return WalkLocal(new Vector2(37.35f, 18.45f), returnBend, new Vector2(42.5f, 17.7f), returnBend);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);

            // The old map could save a foot on the east wing now covered by the cliff.
            Vector2 legacyWallFoot = LighthousePoint(new Vector2(42.4745f, 16.0921f));
            Assert.That(PlayerFootprintSafety.IsClear(feet, legacyWallFoot, session.World.GetBounds("lighthouse-0")), Is.False);
            session.Progress.playerX = legacyWallFoot.x;
            session.Progress.playerY = legacyWallFoot.y;
            session.Progress.hasPosition = true;
            Assert.That(session.Saves.Save(session.Progress, out var saveError), Is.True, saveError);
            yield return Restart();
            Vector2 recovered = session.PlayerTransform.position;
            Assert.That(Vector2.Distance(recovered, LighthousePoint(new Vector2(42.4745f, 17.7f))), Is.LessThan(.08f));
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, recovered, session.World.GetBounds("lighthouse-0")), Is.True);
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);
            yield return WalkLocal(returnBend);

            // Load the ordinary completed-chapter state at the east return road's lower bend.
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.completedFieldIds.Add(Gate);
            session.Progress.chapterCompleted = true;
            Vector2 savedReturnFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(session.World.IsFieldOpen(Return), Is.True);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedReturnFoot), Is.LessThan(.05f));

            yield return WalkLocal(new Vector2(37.35f, 18.45f), upperLanding, stairMiddle, lowerLanding,
                new Vector2(39f, 12f), new Vector2(39f, 8.05f), new Vector2(39f, 3.4f));
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
        }

        [UnityTest]
        public IEnumerator HalfwayRestAndMealSurviveReloadAndRecoverBothActualObserverDefeats()
        {
            MoveTo(LighthousePoint(new Vector2(38.85f, 4.5f)));
            yield return WalkLocal(new Vector2(38.85f, 12f), new Vector2(36.65f, 12.8f), new Vector2(36.65f, 17.7f),
                new Vector2(32f, 19.25f), new Vector2(29.62f, 21.9f),
                new Vector2(26f, 22f), new Vector2(22.5f, 23.8f), new Vector2(20.7f, 26.8f), new Vector2(19.1f, 28.1f));
            var recipient = session.Party.Members.Single(member => member.speciesId == "moatail");
            string recipientId = recipient.instanceId;
            string evolvedId = session.Catalog[recipient.speciesId].evolutionTarget.speciesId;
            recipient.level = 3;
            recipient.experience = 7;
            recipient.bond = 8;
            recipient.currentHp = 1;
            var starter = session.Party.Members.Single(member => member.isStarter);
            int starterExperience = starter.experience;
            int starterBond = starter.bond;
            starter.currentHp = 1;
            session.Inventory.Add("berry", 2);

            yield return TapNearby(HalfwayCamp);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            Assert.That(session.LighthouseCampPrepared, Is.False, "Opening the fire is not the rest action.");
            session.Recover();
            Assert.That(session.LighthouseCampPrepared, Is.True);
            Assert.That(recipient.currentHp, Is.EqualTo(CreatureInstance.MaxHp(session.Catalog["moatail"], 3)));

            session.ShareLighthouseMeal(recipientId);
            Assert.That(session.LighthouseMealServed, Is.False);
            Assert.That((recipient.level, recipient.experience, recipient.bond), Is.EqualTo((3, 7, 8)));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(2), "A missing second ingredient must leave both sides unchanged.");
            session.Inventory.Add("dew", 2);
            session.ShareLighthouseMeal(recipientId);
            Assert.That(session.LighthouseMealServed, Is.True);
            Assert.That(recipient.speciesId, Is.EqualTo(evolvedId));
            Assert.That((recipient.level, recipient.experience, recipient.bond), Is.EqualTo((4, 7, 14)));
            Assert.That((starter.experience, starter.bond), Is.EqualTo((starterExperience, starterBond)));
            session.ShareLighthouseMeal(starter.instanceId);
            Assert.That((starter.experience, starter.bond), Is.EqualTo((starterExperience, starterBond)));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));

            yield return Restart();
            Assert.That(session.LighthouseCampPrepared && session.LighthouseMealServed, Is.True);
            recipient = session.Party.Members.Single(member => member.instanceId == recipientId);
            Assert.That((recipient.speciesId, recipient.level, recipient.experience, recipient.bond), Is.EqualTo((evolvedId, 4, 7, 14)));
            yield return TapNearby(HalfwayCamp);
            session.ShareLighthouseMeal(recipientId);
            Assert.That((recipient.experience, recipient.bond), Is.EqualTo((7, 14)));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            session.ClosePanel();
            yield return WalkLocal(new Vector2(21.5f, 28.3f), new Vector2(22.1f, 32.15f),
                new Vector2(30.3f, 33.1f), new Vector2(39.2f, 33.65f));

            yield return InsertRemainingSeals(3);
            yield return TapWorld(Gate);
            yield return WaitForOpen();
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return TapWorld("lighthouse-warden");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Guardian));
            yield return LoseObserverFightAndConfirmRecovery();
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));

            // Start the second part with a legitimate saved fourth seal without winning a different test fight.
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Save(false);
            yield return Restart();
            yield return TapWorld("final-boss");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.FinalBoss));
            yield return LoseObserverFightAndConfirmRecovery();
            Assert.That(session.Progress.seals.Count, Is.EqualTo(4));
            Assert.That(session.Progress.chapterCompleted, Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
        }

        private IEnumerator LoseObserverFightAndConfirmRecovery()
        {
            foreach (var member in session.Party.Members) member.currentHp = 1;
            for (int turn = 0; turn < 24 && session.Battle.Outcome == BattleOutcome.Ongoing; turn++)
            {
                session.Act(BattleAction.Defend);
                Assert.That(session.Battle.FinalStage, Is.Not.EqualTo(FinalBossStage.Silence));
            }
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            session.LeaveBattle();
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, LighthousePoint(new Vector2(19.1f, 27.72f))), Is.LessThan(.4f));
            Assert.That(session.World.IsFieldOpen(Gate), Is.True);
            Assert.That(session.LighthouseCampPrepared && session.LighthouseMealServed, Is.True);
            foreach (var member in session.Party.Members)
                Assert.That(member.currentHp, Is.EqualTo(CreatureInstance.MaxHp(session.Catalog[member.speciesId], member.level)));
        }

        [UnityTest]
        public IEnumerator TheSameObserverAwakensTheStarterThenLightsTheTowerAndOpensTheReturnStairs()
        {
            yield return TapWorld("M04_CAMP");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Party.Members.First().currentHp = 1;
            session.Recover();
            Assert.That(session.Party.Members.First().currentHp, Is.GreaterThan(1));
            session.ClosePanel();
            Assert.That(session.World.Interactions.Count(item => item.Kind == "chest" && item.Id.StartsWith("M04_", StringComparison.Ordinal)), Is.EqualTo(5));

            yield return InsertRemainingSeals(3);
            yield return TapWorld(Gate);
            yield return WaitForOpen();
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.World.IsFieldOpen(SummitThreshold), Is.False);
            Assert.That(IsSolid(new Vector2(40, 57.5f)), Is.True);
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.False);
            yield return WalkLocal(new Vector2(40f, 53f), new Vector2(38.35f, 54f), new Vector2(38.35f, 56.2f));
            yield return PressNorth();
            float closedThresholdFoot = session.PlayerTransform.position.y - LighthousePoint(Vector2.zero).y;
            Assert.That(closedThresholdFoot, Is.GreaterThan(56.2f).And.LessThan(57f),
                "The summit threshold must stop the traveler even when they can walk around the Observer.");

            yield return WalkLocal(new Vector2(38.35f, 54.2f), new Vector2(40f, 54.2f));
            yield return TapNearby("lighthouse-warden");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Guardian));
            var selectBackdrop = typeof(ChapterInterface).GetMethod("BattleBackdropFor", BindingFlags.Static | BindingFlags.NonPublic);
            string observerCourt = (string)selectBackdrop.Invoke(null, new object[] {
                session.Battle.Kind, DesignPackCatalog.GetMapId(session.Progress.roomId) });
            Assert.That(observerCourt, Is.EqualTo("BeaconV1"));
            string starterName = session.Party.Members.Single(creature => creature.isStarter).nickname;
            FinishCombat();
            Assert.That(session.Battle.Log.Any(line => line.StartsWith(starterName + "进化为 ", StringComparison.Ordinal)), Is.True);
            session.LeaveBattle();
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(4));
            Assert.That(session.World.GetActor("lighthouse-warden").gameObject.activeSelf, Is.False);
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.True);
            Assert.That(IsSolid(new Vector2(40, 57.5f)), Is.False);
            Assert.That(session.Progress.chapterCompleted || stage.BeaconRelit || session.World.IsFieldOpen(Return), Is.False);
            Assert.That(session.Inventory.GetCount("observer-core"), Is.Zero);

            Vector2 savedForecourtFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(session.Progress.seals.Count, Is.EqualTo(4));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedForecourtFoot), Is.LessThan(.01f));
            Assert.That(session.World.IsFieldOpen(SummitThreshold), Is.True);
            Assert.That(session.Progress.chapterCompleted || stage.BeaconRelit || session.World.IsFieldOpen(Return), Is.False,
                "A saved fourth seal must restore the summit path without completing the chapter.");
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.True);
            Assert.That(session.Party.Members.Single(creature => creature.isStarter).awakened, Is.False);

            yield return WalkLocal(new Vector2(40f, 56.35f), new Vector2(40f, 59.2f), new Vector2(37.45f, 59.9f));
            yield return TapNearby("M04_FINAL_ARENA");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Battle, Is.Null, "The summit record must be readable separately from the Observer.");
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WalkLocal(new Vector2(40f, 59.9f), new Vector2(40f, 60.2f));
            yield return TapNearby("final-boss");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.FinalBoss));
            string summit = (string)selectBackdrop.Invoke(null, new object[] {
                session.Battle.Kind, DesignPackCatalog.GetMapId(session.Progress.roomId) });
            Assert.That(summit, Is.EqualTo("BeaconSummitV1"));
            var sky = Resources.Load<Texture2D>("Art/Battlefields/" + summit);
            Assert.That(sky, Is.Not.Null);
            Assert.That(sky.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(sky.wrapModeU, Is.EqualTo(TextureWrapMode.Mirror));
            Assert.That(sky.wrapModeV, Is.EqualTo(TextureWrapMode.Mirror));
            bool sawCharge = false;
            for (int turn = 0; turn < 60 && session.Battle.FinalStage != FinalBossStage.Silence; ++turn)
            {
                session.Act(BattleAction.Attack);
                sawCharge |= session.Battle.FinalStage == FinalBossStage.Charging;
                Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            }
            Assert.That(sawCharge, Is.True);
            Assert.That(session.Battle.FinalStage, Is.EqualTo(FinalBossStage.Silence));
            Assert.That(session.Party.Members.All(creature => creature.currentHp == 0), Is.True);
            session.Act(BattleAction.Continue);
            Assert.That(session.Battle.FinalStage, Is.EqualTo(FinalBossStage.Awakened));
            Assert.That(session.Party.Members.Single(creature => creature.isStarter).awakened, Is.True);
            Assert.That(session.Battle.CurrentActor.isStarter && session.Battle.CanUseFinalResonance, Is.True);
            Assert.That(session.Battle.AwakenedStarter, Is.SameAs(session.Battle.CurrentActor));
            int hpBeforeResonance = session.Battle.Wild.currentHp;
            session.Act(BattleAction.Resonance);
            Assert.That(session.Battle.Wild.currentHp, Is.LessThan(hpBeforeResonance));
            FinishCombat();
            session.LeaveBattle();
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Ending));
            Assert.That(session.Progress.chapterCompleted && stage.BeaconRelit, Is.True);
            Assert.That(stage.transform.parent.GetComponentsInChildren<Light2D>().Single(light => light.name == "Lighthouse sweeping beam").enabled, Is.True);
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.True);
            Assert.That(IsSolid(new Vector2(58.5f, 49)), Is.False);
            Assert.That(session.Inventory.GetCount("observer-core"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("resonance-crystal"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(3));
            var view = Object.FindObjectsByType<CoastalCamera>(FindObjectsSortMode.None)
                .Single(item => item.Target == session.PlayerTransform);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(view.FocusPoint.HasValue, Is.True);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.False);
            session.ClosePanel();
            Assert.That(view.FocusPoint.HasValue, Is.False);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().InputEnabled, Is.True);
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Vector2 savedSummitFoot = session.PlayerTransform.position;
            yield return Restart();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore), "A completed save should not replay the ending.");
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedSummitFoot), Is.LessThan(.01f));
            Assert.That(stage.BeaconRelit && session.World.IsFieldOpen(Return), Is.True);
            Assert.That(session.World.IsFieldOpen(SummitThreshold), Is.True);
            Assert.That(session.World.GetActor("final-boss").gameObject.activeSelf, Is.False);
            Assert.That(session.Party.Members.Single(creature => creature.isStarter).awakened, Is.True);
            Assert.That(session.Inventory.GetCount("observer-core"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("resonance-crystal"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(3));
            Assert.That(session.Progress.completedFieldIds, Is.EquivalentTo(new[] { Gate }),
                "The summit threshold and east stairs are restored from the fourth seal and chapter completion.");
            Assert.That(IsSolid(new Vector2(58.5f, 49)), Is.False);

            Assert.That(session.Objective, Does.Contain("塔顶南侧").And.Contain("下到前庭"));
            yield return WalkLocal(new Vector2(40f, 58f), new Vector2(40f, 56f));
            Assert.That(session.Objective, Does.Contain("前庭向右转").And.Contain("东崖回梯"));
            yield return WalkLocal(new Vector2(45f, 55f));
            yield return new WaitForSecondsRealtime(.24f);
            var arch = stage.transform.Find("Three seals permanent stone arch").GetComponent<SpriteRenderer>();
            Assert.That(arch.color.a, Is.LessThan(.4f), "The upper arch should reveal the stair and traveler at the east turn.");
            Vector4 fade = arch.sharedMaterial.GetVector("_ArchFadeRange");
            Bounds masonry = arch.sprite.bounds;
            Assert.That(arch.sharedMaterial.shader.name, Is.EqualTo("MistIsle/2D/Lighthouse Arch Fade"));
            Assert.That(fade.x, Is.GreaterThan(masonry.min.y), "The grounded end should retain the full texture opacity.");
            Assert.That(fade.y - fade.x, Is.GreaterThan(masonry.size.y * .2f), "The middle of the column needs a gradual transition.");
            yield return WalkLocal(new Vector2(53f, 53.65f), new Vector2(58.5f, 51f));
            Assert.That(arch.color.a, Is.EqualTo(1f).Within(.01f), "The whole arch should return as soon as it clears the traveler.");
            Assert.That(session.Objective, Does.Contain("东崖回梯已通").And.Contain("往南下阶"));
            yield return WalkLocal(new Vector2(58.5f, 46f), new Vector2(57f, 39f));
            Assert.That(session.Objective, Does.Contain("顺路去东瞭望台"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(EastLookout));
            Assert.That(session.Progress.openedChestIds, Does.Not.Contain(EastCache));
            yield return WalkLocal(new Vector2(52f, 34f), new Vector2(52f, 29f), new Vector2(48f, 23f));
            Assert.That(session.Objective, Does.Contain("下到南入口").And.Contain("旅人小屋"));
            yield return WalkLocal(
                new Vector2(43f, 19f), new Vector2(37.35f, 18.45f), new Vector2(36.65f, 17.7f),
                new Vector2(36.65f, 15.6f), new Vector2(36.65f, 12.8f), new Vector2(39f, 12f),
                new Vector2(39f, 8.05f), new Vector2(39f, 3.4f));
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(stage.BeaconRelit && session.World.IsFieldOpen(Return), Is.True);
            Assert.That(session.Objective, Does.Contain("从南入口回潮汐遗迹"));
            Assert.That(session.ChangeRoom("tidal-0", false), Is.True);
            Assert.That(session.Objective, Does.Contain("海岸营地北侧").And.Contain("旅人小屋"));
        }

        [UnityTest]
        public IEnumerator AshlarStairCheeksBlockSideClippingWhileTheCenterAndSavedStepsStayUsable()
        {
            EdgeCollider2D Cheek(string name) => stage.transform.parent.GetComponentsInChildren<EdgeCollider2D>(true)
                .Single(edge => edge.name.Contains(name, StringComparison.Ordinal));
            Assert.That(Cheek("West return stair cheek").gameObject.activeInHierarchy, Is.False);
            Assert.That(Cheek("East return stair cheek").gameObject.activeInHierarchy, Is.False);
            Assert.That(Cheek("West summit stair cheek").gameObject.activeInHierarchy, Is.True);
            Assert.That(Cheek("East summit stair cheek").gameObject.activeInHierarchy, Is.True);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);

            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.completedFieldIds.Add(Gate);
            session.Progress.chapterCompleted = true;
            session.Save(false);
            yield return Restart();

            Assert.That(session.World.IsFieldOpen(Return), Is.True);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var (step, pressSeconds, flight) in new[] {
                (new Vector2(40f, 56.37f), .62f, "summit stair"),
                (new Vector2(58.5f, 46.85f), .70f, "return stair")
            })
            {
                foreach (var (direction, side) in new[] { (Vector2.left, "West"), (Vector2.right, "East") })
                {
                    MoveTo(LighthousePoint(step));
                    yield return PressDirection(direction, pressSeconds);
                    var edge = Cheek(side + " " + flight + " cheek");
                    Assert.That(feet.IsTouching(edge), Is.True, side + " " + flight + " did not stop the real traveler.");
                }
            }

            foreach (var (shore, side) in new[] { (36f, "West"), (44f, "East") })
            {
                var wing = Cheek(side + " summit retaining wing");
                Assert.That(wing.points.All(point => point.x < 37.16f || point.x > 42.84f), Is.True);
                MoveTo(LighthousePoint(new Vector2(shore, 55.16f)));
                yield return PressDirection(Vector2.up, .46f);
                Assert.That(feet.IsTouching(wing), Is.True, "The real traveler crossed the " + side + " visible retaining face.");
            }

            MoveTo(LighthousePoint(new Vector2(40f, 58f)));
            yield return WalkLocal(new Vector2(40f, 56f), new Vector2(45f, 55f), new Vector2(53f, 53.65f), new Vector2(58.5f, 51f));
            yield return WalkLocal(new Vector2(58.5f, 46f));
            Vector2 savedFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedFoot), Is.LessThan(.01f));
            yield return WalkLocal(new Vector2(57f, 39f));
        }

        [UnityTest]
        public IEnumerator AnOldOpenGateSaveCanClaimItsMissingWickAndStillReachTheFinalTrial()
        {
            // These are the fields an already-open pre-wick save really contains.
            // The compatibility fixture supplies no new quest item or quest reward flag.
            session.Progress.storyFlags.AddRange(new[] {
                "lighthouse-socket:forest", "lighthouse-socket:tide", "lighthouse-socket:crystal"
            });
            session.Progress.completedFieldIds.Add(Gate);
            session.Save(false);
            yield return Restart();
            Assert.That(session.World.IsFieldOpen(Gate), Is.True);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);
            yield return TapWorld(Plaza);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1),
                "An old save with its third seal already placed cannot claim the new quest item.");
            yield return TapWorld(Plaza);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1));
            yield return Restart();
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1));
            yield return TapWorld("lighthouse-warden");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Guardian));
            FinishCombat();
            session.LeaveBattle();
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return TapWorld("final-boss");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Battle, Is.Null, "The compatibility path skipped its final introduction.");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.FinalBoss));
        }

        [UnityTest]
        public IEnumerator TheForecourtRecordChartsAnOptionalRelicBeforeTheFourthTrial()
        {
            session.Progress.completedFieldIds.Add(Gate);
            session.Save(false);
            yield return Restart();
            Assert.That(session.LighthouseUpperCacheKnown, Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);
            int relics = session.Inventory.GetCount("lighthouse-relic");
            yield return TapWorld(Forecourt);
            Assert.That(session.DialogueText, Does.Contain("前庭东侧石台"));
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("记在航图"));
            Assert.That(session.LighthouseUpperCacheKnown, Is.False, "The marker belongs to the finished record.");
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.LighthouseUpperCacheKnown, Is.True);
            Assert.That(session.Objective, Does.Contain("第四试炼"));
            var objects = stage.transform.parent.Find("Objects");
            Assert.That(objects.Find(UpperCache + "_Chest").gameObject.activeSelf, Is.True);
            Assert.That(objects.Find(UpperCache + "_Open").gameObject.activeSelf, Is.False);
            yield return WalkLocal(new Vector2(40f, 53f), new Vector2(45f, 54.95f), new Vector2(45.8f, 52.6f), new Vector2(47.6f, 52.6f));
            yield return TapNearby(UpperCache);
            Assert.That(session.Progress.openedChestIds, Does.Contain(UpperCache));
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(relics + 1));
            Assert.That(session.World.IsFieldOpen(SummitThreshold), Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);
            Assert.That(session.Objective, Does.Contain("第四试炼"));
            yield return Restart();
            var spent = session.World.Interactions.Single(item => item.Id == UpperCache);
            objects = stage.transform.parent.Find("Objects");
            Assert.That(objects.Find(UpperCache + "_Chest").gameObject.activeSelf, Is.False);
            Assert.That(objects.Find(UpperCache + "_Open").gameObject.activeSelf, Is.True);
            var foot = stage.transform.parent.Find("Collision/Foundation-Forecourt relic coffer").GetComponent<BoxCollider2D>();
            Assert.That(foot.enabled && spent.OwnsCollider(foot), Is.True);
            Assert.That(spent.CanInteract, Is.False);
            spent.Interact();
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(relics + 1));
            yield return TapWorld(Forecourt);
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("遗物已经收好"));
            yield return OpeningTestDriver.FinishDialogue(session);
        }

        [UnityTest]
        public IEnumerator OldForecourtRecordsAndOldOpenedRelicChestsRestoreTheRightReturnGuidance()
        {
            session.Progress.completedFieldIds.Add(Gate);
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.chapterCompleted = true;
            session.Progress.storyFlags.Add(Forecourt);
            session.Inventory.Add("lighthouse-relic", 3);
            MoveTo(LighthousePoint(new Vector2(45f, 55f)));
            session.Save(false);
            yield return Restart();
            Assert.That(session.LighthouseUpperCacheKnown, Is.True, "An older forecourt record already counts as a discovery.");
            Assert.That(session.Objective, Does.Contain("东崖回梯").And.Contain("可去东侧石台"));
            Assert.That(session.Progress.openedChestIds, Does.Not.Contain(UpperCache));
            yield return WalkLocal(new Vector2(45.8f, 52.6f), new Vector2(47.6f, 52.6f));
            yield return TapNearby(UpperCache);
            Assert.That(session.Objective, Does.Contain("东崖回梯").And.Not.Contain("遗物"));
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(4));

            // Older versions allowed the chest to be found without ever reading the record.
            session.Progress.storyFlags.Remove(Forecourt);
            session.Save(false);
            yield return Restart();
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(Forecourt));
            Assert.That(session.LighthouseUpperCacheKnown, Is.True);
            Assert.That(session.World.Interactions.Single(item => item.Id == UpperCache).CanInteract, Is.False);
            Assert.That(session.Inventory.GetCount("lighthouse-relic"), Is.EqualTo(4));
            yield return WalkLocal(new Vector2(49.5f, 54f), new Vector2(53f, 53.65f), new Vector2(58.5f, 51f),
                new Vector2(58.5f, 46.8f));
            Assert.That(session.Objective, Does.Contain("往南下阶").And.Not.Contain("遗物"));
        }

        [UnityTest]
        public IEnumerator TheEastLookoutIsWalkableBeforeVictoryAndItsSurveyAndCacheSurviveTheOpenedReturnStairs()
        {
            var archFeet = stage.transform.parent.GetComponentsInChildren<BoxCollider2D>()
                .Where(body => body.name.StartsWith("Foundation-East lookout high arch pedestal", StringComparison.Ordinal)).ToArray();
            Assert.That(archFeet, Has.Length.EqualTo(2));
            Assert.That(archFeet.All(body => body.enabled && !body.isTrigger), Is.True);
            var plaza = new Vector2(42.2f, 34.4f);
            var stairFoot = new Vector2(48f, 35.5f);
            var throat = new Vector2(49.70f, 36f);
            var lookoutApproach = new[] {
                new Vector2(53.6f, 37.15f), new Vector2(57.8f, 38.85f), new Vector2(60f, 40.65f)
            };
            var lowerReturnLanding = new Vector2(58.5f, 41f);
            var closedReturnLanding = new Vector2(58.5f, 46.8f);
            // Use the plaza as the start of the test route. Every later landing uses the real body and colliders.
            MoveTo(LighthousePoint(plaza));
            var previousPollen = session.Inventory.GetCount("pollen");
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(EastLookout));
            Assert.That(session.Progress.openedChestIds, Does.Not.Contain(EastCache));
            Assert.That(session.World.IsFieldOpen(Return), Is.False);

            yield return WalkLocal(stairFoot, throat);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var (side, direction) in new[] { ("north", Vector2.up), ("south", Vector2.down) })
            {
                var rim = stage.transform.parent.Find("Collision/East resonance stair " + side + " stone rim");
                Assert.That(rim, Is.Not.Null, side + " stair rim is missing.");
                var edge = rim.GetComponent<EdgeCollider2D>();
                Assert.That(edge != null && edge.enabled && !edge.isTrigger, Is.True);
                Vector2 startingFoot = feet.attachedRigidbody.position;
                yield return PressDirection(direction, .45f);
                Assert.That(feet.IsTouching(edge), Is.True, "The traveler should meet the " + side + " rim.");
                float travel = Vector2.Dot(feet.attachedRigidbody.position - startingFoot, direction);
                Assert.That(travel, Is.InRange(.10f, .74f), "The traveler should move to the rim and stay on the stair.");
                yield return WalkLocal(throat);
            }
            yield return WalkLocal(lookoutApproach);
            yield return WalkLocal(new Vector2(62f, 40.65f));
            yield return TapNearby(EastLookout);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialoguePageCount, Is.GreaterThan(0));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain(EastLookout), "The chart needs the in-person survey flag.");

            var cacheFoot = new Vector2(60.05f, 41f);
            yield return WalkLocal(cacheFoot);
            yield return TapNearby(EastCache);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(previousPollen + 3));
            Assert.That(session.Progress.openedChestIds, Does.Contain(EastCache));
            Assert.That(session.World.IsFieldOpen(Return), Is.False, "The optional east route did not finish the chapter.");
            Vector2 savedCacheFoot = session.PlayerTransform.position;
            session.Save(false);
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedCacheFoot), Is.LessThan(.05f));
            Assert.That(session.Progress.storyFlags, Does.Contain(EastLookout));
            Assert.That(session.World.Interactions.Single(interaction => interaction.Id == EastCache).CanInteract, Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);

            yield return WalkLocal(lowerReturnLanding, closedReturnLanding);
            yield return PressNorth();
            Assert.That((session.PlayerTransform.position - (Vector3)LighthousePoint(Vector2.zero)).y, Is.LessThan(48f));
            var closedFlight = stage.transform.Find("Collapsed eastern return flight").GetComponent<BoxCollider2D>();
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(feet.IsTouching(closedFlight), Is.True, "The upper flight still blocks the traveler before the finale.");
            yield return WalkLocal(closedReturnLanding, lowerReturnLanding);
            yield return WalkLocal(lookoutApproach.Reverse().ToArray());
            yield return WalkLocal(throat);

            // Older maps allowed an F5 position on this side, where the new stone rim now stands.
            var legacyFoot = new Vector2(49.45f, 36.32f);
            Vector2 savedLegacyFoot = LighthousePoint(legacyFoot);
            Assert.That(PlayerFootprintSafety.IsClear(feet, savedLegacyFoot, session.World.GetBounds("lighthouse-0")), Is.False);
            session.Progress.playerX = savedLegacyFoot.x;
            session.Progress.playerY = savedLegacyFoot.y;
            session.Progress.hasPosition = true;
            Assert.That(session.Saves.Save(session.Progress, out var saveError), Is.True, saveError);
            yield return Restart();
            var stairAxis = (lookoutApproach[0] - stairFoot).normalized;
            Vector2 expected = LighthousePoint(stairFoot + stairAxis * Vector2.Dot(legacyFoot - stairFoot, stairAxis));
            Vector2 restored = session.PlayerTransform.position;
            Assert.That(Vector2.Distance(restored, expected), Is.LessThan(.08f));
            feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, restored, session.World.GetBounds("lighthouse-0")), Is.True);
            Assert.That(session.Progress.storyFlags, Does.Contain(EastLookout));
            Assert.That(session.Progress.openedChestIds, Does.Contain(EastCache));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(previousPollen + 3));
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);
            Assert.That(session.World.IsFieldOpen(Return), Is.False);
            yield return WalkLocal(stairFoot, plaza);

            // This is the state a pre-lookout version wrote after the final battle.
            Vector2 savedPlazaFoot = session.PlayerTransform.position;
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.completedFieldIds.Add(Gate);
            session.Progress.chapterCompleted = true;
            session.Save(false);
            yield return Restart();

            Assert.That(Vector2.Distance(session.PlayerTransform.position, savedPlazaFoot), Is.LessThan(.05f));
            Assert.That(session.World.IsFieldOpen(Return), Is.True);
            Assert.That(stage.BeaconRelit && session.World.IsFieldOpen(SummitThreshold), Is.True,
                "An older completed save must restore the summit and relight the tower using its existing completion state.");
            CheckSealInlays(stage.transform.Find("M04 seal circuit"), 3);
            Assert.That(session.Progress.storyFlags, Does.Contain(EastLookout));
            Assert.That(session.Progress.openedChestIds, Does.Contain(EastCache));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(previousPollen + 3));
            Assert.That(session.World.Interactions.Single(interaction => interaction.Id == EastCache).CanInteract, Is.False);
            yield return WalkLocal(stairFoot, throat);
            yield return WalkLocal(lookoutApproach);
            yield return WalkLocal(lowerReturnLanding, closedReturnLanding, new Vector2(58.5f, 51.6f), new Vector2(58.5f, 44.3f));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(previousPollen + 3));
        }

        [UnityTest]
        public IEnumerator TheHalfwayCampStairConnectsTheWestCloisterWithoutBlockingThePlazaRoad()
        {
            var start = new Vector2(22.1f, 32.15f);
            MoveTo(LighthousePoint(start));
            // The previous scene's through-walk to the old relay must still be possible.
            yield return WalkLocal(new Vector2(22.90f, 35.10f), new Vector2(23.45f, 37.30f));
            yield return WalkLocal(new Vector2(23.61f, 36.47f), new Vector2(22.90f, 35.10f),
                new Vector2(22.55f, 33.08f), start);
            yield return WalkLocal(new Vector2(30.3f, 33.1f), new Vector2(39.2f, 33.65f));

            var cheeks = stage.transform.parent.Find("Collision").GetComponentsInChildren<PolygonCollider2D>();
            Assert.That(cheeks.Count(shape => shape.name.StartsWith("Foundation-Camp-to-cloister stair")), Is.EqualTo(2));
            var halfway = LighthousePoint(new Vector2(22.91f, 35.16f));
            MoveTo(halfway);
            yield return PressDirection(Vector2.left, .53f);
            Assert.That(halfway.x - session.PlayerTransform.position.x, Is.InRange(.15f, .90f),
                "The real traveler should move to the west cheek and stay on the stair.");
            MoveTo(halfway);
            yield return PressDirection(Vector2.right, .65f);
            Assert.That(session.PlayerTransform.position.x - halfway.x, Is.InRange(.15f, 1.56f),
                "The real traveler should move to the east cheek and stay on the stair.");
        }

        [UnityTest]
        public IEnumerator TheWestCloisterStairLeadsToTheSealSocketAndKeepsBothWallReturnsSolid()
        {
            var west = new Vector2(28.2f, 35.53f);
            var threshold = new Vector2(33f, 34.5f);
            var socket = new Vector2(39.2f, 33.65f);
            var stairCenter = new Vector2(31.62f, 34.80f);
            var southLanding = new Vector2(36.60f, 31.25f);
            var southRoad = new Vector2(34.90f, 27.55f);

            MoveTo(LighthousePoint(west));
            yield return WalkLocal(threshold, socket);
            var plaza = session.World.Interactions.Single(interaction => interaction.Id == Plaza);
            Assert.That(plaza.Prompt, Does.Contain("放入森印"));
            yield return TapNearby(Plaza);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(plaza.Prompt, Does.Contain("放入潮印"));
            Assert.That(session.World.IsFieldOpen(Gate), Is.False);

            yield return WalkLocal(threshold, west, stairCenter);
            var collisions = stage.transform.parent.Find("Collision");
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var side in new[] { "north", "south" })
            {
                bool north = side == "north";
                var wall = collisions.Find("Foundation-West resonance stair " + side + " cheek");
                Assert.That(wall, Is.Not.Null, side + " stair wall is missing.");
                var collider = wall.GetComponent<BoxCollider2D>();
                Assert.That(collider.isTrigger, Is.False);
                yield return PressDirection(north ? Vector2.up : Vector2.down, .35f);
                Assert.That(feet.IsTouching(collider), Is.True, "The traveler's feet should meet the " + side + " wall.");
                float travel = session.PlayerTransform.GetComponent<Rigidbody2D>().position.y - LighthousePoint(stairCenter).y;
                Assert.That(north ? travel : -travel, Is.InRange(.30f, .88f),
                    "The traveler should reach the wall without passing through it.");
                yield return WalkLocal(stairCenter);
            }
            yield return WalkLocal(threshold, socket, southLanding, southRoad, southLanding, socket);
        }

        [UnityTest]
        public IEnumerator TheWestRelayAcceptsOneCrystalWithoutOpeningTheGateAndItsMessageReachesTheReply()
        {
            const string inscription = "M04_FORECOURT";
            const string cache = "M04_WEST_CLOISTER_CACHE";
            var relayFoot = new Vector2(23.45f, 37.3f);
            var recordFoot = new Vector2(20f, 38.15f);
            Assert.That(stage.transform.Find("Restored west cloister relay").gameObject.activeSelf, Is.False);
            MoveTo(LighthousePoint(new Vector2(19.1f, 27.72f)));
            yield return WalkLocal(new Vector2(21.5f, 28.3f), new Vector2(22.1f, 32.15f),
                new Vector2(22.9f, 35.1f), relayFoot);
            yield return TapNearby(WestRelay);
            Assert.That(session.DialogueText, Does.Contain("铭文"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(WestRelayFlag));
            yield return OpeningTestDriver.FinishDialogue(session);

            yield return WalkLocal(recordFoot);
            yield return TapNearby(inscription);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain(inscription));
            yield return WalkLocal(relayFoot);
            yield return TapNearby(WestRelay);
            Assert.That(session.DialogueText, Does.Contain("晶尘"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(WestRelayFlag));
            yield return OpeningTestDriver.FinishDialogue(session);

            yield return WalkLocal(new Vector2(18.5f, 37.3f), new Vector2(14.4f, 37.3f));
            yield return TapNearby(cache);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(3));
            yield return OpeningTestDriver.FinishDialogue(session);
            yield return WalkLocal(new Vector2(18.5f, 37.3f), relayFoot);
            yield return TapNearby(WestRelay);
            Assert.That(session.DialogueText, Does.Contain("三次").And.Contain("暂缓通行"));
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(2));
            Assert.That(session.Progress.storyFlags.Count(id => id == WestRelayFlag), Is.EqualTo(1));
            Assert.That(stage.transform.Find("Restored west cloister relay").gameObject.activeSelf, Is.True);
            Assert.That(stage.BeaconRelit || session.World.IsFieldOpen(Gate) || session.World.IsFieldOpen(Return), Is.False);
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);
            yield return OpeningTestDriver.FinishDialogue(session);

            yield return Restart();
            Assert.That(stage.transform.Find("Restored west cloister relay").gameObject.activeSelf, Is.True);
            Assert.That(session.Progress.openedChestIds, Does.Contain(cache));
            yield return TapNearby(WestRelay);
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(2));
            Assert.That(session.Progress.storyFlags.Count(id => id == WestRelayFlag), Is.EqualTo(1));

            // Stage the completed chapter to exercise the companion journal in the actual hut.
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Progress.chapterCompleted = true;
            Assert.That(session.ChangeRoom("camp-0", false), Is.True);
            yield return TapWorld("M00_TRAVELER_HUT");
            yield return TapWorld("M00_HUT_JOURNAL");
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("西廊").And.Contain("三次呼叫"));
            yield return OpeningTestDriver.FinishDialogue(session);
            Assert.That(session.Progress.storyFlags, Does.Contain("chapter:reply-sent"));
        }

        private static void CheckSealInlays(Transform circuit, int inserted)
        {
            var renderers = circuit.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.That(renderers, Has.Length.EqualTo(8), "Each part of the seal mechanism must have its own artwork.");
            var layers = renderers.ToDictionary(renderer => renderer.sprite.name);
            CheckGroup(new Rect(35.40f, 33.86f, 9.20f, 7.74f), ("InlayBase", true),
                ("InlayForest", inserted >= 1), ("InlayTide", inserted >= 2), ("InlayCrystal", inserted >= 3));
            CheckGroup(new Rect(37.94f, 35.38f, 2.78f, 7.54f), ("GateFloorBase", true), ("GateFloorLit", inserted == 3));
            CheckGroup(new Rect(39.68f, 42.84f, .64f, 5.59f), ("GateStairsBase", true), ("GateStairsLit", inserted == 3));

            void CheckGroup(Rect footprint, params (string key, bool visible)[] group)
            {
                var foundation = layers["LighthouseSeal" + group[0].key + "V1"];
                foreach (var (key, visible) in group)
                {
                    string asset = "LighthouseSeal" + key + "V1";
                    var layer = layers[asset];
                    Assert.That(layer.sprite, Is.EqualTo(Resources.Load<Sprite>("Art/MapDesignAdditions/" + asset)), asset);
                    Assert.That(layer.enabled && layer.gameObject.activeInHierarchy, Is.EqualTo(visible), asset);
                    var texture = layer.sprite.texture;
                    Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(texture.graphicsFormat),
                        Is.True, asset + " must retain its transparent background.");
                    Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point), asset);
                    Assert.That(layer.sprite.rect, Is.EqualTo(foundation.sprite.rect), asset + " must share the base canvas.");
                    Assert.That(layer.sprite.pivot, Is.EqualTo(foundation.sprite.pivot), asset);
                    if (layer != foundation)
                        Assert.That(layer.sortingOrder, Is.GreaterThan(foundation.sortingOrder), asset);
                    if (!visible) continue;
                    Assert.That(Vector2.Distance(layer.bounds.center, LighthousePoint(footprint.center)), Is.LessThan(.01f), asset);
                    Assert.That(Vector2.Distance(layer.bounds.size, footprint.size), Is.LessThan(.01f), asset);
                }
            }
        }

        private IEnumerator PressNorth() => PressDirection(Vector2.up, 1.3f);

        private IEnumerator PressDirection(Vector2 direction, float duration)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool enabled = motor.enabled;
            motor.enabled = false;
            try
            {
                int steps = Mathf.CeilToInt(duration / Time.fixedDeltaTime);
                for (int i = 0; i < steps; i++)
                {
                    body.linearVelocity = direction * 4.2f;
                    yield return new WaitForFixedUpdate();
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = enabled; }
        }

        private IEnumerator WalkLocal(params Vector2[] localPoints)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            bool enabled = motor.enabled;
            motor.enabled = false;
            try
            {
                foreach (var point in localPoints)
                {
                    Vector2 target = LighthousePoint(point);
                    var origin = LighthousePoint(Vector2.zero);
                    Vector2 start = body.position;
                    int steps = Mathf.CeilToInt(Vector2.Distance(start, target) / (4.2f * Time.fixedDeltaTime)) + 35;
                    for (int step = 0; step < steps && Vector2.Distance(body.position, target) > .06f; step++)
                    {
                        Vector2 delta = target - body.position;
                        body.linearVelocity = delta.normalized * Mathf.Min(4.2f, delta.magnitude / Time.fixedDeltaTime);
                        yield return new WaitForFixedUpdate();
                        Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
                    }
                    body.linearVelocity = Vector2.zero;
                    Assert.That(Vector2.Distance(body.position, target), Is.LessThan(.11f),
                        "Traveler stopped on the route from " + (start - origin) + " to " + point + " at " + (body.position - origin));
                }
            }
            finally { body.linearVelocity = Vector2.zero; motor.enabled = enabled; }
        }

        private static Vector2 LighthousePoint(Vector2 local) => DesignPackCatalog.GetMap("M04").Origin + local;

        private IEnumerator TapNearby(string id)
        {
            yield return new WaitForSecondsRealtime(.25f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            var target = session.World.Interactions.Single(interaction => interaction.Id == id);
            Assert.That(sensor.Current, Is.EqualTo(target), "Could not reach " + id + " through the normal sensor after walking.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
        }

        private IEnumerator WaitForOpen()
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (stage.IsGateOpening && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(session.World.IsFieldOpen(Gate), Is.True);
        }

        private IEnumerator InsertRemainingSeals(int count)
        {
            for (int placed = 0; placed < count; placed++)
            {
                yield return TapWorld(Plaza);
                yield return OpeningTestDriver.FinishDialogue(session);
            }
        }

        private void FinishCombat()
        {
            for (int turn = 0; turn < 80 && session.Battle.Outcome == BattleOutcome.Ongoing; turn++) session.Act(BattleAction.Attack);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory));
        }

        private bool IsSolid(Vector2 local)
        {
            Vector2 point = DesignPackCatalog.GetMap("M04").Origin + local;
            return Physics2D.OverlapCircleAll(point, .19f).Any(collider => !collider.isTrigger && collider.transform.IsChildOf(stage.transform.parent));
        }

        private IEnumerator TapWorld(string id)
        {
            var target = session.World.Interactions.Single(interaction => interaction.Id == id);
            Assert.That(target.CanInteract, Is.True);
            MoveTo((Vector2)target.transform.position + Vector2.down * .8f);
            yield return new WaitForSecondsRealtime(.22f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.EqualTo(target), "Could not reach " + id + " through the normal sensor.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
        }

        private void MoveTo(Vector2 point)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = point;
            session.PlayerTransform.position = point;
            Physics2D.SyncTransforms();
        }

        private IEnumerator CreateSession()
        {
            root = new GameObject("Isolated lighthouse chapter");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = directory;
            yield return null;
            stage = root.GetComponentInChildren<DesignPackLighthouseScene>();
        }

        private IEnumerator Restart()
        {
            RemoveSession();
            yield return null;
            yield return CreateSession();
            session.ContinueJourney();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        private void RemoveSession()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!cameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
        }
    }
}

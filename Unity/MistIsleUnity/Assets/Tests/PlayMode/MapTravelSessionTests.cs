using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Runtime;
using MistIsle.World;
using MistIsle.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class MapTravelSessionTests
    {
        private GameObject root;
        private GameSession session;
        private string saveDirectory;
        private string temporaryLeaf;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            temporaryLeaf = "MistIsle-MapTravel-" + Guid.NewGuid().ToString("N");
            saveDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), temporaryLeaf));
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { cameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { listeners.Add(listener, listener.enabled); listener.enabled = false; }
            yield return CreateSession();
            var data = new WorldSaveData { selectedStarterSpeciesId = "moss-lumi", openingStage = (int)OpeningStage.Complete, captureTutorialCompleted = true };
            var companion = new CreatureInstance(session.Catalog["moss-lumi"], 3, true);
            data.roster.Add(companion); data.deployedIds.Add(companion.instanceId);
            Assert.That(session.Saves.Save(data, out var reason), Is.True, reason);
            session.ContinueJourney();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
        }

        private IEnumerator CreateSession()
        {
            root = new GameObject("Isolated map travel session");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(saveDirectory, "chapter-01.json")));
        }

        private void MovePlayer(Vector2 point)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero; body.position = point;
            session.PlayerTransform.position = point;
            Physics2D.SyncTransforms();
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

        private Vector2 Local(string room, float x, float y) => DesignPackCatalog.GetMap(room).Origin + new Vector2(x, y);

        private void Travel(string target)
        {
            string source = session.Progress.roomId;
            var exit = session.World.Interactions.Single(value => value.Kind == "exit" && value.Id == target
                && session.World.GetRoomId(value.transform.position) == source);
            exit.Interact();
            Assert.That(session.Progress.roomId, Is.EqualTo(target));
        }

        private void AssertAt(Vector2 point)
            => Assert.That(Vector2.Distance(session.PlayerTransform.position, point), Is.LessThan(.01f));

        [UnityTest]
        public IEnumerator ExplorationKeepsTheTravelersScaleNearLandmarksAndInLargerMaps()
        {
            var follow = Object.FindObjectsByType<CoastalCamera>(FindObjectsSortMode.None)
                .Single(value => value.Target == session.PlayerTransform);
            var view = follow.GetComponent<Camera>();
            const float normalSize = 5.6f;
            float travelerHeight = ActorVisualSizing.HumanVisibleHeight / (2f * normalSize);

            void Check(Vector2 position, bool sceneryInView)
            {
                MovePlayer(position);
                follow.Snap();
                Assert.That(view.orthographicSize, Is.EqualTo(normalSize).Within(.001f), session.Progress.roomId + " " + position);
                Vector3 feet = view.WorldToViewportPoint(position);
                Vector3 head = view.WorldToViewportPoint(position + Vector2.up * ActorVisualSizing.HumanVisibleHeight);
                Assert.That(head.y - feet.y, Is.EqualTo(travelerHeight).Within(.001f));
                Assert.That(view.transform.position.x, Is.EqualTo(position.x).Within(.001f));
                float lead = view.transform.position.y - position.y;
                if (sceneryInView) Assert.That(lead, Is.InRange(.1f, 1.46f));
                else Assert.That(lead, Is.EqualTo(0f).Within(.001f));
            }

            Check(Local("camp-0", 21.5f, 19f), false);
            Check(Local("camp-0", 34.5f, 25f), true);
            Assert.That(session.ChangeRoom("tidal-0", false), Is.True);
            Check(Local("tidal-0", 65f, 29f), false);
            Check(Local("tidal-0", 91f, 36.25f), true);
            Vector2 warden = session.World.GetActor("tidal-warden").position;
            Check(warden + Vector2.down * 2.4f, true);
            Check(Local("tidal-0", 56f, 75.2f), true);

            foreach (string guardian in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" })
                session.Progress.seals.RecordGuardianVictory(guardian);
            Assert.That(session.ChangeRoom("lighthouse-0", false), Is.True);
            var midway = session.World.Interactions.Single(target => target.Kind == "waypoint" && target.Id == "midway");
            Check(Local("lighthouse-0", 24.5f, 32.12f), false);
            yield return null;
            Assert.That(session.PlayerTransform.GetComponent<PlayerInteractionSensor>().Current, Is.Not.SameAs(midway),
                "The former site should not offer the relocated waypoint.");
            Check((Vector2)midway.transform.position + Vector2.down * 1.23f, true);
            Vector2 summit = Local("lighthouse-0", 40f, 63.5f);
            Check(summit, true);

            // Deliberately authored panoramas can still pan and zoom independently of ordinary exploration.
            Vector2 panorama = Local("lighthouse-0", 40f, 65.90f);
            follow.FocusPoint = panorama;
            follow.FocusSize = 10.65f;
            follow.Snap();
            Assert.That(view.orthographicSize, Is.EqualTo(10.65f).Within(.001f));
            Assert.That(Vector2.Distance(view.transform.position, panorama), Is.LessThan(.001f));
            follow.FocusSize = null;
            follow.Snap();
            Assert.That(view.orthographicSize, Is.EqualTo(normalSize).Within(.001f));

            follow.FocusSize = 10.65f;
            follow.Snap();
            follow.ClearFocus();
            Assert.That(view.orthographicSize, Is.EqualTo(normalSize).Within(.001f));
            Assert.That(Vector2.Distance(view.transform.position, panorama), Is.LessThan(.001f),
                "Returning from a scene restores exploration scale immediately and lets the position ease back.");
            yield return null;
            Check(summit, true);

            follow.FocusPoint = panorama;
            follow.FocusSize = 10.65f;
            follow.Snap();
            Assert.That(session.ChangeRoom("tidal-0", false), Is.True);
            Assert.That(follow.FocusPoint, Is.Null);
            Assert.That(follow.FocusSize, Is.Null);
            Assert.That(view.orthographicSize, Is.EqualTo(normalSize).Within(.001f));
            Vector3 arrival = view.WorldToViewportPoint(session.PlayerTransform.position);
            Assert.That(arrival.x, Is.InRange(0f, 1f));
            Assert.That(arrival.y, Is.InRange(0f, 1f));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DestroySession(); yield return null;
            foreach (var pair in cameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in listeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            cameras.Clear(); listeners.Clear();
            if (!Directory.Exists(saveDirectory)) yield break;
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!string.Equals(saveDirectory, Path.Combine(allowed, temporaryLeaf), StringComparison.OrdinalIgnoreCase)
                || !saveDirectory.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to remove an unverified map-travel test directory.");
            Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator GuardianIntroductionsKeepTheCrownAndTravelerClearOfDialogueAndRestoreExploration()
        {
            Assert.That(session.ChangeRoom("tidal-0", false), Is.True);
            session.Progress.completedFieldIds.Add("M03_CONDUIT");
            Assert.That(session.World.OpenField("M03_CONDUIT"), Is.True);
            yield return ReadChallenge("crystal-warden", BattleKind.Guardian);
            yield return Restart();
            var camera = Camera.main;
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.IsGuardianIntroduction, Is.False);
            Assert.That(camera.GetComponent<CoastalCamera>().FocusPoint, Is.Null);
            Assert.That(camera.orthographicSize, Is.EqualTo(5.6f).Within(.001f));
            session.Say("旅人", "继续走吧。");
            Assert.That(session.IsGuardianIntroduction, Is.False);
            Assert.That(camera.GetComponent<CoastalCamera>().FocusSize, Is.Null);
            yield return OpeningTestDriver.FinishDialogue(session);

            foreach (string id in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" })
                session.Progress.seals.RecordGuardianVictory(id);
            Assert.That(session.ChangeRoom("lighthouse-0", false), Is.True);
            session.Progress.completedFieldIds.Add("M04_THREE_SEAL_GATE");
            Assert.That(session.World.OpenField("M04_THREE_SEAL_GATE"), Is.True);
            session.RefreshDesignWorldConsequences();
            yield return ReadChallenge("lighthouse-warden", BattleKind.Guardian);
            session.Progress.seals.RecordGuardianVictory("lighthouse-warden");
            session.Save(false);
            yield return Restart();
            yield return ReadChallenge("final-boss", BattleKind.FinalBoss);

            IEnumerator ReadChallenge(string id, BattleKind kind)
            {
                var view = Camera.main;
                var follow = view.GetComponent<CoastalCamera>();
                var interaction = session.World.Interactions.Single(item => item.Id == id);
                var subject = session.World.GetActor(id).GetComponentInChildren<SpriteRenderer>();
                var traveler = session.PlayerTransform.GetComponentInChildren<SpriteRenderer>();
                MovePlayer((Vector2)interaction.transform.position + Vector2.down * .8f);
                follow.Snap();
                yield return new WaitForSecondsRealtime(.24f);
                var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
                Assert.That(sensor.Current, Is.SameAs(interaction));
                Assert.That(sensor.TryInteractCurrent(), Is.True);
                Assert.That(session.DialoguePageCount, Is.EqualTo(4));
                for (int page = 0; page < 4; page++)
                {
                    Assert.That(session.IsGuardianIntroduction, Is.True);
                    Assert.That(session.DialoguePageIndex, Is.EqualTo(page));
                    Assert.That(subject.forceRenderingOff, Is.False);
                    Assert.That(subject.color.a, Is.GreaterThan(.95f));
                    AssertFramed(view, subject);
                    AssertFramed(view, traveler);
                    float height = view.WorldToViewportPoint(subject.bounds.max).y - view.WorldToViewportPoint(subject.bounds.min).y;
                    Assert.That(height, Is.GreaterThan(.34f), id + " must retain its presence on the world stage.");
                    if (id == "crystal-warden" && page == 1)
                    {
                        view.aspect = .82f;
                        yield return null;
                        AssertFramed(view, subject);
                        AssertFramed(view, traveler);
                        view.ResetAspect();
                        follow.Snap();
                        session.Save(false);
                    }
                    yield return new WaitForSecondsRealtime(.18f);
                    session.AdvanceDialogue();
                }
                Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
                Assert.That(session.Battle.Kind, Is.EqualTo(kind));
                Assert.That(subject.forceRenderingOff, Is.True);
                Assert.That(session.IsGuardianIntroduction, Is.False);
                Assert.That(follow.FocusSize, Is.Null);
                Assert.That(view.orthographicSize, Is.EqualTo(5.6f).Within(.001f));
            }

            void AssertFramed(Camera view, SpriteRenderer actor)
            {
                Vector3 lower = view.WorldToViewportPoint(actor.bounds.min);
                Vector3 upper = view.WorldToViewportPoint(actor.bounds.max);
                Assert.That(lower.x, Is.GreaterThan(.24f), actor.name + " overlaps the speaker portrait.");
                Assert.That(lower.y, Is.GreaterThan(.37f), actor.name + " overlaps the dialogue box.");
                Assert.That(upper.x, Is.LessThan(.97f));
                Assert.That(upper.y, Is.LessThan(.96f), actor.name + " is cropped at the crown.");
            }
        }

        [UnityTest]
        public IEnumerator NativeRestingWallContactSurvivesRestartButActualPenetrationDoesNot()
        {
            // Captured from the Windows player after walking north into the hut wall.
            var resting = new Vector2(28.260875701904298f, 36.70500946044922f);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var bounds = session.World.GetBounds("camp-0");
            Assert.That(PlayerFootprintSafety.IsClear(feet, resting, bounds), Is.True,
                "A normal solver resting contact must be legal even when the live player is elsewhere.");
            MovePlayer(resting); session.Save();
            yield return Restart();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, resting), Is.LessThan(.001f));

            var penetrating = resting + Vector2.up * .03f;
            Assert.That(PlayerFootprintSafety.IsClear(feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>(), penetrating, bounds), Is.False);
            MovePlayer(penetrating); session.Save();
            yield return Restart();
            AssertAt(session.World.GetSpawn("camp-0"));
            Assert.That(session.Progress.selectedStarterSpeciesId, Is.EqualTo("moss-lumi"));
        }

        [UnityTest]
        public IEnumerator ContinueRetainsALegalWallAdjacentFootPosition()
        {
            var wall = new GameObject("Authored low wall", typeof(BoxCollider2D));
            wall.transform.SetParent(root.transform, false);
            wall.transform.position = new Vector2(34f, 16f);
            wall.GetComponent<BoxCollider2D>().size = new Vector2(4f, .5f);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var point in new[] { new Vector2(34f, 16.28f), new Vector2(34f, 15.38f),
                new Vector2(31.71f, 16.05f), new Vector2(36.29f, 16.05f) })
            {
                MovePlayer(point);
                Assert.That(Physics2D.OverlapCapsuleAll(point + feet.offset, feet.size, feet.direction, 0f)
                    .Any(shape => !shape.isTrigger && !shape.transform.IsChildOf(session.PlayerTransform)), Is.False,
                    "The real player capsule must be clear before saving the wall-adjacent position.");
                Assert.That(Physics2D.OverlapCircleAll(point + feet.offset, .3f), Does.Contain(wall.GetComponent<BoxCollider2D>()),
                    "This setup must reproduce the former oversized-circle rejection.");
                session.Save(false);
                MovePlayer(session.World.GetSpawn("camp-0"));
                session.ContinueJourney();
                yield return null;
                AssertAt(point);
            }
        }

        [UnityTest]
        public IEnumerator CampEastGateRestoresTheSavedApronAndBothReturnsAndOnlyFadesItsNearPostDuringExploration()
        {
            const string camp = "camp-0", coast = "coast-0";
            var outgoing = DesignPackCatalog.GetExit(camp, coast);
            var incoming = DesignPackCatalog.GetExit(coast, camp);
            var savedApron = Local(camp, 60.916f, 24.204f);
            // The .84 save records the boundary contact; arrival puts the capsule clear of the trigger.
            var recordedDeparture = Local(camp, 61.808f, 24.151934f);
            var rememberedReturn = Local(camp, 61.64f, 24.151934f);

            IEnumerator UsePairedExit(string target)
            {
                var door = session.World.Interactions.Single(value => value.Kind == "exit" && value.Id == target
                    && session.World.GetRoomId(value.transform.position) == session.Progress.roomId);
                var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(sensor.Current, Is.SameAs(door));
                Assert.That(sensor.TryInteractCurrent(), Is.True);
                Assert.That(session.Progress.roomId, Is.EqualTo(target));
            }

            MovePlayer(savedApron);
            session.Save(false);
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo(camp));
            AssertAt(savedApron);
            var threshold = root.GetComponentsInChildren<Transform>().Single(value => value.name == "Camp east trail threshold");
            var near = threshold.Find("East gate near post").GetComponent<SpriteRenderer>();
            var far = threshold.Find("East gate far post").GetComponent<SpriteRenderer>();
            var beam = threshold.Find("East gate blue banner beam").GetComponent<SpriteRenderer>();
            MovePlayer(Local(camp, 58.27f, 24.20f));
            yield return null;
            Assert.That(near.color.a, Is.EqualTo(.30f).Within(.01f));
            Assert.That(far.color.a, Is.EqualTo(1f));
            Assert.That(beam.color.a, Is.EqualTo(1f));
            session.OpenParty();
            yield return null;
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Party));
            Assert.That(near.color.a, Is.EqualTo(1f));
            session.ReturnFromParty();
            yield return null;
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(near.color.a, Is.EqualTo(.30f).Within(.01f));

            // Enter the coast without recording a camp departure, as on a save with no return memory.
            Assert.That(session.ChangeRoom(coast, false), Is.True);
            MovePlayer(outgoing.Spawn);
            yield return null;
            Assert.That(near.color.a, Is.EqualTo(1f));
            Assert.That(session.Progress.mapReturnPoints.Any(value => value.roomId == camp), Is.False);
            yield return UsePairedExit(camp);
            AssertAt(incoming.Spawn);

            yield return new WaitForSecondsRealtime(.8f);
            var motor = session.PlayerTransform.GetComponent<TopDownPlayerMotor>();
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            const float walkSpeed = 4.2f;
            const int stridesToRecordedContact = 12;
            MovePlayer(recordedDeparture - Vector2.right * (stridesToRecordedContact * walkSpeed * Time.fixedDeltaTime));
            motor.enabled = false;
            try
            {
                for (int step = 0; step < stridesToRecordedContact + 2 && session.Progress.roomId == camp; step++)
                {
                    body.linearVelocity = Vector2.right * walkSpeed;
                    yield return new WaitForFixedUpdate();
                }
            }
            finally
            {
                body.linearVelocity = Vector2.zero;
                motor.enabled = true;
            }
            Assert.That(session.Progress.roomId, Is.EqualTo(coast), "The east boundary should record the real leaving foot.");
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo(coast));
            var memory = session.Progress.mapReturnPoints.Single(value => value.roomId == camp && value.sourceExitId == outgoing.SourceExitId);
            Assert.That(Vector2.Distance(new Vector2(memory.localX, memory.localY), recordedDeparture - session.World.GetBounds(camp).min),
                Is.LessThan(.01f));
            yield return UsePairedExit(camp);
            AssertAt(rememberedReturn);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(incoming.Facing));
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(session.Progress.roomId, Is.EqualTo(camp));
            AssertAt(rememberedReturn);
        }

        [UnityTest]
        public IEnumerator SeparateHubExitsReturnToTheirOwnLeavingPositionsAndKeepInwardFacing()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            Vector2 north = Local("coast-0", 40.5f, 52.8f);
            MovePlayer(north); Travel("glowglade-0");
            AssertAt(DesignPackCatalog.GetExit("coast-0", "glowglade-0").Spawn);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(Vector2.up));
            MovePlayer(Local("glowglade-0", 46.6f, 3.3f)); Travel("coast-0");
            AssertAt(north);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(Vector2.down));

            Vector2 east = Local("coast-0", 76.4f, 30.2f);
            MovePlayer(east); Travel("tidal-0");
            AssertAt(DesignPackCatalog.GetExit("coast-0", "tidal-0").Spawn);
            Travel("coast-0"); AssertAt(east);
            Assert.That(session.PlayerTransform.GetComponent<TopDownPlayerMotor>().Facing, Is.EqualTo(Vector2.left));
            var points = session.Progress.mapReturnPoints.Where(point => point.roomId == "coast-0").ToArray();
            Assert.That(points.Length, Is.EqualTo(2));
            Assert.That(points.Select(point => point.sourceExitId), Is.EquivalentTo(new[] { "NORTH_01", "EAST_01" }));
            MovePlayer(north); Travel("glowglade-0");
            AssertAt(Local("glowglade-0", 46.6f, 3.3f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LeavingPositionSurvivesARealSaveAndDestroyedSession()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            Vector2 north = Local("coast-0", 39.4f, 52.7f);
            MovePlayer(north); Travel("glowglade-0");
            yield return Restart();
            Assert.That(session.Progress.roomId, Is.EqualTo("glowglade-0"));
            Assert.That(session.Progress.mapReturnPoints.Single().sourceExitId, Is.EqualTo("NORTH_01"));
            MovePlayer(Local("glowglade-0", 47f, 3.4f)); Travel("coast-0");
            AssertAt(north);
        }

        [UnityTest]
        public IEnumerator ALeavingFootprintInsideTheExitReturnsInwardWithoutAutomaticBounce()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            MovePlayer(Local("coast-0", 40f, 54.1f)); Travel("glowglade-0");
            Travel("coast-0");
            var incoming = DesignPackCatalog.GetExit("glowglade-0", "coast-0");
            var exit = DesignPackCatalog.GetExit("coast-0", "glowglade-0");
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.BoundsAt(feet, session.PlayerTransform.position).Overlaps(exit.TriggerRect), Is.False);
            Assert.That(session.PlayerTransform.position.y, Is.GreaterThan(incoming.Spawn.y), "The valid exit-adjacent return should be minimally adjusted, not reset.");
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"), "A remembered exit position immediately sent the traveler back into the forest.");
        }

        [UnityTest]
        public IEnumerator ABlockedOrInvalidMemoryFallsBackToTheCorrectCanonicalEntrance()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            Vector2 north = Local("coast-0", 40f, 52.9f);
            MovePlayer(north); Travel("glowglade-0");
            var wall = new GameObject("New obstruction at former leaving point", typeof(BoxCollider2D));
            wall.transform.SetParent(root.transform, false);
            wall.transform.position = north + Vector2.up * .17f;
            wall.GetComponent<BoxCollider2D>().size = new Vector2(.6f, .6f);
            Physics2D.SyncTransforms();
            Travel("coast-0");
            AssertAt(DesignPackCatalog.GetExit("glowglade-0", "coast-0").Spawn);
            var memory = session.Progress.mapReturnPoints.Single(point => point.roomId == "coast-0");
            memory.localX = 4000f;
            MovePlayer(north - Vector2.up * 1.5f); Travel("glowglade-0");
            // Make the memory invalid after the fresh departure, rather than relying on an invalid scene teleport.
            memory.localX = float.NaN;
            Travel("coast-0");
            AssertAt(DesignPackCatalog.GetExit("glowglade-0", "coast-0").Spawn);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RejectedSealGateChangesNeitherDepartureMemoryNorPositionNorSaveFile()
        {
            Assert.That(session.ChangeRoom("tidal-0", false), Is.True);
            Vector2 point = Local("tidal-0", 56f, 77.3f);
            MovePlayer(point);
            string before = JsonUtility.ToJson(session.Progress);
            byte[] saved = File.ReadAllBytes(session.Saves.Path);
            Assert.That(session.ChangeRoom("lighthouse-0", true, "tidal-0"), Is.False);
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            AssertAt(point);
            Assert.That(JsonUtility.ToJson(session.Progress), Is.EqualTo(before));
            Assert.That(File.ReadAllBytes(session.Saves.Path), Is.EqualTo(saved));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ContinueRestoresAnOpenBridgeBeforeCheckingItsSavedFootPosition()
        {
            Assert.That(session.ChangeRoom("glowglade-0", false), Is.True);
            Assert.That(DesignPackCatalog.TryGetInteraction("M02_ROOT_BRIDGE", out var node), Is.True);
            session.Progress.completedFieldIds.Add(node.Id); session.World.OpenField(node.Id);
            Vector2 point = node.Position + new Vector2(0f, .2f);
            MovePlayer(point);
            Assert.That(PlayerFootprintSafety.IsClear(session.PlayerTransform.GetComponent<CapsuleCollider2D>(), point,
                session.World.GetBounds("glowglade-0")), Is.True);
            session.Save(false);
            session.Progress.completedFieldIds.Clear(); session.World.ResetFields(_ => false);
            MovePlayer(session.World.GetSpawn("glowglade-0"));
            session.ContinueJourney();
            Assert.That(session.World.IsFieldOpen(node.Id), Is.True);
            AssertAt(point);
            yield return null;
        }

        [UnityTest]
        public IEnumerator APositionOnAClosedBridgeIsRejectedInsteadOfPassingThroughWater()
        {
            Assert.That(session.ChangeRoom("glowglade-0", false), Is.True);
            Assert.That(DesignPackCatalog.TryGetInteraction("M02_ROOT_BRIDGE", out var node), Is.True);
            MovePlayer(node.Position); session.Save(false);
            MovePlayer(session.World.GetSpawn("glowglade-0"));
            session.ContinueJourney();
            AssertAt(session.World.GetSpawn("glowglade-0"));
            Assert.That(session.World.IsFieldOpen(node.Id), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ContinueMovesAnExitOverlappingSaveInwardAndKeepsTheMap()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            MovePlayer(Local("coast-0", 40f, 54.1f)); session.Save(false);
            MovePlayer(Local("coast-0", 3f, 28f)); session.ContinueJourney();
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.BoundsAt(feet, session.PlayerTransform.position)
                .Overlaps(DesignPackCatalog.GetExit("coast-0", "glowglade-0").TriggerRect), Is.False);
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"));
        }

        [UnityTest]
        public IEnumerator ActualBoundaryDepartureAndSensorReturnRememberTheFootPositionWithoutBounce()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            yield return new WaitForSecondsRealtime(.75f);
            MovePlayer(Local("coast-0", 40f, 54.1f));
            yield return new WaitForFixedUpdate(); yield return null;
            Assert.That(session.Progress.roomId, Is.EqualTo("glowglade-0"), "The real exit trigger did not travel into the forest.");
            var memory = session.Progress.mapReturnPoints.Single(value => value.roomId == "coast-0");
            Assert.That(memory.localY, Is.EqualTo(54.1f).Within(.01f));
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            var exit = session.World.Interactions.Single(value => value.Kind == "exit" && value.Id == "coast-0"
                && session.World.GetRoomId(value.transform.position) == "glowglade-0");
            Assert.That(sensor.Current, Is.SameAs(exit), "The canonical forest arrival must allow the real return interaction.");
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"));
            Assert.That(PlayerFootprintSafety.BoundsAt(session.PlayerTransform.GetComponent<CapsuleCollider2D>(), session.PlayerTransform.position)
                .Overlaps(DesignPackCatalog.GetExit("coast-0", "glowglade-0").TriggerRect), Is.False);
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"));
        }

        [UnityTest]
        public IEnumerator FiveWaypointsRegisterFromTheirRealTriggersAndTravelToClearApproaches()
        {
            // Visiting a region before this feature shipped must not silently register its beacon.
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            MovePlayer(Local("coast-0", 40.5f, 52.8f));
            Travel("glowglade-0");
            string returnMemory = JsonUtility.ToJson(session.Progress.mapReturnPoints.Single());
            session.SetPanel(GamePanel.WorldMap);
            Assert.That(session.TravelToWaypoint("east-bridge"), Is.False);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.WorldMap));
            session.SetPanel(GamePanel.Explore);

            foreach (string guardian in new[] { "glowglade-warden", "tidal-warden", "crystal-warden" })
                session.Progress.seals.RecordGuardianVictory(guardian);
            (string room, string id, float x, float y)[] sites =
            {
                ("camp-0", "campfire", 34.5f, 25f), ("coast-0", "east-bridge", 46f, 27.22f),
                ("glowglade-0", "ancient-grove", 42.2f, 35.2f), ("tidal-0", "ruins-court", 20.6f, 37.55f),
                ("lighthouse-0", "midway", 14.95f, 31.77f)
            };
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            foreach (var site in sites)
            {
                Assert.That(session.ChangeRoom(site.room, false), Is.True);
                Vector2 approach = Local(site.room, site.x, site.y);
                var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
                Assert.That(PlayerFootprintSafety.IsClear(feet, approach, session.World.GetBounds(site.room)), Is.True, site.id);
                MovePlayer(approach);
                yield return new WaitForSecondsRealtime(.25f);
                var waypoint = session.World.Interactions.Single(target => target.Kind == "waypoint" && target.Id == site.id);
                Assert.That(sensor.Current, Is.SameAs(waypoint), site.id);
                Assert.That(sensor.TryInteractCurrent(), Is.True);
                Assert.That(session.IsWaypointUnlocked(site.id), Is.True, site.id);
                Assert.That(waypoint.InteractionPrompt, Is.EqualTo("打开航图"));
            }

            yield return Restart();
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False);
            foreach (var site in sites)
            {
                Assert.That(session.IsWaypointUnlocked(site.id), Is.True, site.id);
                session.SetPanel(GamePanel.WorldMap);
                Assert.That(session.TravelToWaypoint(site.id), Is.True, site.id);
                Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
                Assert.That(session.Progress.roomId, Is.EqualTo(site.room));
                AssertAt(Local(site.room, site.x, site.y));
                Assert.That(JsonUtility.ToJson(session.Progress.mapReturnPoints.Single()), Is.EqualTo(returnMemory));
            }
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False);
        }

        [UnityTest]
        public IEnumerator EarlyLessonAndMissingSealsPreventWaypointShortcuts()
        {
            var camp = session.World.Interactions.Single(target => target.Kind == "waypoint" && target.Id == "campfire");
            MovePlayer(Local("camp-0", 34.5f, 25f));
            session.Progress.openingStage = (int)OpeningStage.ReportWatcher;
            camp.Interact();
            Assert.That(session.IsWaypointUnlocked("campfire"), Is.False);
            Assert.That(session.Toast, Does.Contain("Watcher"));

            session.Progress.storyFlags.Add("waypoint:campfire");
            session.SetPanel(GamePanel.WorldMap);
            Assert.That(session.TravelToWaypoint("campfire"), Is.False);
            session.Progress.openingStage = (int)OpeningStage.Complete;
            session.Progress.visitedMapIds.Add("lighthouse-0");
            session.Progress.storyFlags.Add("waypoint:midway");
            Assert.That(session.TravelToWaypoint("midway"), Is.False);
            Assert.That(session.TravelToWaypoint("unknown"), Is.False);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.WorldMap));
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ABlockedWaypointArrivalKeepsTheCurrentRoomAndCanBeRetried()
        {
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            session.Progress.storyFlags.Add("waypoint:campfire");
            Vector2 before = session.PlayerTransform.position;
            var obstruction = new GameObject("Temporary blocker at beacon arrival", typeof(BoxCollider2D));
            obstruction.transform.SetParent(root.transform);
            obstruction.transform.position = Local("camp-0", 34.5f, 24.8f);
            var shape = obstruction.GetComponent<BoxCollider2D>();
            shape.size = Vector2.one;
            Physics2D.SyncTransforms();

            session.SetPanel(GamePanel.WorldMap);
            Assert.That(session.TravelToWaypoint("campfire"), Is.False);
            Assert.That(session.Toast, Does.Contain("暂时被阻挡"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.WorldMap));
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"));
            AssertAt(before);

            shape.enabled = false;
            Physics2D.SyncTransforms();
            Assert.That(session.TravelToWaypoint("campfire"), Is.True);
            AssertAt(Local("camp-0", 34.5f, 25f));
            yield return null;
        }
    }
}

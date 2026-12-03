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
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class DesignWorldSessionTests
    {
        private GameObject root;
        private GameSession session;
        private string temporaryDirectory;
        private string temporaryLeaf;
        private readonly Dictionary<Camera, bool> previousCameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> previousListeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            temporaryLeaf = "MistIsle-DesignWorldSession-" + Guid.NewGuid().ToString("N");
            temporaryDirectory = Path.GetFullPath(Path.Combine(Path.GetTempPath(), temporaryLeaf));
            previousCameras.Clear(); previousListeners.Clear();
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { previousCameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { previousListeners.Add(listener, listener.enabled); listener.enabled = false; }
            yield return CreateSession();
        }

        private IEnumerator CreateSession()
        {
            root = new GameObject("IsolatedDesignWorldSession");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = temporaryDirectory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(temporaryDirectory, "chapter-01.json")),
                "The fixture must never use the player's persistent save directory.");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Title));
            Assert.That(root.transform.Find("DesignPackWorld"), Is.Not.Null, "GameSession did not build the supplied design maps.");
        }

        private void DestroySession()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!previousCameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
        }

        private IEnumerator RestartFromDisk()
        {
            DestroySession();
            yield return null;
            yield return CreateSession();
            session.ContinueJourney();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DestroySession();
            yield return null;
            foreach (var pair in previousCameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in previousListeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            if (!Directory.Exists(temporaryDirectory)) yield break;
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(temporaryDirectory);
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(Path.GetFileName(full), temporaryLeaf, StringComparison.Ordinal)
                || !string.Equals(full, Path.Combine(allowed, temporaryLeaf), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to remove an unverified design-world session directory.");
            Directory.Delete(full, true);
        }

        // Start from a real saved post-tutorial checkpoint; these tests exercise the new world loop.
        private void ResumeExploration(string starterId = "moss-lumi", string roomId = "camp-0", bool finalReady = false,
            OpeningStage openingStage = OpeningStage.Complete)
        {
            var data = new WorldSaveData {
                selectedStarterSpeciesId = starterId, openingStage = (int)openingStage,
                captureTutorialCompleted = true, roomId = roomId, hasPosition = false
            };
            var starter = new CreatureInstance(session.Catalog[starterId], 3, true);
            data.roster.Add(starter); data.deployedIds.Add(starter.instanceId);
            data.inventoryItemIds.Add(ShopCatalog.CurrencyItemId); data.inventoryCounts.Add(24);
            if (finalReady)
            {
                foreach (string id in GameCatalog.GuardianIds) data.seals.RecordGuardianVictory(id);
                data.completedFieldIds.Add("M04_THREE_SEAL_GATE");
            }
            Assert.That(session.Saves.Save(data, out var error), Is.True, error);
            session.ContinueJourney();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.OpeningPhase, Is.EqualTo(openingStage));
        }

        private WorldInteraction Target(string id) => session.World.Interactions.Single(value => value.Id == id);

        private void MovePlayer(Vector2 point)
        {
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero; body.position = point;
            session.PlayerTransform.position = point;
            Physics2D.SyncTransforms();
        }

        private IEnumerator Interact(WorldInteraction target, Vector2? offset = null)
        {
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(target.CanInteract, Is.True, target.Id);
            MovePlayer((Vector2)target.transform.position + (offset ?? Vector2.down * .8f));
            // Honour the real post-dialogue input suppression, then query the real sensor.
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(target), "The real sensor could not reach " + target.Id);
            Assert.That(sensor.TryInteractCurrent(), Is.True, target.Id);
        }

        private IEnumerator ReadDialogue()
        {
            int pages = 32;
            while (session.Panel == GamePanel.Dialogue && pages-- > 0)
            {
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            Assert.That(pages, Is.GreaterThan(0), "The dialogue did not return control or start its encounter.");
        }

        [UnityTest]
        public IEnumerator NewJourneyBeginsWithModestSupplyMoneyAndASafeDesignPackHub()
        {
            session.NewJourney();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(24));
            Assert.That(session.Party.Count, Is.Zero);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Progress.mapContentVersion, Is.EqualTo(1));
            Assert.That(session.World.Interactions.Any(value => value.Kind == "encounter"
                && session.World.GetRoomId(value.transform.position) == "camp-0"), Is.False);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var saved, out var reason), Is.True, reason);
            Assert.That(saved.inventoryItemIds.IndexOf(ShopCatalog.CurrencyItemId), Is.GreaterThanOrEqualTo(0));
            Assert.That(saved.inventoryCounts[saved.inventoryItemIds.IndexOf(ShopCatalog.CurrencyItemId)], Is.EqualTo(24));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MarketKeepsTheExactNativeCounterFootAfterReloadAndAllowsNormalTrade()
        {
            ResumeExploration();
            var counterFoot = new Vector2(13.700706f, 26.705004f);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var oldMarketSave, out var reason), Is.True, reason);
            oldMarketSave.hasPosition = true;
            oldMarketSave.playerX = counterFoot.x;
            oldMarketSave.playerY = counterFoot.y;
            Assert.That(session.Saves.Save(oldMarketSave, out reason), Is.True, reason);
            yield return RestartFromDisk();

            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, counterFoot), Is.LessThan(.01f));
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, counterFoot, session.World.GetBounds("camp-0")), Is.True);
            yield return new WaitForSecondsRealtime(.24f);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(Target("M00_SUPPLY_SHOP")));
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Shop));

            int balance = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            session.BuySupply("berry-treat");
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance - 8));
            session.ClosePanel();
            yield return RestartFromDisk();
            Assert.That(Vector2.Distance(session.PlayerTransform.position, counterFoot), Is.LessThan(.01f));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance - 8));
        }

        [UnityTest]
        public IEnumerator TheCampShopExchangesAGatheredShellForNurseryPollenAndSavesItForALegacyJourney()
        {
            ResumeExploration(openingStage: OpeningStage.None);
            session.Inventory.Add("shell");
            yield return Interact(Target("M00_GATHER_SHELL"), Vector2.up * .8f);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(2));
            int balance = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);

            session.ExchangePollenSupplies();
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero, "Exchange must be used from the actual shop.");
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Shop));
            session.ExchangePollenSupplies();
            Assert.That(session.Inventory.GetCount("shell"), Is.Zero);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance - 1));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            session.ExchangePollenSupplies();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance - 1));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));

            yield return RestartFromDisk();
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance - 1));
            Assert.That(session.Inventory.GetCount("shell"), Is.Zero);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TideKelpCareSelectsOnePartyMemberAndSavesTheirEvolution()
        {
            ResumeExploration("moatail");
            var starter = session.Party.Members.Single();
            int starterBond = starter.bond, starterExperience = starter.experience;
            var moss = new CreatureInstance(session.Catalog["moss-lumi"], 3, false) {
                experience = GrowthRules.ExperienceToNextLevel(3) - 1, bond = 12
            };
            Assert.That(session.Party.TryAdd(moss), Is.True);
            session.OpenParty();
            session.FeedTideKelp(moss.instanceId);
            Assert.That(session.Toast, Does.Contain("缺少浅湾潮藻"));
            Assert.That(moss.speciesId, Is.EqualTo("moss-lumi"));
            session.Inventory.Add(GameCatalog.TideKelpId, 2);
            session.FeedTideKelp("absent-companion");
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(2));
            session.FeedTideKelp(moss.instanceId);

            Assert.That(session.Panel, Is.EqualTo(GamePanel.Party));
            Assert.That(session.Toast, Does.Contain("进化"));
            Assert.That(session.Progress.discoveredSpeciesIds, Does.Contain("moss-lumi-evolved"));
            yield return RestartFromDisk();
            var caredFor = session.Party.Members.Single(member => member.instanceId == moss.instanceId);
            Assert.That(caredFor.speciesId, Is.EqualTo("moss-lumi-evolved"));
            Assert.That(caredFor.level, Is.EqualTo(4));
            Assert.That(caredFor.bond, Is.EqualTo(14));
            Assert.That(caredFor.experience, Is.EqualTo(GameSession.TideKelpExperience - 1));
            var unchanged = session.Party.Members.Single(member => member.instanceId == starter.instanceId);
            Assert.That(unchanged.bond, Is.EqualTo(starterBond));
            Assert.That(unchanged.experience, Is.EqualTo(starterExperience));
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TideKelpRemainsAvailableAtTheGrowthCapAndSellsAtTheCampCounter()
        {
            ResumeExploration();
            var member = session.Party.Members.Single();
            member.level = GrowthRules.LevelCap;
            member.bond = 99;
            session.Inventory.Add(GameCatalog.TideKelpId, 2);
            session.FeedTideKelp(member.instanceId);
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(2));
            session.OpenParty();
            session.FeedTideKelp(member.instanceId);
            Assert.That(session.Toast, Does.Contain("经验 +0，亲密 +1"));
            Assert.That(member.bond, Is.EqualTo(100));
            session.FeedTideKelp(member.instanceId);
            Assert.That(session.Toast, Does.Contain("成长已满"));
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.EqualTo(1));
            session.ReturnFromParty();

            yield return Interact(Target("M00_SUPPLY_SHOP"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Shop));
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            session.SellSupply(GameCatalog.TideKelpId);
            session.SellSupply(GameCatalog.TideKelpId);
            yield return RestartFromDisk();
            Assert.That(session.Inventory.GetCount(GameCatalog.TideKelpId), Is.Zero);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins + 3));
        }

        [UnityTest]
        public IEnumerator RealShopNodePurchasesSurviveDestructionAndContinuationWithTheSameBalanceAndPosition()
        {
            ResumeExploration();
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Shop));
            session.BuySupply("berry-treat");
            session.BuySupply("resonance-capsule");
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(4));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            Vector2 position = session.PlayerTransform.position;
            session.Save(false);

            yield return RestartFromDisk();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(4));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, position), Is.LessThan(.02f));
            Assert.That(session.Progress.hasPosition, Is.True);
        }

        [UnityTest]
        public IEnumerator CampPlantsShowHarvestedLeavesThroughReloadUntilTheirGatheringDeadline()
        {
            ResumeExploration();
            var sites = new[] { "berry-camp-0-0", "dew-camp-0-1" };
            foreach (var id in sites)
            {
                AssertPlant(id, true);
                yield return Interact(Target(id));
                AssertPlant(id, false);
            }
            yield return RestartFromDisk();
            foreach (var id in sites)
            {
                AssertPlant(id, false);
                session.Progress.nodeRefreshStates.Single(state => state.id == id).availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            foreach (var id in sites) AssertPlant(id, true);

            void AssertPlant(string id, bool available)
            {
                var target = Target(id);
                var objects = target.transform.parent.parent.Find("Objects");
                Assert.That(target.CanInteract, Is.EqualTo(available), id);
                Assert.That(objects.Find(id + "_Pickup").gameObject.activeInHierarchy, Is.EqualTo(available), id);
                Assert.That(objects.Find(id + "_Picked").gameObject.activeInHierarchy, Is.EqualTo(!available), id);
            }
        }

        [UnityTest]
        public IEnumerator FreeRecoveryDoesNotRefreshHarvestedResourcesButTheirSavedDeadlineDoes()
        {
            ResumeExploration();
            var resource = Target("M00_GATHER_SHELL");
            yield return Interact(resource);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));
            Assert.That(resource.CanInteract, Is.False);
            long deadline = session.Progress.nodeRefreshStates.Single(value => value.id == resource.Id).availableAtUtc;
            Assert.That(deadline, Is.GreaterThan(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            session.Party.Members[0].currentHp = 1;
            session.Recover(false);
            Assert.That(session.Party.Members[0].currentHp, Is.EqualTo(CreatureInstance.MaxHp(session.Catalog["moss-lumi"], 3)));
            Assert.That(resource.CanInteract, Is.False, "Free healing also refreshed a harvested node.");
            Assert.That(session.NodeAvailable(resource.Id), Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == resource.Id).availableAtUtc, Is.EqualTo(deadline));

            yield return RestartFromDisk();
            resource = Target("M00_GATHER_SHELL");
            Assert.That(resource.CanInteract, Is.False);
            Assert.That(session.NodeAvailable(resource.Id), Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(value => value.id == resource.Id).availableAtUtc, Is.EqualTo(deadline));
            resource.Interact();
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));
            // Move only the fixture's saved deadline across the real wall-clock boundary.
            session.Progress.nodeRefreshStates.Single(value => value.id == resource.Id).availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(resource.CanInteract, Is.True);
            yield return Interact(resource);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TidewindExitActuallyEntersTheRuinsWithoutRequiringTheForestSeal()
        {
            ResumeExploration();
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False);
            var exit = session.World.Interactions.Single(value => value.Kind == "exit" && value.Id == "tidal-0"
                && session.World.GetRoomId(value.transform.position) == "coast-0");
            yield return new WaitForSecondsRealtime(.75f);
            MovePlayer(exit.transform.position);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"), "The actual boundary trigger imposed the former linear-region gate.");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.visitedMapIds, Does.Contain("tidal-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, DesignPackCatalog.GetExit("coast-0", "tidal-0").Spawn), Is.LessThan(.05f));
            Assert.That(session.Progress.seals.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator HarvestUsesTheConfiguredMultiPartItemIdAndPersistsItIntact()
        {
            ResumeExploration();
            Assert.That(DesignPackCatalog.TryGetInteraction("M00_GATHER_SHELL", out var node), Is.True);
            var itemProperty = typeof(DesignPackNode).GetProperty(nameof(DesignPackNode.ItemId));
            string original = node.ItemId;
            try
            {
                // Represent a future tool pickup without changing source JSON or inventing an item.
                itemProperty.SetValue(node, "resonance-capsule");
                yield return Interact(Target(node.Id));
                Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(node.Amount));
                Assert.That(session.Inventory.GetCount("resonance"), Is.Zero);
                Assert.That(session.Inventory.GetCount(node.Id), Is.Zero);
                Assert.That(session.Inventory.GetCount("shell"), Is.Zero);
                yield return RestartFromDisk();
                Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(node.Amount));
                Assert.That(session.Inventory.GetCount("resonance"), Is.Zero);
            }
            finally { itemProperty.SetValue(node, original); }
        }

        [UnityTest]
        public IEnumerator AnUnavailableAbilityCannotClaimSuccessButARealPartnerOpensAndRestoresTheRoute()
        {
            ResumeExploration("crystal-gecko");
            Assert.That(session.ChangeRoom("glowglade-0", false), Is.True);
            var field = Target("M02_ROOT_BRIDGE");
            yield return Interact(field);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.World.IsFieldOpen(field.Id), Is.False);
            Assert.That(session.Progress.completedFieldIds, Does.Not.Contain(field.Id));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(24));
            string successPage = DesignPackNarrative.Observe("M02_ROOT_BRIDGE")[0].text;
            Assert.That(session.DialogueText, Is.Not.EqualTo(successPage), "A blocked ability showed successful restoration prose.");
            Assert.That(session.DialogueText, Does.Not.Contain("两岸的根须沿岩肩伸出"));
            yield return ReadDialogue();
            var helper = new CreatureInstance(session.Catalog["wild-01"], 2, false);
            Assert.That(session.Party.TryAdd(helper), Is.True);
            yield return Interact(field);
            Assert.That(session.World.IsFieldOpen(field.Id), Is.True);
            Assert.That(session.Progress.completedFieldIds, Does.Contain(field.Id));
            Assert.That(session.DialogueText, Does.Contain("两岸的根须沿岩肩伸出"));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(36));
            Assert.That(helper.bond, Is.EqualTo(3));
            Assert.That(field.CanInteract, Is.False);
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo(field.Id));
            Vector2 savedFoot = session.PlayerTransform.position;
            SpriteRenderer BridgeArt() => root.GetComponentsInChildren<SpriteRenderer>()
                .Single(renderer => renderer.name == "OpenGate-M02_ROOT_BRIDGE");
            var deck = BridgeArt();
            var original = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            Assert.That(deck.sharedMaterial.shader.name, Is.EqualTo("MistIsle/2D/Root Bridge Growth"));
            Assert.That(deck.sharedMaterial.HasProperty("_BridgeGrowth"), Is.True);
            bool sawPartialGrowth = false;
            float timeout = Time.realtimeSinceStartup + 4f;
            while (deck.sharedMaterial != original && Time.realtimeSinceStartup < timeout)
            {
                float amount = deck.sharedMaterial.GetFloat("_BridgeGrowth");
                if (amount > .01f && amount < .99f) sawPartialGrowth = true;
                yield return null;
            }
            Assert.That(sawPartialGrowth, Is.True, "The live sprite never showed an intermediate growth frame.");
            Assert.That(deck.sharedMaterial, Is.SameAs(original));
            // The field itself has already saved the real crossing and its reward during the first page.
            yield return RestartFromDisk();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Is.EqualTo(successPage));
            Assert.That(BridgeArt().sharedMaterial, Is.SameAs(original));
            Assert.That(Vector2.Distance(savedFoot, session.PlayerTransform.position), Is.LessThan(.15f));
            var camera = Object.FindObjectsByType<CoastalCamera>(FindObjectsSortMode.None)
                .Single(item => item.Target == session.PlayerTransform);
            foreach (int page in new[] { 0, 1 })
            {
                Assert.That(session.DialoguePageIndex, Is.EqualTo(page));
                Assert.That(camera.FocusPoint.HasValue, Is.True);
                Assert.That(Vector2.Distance(camera.FocusPoint.Value, savedFoot), Is.LessThan(.15f),
                    "A saved, already-restored bridge replayed its on-site reveal.");
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(camera.FocusPoint, Is.Null);
            Assert.That(session.Toast ?? "", Does.Not.Contain("根桥已恢复"));
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            Assert.That(session.Progress.completedFieldIds, Does.Contain("M02_ROOT_BRIDGE"));
            Assert.That(Target("M02_ROOT_BRIDGE").CanInteract, Is.False);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(36));
            Assert.That(session.Party.Members.Single(value => value.instanceId == helper.instanceId).bond, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator TheHutDoorJournalChartAndRememberedDoorstepSurviveAReload()
        {
            ResumeExploration();
            var detail = Target("M00_TRAVELER_HUT");
            Vector2 doorstep = (Vector2)detail.transform.position + Vector2.down * .8f;
            yield return Interact(detail);
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-hut"));
            Assert.That((Vector2)session.PlayerTransform.position, Is.EqualTo(session.World.GetSpawn("camp-hut")));
            Assert.That(session.Progress.visitedMapIds, Is.EquivalentTo(new[] { "camp-0" }));
            yield return Interact(Target("M00_HUT_CHART"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.WorldMap));
            yield return null;
            session.ClosePanel();

            yield return Interact(Target("M00_HUT_JOURNAL"));
            var readingPosition = (Vector2)session.PlayerTransform.position;
            string page = session.DialogueText;
            Assert.That(page, Does.Contain("航单"));
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-hut"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, readingPosition), Is.LessThan(.02f));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Is.EqualTo(page));
            yield return ReadDialogue();
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_HUT_JOURNAL"));
            yield return Interact(Target("M00_HUT_EXIT"), Vector2.up * .8f);
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, doorstep), Is.LessThan(.025f));
            Assert.That(session.Party.Members.Single().speciesId, Is.EqualTo("moss-lumi"));
        }

        [UnityTest]
        public IEnumerator TheSuppliedCharacterPackDrivesBothActorsAndPlaysBothContactPoses()
        {
            ResumeExploration();
            yield return null;
            var traveler = session.PlayerTransform.GetComponent<SpriteFrameAnimator>();
            Assert.That(traveler.FrameCount, Is.EqualTo(16));
            var playerArt = session.PlayerTransform.GetComponentInChildren<SpriteRenderer>();
            Assert.That(playerArt.sprite.texture.name, Is.EqualTo("Traveler_4Direction"));
            Assert.That(playerArt.sprite.pixelsPerUnit, Is.EqualTo(144));

            var guide = session.World.GetActor("shiguang");
            var animator = guide.GetComponent<SpriteFrameAnimator>();
            Assert.That(animator.FrameCount, Is.EqualTo(16));
            var sprite = guide.GetComponentInChildren<SpriteRenderer>();
            Assert.That(sprite.sprite.texture.name, Is.EqualTo("Shiguang_4Direction"));
            var changes = new List<int>();
            animator.SetMotion(Vector2.right, true);
            float until = Time.time + .59f;
            while (Time.time < until)
            {
                int column = animator.CurrentFrameIndex % 4;
                if (changes.Count == 0 || changes[changes.Count - 1] != column) changes.Add(column);
                yield return null;
            }
            Assert.That(changes.Take(4), Is.EqualTo(new[] { 1, 2, 3, 2 }));
            animator.SetMotion(Vector2.right, false);
            Assert.That(sprite.sprite.name, Is.EqualTo("shiguang_right_idle"));
            Assert.That(sprite.flipX, Is.False);
        }

        [UnityTest]
        public IEnumerator OneSelectedPixelCompanionFollowsAndSurvivesASaveReload()
        {
            ResumeExploration();
            var selected = new CreatureInstance(session.Catalog["wild-03"], 3, false);
            Assert.That(session.Party.TryAdd(selected), Is.True);
            session.OpenParty();
            session.SelectFollowingCompanion(selected.instanceId);
            session.ClosePanel();
            yield return null;
            var companion = root.GetComponentsInChildren<CompanionTrail>().Single();
            Assert.That(companion.InstanceId, Is.EqualTo(selected.instanceId));
            var sprite = companion.GetComponentInChildren<SpriteRenderer>().sprite;
            Assert.That(sprite.texture.width, Is.EqualTo(96));
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(ActorVisualSizing.GetVisibleLocalBounds(sprite).height * sprite.pixelsPerUnit, Is.GreaterThan(37f),
                "The native pixel body was accidentally downsampled to the legacy 33-pixel height.");
            MovePlayer(new Vector2(26.2f, 15.2f));
            yield return new WaitForSecondsRealtime(.12f);
            Vector2 first = companion.transform.position;
            for (int i = 1; i <= 24; i++)
            {
                MovePlayer(new Vector2(26.2f + i * .165f, 15.2f));
                yield return new WaitForSecondsRealtime(.04f);
            }
            yield return new WaitForSecondsRealtime(.36f);
            Assert.That(Vector2.Distance(first, companion.transform.position), Is.GreaterThan(2f));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, companion.transform.position), Is.InRange(1.1f, 1.9f));
            var shadow = companion.transform.Find("Companion ground contact").GetComponent<MeshRenderer>();
            Assert.That(shadow.enabled, Is.True, "The stationary pixel companion must retain its own dry-ground projection.");
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.FollowingCompanion.instanceId, Is.EqualTo(selected.instanceId));
            Assert.That(root.GetComponentsInChildren<CompanionTrail>().Single().InstanceId, Is.EqualTo(selected.instanceId));
            session.Deposit(session.FollowingCompanion);
            Assert.That(session.FollowingCompanion.isStarter, Is.True);
            Assert.That(root.GetComponentsInChildren<CompanionTrail>().Single().InstanceId, Is.EqualTo(session.FollowingCompanion.instanceId));
        }

        [UnityTest]
        public IEnumerator TheSelectedCompanionStepsBackAlongTheEastStairAndKeepsFollowing()
        {
            ResumeExploration("crystal-gecko", "coast-0");
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            var traveler = session.PlayerTransform;
            var motor = traveler.GetComponent<TopDownPlayerMotor>();
            var companion = root.GetComponentsInChildren<CompanionTrail>().Single();
            var visual = companion.GetComponentInChildren<SpriteRenderer>();
            Vector2 stairFoot = origin + new Vector2(67.36f, 39.59f);
            MovePlayer(stairFoot);
            motor.SetFacing(Vector2.up);
            yield return null;
            companion.transform.position = stairFoot - Vector2.up * .22f;

            yield return new WaitForSecondsRealtime(.42f);
            Vector2 recovered = companion.transform.position;
            Assert.That(Vector2.Distance(recovered, stairFoot), Is.InRange(1.30f, 1.85f));
            Assert.That(recovered.y, Is.LessThan(stairFoot.y - .90f),
                "On the stairs the companion should give space along dry footing.");
            Assert.That(visual.forceRenderingOff, Is.False);

            Vector2 upperFoot = origin + new Vector2(69.05f, 42.1f);
            for (int step = 1; step <= 18; step++)
            {
                MovePlayer(Vector2.Lerp(stairFoot, upperFoot, step / 18f));
                yield return new WaitForSecondsRealtime(.047f);
            }
            yield return new WaitForSecondsRealtime(.36f);
            Assert.That(Vector2.Distance(recovered, companion.transform.position), Is.GreaterThan(1.8f));
            Assert.That(Vector2.Distance(upperFoot, companion.transform.position), Is.InRange(1.25f, 1.9f));
            Assert.That(root.GetComponentsInChildren<CompanionTrail>(), Has.Length.EqualTo(1));
            Assert.That(companion.InstanceId, Is.EqualTo(session.FollowingCompanion.instanceId));
        }

        [UnityTest]
        public IEnumerator TheCompanionCenterLinksCultivationTrainingCollectionsAndSavedTravel()
        {
            ResumeExploration();
            session.Inventory.Add("berry", 1);
            session.Inventory.Add("dew", 2);
            var starter = session.Party.Members.Single();
            starter.level = 4;
            Assert.That(session.Party.TryAdd(new CreatureInstance(session.Catalog["wild-01"], 3, false)), Is.True);
            var resident = new CreatureInstance(session.Catalog["wild-03"], 3, false);
            Assert.That(session.Party.TryAdd(resident), Is.True);
            session.Deposit(resident);

            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("camp-companion-center"));
            var door = Target("M00_STORAGE");
            var approach = (Vector2)door.transform.position + Vector2.down * .8f;
            yield return Interact(door);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterReveal));
            Assert.That(session.Progress.visitedMapIds, Does.Contain("camp-companion-center"));
            session.FinishCenterReveal();
            Assert.That(session.PlayerTransform.GetComponent<PlayerInteractionSensor>().TryInteractCurrent(), Is.False,
                "The reveal's confirm key must not also activate the exit.");
            resident.currentHp = 1;
            yield return Interact(Target("M00_CENTER_CARE"));
            Assert.That(resident.currentHp, Is.EqualTo(CreatureInstance.MaxHp(session.Catalog[resident.speciesId], resident.level)));
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterNursery));
            session.PlantNurseryPlot();
            Assert.That(session.GetNurseryPlot(0), Is.Not.Null);
            Assert.That(session.Inventory.GetCount("berry"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            session.PlantNurseryPlot();
            session.HarvestNurseryPlot();
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            var growing = session.GetNurseryPlot(0);
            Assert.That(session.NurseryRemaining(growing), Is.InRange(117L, 120L));
            growing.readyAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            session.Save(false);

            yield return RestartFromDisk();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-companion-center"));
            Assert.That(session.Storage.Members.Single().instanceId, Is.EqualTo(resident.instanceId));
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            session.HarvestNurseryPlot();
            session.HarvestNurseryPlot();
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(3));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            session.ClosePanel();
            yield return Interact(Target("M00_CENTER_TRAINING"));
            session.TeachHarborWard(starter.instanceId);
            Assert.That(session.Party.Members.Single(member => member.isStarter).knowsHarborWard, Is.True);
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.Zero);
            session.ClosePanel();

            yield return Interact(Target("M00_CENTER_REGISTER"));
            Assert.That(session.CollectedSpeciesCount, Is.EqualTo(3));
            session.ClaimCenterCollection(3);
            session.ClaimCenterCollection(3);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(36));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            session.ClosePanel();
            yield return Interact(Target("M00_CENTER_EXIT"), Vector2.up * .8f);
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            Assert.That(Vector2.Distance(session.PlayerTransform.position, approach), Is.LessThan(.025f));
            yield return RestartFromDisk();
            Assert.That(session.Party.Members.Single(member => member.isStarter).knowsHarborWard, Is.True);
            Assert.That(session.Progress.claimedCollectionRewards, Is.EqualTo(new[] { 3 }));
            Assert.That(session.GetNurseryPlot(0), Is.Null);
        }

        [UnityTest]
        public IEnumerator CoralWardTrainingAcceptsALegacyHarborWardAndConsumesTheMaterialsOnlyOnce()
        {
            ResumeExploration(starterId: "moatail");
            var starter = session.Party.Members.Single();
            starter.level = 4;
            var recruit = new CreatureInstance(session.Catalog["wild-03"], 4, false) { bond = 6 };
            Assert.That(session.Party.TryAdd(recruit), Is.True);
            session.Inventory.Add("pollen", 2);
            session.Inventory.Add("dew");
            session.Inventory.Add(GameCatalog.BackwaterCoralId, 3);
            session.Inventory.Add("shell", 3);

            yield return Interact(Target("M00_STORAGE"));
            session.FinishCenterReveal();
            var trainingFoot = new Vector2(.07f, -.76f);
            yield return Interact(Target("M00_CENTER_TRAINING"), trainingFoot);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterTraining));
            Assert.That(session.CoralWardRequirement(starter), Is.Not.Null);
            session.TeachCoralWard(starter.instanceId);
            Assert.That(starter.knowsCoralWard, Is.False);
            Assert.That(session.Inventory.GetCount(GameCatalog.BackwaterCoralId), Is.EqualTo(3));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(3));

            Assert.That(session.HarborWardRequirement(starter), Is.Null);
            session.TeachHarborWard(starter.instanceId);
            Assert.That(starter.knowsHarborWard, Is.True);
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.Zero);
            string legacy = JsonUtility.ToJson(session.Progress).Replace("\"knowsCoralWard\":false,", "")
                .Replace(",\"knowsCoralWard\":false", "");
            Assert.That(legacy, Does.Not.Contain("knowsCoralWard"));
            File.WriteAllText(session.Saves.Path, legacy);

            yield return RestartFromDisk();
            starter = session.Party.Members.Single(companion => companion.isStarter);
            recruit = session.Party.Members.Single(companion => !companion.isStarter);
            Assert.That(starter.knowsHarborWard, Is.True);
            Assert.That(starter.knowsCoralWard || recruit.knowsHarborWard, Is.False);
            session.Progress.seals.RecordGuardianVictory("tidal-warden");
            session.TeachCoralWard(starter.instanceId);
            Assert.That(starter.knowsCoralWard, Is.False, "Training should require opening the real training station.");
            yield return Interact(Target("M00_CENTER_TRAINING"), trainingFoot);
            Assert.That(session.CoralWardRequirement(starter), Is.Null);
            session.TeachCoralWard(starter.instanceId);
            session.TeachCoralWard(starter.instanceId);
            Assert.That(starter.knowsHarborWard && starter.knowsCoralWard, Is.True);
            Assert.That(session.Inventory.GetCount(GameCatalog.BackwaterCoralId), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(2));
            Assert.That(session.CoralWardRequirement(recruit), Is.Null);
            session.TeachCoralWard(recruit.instanceId);
            Assert.That(recruit.knowsHarborWard && recruit.knowsCoralWard, Is.True);
            Assert.That(session.Inventory.GetCount(GameCatalog.BackwaterCoralId), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));

            yield return RestartFromDisk();
            Assert.That(session.Party.Members.All(companion => companion.knowsHarborWard && companion.knowsCoralWard), Is.True);
            Assert.That(session.Inventory.GetCount(GameCatalog.BackwaterCoralId), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LegacyBerryAndHerbPlotsKeepTheirDeadlinesWhenTheFreeBedGrowsTidewindGrass()
        {
            ResumeExploration();
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long berryDeadline = now - 60, herbDeadline = now + 600;
            // Load the actual pre-crop schema-4 representation through the save store.
            string emptyPlots = "\"nurseryPlots\":[]";
            string legacy = JsonUtility.ToJson(session.Progress);
            Assert.That(legacy, Does.Contain(emptyPlots));
            string oldPlots = "\"nurseryPlots\":[{\"index\":1,\"readyAtUtc\":" + berryDeadline + ",\"forestHerbs\":false},"
                + "{\"index\":2,\"readyAtUtc\":" + herbDeadline + ",\"forestHerbs\":true}]";
            File.WriteAllText(session.Saves.Path, legacy.Replace(emptyPlots, oldPlots));
            yield return RestartFromDisk();

            void AssertOldPlots()
            {
                Assert.That(session.GetNurseryPlot(1).Crop, Is.EqualTo(CompanionNurseryCrop.Berries));
                Assert.That(session.GetNurseryPlot(1).readyAtUtc, Is.EqualTo(berryDeadline));
                Assert.That(session.GetNurseryPlot(2).Crop, Is.EqualTo(CompanionNurseryCrop.ForestHerbs));
                Assert.That(session.GetNurseryPlot(2).readyAtUtc, Is.EqualTo(herbDeadline));
            }
            AssertOldPlots();
            const string seed = GameCatalog.TidewindGrassSeedId;
            session.Inventory.Add(seed, 2);
            yield return Interact(Target("M00_STORAGE"));
            session.FinishCenterReveal();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            session.PlantTidewindGrass();
            Assert.That(session.GetNurseryPlot(0), Is.Null, "Missing water must leave the seed in the bag.");
            Assert.That(session.Inventory.GetCount(seed), Is.EqualTo(2));
            session.Inventory.Add("dew", 2);
            session.PlantTidewindGrass();
            var grass = session.GetNurseryPlot(0);
            Assert.That(grass.Crop, Is.EqualTo(CompanionNurseryCrop.TidewindGrass));
            long grassDeadline = grass.readyAtUtc;
            Assert.That(session.NurseryRemaining(grass), Is.InRange(GameSession.TidewindGrassSeconds - 2L, (long)GameSession.TidewindGrassSeconds));
            session.PlantTidewindGrass();
            session.HarvestNurseryPlot();
            Assert.That(session.Inventory.GetCount(seed), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(GameCatalog.TidewindGrassSheafId), Is.Zero);
            yield return RestartFromDisk();
            AssertOldPlots();
            Assert.That(session.Progress.nurseryPlots, Has.Count.EqualTo(3));
            Assert.That(session.GetNurseryPlot(0).Crop, Is.EqualTo(CompanionNurseryCrop.TidewindGrass));
            Assert.That(session.GetNurseryPlot(0).readyAtUtc, Is.EqualTo(grassDeadline));
            Assert.That(session.Inventory.GetCount(seed), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MatureTidewindGrassSurvivesAFullBagAndPaysForOneVisibleShelterMat()
        {
            const string sheaf = GameCatalog.TidewindGrassSheafId;
            ResumeExploration();
            session.Inventory.Add(GameCatalog.TidewindGrassSeedId);
            session.Inventory.Add("dew");
            yield return Interact(Target("M00_STORAGE"));
            session.FinishCenterReveal();
            yield return Interact(Target("M00_CENTER_STORAGE"));
            session.PlaceCompanionWovenMat();
            Assert.That(session.WovenMatPlaced, Is.False);
            SpriteRenderer Mat() => Target("M00_CENTER_STORAGE").transform.parent
                .Find("Woven tidewind companion mat").GetComponent<SpriteRenderer>();
            Assert.That(Mat().gameObject.activeInHierarchy, Is.False);
            session.ClosePanel();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            session.PlantTidewindGrass();
            long ripeAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1L;
            session.GetNurseryPlot(0).readyAtUtc = ripeAt;
            session.Inventory.Add(sheaf, int.MaxValue - 1);
            session.Save(false);
            yield return RestartFromDisk();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            yield return new WaitForSecondsRealtime(.55f);
            SpriteRenderer[] RipeShoots() => Target("M00_CENTER_PLOT_A").transform.parent.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer => renderer.enabled && renderer.transform.parent.name == "Mature tidewind grass").ToArray();
            var shoots = RipeShoots();
            Assert.That(shoots, Is.Not.Empty);
            Assert.That(shoots.All(shoot => shoot.sprite != null && Mathf.Abs(shoot.bounds.center.x
                - Target("M00_CENTER_PLOT_A").transform.position.x) < 1.5f), Is.True, "Ripe grass should appear in the planted bed.");
            session.HarvestNurseryPlot();
            Assert.That(session.Inventory.GetCount(sheaf), Is.EqualTo(int.MaxValue - 1));
            Assert.That(session.GetNurseryPlot(0).readyAtUtc, Is.EqualTo(ripeAt));
            Assert.That(RipeShoots().Length, Is.EqualTo(shoots.Length));

            // Free space, keeping two surplus sheaves so a second exchange could otherwise charge again.
            Assert.That(session.Inventory.TryConsume(sheaf, int.MaxValue - 3), Is.True);
            session.HarvestNurseryPlot();
            session.HarvestNurseryPlot();
            Assert.That(session.GetNurseryPlot(0), Is.Null);
            Assert.That(session.Inventory.GetCount(sheaf), Is.EqualTo(4));
            session.PlaceCompanionWovenMat();
            Assert.That(session.WovenMatPlaced, Is.False, "Only the shelter counter can redeem the mat.");
            session.ClosePanel();
            yield return Interact(Target("M00_CENTER_STORAGE"));
            Assert.That(RipeShoots(), Is.Empty);
            session.PlaceCompanionWovenMat();
            session.PlaceCompanionWovenMat();
            Assert.That(session.Inventory.GetCount(sheaf), Is.EqualTo(2));
            yield return RestartFromDisk();
            yield return Interact(Target("M00_CENTER_STORAGE"));
            session.PlaceCompanionWovenMat();
            Assert.That(session.WovenMatPlaced, Is.True);
            Assert.That(session.Inventory.GetCount(sheaf), Is.EqualTo(2));
            Assert.That(Mat().enabled && Mat().gameObject.activeInHierarchy, Is.True);
            Assert.That(Mat().sprite.texture.name, Is.EqualTo("CompanionWovenMatV1"));
            session.ClosePanel();
            yield return Interact(Target("M00_CENTER_EXIT"), Vector2.up * .8f);
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            session.SellSupply(sheaf);
            Assert.That(session.Inventory.GetCount(sheaf), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins + 3));
        }

        [UnityTest]
        public IEnumerator SproutCompostUsesOnePollenAndPersistsAShorterForestNurseryDeadline()
        {
            const string compost = "sprout-compost";
            ResumeExploration();
            session.Inventory.Add("pollen");
            session.Inventory.Add("dew");
            session.Inventory.Add(compost);
            yield return Interact(Target("M00_STORAGE"));
            session.FinishCenterReveal();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterNursery));
            Assert.That(session.ForestNurseryUnlocked, Is.False);
            session.PlantForestNurseryWithCompost();
            Assert.That(session.GetNurseryPlot(0), Is.Null);
            Assert.That(session.Inventory.GetCount(compost), Is.EqualTo(1));

            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            session.Progress.storyFlags.Add("M02_RESTORED_CLEARING");
            Assert.That(session.ForestNurseryUnlocked, Is.True);
            session.PlantForestNurseryPlot();
            Assert.That(session.GetNurseryPlot(0), Is.Null, "The usual recipe still needs two pollen.");
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));

            session.PlantForestNurseryWithCompost();
            var plot = session.GetNurseryPlot(0);
            Assert.That(plot, Is.Not.Null);
            Assert.That(plot.forestHerbs, Is.True);
            Assert.That(session.NurseryRemaining(plot), Is.InRange(117L, 120L));
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.Zero);
            Assert.That(session.Inventory.GetCount(compost), Is.Zero);
            long deadline = plot.readyAtUtc;
            session.PlantForestNurseryWithCompost();
            Assert.That(session.GetNurseryPlot(0).readyAtUtc, Is.EqualTo(deadline));

            yield return RestartFromDisk();
            Assert.That(session.GetNurseryPlot(0).readyAtUtc, Is.EqualTo(deadline));
            Assert.That(session.GetNurseryPlot(0).forestHerbs, Is.True);
            Assert.That(session.Inventory.GetCount(compost), Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheWorkbenchKeepsTheFirstLessonAtTheFireThenMakesBaitByChoice()
        {
            yield return OpeningTestDriver.ChooseCompanion(session);
            yield return Interact(Target("berry-camp-0-0"));
            yield return Interact(Target("dew-camp-0-1"));
            yield return ReadDialogue();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.CraftTreat));
            var recipe = session.Recipes.Single(item => item.recipeId == "berry-treat");
            var mainBench = Target("M00_SHIGUANG_STATION");
            MovePlayer(new Vector2(45f, 33.18f));
            yield return null;
            Assert.That(session.PlayerTransform.GetComponent<PlayerInteractionSensor>().Current, Is.Not.SameAs(mainBench),
                "The solid counter must block interaction from the back.");
            yield return Interact(mainBench, new Vector2(45f, 31.08f) - (Vector2)mainBench.transform.position);
            yield return ReadDialogue();
            Assert.That(session.AtShiguangWorkbench, Is.True);
            Assert.That(session.ActiveWorkbenchName, Is.EqualTo("拾光工作台"));
            int berries = session.Inventory.GetCount("berry");
            int dew = session.Inventory.GetCount("dew");
            session.Craft(recipe);
            Assert.That(session.Toast, Does.Contain("中央篝火"));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(berries));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(dew));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.Zero);
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.CraftTreat));
            session.ClosePanel();
            yield return Interact(mainBench);
            Assert.That(session.AtShiguangWorkbench, Is.True, "The original south approach must still open the same bench.");
            session.ClosePanel();

            yield return Interact(Target("M00_CAMPFIRE"));
            session.Craft(recipe);
            yield return ReadDialogue();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.FollowGuide));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            int capsules = session.Inventory.GetCount("resonance-capsule");
            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            yield return Interact(Target("berry-coast-0-0"));
            Assert.That(session.ChangeRoom("camp-0", false), Is.True);
            var sideBench = Target("M00_YARD_PREP_BENCH");
            yield return Interact(sideBench);
            Assert.That(session.AtShiguangWorkbench, Is.True);
            Assert.That(session.ActiveWorkbenchName, Is.EqualTo(sideBench.Prompt));
            Assert.That(session.Progress.storyFlags.Count(id => id == "M00_SHIGUANG_STATION"), Is.EqualTo(1));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(sideBench.Id));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1), "Opening the workbench must wait for a recipe choice.");
            berries = session.Inventory.GetCount("berry");
            dew = session.Inventory.GetCount("dew");
            MovePlayer((Vector2)Target("M00_SHIGUANG_STATION").transform.position + Vector2.down * .8f);
            Assert.That(session.AtShiguangWorkbench, Is.False, "The second counter must keep its own interaction range.");
            session.Craft(recipe);
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(berries));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(dew));
            yield return null;
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            sideBench.Interact();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            yield return Interact(sideBench);
            session.Craft(recipe);
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(berries - 2));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(dew - 1));
            session.Craft(recipe);
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(2), "A second click with missing ingredients must not yield bait.");
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(capsules), "Extra bait must not repeat the tutorial reward.");
            session.ClosePanel();
            yield return RestartFromDisk();
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(2));
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.FollowGuide));
        }

        [UnityTest]
        public IEnumerator TheLookoutNotesUnlockSporeTreatsAtShiguangsWorkbenchAndTrackRealSpentSupplies()
        {
            ResumeExploration();
            session.Inventory.Add("berry", 4);
            session.Inventory.Add("dew", 3);
            session.Inventory.Add(GameCatalog.MistSporesId);
            yield return Interact(Target("M00_YARD_PREP_BENCH"));
            yield return ReadDialogue();
            Assert.That(session.AtShiguangWorkbench, Is.True);
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_SHIGUANG_STATION"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M00_YARD_PREP_BENCH"));
            Assert.That(session.ShiguangSporeTreatUnlocked, Is.False);
            session.Craft(session.ShiguangSporeTreatRecipe);
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(GameCatalog.SporeTreatId), Is.Zero);
            session.ClosePanel();

            Assert.That(session.ChangeRoom("glowglade-0", false), Is.True);
            yield return Interact(Target("M02_WATERFALL_LOOKOUT"));
            Assert.That(session.ShiguangSporeTreatUnlocked, Is.False);
            yield return ReadDialogue();
            Assert.That(session.ShiguangSporeTreatUnlocked, Is.True);
            yield return Interact(Target("M02_LOOKOUT_SPORES"));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(2));
            Assert.That(session.ChangeRoom("camp-0", false), Is.True);
            yield return Interact(Target("M00_CAMPFIRE"));
            Assert.That(session.AtShiguangWorkbench, Is.False);
            session.Craft(session.ShiguangSporeTreatRecipe);
            Assert.That(session.Inventory.GetCount(GameCatalog.SporeTreatId), Is.Zero);
            session.ClosePanel();

            yield return Interact(Target("M00_SHIGUANG_STATION"));
            Assert.That(session.AtShiguangWorkbench, Is.True);
            session.Craft(session.Recipes.Single(item => item.recipeId == "berry-treat"));
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(2), "Choosing plain bait must leave the spores on the shelf.");
            Assert.That(session.Inventory.GetCount(GameCatalog.SporeTreatId), Is.Zero);
            session.Craft(session.ShiguangSporeTreatRecipe);
            Assert.That(session.Inventory.GetCount(GameCatalog.SporeTreatId), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            session.ClosePanel();

            yield return Interact(Target("M00_SUPPLY_SHOP"));
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            session.SellSupply(GameCatalog.MistSporesId);
            yield return RestartFromDisk();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins + 3));
            Assert.That(session.Inventory.GetCount(GameCatalog.MistSporesId), Is.Zero);
            Assert.That(session.Inventory.GetCount(GameCatalog.SporeTreatId), Is.EqualTo(1));
            Assert.That(session.ShiguangSporeTreatUnlocked && !session.AtShiguangWorkbench, Is.True);
        }

        [UnityTest]
        public IEnumerator AStoredPartnerCanTendTheExistingMatureHerbsWithoutLeavingTheShelter()
        {
            ResumeExploration();
            session.Progress.seals.RecordGuardianVictory("glowglade-warden");
            session.Progress.storyFlags.Add("M02_RESTORED_CLEARING");
            session.Inventory.Add("pollen", 2);
            session.Inventory.Add("dew");
            for (int i = 0; i < 8; i++)
            {
                var partner = new CreatureInstance(session.Catalog["wild-01"], 3, false) { experience = 2, bond = 2 };
                Assert.That(session.Party.TryAdd(partner), Is.True);
                session.Deposit(partner);
            }
            string residentId = session.Storage.Members[7].instanceId;
            yield return Interact(Target("M00_STORAGE"));
            session.FinishCenterReveal();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            session.PlantForestNurseryPlot();
            var plot = session.GetNurseryPlot(0);
            Assert.That(plot, Is.Not.Null);
            session.TendCompanionWithForestHerbs(residentId);
            Assert.That(session.Storage.Members[7].bond, Is.EqualTo(2), "An immature harvest cannot be used early.");
            plot.readyAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            session.Save(false);

            yield return RestartFromDisk();
            yield return Interact(Target("M00_CENTER_PLOT_A"));
            session.TendCompanionWithForestHerbs(residentId);
            session.TendCompanionWithForestHerbs(residentId);
            Assert.That(session.GetNurseryPlot(0), Is.Null);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(1));

            yield return RestartFromDisk();
            var resident = session.Storage.Members.Single(member => member.instanceId == residentId);
            Assert.That(session.Storage.Members.Count, Is.EqualTo(8));
            Assert.That(session.Party.Members, Has.Count.EqualTo(1));
            Assert.That(resident.level, Is.EqualTo(4));
            Assert.That(resident.experience, Is.EqualTo(2));
            Assert.That(resident.bond, Is.EqualTo(8));
            Assert.That(session.Storage.Members.Where(member => member.instanceId != residentId).All(member => member.bond == 2), Is.True);
            Assert.That(session.GetNurseryPlot(0), Is.Null);
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TheShellShoreLessonPersistsAndChangesAnActualWildCapture()
        {
            ResumeExploration(starterId: "crystal-gecko");
            var learner = session.Party.Members.Single();
            learner.level = 4;
            session.Inventory.Add("pollen", 1);
            session.Inventory.Add("resonance-capsule", 1);
            Assert.That(session.ShellCalmTrainingUnlocked, Is.False);
            Assert.That(session.ShellCalmRequirement(learner), Does.Contain("贝滩路牌"));

            yield return Interact(Target("M00_SHELL_PATH_SIGN"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            yield return ReadDialogue();
            Assert.That(session.ShellCalmTrainingUnlocked, Is.True);
            Assert.That(session.ShellCalmRequirement(learner), Does.Contain("贝壳"));
            yield return Interact(Target("M00_GATHER_SHELL"), Vector2.up * .8f);
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));

            yield return Interact(Target("M00_STORAGE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterReveal));
            session.FinishCenterReveal();
            yield return Interact(Target("M00_CENTER_TRAINING"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterTraining));
            Assert.That(session.ShellCalmRequirement(learner), Is.Null);
            session.TeachShellCalm(learner.instanceId);
            session.TeachShellCalm(learner.instanceId);
            Assert.That(learner.knowsShellCalm, Is.True);
            Assert.That(session.Inventory.GetCount("shell"), Is.Zero);
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            yield return RestartFromDisk();

            Assert.That(session.ShellCalmTrainingUnlocked, Is.True);
            Assert.That(session.Party.Members.Single().knowsShellCalm, Is.True);
            Assert.That(session.Inventory.GetCount("shell"), Is.Zero);
            Assert.That(session.Inventory.GetCount("pollen"), Is.Zero);
            yield return Interact(Target("M00_CENTER_EXIT"), Vector2.up * .8f);
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-0"));
            var exit = session.World.Interactions.Single(target => target.Kind == "exit" && target.Id == "coast-0"
                && session.World.GetRoomId(target.transform.position) == "camp-0");
            yield return new WaitForSecondsRealtime(.75f);
            MovePlayer(exit.transform.position);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(session.Progress.roomId, Is.EqualTo("coast-0"));
            yield return Interact(Target("M01_ENCOUNTER_GRASS"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.IsCaptureLesson, Is.False);
            Assert.That(session.Battle.CanUseShellCalm, Is.True);
            int wildHp = session.Battle.Wild.currentHp;

            session.Act(BattleAction.ShellCalm);
            Assert.That(session.Battle.ShellCalmed, Is.True);
            Assert.That(session.Battle.LastEffects.Any(effect => effect.Kind == BattleEffectKind.Calm), Is.True);
            Assert.That(session.Battle.Wild.currentHp, Is.EqualTo(wildHp));
            Assert.That(session.Battle.CanUseShellCalm, Is.False);
            int actionAfterCalming = session.Battle.ActionSequence;
            session.Act(BattleAction.ShellCalm);
            Assert.That(session.Battle.ActionSequence, Is.EqualTo(actionAfterCalming));

            var wild = session.Battle.Wild;
            float resistance = session.Battle.WildSpecies.temperamentResistance;
            float before = CaptureCalculator.Calculate(new CaptureContext(0f, 0f, 0f, .65f, resistance), feeding: false);
            float after = CaptureCalculator.Calculate(new CaptureContext(0f, 0f, 0f, .65f, resistance,
                BattleSession.ShellCalmCaptureBonus), feeding: false);
            RollCaptureBetween(before, after);
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Captured));
            Assert.That(session.Party.Members, Does.Contain(wild));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.Zero);
            session.LeaveBattle();
            yield return RestartFromDisk();
            Assert.That(session.Party.Members.Any(member => member.instanceId == wild.instanceId), Is.True);
            Assert.That(session.Party.Members.Single(member => member.isStarter).knowsShellCalm, Is.True);
        }

        private void RollCaptureBetween(float uncalmed, float calmed)
        {
            var original = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(3417);
                for (int sample = 0; sample < 256; sample++)
                {
                    var beforeRoll = UnityEngine.Random.state;
                    float value = UnityEngine.Random.value;
                    if (value < uncalmed || value >= calmed) continue;
                    UnityEngine.Random.state = beforeRoll;
                    session.Act(BattleAction.Capture);
                    return;
                }
                Assert.Fail("No deterministic Unity random sample fell between the uncalmed and calmed probabilities.");
            }
            finally { UnityEngine.Random.state = original; }
        }

        [UnityTest]
        public IEnumerator TheMeadowSignAndLeewardDewRewardTheOptionalRoute()
        {
            ResumeExploration(roomId: "coast-0");
            yield return Interact(Target("M01_MEADOW_TRAIL_SIGN"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Does.Contain("溪畔"));
            yield return ReadDialogue();

            int dew = session.Inventory.GetCount("dew");
            var plant = Target("M01_LEEWARD_DEW");
            yield return Interact(plant);
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(dew + 2));
            Assert.That(session.NodeAvailable(plant.Id), Is.False);
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(dew + 2));
            Assert.That(session.NodeAvailable(plant.Id), Is.False);
            Assert.That(session.Progress.storyFlags, Does.Contain("M01_MEADOW_TRAIL_SIGN"));
        }

        [UnityTest]
        public IEnumerator TidewindOrderConnectsARealHarvestToCampSuppliesWithoutDuplicatePay()
        {
            const string supplyPost = "M01_LEEWARD_SUPPLY_POST";
            const string dewSite = "M01_LEEWARD_DEW";
            ResumeExploration(roomId: "coast-0");
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(supplyPost));
            yield return Interact(Target("M01_LOOKOUT"));
            yield return ReadDialogue();
            Assert.That(session.ChangeRoom("camp-0", false, "coast-0"), Is.True);
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.CampNoticeSupply, Does.Contain("补给牌").And.Not.Contain("可交"));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(supplyPost));
            session.ClosePanel();

            Assert.That(session.ChangeRoom("coast-0", false, "camp-0"), Is.True);
            yield return Interact(Target(supplyPost));
            Assert.That(session.DialogueText, Does.Contain("向南"));
            yield return ReadDialogue();

            yield return Interact(Target("dew-coast-0-1"));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(2));
            Assert.That(session.ChangeRoom("camp-0", false, "coast-0"), Is.True);
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.CampNoticeSupply, Does.Contain("露草").And.Not.Contain("可交"));
            session.ClosePanel();
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            session.DeliverTidewindSupply();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(24),
                "Generic dew cannot replace the fresh signed harvest.");
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(2));
            session.ClosePanel();

            Assert.That(session.ChangeRoom("coast-0", false, "camp-0"), Is.True);
            yield return Interact(Target(dewSite));
            Assert.That(session.Toast, Does.Contain("补给商店"));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(4));
            yield return RestartFromDisk();
            Assert.That(session.ChangeRoom("camp-0", false, "coast-0"), Is.True);
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.CampNoticeSupply, Does.Contain("可交").And.Contain("补给商店"));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(24));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(4));
            session.ClosePanel();
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            session.DeliverTidewindSupply();
            session.DeliverTidewindSupply();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(36));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(3));

            session.BuySupply("resonance-capsule");
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            yield return RestartFromDisk();
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            session.DeliverTidewindSupply();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(24));
            session.ClosePanel();
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.CampNoticeSupply, Does.Not.Contain("可交"));
            session.ClosePanel();

            Assert.That(session.ChangeRoom("coast-0", false, "camp-0"), Is.True);
            session.Progress.nodeRefreshStates.Single(state => state.id == dewSite).availableAtUtc = 0;
            yield return new WaitForSecondsRealtime(1.15f);
            yield return Interact(Target(dewSite));
            Assert.That(session.ChangeRoom("camp-0", false, "coast-0"), Is.True);
            yield return Interact(Target("M00_SUPPLY_SHOP"));
            session.DeliverTidewindSupply();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(28));
            Assert.That(session.Inventory.GetCount("pollen"), Is.EqualTo(2), "The first-order gift must remain a one-off.");
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ReefCachePaysItsStarterSuppliesOnce()
        {
            ResumeExploration();
            var chest = Target("M00_REEF_CACHE");
            Assert.That(chest.GetComponentsInChildren<Collider2D>().All(shape => shape.isTrigger), Is.True);
            var art = root.GetComponentsInChildren<SpriteRenderer>().Single(renderer => renderer.name == "M00_REEF_CACHE_Chest");
            Assert.That(art.sprite.name, Is.EqualTo("CoastalPatrolChest"));
            yield return Interact(chest);
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(32));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.Zero);
            yield return ReadDialogue();
            yield return RestartFromDisk();
            Assert.That(Target(chest.Id).CanInteract, Is.False);
            Assert.That(session.Progress.openedChestIds, Does.Contain("M00_REEF_CACHE"));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(32));
        }

        [UnityTest]
        public IEnumerator TidewindLookoutAndBothOptionalShortcutsUseTheNormalSessionAndSave()
        {
            ResumeExploration("crystal-gecko", "coast-0");
            const string lookoutId = "M01_LOOKOUT";
            var camera = Camera.main.GetComponent<CoastalCamera>();
            var lookout = Target(lookoutId);
            var approach = (Vector2)lookout.transform.position + Vector2.down * .8f;
            var footprint = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(footprint, approach, session.World.GetBounds("coast-0")), Is.True);
            var knownAreas = session.Progress.visitedMapIds.ToArray();
            Assert.That(session.TidewindLookoutSurveyed, Is.False);
            Assert.That(camera.FocusPoint, Is.Null);

            yield return Interact(lookout);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, approach), Is.LessThan(.025f));
            Assert.That(session.DialogueText, Does.Contain("望远镜"));
            Assert.That(session.DialoguePageCount, Is.EqualTo(3));
            Assert.That(camera.FocusPoint, Is.Not.Null);
            Assert.That(camera.FocusSize, Is.Not.Null);
            Vector2 firstView = camera.FocusPoint.Value;
            for (int page = 1; page < session.DialoguePageCount; page++)
            {
                Assert.That(session.TidewindLookoutSurveyed, Is.False);
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
                Assert.That(session.DialoguePageIndex, Is.EqualTo(page));
                Assert.That(camera.FocusPoint, Is.Not.Null);
                Assert.That(camera.FocusSize, Is.Not.Null);
                if (page == 1)
                {
                    Assert.That(Vector2.Distance(camera.FocusPoint.Value, firstView), Is.GreaterThan(1f));
                    Vector2 local = camera.FocusPoint.Value - DesignPackCatalog.GetMap("M01").Origin;
                    Assert.That(local.x, Is.InRange(69f, 73f), "The telescope should frame the east return loop.");
                    Assert.That(local.y, Is.InRange(35f, 41f));
                    Assert.That(session.DialogueText, Does.Contain("旧石阶").And.Contain("遗迹路"));
                }
            }
            Assert.That(session.TidewindLookoutSurveyed, Is.False, "The chart should update only after finishing the last page.");
            yield return ReadDialogue();
            Assert.That(session.TidewindLookoutSurveyed, Is.True);
            Assert.That(camera.FocusPoint, Is.Null);
            Assert.That(camera.FocusSize, Is.Null);
            CollectionAssert.AreEquivalent(knownAreas, session.Progress.visitedMapIds);
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M01_LEEWARD_SUPPLY_POST"));
            Assert.That(session.IsWaypointUnlocked("east-bridge"), Is.False);
            session.SetPanel(GamePanel.WorldMap);
            Assert.That(session.CanTravelToWaypoint("east-bridge"), Is.False);
            Assert.That(session.CanTravelToWaypoint("ancient-grove"), Is.False);
            Assert.That(session.CanTravelToWaypoint("ruins-court"), Is.False);
            session.SetPanel(GamePanel.Explore);
            var fromTrail = Vector2.up * .7f;
            var vine = Target("M01_VINE_SHORTCUT");
            var rock = Target("M01_ROCK_SHORTCUT");
            yield return Interact(vine, fromTrail);
            Assert.That(session.World.IsFieldOpen(vine.Id), Is.False);
            Assert.That(session.DialogueText, Does.Contain("苔藓系"));
            yield return ReadDialogue();
            yield return Interact(rock, fromTrail);
            Assert.That(session.World.IsFieldOpen(rock.Id), Is.True);
            Assert.That(session.World.IsFieldOpen(vine.Id), Is.False);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(36));
            yield return ReadDialogue();

            var helper = new CreatureInstance(session.Catalog["wild-01"], 3, false);
            Assert.That(session.Party.TryAdd(helper), Is.True);
            yield return Interact(vine, fromTrail);
            Assert.That(session.World.IsFieldOpen(vine.Id), Is.True);
            yield return ReadDialogue();
            yield return RestartFromDisk();
            Assert.That(session.World.IsFieldOpen(vine.Id) && session.World.IsFieldOpen(rock.Id), Is.True);
            Assert.That(Target(vine.Id).CanInteract || Target(rock.Id).CanInteract, Is.False);
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(48));
            Assert.That(session.TidewindLookoutSurveyed, Is.True);
            Assert.That(session.Progress.storyFlags, Does.Contain(lookoutId));
            Assert.That(session.IsWaypointUnlocked("east-bridge"), Is.False);
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("glowglade-0"));
            Assert.That(session.Progress.visitedMapIds, Does.Not.Contain("tidal-0"));
        }

        [UnityTest]
        public IEnumerator TidewindHeadwaterMarkRecordsTheDryBranchOnlyAfterReadingAndKeepsTheForestExitOpen()
        {
            const string markId = "M01_HEADWATER_MARK";
            ResumeExploration("moss-lumi", "coast-0");
            var region = DesignPackCatalog.GetMap("M01");
            var forestExit = region.Exits.Single(exit => exit.TargetMap == "M02");
            var bounds = session.World.GetBounds("coast-0");
            var footprint = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            foreach (var local in new[] { new Vector2(39.85f, 42.45f), new Vector2(37.47f, 44.55f),
                new Vector2(37.50f, 46.05f), new Vector2(37.65f, 48.8f), new Vector2(39.7f, 49.6f) })
                Assert.That(PlayerFootprintSafety.IsClear(footprint, region.Origin + local, bounds), Is.True, local.ToString());
            Assert.That(session.World.IsFieldOpen(forestExit.Id), Is.True);
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(markId));
            var visitedBefore = session.Progress.visitedMapIds.ToArray();

            var approach = Vector2.right * .79f;
            yield return Interact(Target(markId), approach);
            var camera = Camera.main.GetComponent<CoastalCamera>();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Does.Contain("水位").Or.Contain("涨水"));
            Assert.That(session.DialoguePageCount, Is.EqualTo(2));
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo(markId));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(markId));
            Assert.That(camera.FocusPoint, Is.Not.Null);
            Assert.That(camera.FocusSize, Is.Null);

            yield return RestartFromDisk();
            camera = Camera.main.GetComponent<CoastalCamera>();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(markId));
            Assert.That(camera.FocusPoint, Is.Not.Null);
            Vector2 lowerFall = camera.FocusPoint.Value;
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialoguePageIndex, Is.EqualTo(1));
            Assert.That(session.DialogueText, Does.Contain("古树环庭"));
            Assert.That(camera.FocusPoint.Value.y, Is.GreaterThan(lowerFall.y + 3f));
            Assert.That(camera.FocusSize, Is.Null);
            Assert.That(session.Progress.storyFlags, Does.Not.Contain(markId));
            yield return ReadDialogue();

            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(camera.FocusPoint, Is.Null);
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Progress.storyFlags, Does.Contain(markId));
            Assert.That(session.World.IsFieldOpen(forestExit.Id), Is.True);
            Assert.That(session.IsWaypointUnlocked("east-bridge"), Is.False);
            CollectionAssert.AreEquivalent(visitedBefore, session.Progress.visitedMapIds);
            yield return Interact(Target(markId), approach);
            yield return ReadDialogue();
            Assert.That(session.Saves.TryLoad(session.Catalog, out var saved, out var reason), Is.True, reason);
            Assert.That(saved.storyFlags.Count(id => id == markId), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TidewindRockShortcutRevealsAReusableCrystalDepositAndPreservesItsCooldown()
        {
            const string shortcutId = "M01_ROCK_SHORTCUT";
            const string crystalId = "M01_ROCK_LEDGE_CRYSTAL";
            ResumeExploration("crystal-gecko", "coast-0", openingStage: OpeningStage.None);

            var crystal = Target(crystalId);
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.False);
            Assert.That(session.NodeAvailable(crystalId), Is.False);
            Assert.That(crystal.CanInteract, Is.False);
            crystal.Interact();
            Assert.That(session.Inventory.GetCount("crystal"), Is.Zero);
            Assert.That(Target("M01_TREASURE").CanInteract, Is.True);

            yield return Interact(Target(shortcutId), Vector2.up * .7f);
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.True);
            Assert.That(session.NodeAvailable(crystalId), Is.True);
            Assert.That(crystal.CanInteract, Is.True, "The deposit should appear as soon as the shortcut opens.");
            yield return ReadDialogue();

            // Existing open-shortcut saves have the field ID but no harvest state for this deposit.
            yield return RestartFromDisk();
            crystal = Target(crystalId);
            Assert.That(session.Progress.completedFieldIds, Does.Contain(shortcutId));
            Assert.That(session.Progress.nodeRefreshStates.Any(state => state.id == crystalId), Is.False);
            Assert.That(crystal.CanInteract, Is.True);

            long beforeHarvest = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            yield return Interact(crystal);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(1));
            Assert.That(crystal.CanInteract, Is.False);
            long deadline = session.Progress.nodeRefreshStates.Single(state => state.id == crystalId).availableAtUtc;
            Assert.That(deadline, Is.InRange(beforeHarvest + 180, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 180));
            Assert.That(session.Progress.openedChestIds, Does.Not.Contain("M01_TREASURE"));

            yield return RestartFromDisk();
            crystal = Target(crystalId);
            Assert.That(session.World.IsFieldOpen(shortcutId), Is.True);
            Assert.That(crystal.CanInteract, Is.False);
            Assert.That(session.Progress.nodeRefreshStates.Single(state => state.id == crystalId).availableAtUtc, Is.EqualTo(deadline));
            crystal.Interact();
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(1));

            session.Progress.nodeRefreshStates.Single(state => state.id == crystalId).availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(crystal.CanInteract, Is.True);
            yield return Interact(crystal);
            Assert.That(session.Inventory.GetCount("crystal"), Is.EqualTo(2));
            Assert.That(Target("M01_TREASURE").CanInteract, Is.True);
        }

        [UnityTest]
        public IEnumerator TheCampNoticeKeepsItsOriginalReadingDuringTheOpening()
        {
            session.NewJourney();
            yield return ReadDialogue();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.MeetWatcher));
            session.ReadCampNoticeNotes();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Does.Contain("采药便笺"));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.MeetWatcher));
        }

        [UnityTest]
        public IEnumerator ACompatibleSaveWithoutAnOpeningStageCanUseTheCampNotice()
        {
            ResumeExploration(openingStage: OpeningStage.None);
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.CampNoticeRoute, Does.Contain("林地").And.Contain("遗迹"));
            session.ReadCampNoticeNotes();
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo("M00_NOTICE"));
            string firstPage = session.DialogueText;
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.None));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialogueText, Is.EqualTo(firstPage));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_NOTICE"));
        }

        [UnityTest]
        public IEnumerator UnreadCluesCanBeReadAfterReloadAndAnOpenedChestNeverAwardsTwice()
        {
            ResumeExploration();
            yield return Interact(Target("M00_NOTICE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.NoticeBoard));
            Assert.That(session.CampNoticeRoute, Does.Contain("林地").And.Contain("遗迹"));
            Assert.That(session.CampNoticeSupply, Is.Empty);
            Assert.That(session.CampNoticeNursery, Is.Empty);
            Assert.That(session.Progress.pendingStoryId, Is.Null.Or.Empty);
            session.ReadCampNoticeNotes();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.DialoguePageCount, Is.EqualTo(4));
            string firstPage = session.DialogueText;
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M00_NOTICE"));
            Assert.That(session.Progress.pendingStoryId, Is.EqualTo("M00_NOTICE"));
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M00_NOTICE"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue), "An unfinished saved clue must resume automatically.");
            Assert.That(session.DialogueText, Is.EqualTo(firstPage));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_NOTICE"));

            Assert.That(session.ChangeRoom("coast-0", false), Is.True);
            yield return Interact(Target("M01_TREASURE"));
            Assert.That(session.Progress.openedChestIds, Does.Contain("M01_TREASURE"));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(44));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            int berries = session.Inventory.GetCount("berry");
            yield return ReadDialogue();
            session.Recover(false);
            Assert.That(Target("M01_TREASURE").CanInteract, Is.False);
            yield return RestartFromDisk();
            Assert.That(session.Progress.storyFlags, Does.Contain("M00_NOTICE"));
            var chest = Target("M01_TREASURE");
            Assert.That(chest.CanInteract, Is.False);
            chest.Interact();
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(44));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(berries));
        }

        [UnityTest]
        public IEnumerator TheFinalEncounterWaitsForEveryIntroPageAndAnInterruptedIntroCanBeReplayed()
        {
            ResumeExploration("moss-lumi", "lighthouse-0", true);
            yield return Interact(Target("final-boss"));
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Battle, Is.Null);
            Assert.That(session.DialoguePageCount, Is.GreaterThan(1));
            string firstPage = session.DialogueText;
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialoguePageIndex, Is.EqualTo(1));
            Assert.That(session.Battle, Is.Null, "The encounter started before the core motivation was read.");
            session.Save(false);
            yield return RestartFromDisk();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(session.Battle, Is.Null);
            yield return Interact(Target("final-boss"));
            Assert.That(session.DialogueText, Is.EqualTo(firstPage));
            yield return ReadDialogue();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle, Is.Not.Null);
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.FinalBoss));
            Assert.That(session.Battle.Wild.speciesId, Is.EqualTo("final-boss"));
            Assert.That(session.Progress.chapterCompleted, Is.False);
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace MistIsle.Tests
{
    /// <summary>
    /// A session integration journey, not a navigation or encounter-pacing benchmark.
    /// Staging uses clear feet in the current room; every action goes through the real sensor.
    /// Companions, money, experience, items, field flags and seals are never injected.
    /// </summary>
    public sealed class FreshSaveAbilityJourneyTests
    {
        private const string Prefix = "MistIsle-FreshAbilityJourney-";
        private GameObject root;
        private GameSession session;
        private string directory;
        private Random.State previousRandom;
        private readonly Dictionary<Camera, bool> cameras = new Dictionary<Camera, bool>();
        private readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), Prefix + Guid.NewGuid().ToString("N"));
            previousRandom = Random.state;
            Random.InitState(20261119);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            { cameras.Add(camera, camera.enabled); camera.enabled = false; }
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            { listeners.Add(listener, listener.enabled); listener.enabled = false; }
            yield return CreateSession();
            Assert.That(File.Exists(session.Saves.Path), Is.False, "The journey must start without a primary save.");
            Assert.That(File.Exists(session.Saves.Path + ".bak"), Is.False);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RemoveSession();
            yield return null;
            foreach (var pair in cameras) if (pair.Key != null) pair.Key.enabled = pair.Value;
            foreach (var pair in listeners) if (pair.Key != null) pair.Key.enabled = pair.Value;
            cameras.Clear(); listeners.Clear();
            Random.state = previousRandom;
            string full = Path.GetFullPath(directory);
            string parent = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (!full.StartsWith(parent, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(full).StartsWith(Prefix, StringComparison.Ordinal)
                || !string.Equals(full, Path.Combine(parent, Path.GetFileName(directory)), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to remove an unverified journey save directory.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator MoatailFreshSaveEarnsItsAbilitiesAndCompletesTheChapter()
        {
            yield return CompleteOpening();
            var starter = session.Party.Members.Single(member => member.isStarter);
            Assert.That(starter.speciesId, Is.EqualTo("moatail"));
            Assert.That(starter.level, Is.EqualTo(3), "The teaching capture must not seed a high-level party.");
            Assert.That(session.Party.Count, Is.EqualTo(2));
            Assert.That(HasAbility(ElementType.Verdant) || HasAbility(ElementType.Crystal), Is.False);
            Assert.That(session.Progress.seals.Count, Is.Zero);

            // Supplies come from authored rewards and the camp shop, including their save callbacks.
            yield return Tap("M00_REEF_CACHE");
            yield return Read();
            yield return Travel("coast-0");
            yield return Tap("M01_TREASURE");
            yield return Read();
            foreach (string id in new[] { "M01_GATHER_MEADOW", "berry-coast-0-0", "dew-coast-0-1" })
            { yield return Tap(id); yield return Read(); }
            yield return Travel("camp-0");
            yield return Tap("M00_SUPPLY_SHOP");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Shop));
            int coins = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            for (int i = 0; i < 5; i++) session.BuySupply("berry-treat");
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(5));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(coins - 40));
            session.ClosePanel();

            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False,
                "The free ruins branch was reached only after granting the Forest Seal.");
            yield return Tap("M03_CONDUIT");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M03_CONDUIT"), Is.False);
            Assert.That(session.Progress.completedFieldIds, Does.Not.Contain("M03_CONDUIT"));
            yield return Tap("M03_CRYSTAL_SNAIL_SIGN");
            yield return Read();
            yield return CaptureFrom("M03_CRYSTAL_SNAIL_SIGHTING", "wild-09", 1);
            Assert.That(HasAbility(ElementType.Crystal), Is.True);
            Assert.That(session.Party.Members.Single(member => member.speciesId == "wild-09").level, Is.InRange(4, 5));
            yield return Tap("M03_CONDUIT");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M03_CONDUIT"), Is.True);
            yield return Tap("M03_INDEX_DOOR");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-index"));
            yield return Tap("M03_INDEX_RECORD");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue));
            Assert.That(session.Progress.storyFlags, Does.Not.Contain("M03_INDEX_RECORD"),
                "Entering the archive marked its ancient page read before the traveler finished it.");
            var ancientPage = new List<string>();
            for (int page = 0; page < 12 && session.Panel == GamePanel.Dialogue; page++)
            {
                ancientPage.Add(session.DialogueText);
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore));
            Assert.That(string.Join("\n", ancientPage), Does.Contain("无焰灯芯"),
                "The real archive page did not introduce the wick legend before the final trial.");
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_INDEX_RECORD"));
            Assert.That(starter.awakened, Is.False, "Reading a legend activated the final transformation early.");
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero,
                "Reading the archive granted the altar's quest item early.");
            yield return Tap("M03_INDEX_EXIT");
            Assert.That(session.Progress.roomId, Is.EqualTo("tidal-0"));
            yield return Tap("M03_WATER_CHANNEL");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M03_WATER_CHANNEL"), Is.True);
            Assert.That(session.Progress.seals.Count, Is.Zero, "Operating either mechanism must not award a seal.");

            yield return Travel("coast-0");
            yield return Travel("glowglade-0");
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False,
                "A Tide starter and Crystal capture incorrectly supplied the Verdant ability.");
            yield return Travel("coast-0");
            yield return Tap("M01_FOREST_SCOUT_SIGN");
            yield return Read();
            yield return CaptureFrom("M01_ENCOUNTER_GRASS", "wild-01", 12);
            Assert.That(HasAbility(ElementType.Verdant), Is.True);
            DeployEarnedHelpers();
            yield return RestAtCamp();
            yield return Travel("coast-0");
            yield return Travel("glowglade-0");
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            yield return WinGuardian("glowglade-warden");
            Assert.That(session.Progress.seals.Count, Is.EqualTo(1));
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.True);
            Assert.That(starter.level, Is.GreaterThan(3), "Normal captures and a guardian victory awarded no growth.");
            Assert.That(starter.speciesId, Is.EqualTo("moatail-evolved"));

            yield return Travel("coast-0");
            yield return RestAtCamp();
            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            yield return RideFerry("M03_FLOATING_PLATFORMS", "M03_FLOATING_PLATFORMS_EAST");
            yield return WinGuardian("tidal-warden");
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.World.IsFieldOpen("C03_04"), Is.False);
            yield return RideFerry("M03_FLOATING_PLATFORMS_EAST", "M03_FLOATING_PLATFORMS");
            yield return Travel("coast-0");
            yield return RestAtCamp();
            yield return Tap("watcher");
            yield return Read();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Watcher));
            int beforeReunion = session.Party.Count;
            session.ReuniteStarter("moss-lumi");
            Assert.That(session.DialogueText, Does.Contain("花圃"));
            yield return Read();
            Assert.That(session.Party.Count, Is.EqualTo(beforeReunion));
            session.ReuniteStarter("crystal-gecko");
            Assert.That(session.DialogueText, Does.Contain("双棱纹"));
            Assert.That(session.Party.Count, Is.EqualTo(beforeReunion), "The companion should join after the reunion is read.");
            yield return Read();
            Assert.That(session.Party.Count, Is.EqualTo(beforeReunion + 1));
            Assert.That(session.Progress.storyFlags, Does.Contain("reunited:crystal-gecko"));
            session.ReuniteStarter("crystal-gecko");
            Assert.That(session.Party.Members.Count(member => member.speciesId == "crystal-gecko"), Is.EqualTo(1));
            session.ClosePanel();
            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            Assert.That(session.World.IsFieldOpen("M03_CONDUIT"), Is.True);
            yield return WinGuardian("crystal-warden");
            Assert.That(session.HasThreeSeals, Is.True);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));
            yield return Travel("lighthouse-0");
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.False,
                "Entering M04 must retain its actual three-seal insertion ritual.");
            Assert.That(session.Party.Members.All(member => member.level < 19), Is.True,
                "The fresh integration route silently became a seeded endgame fixture.");
            TestContext.WriteLine("Fresh three-seal party: " + string.Join(", ", session.Party.Members.Select(
                member => member.speciesId + " Lv" + member.level + " HP" + member.currentHp)));

            string[] ids = session.Party.Members.Select(member => member.instanceId).ToArray();
            int balance = session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            session.Save(false);
            RemoveSession(); yield return null;
            yield return CreateSession();
            session.ContinueJourney(); yield return null;
            CollectionAssert.AreEqual(ids, session.Party.Members.Select(member => member.instanceId));
            Assert.That(session.Inventory.GetCount(ShopCatalog.CurrencyItemId), Is.EqualTo(balance));
            Assert.That(session.Progress.roomId, Is.EqualTo("lighthouse-0"));
            Assert.That(session.Progress.seals.Count, Is.EqualTo(3));
            foreach (string field in new[] { "M02_ROOT_BRIDGE", "M03_CONDUIT", "M03_WATER_CHANNEL" })
                Assert.That(session.World.IsFieldOpen(field), Is.True, field);
            Assert.That(session.Progress.openingStage, Is.EqualTo((int)OpeningStage.Complete));
            Assert.That(session.Progress.chapterCompleted, Is.False);
            Assert.That(session.Progress.storyFlags, Does.Contain("M03_INDEX_RECORD"));
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.Zero);

            yield return CompleteLighthouse();
            yield return Travel("tidal-0");
            yield return Travel("coast-0");
            yield return Travel("camp-0");
            yield return Tap("M00_TRAVELER_HUT");
            Assert.That(session.Progress.roomId, Is.EqualTo("camp-hut"));
            yield return Tap("M00_HUT_JOURNAL");
            yield return Read();
            Assert.That(session.Progress.storyFlags, Does.Contain("chapter:reply-sent"));
            Assert.That(session.Progress.pendingStoryId, Is.Null);
            Assert.That(session.Inventory.GetCount("observer-core"), Is.EqualTo(1));
            TestContext.WriteLine("Fresh chapter completed, with the reply received by the offshore station.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MossLumiFreshSaveEvolvesInTheWaysideGrassAndRestoresTheForestBridge()
        {
            yield return CompleteOpening("moss-lumi");
            var starter = session.Party.Members.Single(member => member.isStarter);
            Assert.That(starter.level, Is.EqualTo(3));
            Assert.That(session.Party.Count, Is.EqualTo(2));
            Assert.That(HasAbility(ElementType.Verdant) && HasAbility(ElementType.Tide), Is.True);

            yield return Travel("coast-0");
            yield return Tap("M01_FOREST_SCOUT_SIGN");
            Assert.That(session.DialogueText, Does.Contain("露栗团鼠").And.Contain("莓果团"));
            yield return Read();
            yield return Tap("M01_ENCOUNTER_GRASS");
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
            Assert.That(session.Battle.IsCaptureLesson, Is.False);
            session.Act(BattleAction.Skill);
            Assert.That(session.Battle.Log.Any(line => line.Contains("藤光")), Is.True);
            for (int turn = 0; turn < 32 && session.Battle.Outcome == BattleOutcome.Ongoing; turn++)
                TakeCombatTurn();
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory), string.Join(" | ", session.Battle.Log));
            session.LeaveBattle();
            Assert.That(starter.level, Is.GreaterThanOrEqualTo(4));
            Assert.That(starter.speciesId, Is.EqualTo("moss-lumi-evolved"));

            yield return Travel("glowglade-0");
            yield return Tap("M02_SOUTH_ENTRY");
            yield return new WaitForSecondsRealtime(.18f);
            session.AdvanceDialogue();
            Assert.That(session.DialogueText, Does.Contain("藤角鹿").And.Contain("莓果团"));
            yield return Read();
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE") && session.World.IsFieldOpen("M02_SEAL_GATE"), Is.True);
            Assert.That(session.World.IsFieldOpen("M02_SANCTUARY_RETURN"), Is.False);
            Assert.That(session.Progress.seals.Count, Is.Zero);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator CrystalGeckoFreshSaveClearsTheRuinsBeforeTheForestAndFinishesTheChapter()
        {
            yield return CompleteOpening("crystal-gecko");
            var starter = session.Party.Members.Single(member => member.isStarter);
            Assert.That(starter.level, Is.EqualTo(3));
            Assert.That(HasAbility(ElementType.Crystal) && HasAbility(ElementType.Tide), Is.True);
            Assert.That(HasAbility(ElementType.Verdant), Is.False);

            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            yield return Tap("M03_CONDUIT");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M03_CONDUIT"), Is.True);
            yield return Tap("M03_WATER_CHANNEL");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M03_WATER_CHANNEL"), Is.True);
            Assert.That(session.Progress.seals.Count, Is.Zero);

            yield return Travel("coast-0");
            yield return Tap("M01_FOREST_SCOUT_SIGN");
            yield return Read();
            foreach (string id in new[] { "M01_GATHER_MEADOW", "berry-coast-0-0", "dew-coast-0-1", "M01_TREASURE" })
            { yield return Tap(id); yield return Read(); }
            yield return RestAtCamp();
            yield return Tap("M00_CAMPFIRE");
            var recipe = session.Recipes.Single(value => value.recipeId == "berry-treat");
            for (int i = 0; i < 3; i++) session.Craft(recipe);
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.EqualTo(3));
            session.ClosePanel();

            yield return Travel("coast-0");
            yield return CaptureFrom("M01_ENCOUNTER_GRASS", "wild-01", 12);
            Assert.That(session.Inventory.GetCount("berry-treat"), Is.LessThan(3));
            Assert.That(starter.speciesId, Is.EqualTo("crystal-gecko-evolved"));
            Assert.That(HasAbility(ElementType.Verdant), Is.True);

            Assert.That(session.Party.Deployed.Count, Is.EqualTo(3));
            yield return RestAtCamp();
            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            yield return Tap("M03_CRYSTAL_ARCHIVE");
            yield return Read();
            foreach (var id in new[] { "wild-10", "wild-11", "wild-12" })
            {
                Assert.That(FieldHabitatRecords.ReadFor(session.Progress, id).Single().Node.Id, Is.EqualTo("M03_CRYSTAL_ENCOUNTER"));
                Assert.That(session.Progress.adoptedSpeciesIds, Does.Not.Contain(id));
            }
            yield return Tap("M03_INDEX_DOOR");
            yield return Tap("M03_INDEX_RECORD");
            yield return Read();
            yield return Tap("M03_INDEX_EXIT");
            yield return WinGuardian("crystal-warden");
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False);
            yield return Travel("coast-0");
            yield return RestAtCamp();
            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            yield return Tap("M03_TIDE_TEMPLE");
            yield return Read();
            foreach (var id in new[] { "wild-07", "wild-08", "wild-09" })
                Assert.That(FieldHabitatRecords.ReadFor(session.Progress, id).Any(habitat => habitat.Node.Id == "M03_TIDE_ENCOUNTER"), Is.True);
            yield return Tap("M03_CISTERN_DOOR");
            yield return Tap("M03_CISTERN_RECORD");
            yield return Read();
            yield return Tap("M03_CISTERN_EXIT");
            yield return RideFerry("M03_FLOATING_PLATFORMS", "M03_FLOATING_PLATFORMS_EAST");
            yield return WinGuardian("tidal-warden");
            Assert.That(session.Progress.seals.Count, Is.EqualTo(2));
            Assert.That(session.Progress.seals.HasSeal("glowglade-warden"), Is.False);
            yield return RideFerry("M03_FLOATING_PLATFORMS_EAST", "M03_FLOATING_PLATFORMS");
            yield return Travel("coast-0");
            yield return RestAtCamp();
            yield return Travel("coast-0");
            yield return Travel("glowglade-0");
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            yield return Tap("M02_HIDDEN_CLEARING");
            yield return Read();
            yield return WinGuardian("glowglade-warden");
            Assert.That(session.HasThreeSeals, Is.True);
            yield return Travel("coast-0");
            yield return Travel("tidal-0");
            yield return Travel("lighthouse-0");
            yield return CompleteLighthouse();
            yield return Travel("tidal-0");
            yield return Travel("coast-0");
            yield return Travel("camp-0");
            yield return Tap("watcher");
            yield return Read();
            foreach (var id in new[] { "moss-lumi", "moatail" })
            {
                Assert.That(session.StarterReunionHint(id), Does.Contain("已有线索"));
                session.ReuniteStarter(id);
                yield return Read();
                var companion = session.Party.Members.Single(member => member.speciesId == id);
                Assert.That(companion.level, Is.EqualTo(5));
                Assert.That(companion.bond, Is.EqualTo(9));
                Assert.That(session.Progress.storyFlags, Does.Contain("reunited:" + id));
            }
            session.ClosePanel();
            yield return Tap("M00_TRAVELER_HUT");
            yield return Tap("M00_HUT_JOURNAL");
            yield return Read();
            Assert.That(session.Progress.storyFlags, Does.Contain("chapter:reply-sent"));
            Assert.That(session.Inventory.GetCount("observer-core"), Is.EqualTo(1));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator GlowgladeFirstRouteFollowsTheActualStateOfAFieldPartner()
        {
            yield return CompleteOpening();
            yield return Travel("coast-0");
            foreach (string id in new[] { "M01_GATHER_MEADOW", "berry-coast-0-0", "dew-coast-0-1", "M01_TREASURE" })
            {
                yield return Tap(id);
                yield return Read();
            }
            yield return RestAtCamp();
            yield return Tap("M00_CAMPFIRE");
            var recipe = session.Recipes.Single(value => value.recipeId == "berry-treat");
            for (int index = 0; index < 3; index++) session.Craft(recipe);
            session.ClosePanel();
            yield return Travel("coast-0");
            yield return Travel("glowglade-0");

            Assert.That(session.Objective, Does.Contain("南门巡路牌").And.Contain("西岔"));
            Assert.That(session.Objective, Does.Not.Contain("藤角鹿"));
            yield return Tap("M02_SOUTH_ENTRY");
            yield return Read();
            Assert.That(session.Objective, Does.Contain("萤火草甸").And.Contain("藤角鹿").And.Contain("莓果团"));
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False);

            yield return Travel("coast-0");
            yield return CaptureFrom("M01_ENCOUNTER_GRASS", "wild-01", 12);
            var helper = session.Party.Members.Single(member => member.speciesId == "wild-01");
            session.ToggleDeployment(helper);
            Assert.That(session.Party.DeployedIds, Does.Not.Contain(helper.instanceId));
            yield return Travel("glowglade-0");
            Assert.That(session.Objective, Does.Contain("北路").And.Contain("古树环庭"));

            helper.currentHp = 0;
            Assert.That(session.Objective, Does.Contain("倒下").And.Contain("Watcher"));
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.False);

            yield return Travel("coast-0");
            yield return RestAtCamp();
            yield return Tap("M00_STORAGE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.CenterReveal));
            session.FinishCenterReveal();
            yield return Tap("M00_CENTER_STORAGE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Storage));
            session.Deposit(helper);
            session.ClosePanel();
            yield return Tap("M00_CENTER_EXIT");
            yield return Travel("coast-0");
            yield return Travel("glowglade-0");
            Assert.That(session.Objective, Does.Contain("伙伴中心").And.Contain("归队"));

            yield return Travel("coast-0");
            yield return Travel("camp-0");
            yield return Tap("M00_STORAGE");
            yield return Tap("M00_CENTER_STORAGE");
            session.Withdraw(helper);
            session.ClosePanel();
            yield return Tap("M00_CENTER_EXIT");
            yield return Travel("coast-0");
            yield return Travel("glowglade-0");
            Assert.That(session.Objective, Does.Contain("古树环庭"));
            yield return Tap("M02_ANCIENT_GROVE");
            yield return Read();
            Assert.That(session.World.IsFieldOpen("M02_ROOT_BRIDGE"), Is.True);
            Assert.That(session.Objective, Does.Contain("森林封印门"));
        }

        private IEnumerator CompleteLighthouse()
        {
            yield return Tap("M04_CAMP");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Recover();
            session.ClosePanel();
            for (int placed = 0; placed < 3; placed++)
            {
                yield return Tap("M04_RESONANCE_PLAZA");
                Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(placed == 2 ? 1 : 0),
                    "The third placement must award its quest item before the altar dialogue is dismissed.");
                yield return Read();
                Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(placed == 2 ? 1 : 0),
                    "Only the actual third seal placement may award the unlit wick.");
            }
            Assert.That(session.Progress.storyFlags, Does.Contain("lighthouse:unlit-wick-recovered"));
            yield return Tap("M04_RESONANCE_PLAZA");
            yield return Read();
            Assert.That(session.Inventory.GetCount("unlit-wick"), Is.EqualTo(1), "The completed altar duplicated its reward.");
            session.Save(false);
            Assert.That(session.Saves.TryLoad(session.Catalog, out var altarSave, out var altarError), Is.True, altarError);
            int wickIndex = altarSave.inventoryItemIds.IndexOf("unlit-wick");
            Assert.That(wickIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(altarSave.inventoryCounts[wickIndex], Is.EqualTo(1));
            Assert.That(altarSave.storyFlags, Does.Contain("lighthouse:unlit-wick-recovered"));
            yield return Tap("M04_THREE_SEAL_GATE");
            var tower = root.GetComponentInChildren<DesignPackLighthouseScene>();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (tower.IsGateOpening && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(session.World.IsFieldOpen("M04_THREE_SEAL_GATE"), Is.True);
            yield return Read();
            yield return WinGuardian("lighthouse-warden");
            Assert.That(session.World.IsFieldOpen("M04_FINAL_THRESHOLD"), Is.True);
            yield return Tap("final-boss");
            yield return Read();
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.FinalBoss));

            for (int turn = 0; turn < 60 && session.Battle.Outcome == BattleOutcome.Ongoing
                && session.Battle.FinalStage != FinalBossStage.Silence; turn++)
                TakeCombatTurn();
            Assert.That(session.Battle.FinalStage, Is.EqualTo(FinalBossStage.Silence),
                "The earned party could not reach the final charge sequence: " + string.Join(" | ", session.Battle.Log));

            session.Act(BattleAction.Continue);
            Assert.That(session.Battle.CanUseFinalResonance, Is.True);
            session.Act(BattleAction.Resonance);
            Assert.That(session.Battle.HasReleasedFinalResonance, Is.True);
            for (int turn = 0; turn < 60 && session.Battle.Outcome == BattleOutcome.Ongoing; turn++)
                TakeCombatTurn();
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory),
                "The earned party could not finish the final trial: " + string.Join(" | ", session.Battle.Log));
            session.LeaveBattle();
            yield return Read();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Ending));
            Assert.That(session.Progress.chapterCompleted && tower.BeaconRelit, Is.True);
            Assert.That(session.World.IsFieldOpen("M04_RETURN_STAIRS"), Is.True);
            Assert.That(session.Party.Members.Single(member => member.isStarter).awakened, Is.True);
            yield return new WaitForSecondsRealtime(1.7f);
            session.ClosePanel();
        }

        private IEnumerator CompleteOpening(string starterId = "moatail")
        {
            session.NewJourney();
            Assert.That(session.Party.Count, Is.Zero);
            yield return Read();
            yield return Tap("watcher"); yield return Read();
            yield return Tap("shiguang"); yield return Read();
            yield return Tap(starterId); yield return Read();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Starter));
            session.ChooseStarter(starterId); yield return Read();
            foreach (string id in new[] { "berry-camp-0-0", "dew-camp-0-1" })
            { yield return Tap(id); yield return Read(); }
            yield return Tap("M00_CAMPFIRE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Craft(session.Recipes.Single(recipe => recipe.recipeId == "berry-treat"));
            yield return Read();
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.FollowGuide));
            Assert.That(session.Inventory.GetCount("resonance-capsule"), Is.EqualTo(1));
            yield return Travel("coast-0");
            yield return Tap("tutorial-coast-crab"); yield return Read();
            Assert.That(session.Battle.IsCaptureLesson, Is.True);
            session.Act(BattleAction.Attack);
            Assert.That(session.Battle.CaptureLessonWeakened, Is.True);
            session.Act(BattleAction.Feed, "berry-treat");
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Captured));
            session.LeaveBattle(); yield return Read();
            yield return Travel("camp-0");
            yield return Tap("watcher");
            var report = new List<string>();
            for (int page = 0; page < 12 && session.Panel == GamePanel.Dialogue; page++)
            {
                report.Add(session.DialogueText);
                yield return new WaitForSecondsRealtime(.18f);
                session.AdvanceDialogue();
            }
            string partner = session.Catalog[starterId].displayName;
            Assert.That(report.Any(line => line.Contains(partner) && line.Contains("四级") && line.Contains("进化")), Is.True,
                "The in-game handoff did not offer the current starter a practice path to its first evolution.");
            Assert.That(session.OpeningPhase, Is.EqualTo(OpeningStage.Complete));
            Assert.That(session.Party.Members.Any(member => member.speciesId == "wild-03"), Is.True);
        }

        private IEnumerator CaptureFrom(string nodeId, string wantedSpecies, int encounterLimit)
        {
            for (int encounter = 0; encounter < encounterLimit; encounter++)
            {
                yield return Tap(nodeId);
                Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle), nodeId);
                Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Wild));
                if (session.Battle.Wild.speciesId != wantedSpecies)
                {
                    session.Act(BattleAction.Flee); session.LeaveBattle();
                    yield return Read(); continue;
                }
                // Repeated food builds trust without accidentally defeating the sought helper.
                for (int attempt = 0; attempt < 12 && session.Battle.Outcome == BattleOutcome.Ongoing; attempt++)
                {
                    string food = session.Inventory.GetCount("berry-treat") > 0 ? "berry-treat" : "berry";
                    if (session.Inventory.GetCount(food) > 0) session.Act(BattleAction.Feed, food);
                    else if (session.Inventory.GetCount("resonance-capsule") > 0) session.Act(BattleAction.Capture);
                    else Assert.Fail("Earned supplies ran out while seeking " + wantedSpecies + ".");
                }
                Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Captured),
                    "Normal capture rolls or low-level survival blocked " + wantedSpecies + ": "
                    + string.Join(" | ", session.Battle.Log));
                session.LeaveBattle(); yield return Read();
                Assert.That(session.Party.Members.Any(member => member.speciesId == wantedSpecies), Is.True);
                yield break;
            }
            Assert.Fail("Authored encounter pool did not offer " + wantedSpecies + " within " + encounterLimit + " ordinary attempts.");
        }

        private void DeployEarnedHelpers()
        {
            session.OpenParty();
            var crab = session.Party.Members.Single(member => member.speciesId == "wild-03");
            var verdant = session.Party.Members.Single(member => member.speciesId == "wild-01");
            session.ToggleDeployment(crab);
            session.ToggleDeployment(verdant);
            session.ReturnFromParty();
            CollectionAssert.AreEquivalent(new[] { "wild-01", "wild-09", session.Party.Members.Single(member => member.isStarter).speciesId },
                session.Party.Deployed.Select(member => member.speciesId));
        }

        private IEnumerator WinGuardian(string id)
        {
            int priorSeals = session.Progress.seals.Count;
            yield return Tap(id);
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Dialogue), "The trial introduction was skipped.");
            Assert.That(session.Battle, Is.Null);
            yield return Read();
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Battle));
            Assert.That(session.Battle.Kind, Is.EqualTo(BattleKind.Guardian));
            Assert.That(session.Battle.Wild.speciesId, Is.EqualTo(id));
            for (int action = 0; action < 90 && session.Battle.Outcome == BattleOutcome.Ongoing; action++)
                TakeCombatTurn();
            Assert.That(session.Battle.Outcome, Is.EqualTo(BattleOutcome.Victory),
                "Earned party could not clear " + id + ": " + string.Join(" | ", session.Battle.Log));
            session.LeaveBattle(); yield return Read();
            Assert.That(session.Progress.seals.HasSeal(id), Is.True);
            Assert.That(session.Progress.seals.Count, Is.EqualTo(priorSeals + 1));
            TestContext.WriteLine("Earned guardian victory: " + id);
        }

        private void TakeCombatTurn()
        {
            int messages = session.Battle.Log.Count;
            session.Act(session.Battle.TideWaveIncoming ? BattleAction.Defend : BattleAction.Skill);
            if (session.Battle.Log.Count == messages) session.Act(BattleAction.Attack);
        }

        private IEnumerator RestAtCamp()
        {
            if (session.Progress.roomId != "camp-0") yield return Travel("camp-0");
            yield return Tap("M00_CAMPFIRE");
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Campfire));
            session.Recover(); session.ClosePanel();
            Assert.That(session.Party.Members.All(member => member.currentHp == CreatureInstance.MaxHp(session.Catalog[member.speciesId], member.level)), Is.True);
        }

        private IEnumerator RideFerry(string from, string to)
        {
            yield return Tap(from);
            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            Assert.That(ferry.IsRiding, Is.True, "The tide island must be entered by its powered floating platform.");
            float until = Time.realtimeSinceStartup + 6f;
            while (ferry.IsMoving && Time.realtimeSinceStartup < until) yield return null;
            Assert.That(ferry.IsMoving || ferry.IsRiding, Is.False);
            Assert.That(Vector2.Distance(session.PlayerTransform.position, Target(to).transform.position), Is.LessThan(.04f));
        }

        private IEnumerator Travel(string room)
        {
            string from = session.Progress.roomId;
            var exit = DesignPackCatalog.GetExit(from, room);
            Assert.That(exit, Is.Not.Null, "No authored exit from " + from + " to " + room);
            var map = session.World.GetBounds(from);
            var target = session.World.Interactions.Single(value => value.Kind == "exit" && value.Id == room
                && session.World.GetRoomId(value.transform.position) == from);
            Vector2 inward = (map.center - exit.TriggerRect.center).normalized;
            // Stay outside the automatic trigger, so the real E interaction performs the transition.
            Vector2 point = exit.TriggerRect.center;
            if (Mathf.Abs(inward.x) > Mathf.Abs(inward.y))
                point += new Vector2(Mathf.Sign(inward.x) * (exit.TriggerRect.width * .5f + .72f), 0f);
            else point += new Vector2(0f, Mathf.Sign(inward.y) * (exit.TriggerRect.height * .5f + .72f));
            Stage(point);
            yield return new WaitForSecondsRealtime(.26f);
            Assert.That(session.Progress.roomId, Is.EqualTo(from), "Arrival staging accidentally auto-travelled.");
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            Assert.That(sensor.Current, Is.SameAs(target), from + " -> " + room);
            Assert.That(sensor.TryInteractCurrent(), Is.True);
            Assert.That(session.Progress.roomId, Is.EqualTo(room), "The normal exit rejected " + from + " -> " + room);
            yield return new WaitForSecondsRealtime(.26f);
        }

        private IEnumerator Tap(string id)
        {
            Assert.That(session.Panel, Is.EqualTo(GamePanel.Explore), "World input unavailable before " + id);
            var target = Target(id);
            Assert.That(target.CanInteract, Is.True, id + " is depleted or story-locked.");
            Assert.That(session.World.GetRoomId(target.transform.position), Is.EqualTo(session.Progress.roomId),
                "A remote interaction would bypass map progression: " + id);
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            var bounds = session.World.GetBounds(session.Progress.roomId);
            var sensor = session.PlayerTransform.GetComponent<PlayerInteractionSensor>();
            foreach (Vector2 offset in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up,
                new Vector2(-.7f, -.7f), new Vector2(.7f, -.7f) })
            {
                Vector2 point = (Vector2)target.transform.position + offset * .8f;
                if (!PlayerFootprintSafety.IsClear(feet, point, bounds)) continue;
                Stage(point);
                yield return new WaitForSecondsRealtime(.26f);
                if (sensor.Current != target) continue;
                Assert.That(sensor.TryInteractCurrent(), Is.True, id);
                yield break;
            }
            Assert.Fail("No clear-foot sensor approach to " + id + "; current=" + (sensor.Current as Component)?.name);
        }

        private void Stage(Vector2 point)
        {
            var feet = session.PlayerTransform.GetComponent<CapsuleCollider2D>();
            Assert.That(PlayerFootprintSafety.IsClear(feet, point, session.World.GetBounds(session.Progress.roomId)), Is.True,
                "Staged foot position is blocked: " + point);
            var body = session.PlayerTransform.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = point; body.transform.position = point;
            Physics2D.SyncTransforms();
        }

        private bool HasAbility(ElementType element) => session.Party.Members.Any(member => member.currentHp > 0
            && session.Catalog[member.speciesId].primaryElement == element);
        private WorldInteraction Target(string id)
        {
            var target = session.World.Interactions.SingleOrDefault(value => value.Id == id);
            Assert.That(target, Is.Not.Null, "Missing active world interaction " + id);
            return target;
        }
        private IEnumerator Read() => OpeningTestDriver.FinishDialogue(session);

        private IEnumerator CreateSession()
        {
            root = new GameObject("Isolated fresh ability journey");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = directory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(directory, "chapter-01.json")));
        }

        private void RemoveSession()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!cameras.ContainsKey(camera)) Object.Destroy(camera.gameObject);
        }
    }
}

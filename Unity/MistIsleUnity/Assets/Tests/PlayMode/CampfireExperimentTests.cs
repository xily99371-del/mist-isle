using System;
using System.Collections;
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

namespace MistIsle.Tests
{
    public sealed class CampfireExperimentTests
    {
        private string saveDirectory;
        private GameObject root;
        private Camera originalCamera;
        private GameSession session;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "MistIsle-Campfire-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(saveDirectory);
            originalCamera = Camera.main;
            if (originalCamera != null) originalCamera.enabled = false;
            yield return StartSession();
        }

        [UnityTest]
        public IEnumerator DiscoverTwoDistinctMaterialsSpendOnceAndKeepTheExactRecipesAfterRestart()
        {
            var oldSave = new WorldSaveData
            {
                openingStage = (int)OpeningStage.Complete,
                captureTutorialCompleted = true,
                selectedStarterSpeciesId = "moss-lumi"
            };
            oldSave.roster.Add(new CreatureInstance(session.Catalog["moss-lumi"], 4, true));
            oldSave.inventoryItemIds.AddRange(new[] { "berry", "dew", "shell" });
            oldSave.inventoryCounts.AddRange(new[] { 4, 3, 1 });
            Assert.That(session.Saves.Save(oldSave, out var error), Is.True, error);
            session.ContinueJourney();
            Assert.That(session.CampfireNotebook, Is.Empty);
            Assert.That(session.TryCampfireExperiment(3), Is.Null, "Trial is unavailable outside a campfire");
            session.SetPanel(GamePanel.Campfire);
            Assert.That(session.TryCampfireExperiment(1), Is.Null, "One raw material cannot discover a recipe");
            Assert.That(session.TryCampfireExperiment(17), Is.Null, "No crystal was brought to the fire");
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(4));

            var first = session.TryCampfireExperiment(3);
            Assert.That(first, Is.Not.Null);
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(3));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(2));
            string output = first.outputItemId;
            Assert.That(session.Inventory.GetCount(output), Is.EqualTo(1));
            var different = session.TryCampfireExperiment(5);
            Assert.That(different, Is.Not.Null);
            Assert.That(different.outputItemId, Is.Not.EqualTo(output));
            Assert.That(session.Progress.campfireDiscoveries.Count, Is.EqualTo(2));

            yield return StopSession();
            yield return StartSession();
            session.ContinueJourney();
            session.SetPanel(GamePanel.Campfire);
            var reloaded = session.FindCampfireMixture(3);
            Assert.That(reloaded, Is.Not.Null);
            Assert.That(reloaded.outputItemId, Is.EqualTo(output));
            Assert.That(session.CampfireNotebook.First(), Is.SameAs(reloaded));
            session.Craft(reloaded);
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount(output), Is.EqualTo(2));
            Assert.That(session.TryCampfireExperiment(3).outputItemId, Is.EqualTo(output));
            Assert.That(session.Inventory.GetCount(output), Is.EqualTo(3));
            Assert.That(session.TryCampfireExperiment(3), Is.Null);
            Assert.That(session.Progress.campfireDiscoveries.Count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator RepeatedPortionsHaveAnOrderIndependentRecipeAndKeepOldRecipesIntact()
        {
            // Exercise the same internal selection helper as the campfire ingredient controls.
            var selectionType = typeof(CampfireDiscovery).Assembly.GetType("MistIsle.Items.CampfireExperiments", true);
            var select = (Func<int, int, int, int>)selectionType.GetMethod("WithMaterialQuantity")
                .CreateDelegate(typeof(Func<int, int, int, int>));
            int twoBerries = select(0, 0, 2);
            int berriesThenDew = select(twoBerries, 1, 1);
            int dewThenBerries = select(select(0, 1, 1), 0, 2);
            Assert.That(berriesThenDew, Is.EqualTo(dewThenBerries));
            Assert.That(select(berriesThenDew, 0, 1), Is.EqualTo(3));
            Assert.That(select(berriesThenDew, 1, 0), Is.EqualTo(twoBerries));
            Assert.That(select(twoBerries, 0, 0), Is.Zero);

            var oldSave = new WorldSaveData
            {
                openingStage = (int)OpeningStage.Complete,
                captureTutorialCompleted = true,
                selectedStarterSpeciesId = "moss-lumi"
            };
            oldSave.roster.Add(new CreatureInstance(session.Catalog["moss-lumi"], 4, true));
            oldSave.inventoryItemIds.AddRange(new[] { "berry", "dew", "shell" });
            oldSave.inventoryCounts.AddRange(new[] { 6, 2, 1 });
            oldSave.campfireDiscoveries.Add(new CampfireDiscovery { materialMask = 3, outputItemId = "berry-glaze" });
            Assert.That(session.Saves.Save(oldSave, out var error), Is.True, error);
            session.ContinueJourney();
            session.SetPanel(GamePanel.Campfire);
            Assert.That(session.FindCampfireMixture(3).recipeId, Is.EqualTo("campfire-experiment-3"));

            Assert.That(session.TryCampfireExperiment(select(0, 2, 2)), Is.Null, "One shell is insufficient for two portions.");
            Assert.That(session.TryCampfireExperiment(select(berriesThenDew, 1, 2)), Is.Null, "Four portions are invalid even with enough stock.");
            Assert.That(session.Inventory.GetCount("shell"), Is.EqualTo(1));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(6));
            Assert.That(session.Progress.campfireDiscoveries.Count, Is.EqualTo(1));
            Assert.That(session.CampfireExperimentRequirement(select(0, 0, 3)), Is.Null, "Three portions may all use the same ingredient.");

            var repeated = session.TryCampfireExperiment(twoBerries);
            Assert.That(repeated, Is.Not.Null);
            Assert.That(repeated.ingredients.Single().amount, Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(4));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(2));
            string repeatedOutput = repeated.outputItemId;

            var mixed = session.TryCampfireExperiment(dewThenBerries);
            Assert.That(mixed, Is.Not.Null);
            Assert.That(mixed.recipeId, Is.Not.EqualTo(repeated.recipeId).And.Not.EqualTo("campfire-experiment-3"));
            string mixedOutput = mixed.outputItemId;
            Assert.That(session.Inventory.GetCount("berry"), Is.EqualTo(2));
            Assert.That(session.Inventory.GetCount("dew"), Is.EqualTo(1));

            yield return StopSession();
            yield return StartSession();
            session.ContinueJourney();
            session.SetPanel(GamePanel.Campfire);
            Assert.That(session.FindCampfireMixture(3).outputItemId, Is.EqualTo("berry-glaze"));
            Assert.That(session.FindCampfireMixture(twoBerries).outputItemId, Is.EqualTo(repeatedOutput));
            var reloaded = session.FindCampfireMixture(berriesThenDew);
            Assert.That(reloaded.outputItemId, Is.EqualTo(mixedOutput));
            int beforeReplay = session.Inventory.GetCount(mixedOutput);
            session.Craft(reloaded);
            Assert.That(session.Inventory.GetCount("berry"), Is.Zero);
            Assert.That(session.Inventory.GetCount("dew"), Is.Zero);
            Assert.That(session.Inventory.GetCount(mixedOutput), Is.EqualTo(beforeReplay + 1));
            Assert.That(session.TryCampfireExperiment(twoBerries), Is.Null);
            Assert.That(session.Progress.campfireDiscoveries.Count, Is.EqualTo(3));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return StopSession();
            if (originalCamera != null) originalCamera.enabled = true;
            if (saveDirectory != null && Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private IEnumerator StartSession()
        {
            root = new GameObject("Campfire Experiment Test");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = saveDirectory;
            yield return null;
        }

        private IEnumerator StopSession()
        {
            if (root != null)
            {
                var camera = Camera.main;
                if (camera != null && camera != originalCamera) Object.Destroy(camera.gameObject);
                Object.Destroy(root);
                root = null;
                yield return null;
            }
        }
    }
}

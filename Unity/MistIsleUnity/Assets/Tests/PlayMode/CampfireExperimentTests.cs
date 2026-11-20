using System;
using System.Collections;
using System.IO;
using System.Linq;
using MistIsle.Creatures;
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

        [UnityTest]
        public IEnumerator DiscoverTwoDistinctMaterialsSpendOnceAndKeepTheExactRecipesAfterRestart()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "MistIsle-Campfire-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(saveDirectory);
            originalCamera = Camera.main;
            if (originalCamera != null) originalCamera.enabled = false;
            yield return StartSession();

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

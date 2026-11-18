using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MistIsle.Creatures;
using MistIsle.Runtime;
using MistIsle.World;
using NUnit.Framework;
using UnityEngine;

namespace MistIsle.Tests
{
    public sealed class MapTravelSaveTests
    {
        private Dictionary<string, CreatureSpecies> catalog;
        private string directory;

        [SetUp]
        public void SetUp()
        {
            catalog = GameCatalog.CreateSpecies();
            directory = Path.Combine(Path.GetTempPath(), "MistIsle-MapTravelSave-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var species in catalog.Values) UnityEngine.Object.DestroyImmediate(species);
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(directory);
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(full).StartsWith("MistIsle-MapTravelSave-", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to remove an unverified travel-save test directory.");
            if (Directory.Exists(full)) Directory.Delete(full, true);
        }

        private WorldSaveData Journey()
        {
            var data = new WorldSaveData { selectedStarterSpeciesId = "moss-lumi", roomId = "coast-0",
                openingStage = (int)OpeningStage.Complete, captureTutorialCompleted = true, hasPosition = true,
                playerX = 296f, playerY = 52.8f };
            var partner = new CreatureInstance(catalog["moss-lumi"], 7, true) { bond = 31, experience = 9 };
            data.roster.Add(partner); data.deployedIds.Add(partner.instanceId);
            data.storedRoster.Add(new CreatureInstance(catalog["wild-03"], 4, false));
            data.inventoryItemIds.Add("resonance-capsule"); data.inventoryCounts.Add(6);
            data.seals.RecordGuardianVictory("glowglade-warden");
            return data;
        }

        [Test]
        public void SchemaFourWithoutTheOptionalListLoadsWithoutChangingItsOriginalFileOrJourney()
        {
            var store = new ChapterSaveStore(directory);
            var before = Journey();
            string json = JsonUtility.ToJson(before).Replace(",\"mapReturnPoints\":[]", "");
            Assert.That(json, Does.Not.Contain("mapReturnPoints"));
            File.WriteAllText(store.Path, json, new UTF8Encoding(false));
            byte[] original = File.ReadAllBytes(store.Path);
            Assert.That(store.TryLoad(catalog, out var loaded, out var reason), Is.True, reason);
            Assert.That(loaded.mapReturnPoints, Is.Empty);
            Assert.That(JsonUtility.ToJson(loaded.roster[0]), Is.EqualTo(JsonUtility.ToJson(before.roster[0])));
            Assert.That(JsonUtility.ToJson(loaded.storedRoster[0]), Is.EqualTo(JsonUtility.ToJson(before.storedRoster[0])));
            Assert.That(loaded.inventoryCounts, Is.EqualTo(before.inventoryCounts));
            Assert.That(loaded.seals.HasSeal("glowglade-warden"), Is.True);
            Assert.That(loaded.playerX, Is.EqualTo(before.playerX));
            Assert.That(loaded.schemaVersion, Is.EqualTo(4));
            Assert.That(loaded.mapContentVersion, Is.EqualTo(1));
            Assert.That(File.ReadAllBytes(store.Path), Is.EqualTo(original));
        }

        [Test]
        public void DistinctExitMemoriesRoundTripAsMapLocalCoordinates()
        {
            var store = new ChapterSaveStore(directory);
            var before = Journey();
            before.mapReturnPoints.Add(new MapReturnPoint { roomId = "coast-0", sourceExitId = "NORTH_01", localX = 40.5f, localY = 52.8f });
            before.mapReturnPoints.Add(new MapReturnPoint { roomId = "coast-0", sourceExitId = "EAST_01", localX = 76.4f, localY = 30.2f });
            Assert.That(store.Save(before, out var reason), Is.True, reason);
            Assert.That(store.TryLoad(catalog, out var loaded, out reason), Is.True, reason);
            Assert.That(loaded.mapReturnPoints.Count, Is.EqualTo(2));
            Assert.That(loaded.mapReturnPoints[0].localX, Is.EqualTo(40.5f));
            Assert.That(loaded.mapReturnPoints[1].localY, Is.EqualTo(30.2f));
            Assert.That(loaded.mapReturnPoints.Select(value => value.sourceExitId), Is.EquivalentTo(new[] { "NORTH_01", "EAST_01" }));
        }

        [Test]
        public void InvalidAndDuplicateEntriesDoNotDiscardThePartyOrOtherValidMemories()
        {
            var data = Journey();
            data.mapReturnPoints.AddRange(new[] { null,
                new MapReturnPoint { roomId = "coast-0", sourceExitId = "EAST_01", localX = 75f, localY = 28f },
                new MapReturnPoint { roomId = "coast-0", sourceExitId = "EAST_01", localX = 76f, localY = 30f },
                new MapReturnPoint { roomId = "coast-0", sourceExitId = "NORTH_01", localX = float.NaN },
                new MapReturnPoint { roomId = "camp-0", sourceExitId = "EAST_01", localY = float.PositiveInfinity },
                new MapReturnPoint { roomId = "", sourceExitId = "WEST_01" },
                new MapReturnPoint { roomId = "tidal-0", sourceExitId = "" } });
            ChapterSaveStore.Validate(data, catalog);
            Assert.That(data.mapReturnPoints.Count, Is.EqualTo(1));
            Assert.That(data.mapReturnPoints[0].localX, Is.EqualTo(76f));
            Assert.That(data.roster.Count, Is.EqualTo(1));
            Assert.That(data.inventoryCounts.Single(), Is.EqualTo(6));
        }

        [Test]
        public void LegacyMapMigrationClearsOnlyObsoleteCoordinatesIncludingOptionalReturnMemory()
        {
            var data = Journey(); data.schemaVersion = 3; data.roomId = "crystal-1";
            data.mapReturnPoints.Add(new MapReturnPoint { roomId = "crystal-1", sourceExitId = "WEST_01", localX = 3f, localY = 4f });
            string partner = JsonUtility.ToJson(data.roster.Single());
            ChapterSaveStore.Validate(data, catalog);
            Assert.That(data.mapReturnPoints, Is.Empty);
            Assert.That(data.roomId, Is.EqualTo("tidal-0"));
            Assert.That(data.hasPosition, Is.False);
            Assert.That(JsonUtility.ToJson(data.roster.Single()), Is.EqualTo(partner));
            Assert.That(data.inventoryCounts.Single(), Is.EqualTo(6));
        }
    }
}

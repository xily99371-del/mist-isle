using System;
using System.Collections.Generic;
using MistIsle.Creatures;
using MistIsle.Items;

namespace MistIsle.World
{
    [Serializable]
    public sealed class WorldSaveData
    {
        public const int CurrentSchemaVersion = 4;
        public int schemaVersion = CurrentSchemaVersion;
        public string lastSceneId = "coastal-camp";
        public string selectedStarterSpeciesId;
        public List<CreatureInstance> roster = new List<CreatureInstance>();
        public List<CreatureInstance> storedRoster = new List<CreatureInstance>();
        public SealProgression seals = new SealProgression();
        public List<string> inventoryItemIds = new List<string>();
        public List<int> inventoryCounts = new List<int>();
        public bool captureTutorialCompleted;
        public string roomId = "camp-0";
        public float playerX;
        public float playerY;
        public bool hasPosition;
        public List<string> deployedIds = new List<string>();
        public List<string> collectedNodeIds = new List<string>();
        public List<string> discoveredSpeciesIds = new List<string>();
        public List<string> completedFieldIds = new List<string>();
        public bool chapterCompleted;
        public float playSeconds;
        public int openingStage;
        public int mapContentVersion = 1;
        public List<string> storyFlags = new List<string>();
        public List<string> visitedMapIds = new List<string>();
        public List<string> openedChestIds = new List<string>();
        public List<NodeRefreshState> nodeRefreshStates = new List<NodeRefreshState>();
        public string pendingStoryId;
        // Optional schema-4 extension. Coordinates are local to the map, independently for each exit.
        public List<MapReturnPoint> mapReturnPoints = new List<MapReturnPoint>();
        public List<CompanionNurseryPlot> nurseryPlots = new List<CompanionNurseryPlot>();
        public List<string> adoptedSpeciesIds = new List<string>();
        public List<int> claimedCollectionRewards = new List<int>();
        public string followingCompanionId;
        public List<CampfireDiscovery> campfireDiscoveries = new List<CampfireDiscovery>();
    }

    public enum CompanionNurseryCrop { Berries, ForestHerbs, TidewindGrass }

    [Serializable]
    public sealed class CompanionNurseryPlot
    {
        public int index;
        public long readyAtUtc;
        // Existing schema-4 plots only recorded forestHerbs. Missing crop defaults to berries.
        public CompanionNurseryCrop crop;
        public bool forestHerbs;
        public CompanionNurseryCrop Crop => forestHerbs ? CompanionNurseryCrop.ForestHerbs : crop;
    }

    [Serializable]
    public sealed class NodeRefreshState
    {
        public string id;
        public long availableAtUtc;
    }

    [Serializable]
    public sealed class MapReturnPoint
    {
        public string roomId;
        public string sourceExitId;
        public float localX;
        public float localY;
    }
}

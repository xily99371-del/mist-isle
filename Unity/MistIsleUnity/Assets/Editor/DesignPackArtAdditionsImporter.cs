#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MistIsle.Editor
{
    /// <summary>Only new standalone map additions. Original handoff files and the historical importer stay untouched.</summary>
    public static class DesignPackArtAdditionsImporter
    {
        private const string Source = "Assets/Art/MapDesignAdditions/Source/";
        private const string Output = "Assets/Resources/Art/MapDesignAdditions/";
        private const string ItemOutput = "Assets/Resources/Art/UI/Items/";
        private static readonly string[] InventoryIcons = {
            "berry", "dew", "berry-treat", "resonance-capsule", "camp-token", "unlit-wick",
            "observer-core", "lighthouse-relic", "lighthouse-stew"
        };
        private static readonly string[] ExperimentIcons = { "berry-glaze", "tide-salt", "sprout-compost" };
        private static readonly string[] SceneArtwork = {
            "TravelerHutBackWallV1", "TravelerHutFloorV1", "TravelerHutCompassRugV1",
            "TidewindLookoutDeckV1", "ForestGuardianDaisV1", "IslandStoneColumnV1",
            "CoastalSlateFaceV1", "CampNorthwestLookoutV1", "CampHutStoneStairV1", "ThreeSealGateLeafV1",
            "CoastalPartnerHallV1", "CoastalNurseryTroughV1"
        };
        private static readonly (string Name, RectInt Crop)[] ForestProps = {
            ("ForestOak", new RectInt(0,18,83,91)),
            ("ForestAmberOak", new RectInt(83,18,73,91)),
            ("ForestRoseOak", new RectInt(157,18,75,91)),
            ("ForestFir", new RectInt(234,20,63,89)),
            ("ForestShrub", new RectInt(299,23,65,70)),
            ("ForestStump", new RectInt(242,119,55,40)),
            ("ForestGlowFlowers", new RectInt(131,119,46,39))
        };
        private static string backupFolder;

        [MenuItem("Mist Isle/Design Pack/Import Art Additions")]
        public static void ImportAdditions()
        {
            Import(Source + "SupplyShopV1-source.png", null, "SupplyShopV1");
            ImportHarborCamp();
            ImportTidewindEasternRuins();
            ImportTidewindHeadwater();
            ImportForestGroveTerrace();
            ImportForestWaterfall();
            ImportTwinSealCauseway();
            ImportTideSluiceHeadwall();
            ImportCrystalConduit();
            ImportLighthouseCrossing();
            ImportLighthouseResonanceTerrace();
            ImportLighthouseResonanceEastJoin();
            ImportLighthouseGateEastAscent();
            ImportLighthouseSummit();
            ImportLighthouseSurf();
            ImportRuinsArrival();
            ImportSouthCauseway();
            ImportRuinsCanalBank();
            ImportRuinsTideCourt();
            ImportForestSanctuary();
            ImportOpeningRoutes();
            ImportCrystalSealCourt();
            ImportLighthouseLowerWalk();
            ImportTideCourtReturn();
            ImportLighthouseEasternDescent();
            ImportLowGrassGround();
            ImportCampWharfJoin();
            Import(Source + "StorageShedV1-source.png", null, "StorageShedV1");
            Import(Source + "GuideStationV1-source.png", null, "GuideStationV1");
            Import(Source + "ShellBankV1-source.png", null, "ShellBankV1");
            Import(Source + "CrystalClusterV1-source.png", null, "CrystalClusterV1");
            Import(Source + "AncientGroveTreeV1-source.png", null, "AncientGroveTreeV1");
            Import(Source + "RootBridgeV1-source.png", null, "RootBridgeV1");
            Import(Source + "TideTempleColonnadeV1-source.png", null, "TideTempleColonnadeV1");
            Import(Source + "CrystalArchiveFacadeV1-source.png", null, "CrystalArchiveFacadeV1");
            Import(Source + "ThreeSealArchV1-source.png", null, "ThreeSealArchV1");
            Import(Source + "LighthouseTowerUnlitV2-source.png", null, "LighthouseTowerUnlitV2");
            Import(Source + "LighthouseCloisterArchV1-source.png", null, "LighthouseCloisterArchV1");
            ImportLighthouseEastLookout();
            ImportLighthouseWestCloister();
            ImportForestMeadow();
            ImportForestEastSpring();
            ImportWestForestGlade();
            ImportWayfinderArchitecture();
            ImportArchiveAndInventory();
            ImportExperimentIcons();
            ImportTideCanal();
            Import(Source + "TidewindFootbridgeV1-source.png", null, "TidewindFootbridgeV1");
            Import(Source + "TidewindLookoutScopeV1-source.png", null, "TidewindLookoutScopeV1");
            Import(Source + "ForestSealGateV1-source.png", null, "ForestSealGateV1");
            Import(Source + "TravelerHutBedV1-source.png", null, "TravelerHutBedV1");
            Import(Source + "TravelerHutDeskV1-source.png", null, "TravelerHutDeskV1");
            foreach (string art in SceneArtwork)
                Import(Source + art + "-source.png", null, art);
            foreach (var prop in ForestProps)
                Import(Source + "ApprovedForestNatureAtlas.png", prop.Crop, prop.Name, prop.Crop.yMin < 100);
            // Top-left rectangles were reviewed against the real 774x274 transparent atlas, not its approximate manifest.
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(638, 0, 126, 156), "Lighthouse");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(388, 111, 122, 109), "StoneArch");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(123, 171, 154, 96), "Bridge");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(0, 171, 122, 96), "Dock");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(467, 220, 52, 42), "CoastalPatrolChest");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(526, 151, 115, 112), "IslandSealPlatform");
            Import(Source + "ApprovedEnvironmentAtlas.png", new RectInt(646, 164, 109, 99), "IslandStoneSteps");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("MIST_ISLE_DESIGN_ADDITIONS: independent props imported with real alpha, 16PPU and bottom pivots.");
        }

        public static void ImportForestGroveTerrace()
        {
            Import(Source + "ForestGroveTerraceV1-source.png", null, "ForestGroveTerraceV1");
            Validate("ForestGroveTerraceV1");
        }

        public static void ImportForestWaterfall()
        {
            Import(Source + "ForestWaterfallCurtainV1-source.png", null, "ForestWaterfallCurtainV1");
            Import(Source + "ForestWaterfallOverlookV1-source.png", null, "ForestWaterfallOverlookV1");
            ValidateForestWaterfall();
        }

        public static void ImportTwinSealCauseway()
        {
            Import(Source + "TwinSealCausewayV1-source.png", null, "TwinSealCausewayV1");
            Validate("TwinSealCausewayV1");
        }

        public static void ImportTideSluiceHeadwall()
        {
            Import(Source + "TideSluiceHeadwallV1-source.png", null, "TideSluiceHeadwallV1");
            Validate("TideSluiceHeadwallV1");
        }

        public static void ImportCrystalConduit()
        {
            Import(Source + "CrystalConduitReceiverV1-source.png", null, "CrystalConduitReceiverV1", cutoutLongSide: 304);
            Import(Source + "CrystalConduitBridgeV1-source.png", null, "CrystalConduitBridgeV1", cutoutLongSide: 384);
            ValidateCrystalConduit();
        }

        private static void ValidateCrystalConduit()
        {
            Validate("CrystalConduitReceiverV1");
            Validate("CrystalConduitBridgeV1");
        }

        public static void ImportLighthouseCrossing()
        {
            Import(Source + "NorthSealProcessionalStairsV1-source.png", null, "NorthSealProcessionalStairsV1", cutoutLongSide: 488);
            Import(Source + "LighthouseSouthLandingArchV1-source.png", null, "LighthouseSouthLandingArchV1", cutoutLongSide: 608);
            ValidateLighthouseCrossing();
        }

        private static void ValidateLighthouseCrossing()
        {
            Validate("NorthSealProcessionalStairsV1");
            Validate("LighthouseSouthLandingArchV1");
        }

        public static void ImportLighthouseResonanceTerrace()
        {
            Import(Source + "LighthouseResonanceTerraceV1-source.png", null, "LighthouseResonanceTerraceV1", cutoutLongSide: 920);
            Validate("LighthouseResonanceTerraceV1");
        }

        public static void ImportLighthouseResonanceEastJoin()
        {
            Import(Source + "LighthouseResonanceEastJoinV1-source.png", null, "LighthouseResonanceEastJoinV1", cutoutLongSide: 568);
            Validate("LighthouseResonanceEastJoinV1");
        }

        public static void ImportLighthouseGateEastAscent()
        {
            Import(Source + "LighthouseGateEastAscentV1-source.png", null, "LighthouseGateEastAscentV1", cutoutLongSide: 648);
            Validate("LighthouseGateEastAscentV1");
        }

        public static void ImportLighthouseSummit()
        {
            Import(Source + "LighthouseSummitDaisV1-source.png", null, "LighthouseSummitDaisV1", cutoutLongSide: 1056);
            Import(Source + "LighthouseAshlarStairV1-source.png", null, "LighthouseAshlarStairV1", cutoutLongSide: 488);
            ValidateLighthouseSummit();
        }

        public static void ImportLighthouseSurf()
        {
            Import(Source + "LighthouseBreakerFoamV1-source.png", null, "LighthouseBreakerFoamV1", cutoutLongSide: 512);
            Import(Source + "LighthouseSlateSkerryV1-source.png", null, "LighthouseSlateSkerryV1", cutoutLongSide: 448);
            ValidateLighthouseSurf();
        }

        private static void ValidateLighthouseSurf()
        {
            Validate("LighthouseBreakerFoamV1");
            Validate("LighthouseSlateSkerryV1");
        }

        public static void ImportRuinsArrival()
        {
            Import(Source + "RuinsArrivalCompassV1-source.png", null, "RuinsArrivalCompassV1", cutoutLongSide: 744);
            Import(Source + "RuinsArrivalTabletV1-source.png", null, "RuinsArrivalTabletV1", cutoutLongSide: 224);
            ValidateRuinsArrival();
        }

        private static void ValidateRuinsArrival()
        {
            Validate("RuinsArrivalCompassV1");
            Validate("RuinsArrivalTabletV1");
        }

        public static void ImportSouthCauseway()
        {
            Import(Source + "RuinsSouthCausewayV1-source.png", null, "RuinsSouthCausewayV1", cutoutLongSide: 1040);
            Validate("RuinsSouthCausewayV1");
        }

        public static void ImportRuinsCanalBank()
        {
            Import(Source + "RuinsCanalBankV1-source.png", null, "RuinsCanalBankV1", cutoutLongSide: 560);
            Validate("RuinsCanalBankV1");
        }

        public static void ImportRuinsTideCourt()
        {
            Import(Source + "RuinsTideCourtV1-source.png", null, "RuinsTideCourtV1", cutoutLongSide: 1160);
            Validate("RuinsTideCourtV1");
        }

        public static void ImportForestSanctuary()
        {
            Import(Source + "ForestSanctuarySouthTerraceV1-source.png", null, "ForestSanctuarySouthTerraceV1", cutoutLongSide: 1320);
            Import(Source + "ShiguangSporeTreatV1-source.png", null, "ShiguangSporeTreatV1", cutoutLongSide: 108, trimSaturatedMatte: false);
            ValidateForestSanctuary();
        }

        public static void ImportOpeningRoutes()
        {
            Import(Source + "CampLandingRampV1-source.png", null, "CampLandingRampV1", cutoutLongSide: 384);
            Import(Source + "TidewindForkShelfV1-source.png", null, "TidewindForkShelfV1", cutoutLongSide: 608);
            Import(Source + "TidewindForkSignV1-source.png", null, "TidewindForkSignV1", cutoutLongSide: 160);
            Validate("CampLandingRampV1");
            Validate("TidewindForkShelfV1");
            Validate("TidewindForkSignV1");
        }

        public static void ImportCrystalSealCourt()
        {
            Import(Source + "RuinsCrystalCourtV1-source.png", null, "RuinsCrystalCourtV1", cutoutLongSide: 1140);
            Import(Source + "RuinsCrystalCourtCliffsV1-source.png", null, "RuinsCrystalCourtCliffsV1", cutoutLongSide: 1330);
            Validate("RuinsCrystalCourtV1");
            Validate("RuinsCrystalCourtCliffsV1");
        }

        public static void ImportLighthouseLowerWalk()
        {
            Import(Source + "LighthouseLowerSwitchbackV1-source.png", null, "LighthouseLowerSwitchbackV1", cutoutLongSide: 870);
            Import(Source + "LighthouseCampCliffSillV1-source.png", null, "LighthouseCampCliffSillV1", cutoutLongSide: 980);
            Validate("LighthouseLowerSwitchbackV1");
            Validate("LighthouseCampCliffSillV1");
        }

        public static void ImportLighthouseLowerCliffWings()
        {
            const string source = Source + "LighthouseLowerCliffWingsV1-source.png";
            Import(source, new RectInt(55, 145, 710, 510), "LighthouseLowerCliffWestV1", cutoutLongSide: 392);
            Import(source, new RectInt(1311, 36, 807, 620), "LighthouseLowerCliffEastV1", cutoutLongSide: 416);
            Validate("LighthouseLowerCliffWestV1");
            Validate("LighthouseLowerCliffEastV1");
        }

        public static void ImportLighthouseLowerAscentPaving()
        {
            Import(Source + "LighthouseFirstAscentApronV1-source.png", null, "LighthouseFirstAscentApronV1", cutoutLongSide: 418);
            Import(Source + "LighthouseLowerPlazaForkV1-source.png", null, "LighthouseLowerPlazaForkV1", cutoutLongSide: 172);
            Validate("LighthouseFirstAscentApronV1");
            Validate("LighthouseLowerPlazaForkV1");
        }

        public static void ImportCampArrivalBerth()
        {
            const string deck = Source + "CampArrivalDeckV1-source.png";
            // Separate at the inside corner so both lengths match the authored walkable rectangles.
            Import(deck, new RectInt(0, 0, 772, 1060), "CampArrivalDeckWestV1", cutoutLongSide: 512);
            Import(deck, new RectInt(772, 0, 712, 1060), "CampArrivalDeckEastV1", cutoutLongSide: 600);
            Import(Source + "CampArrivalSkiffV1-source.png", null, "CampArrivalSkiffV1", cutoutLongSide: 314);
            Import(Source + "CampArrivalMooringV1-source.png", null, "CampArrivalMooringV1", cutoutLongSide: 208);
            ValidateCampArrivalBerth();
        }

        private static void ValidateCampArrivalBerth()
        {
            Validate("CampArrivalDeckWestV1");
            Validate("CampArrivalDeckEastV1");
            Validate("CampArrivalSkiffV1");
            Validate("CampArrivalMooringV1");
        }

        public static void ImportTideCourtReturn()
        {
            Import(Source + "RuinsTideCourtSpillwallV1-source.png", null, "RuinsTideCourtSpillwallV1", cutoutLongSide: 820);
            Import(Source + "RuinsWestboundFerryMarkV1-source.png", null, "RuinsWestboundFerryMarkV1", cutoutLongSide: 200);
            Validate("RuinsTideCourtSpillwallV1");
            Validate("RuinsWestboundFerryMarkV1");
        }

        public static void ImportLighthouseEasternDescent()
        {
            Import(Source + "LighthouseEastLookoutFoundationV1-source.png", null, "LighthouseEastLookoutFoundationV1", cutoutLongSide: 1030);
            Import(Source + "LighthouseEastDescentCliffV1-source.png", null, "LighthouseEastDescentCliffV1", cutoutLongSide: 870);
            Validate("LighthouseEastLookoutFoundationV1");
            Validate("LighthouseEastDescentCliffV1");
        }

        public static void ImportLowGrassGround()
        {
            const string name = "LowGrassGroundV1";
            Import(Source + name + "-source.png", null, name, cutoutLongSide: 1024, opaqueTexture: true);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Output + name + ".png");
            if (texture == null || texture.width != 1024 || texture.height != 1024 ||
                texture.filterMode != FilterMode.Point || texture.mipmapCount != 1)
                throw new InvalidDataException("The low-grass albedo requires a square 1024-pixel point texture without mipmaps.");
        }

        public static void ImportCampWharfJoin()
        {
            const string name = "CampWharfJoinV1";
            Import(Source + name + "-source.png", null, name, cutoutLongSide: 714);
            Validate(name);
        }

        private static void ValidateForestSanctuary()
        {
            Validate("ForestSanctuarySouthTerraceV1");
            Validate("ShiguangSporeTreatV1");
        }

        private static void ValidateLighthouseSummit()
        {
            Validate("LighthouseSummitDaisV1");
            Validate("LighthouseAshlarStairV1");
        }

        private static void ValidateForestWaterfall()
        {
            Validate("ForestWaterfallCurtainV1");
            Validate("ForestWaterfallOverlookV1");
        }

        public static void ImportTidewindHeadwater()
        {
            const string source = Source + "TidewindHeadwaterV1-source.png";
            Import(source, new RectInt(0, 0, 540, 724), "TidewindHeadwaterUpperWestV1");
            Import(source, new RectInt(540, 0, 335, 724), "TidewindHeadwaterUpperEastV1");
            Import(source, new RectInt(875, 0, 465, 724), "TidewindHeadwaterLowerWestV1");
            Import(source, new RectInt(1340, 0, 420, 724), "TidewindHeadwaterLowerEastV1");
            Import(source, new RectInt(1820, 230, 268, 372), "TidewindHeadwaterFallV1");
            ValidateTidewindHeadwater();
        }

        private static void ValidateTidewindHeadwater()
        {
            Validate("TidewindHeadwaterUpperWestV1");
            Validate("TidewindHeadwaterUpperEastV1");
            Validate("TidewindHeadwaterLowerWestV1");
            Validate("TidewindHeadwaterLowerEastV1");
            Validate("TidewindHeadwaterFallV1");
        }

        public static void ImportTidewindEasternRuins()
        {
            const string source = Source + "TidewindEasternRuinsV1-source.png";
            Import(source, new RectInt(0, 0, 920, 724), "TidewindRuinGatewayV1");
            Import(source, new RectInt(920, 0, 508, 724), "TidewindRuinedStoneStairV1");
            Import(source, new RectInt(1428, 0, 744, 724), "TidewindCacheTerraceV1");
            ValidateTidewindEasternRuins();
        }

        private static void ValidateTidewindEasternRuins()
        {
            Validate("TidewindRuinGatewayV1");
            Validate("TidewindRuinedStoneStairV1");
            Validate("TidewindCacheTerraceV1");
        }

        public static void ImportHarborCamp()
        {
            const string market = Source + "HarborMarketV2-source.png";
            Import(market, new RectInt(0, 0, 930, 724), "HarborMarketHallV2");
            Import(market, new RectInt(930, 0, 530, 724), "HarborExchangeAwningV1");
            Import(market, new RectInt(1460, 0, 712, 724), "HarborMarketDeckV1");
            Import(Source + "CampEastTrailGateV1-source.png", null, "CampEastTrailGateV1");
            ValidateHarborCamp();
        }

        private static void ValidateHarborCamp()
        {
            Validate("HarborMarketHallV2");
            Validate("HarborExchangeAwningV1");
            Validate("HarborMarketDeckV1");
            Validate("CampEastTrailGateV1");
        }

        public static void ImportLighthouseEastLookout()
        {
            const string art = Source + "LighthouseEastLookoutV1-source.png";
            Import(art, new RectInt(0, 0, 650, 793), "LighthouseEastScopeV1");
            Import(art, new RectInt(650, 0, 1333, 793), "LighthouseEastParapetV1");
            Validate("LighthouseEastScopeV1");
            Validate("LighthouseEastParapetV1");
        }

        public static void ImportLighthouseWestCloister()
        {
            const string art = Source + "LighthouseWestCloisterV1-source.png";
            Import(art, new RectInt(0, 0, 1008, 724), "LighthouseWestArcadeV1");
            Import(art, new RectInt(1008, 0, 544, 724), "LighthouseWestProcessionStairV1");
            Import(art, new RectInt(1552, 0, 620, 724), "LighthouseWestKeeperLecternV1");
            ValidateLighthouseWestCloister();
        }

        private static void ValidateLighthouseWestCloister()
        {
            Validate("LighthouseWestArcadeV1");
            Validate("LighthouseWestProcessionStairV1");
            Validate("LighthouseWestKeeperLecternV1");
        }

        public static void ImportForestMeadow()
        {
            const string art = Source + "ForestMeadowEntranceV1-source.png";
            Import(art, new RectInt(0, 0, 700, 821), "ForestSouthLanternPierV1");
            Import(art, new RectInt(700, 0, 1215, 821), "ForestMeadowFlowerBankV1");
            Validate("ForestSouthLanternPierV1");
            Validate("ForestMeadowFlowerBankV1");
        }

        public static void ImportForestEastSpring()
        {
            Import(Source + "ForestEastSpringHeadV1-source.png", null, "ForestEastSpringHeadV1");
            Validate("ForestEastSpringHeadV1");
        }

        public static void ImportWestForestGlade()
        {
            const string art = Source + "WestGladeGardenV1-source.png";
            Import(art, new RectInt(0, 0, 1000, 793), "WestGladeBrokenArchV1");
            Import(art, new RectInt(1000, 0, 983, 793), "WestGladeSeedBedV1");
            Validate("WestGladeBrokenArchV1");
            Validate("WestGladeSeedBedV1");
        }

        public static void ImportWayfinderArchitecture()
        {
            const string art = Source + "WayfinderArchitectureV1-source.png";
            Import(art, new RectInt(0, 0, 720, 887), "WayfinderMonumentV1");
            Import(art, new RectInt(720, 0, 1054, 887), "WayfinderPlinthV1");
            Validate("WayfinderMonumentV1");
            Validate("WayfinderPlinthV1");
        }

        public static void ImportArchiveAndInventory()
        {
            const string archive = Source + "CrystalArchiveInteriorBaysV1-source.png";
            Import(archive, new RectInt(135, 49, 643, 625), "ArchiveUpperRecessV1");
            Import(archive, new RectInt(1079, 146, 960, 521), "ArchiveLowerLendingV1");
            const string icons = Source + "InventoryIconsV1-source.png";
            const int cell = 418;
            for (int i = 0; i < InventoryIcons.Length; i++)
                Import(icons, new RectInt(i % 3 * cell, i / 3 * cell, cell, cell), InventoryIcons[i], outputFolder: ItemOutput);
            ValidateArchiveAndInventory();
        }

        private static void ValidateArchiveAndInventory()
        {
            Validate("ArchiveUpperRecessV1");
            Validate("ArchiveLowerLendingV1");
            foreach (string icon in InventoryIcons) Validate(icon, ItemOutput);
        }

        public static void ImportExperimentIcons()
        {
            const string icons = Source + "CampfireExperimentIconsV1-source.png";
            const int cell = 724;
            for (int i = 0; i < ExperimentIcons.Length; i++)
                Import(icons, new RectInt(i * cell, 0, cell, cell), ExperimentIcons[i], outputFolder: ItemOutput);
            ValidateExperimentIcons();
        }

        private static void ValidateExperimentIcons()
        {
            foreach (string icon in ExperimentIcons) Validate(icon, ItemOutput);
        }

        public static void ImportTideCanal()
        {
            const string hardware = Source + "TideCanalHardwareV1-source.png";
            const string coral = Source + "TideCanalCoralV1-source.png";
            Import(hardware, new RectInt(0, 0, 1200, 912), "TideCanalFerryV1");
            Import(hardware, new RectInt(1200, 0, 525, 912), "FerryMooringPierV1");
            Import(coral, new RectInt(0, 0, 900, 724), "CanalSeaweedCoralV1");
            Import(coral, new RectInt(900, 0, 1272, 724), "CanalSlateCoralV1");
            ValidateTideCanal();
        }

        private static void ValidateTideCanal()
        {
            Validate("TideCanalFerryV1");
            Validate("FerryMooringPierV1");
            Validate("CanalSeaweedCoralV1");
            Validate("CanalSlateCoralV1");
        }

        [MenuItem("Mist Isle/Design Pack/Rebuild Art Additions With Backup")]
        public static void RebuildAdditionsWithBackup()
        {
            backupFolder = Path.Combine("Builds", "ArtBackups", "map-design-additions-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
            try { ImportAdditions(); ValidateAdditions(); }
            finally { backupFolder = null; }
        }

        private static void Import(string sourcePath, RectInt? reviewedRect, string name, bool cleanForestMatte = false,
            string outputFolder = Output, int cutoutLongSide = 0, bool trimSaturatedMatte = true, bool opaqueTexture = false)
        {
            if (!File.Exists(sourcePath)) throw new FileNotFoundException("Map art addition source was not copied into the project.", sourcePath);
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(source, File.ReadAllBytes(sourcePath), false)) throw new InvalidDataException(sourcePath);
                RectInt rect = reviewedRect ?? new RectInt(0, 0, source.width, source.height);
                if (rect.x < 0 || rect.y < 0 || rect.xMax > source.width || rect.yMax > source.height) throw new InvalidDataException("Reviewed addition rectangle exceeds source: " + name);
                Color32[] all = source.GetPixels32();
                bool KeepPixel(Color32 pixel)
                {
                    if (opaqueTexture) return true;
                    if (cutoutLongSide > 0) return trimSaturatedMatte ? SolidCutoutPixel(pixel) : pixel.a >= 128;
                    return pixel.a >= 16 && !(cleanForestMatte && ForestSheetMatte(pixel));
                }
                int left = rect.width, right = -1, bottom = rect.height, top = -1;
                for (int y = 0; y < rect.height; y++) for (int x = 0; x < rect.width; x++)
                {
                    Color32 pixel = all[(source.height - rect.yMax + y) * source.width + rect.x + x];
                    if (!KeepPixel(pixel)) continue;
                    left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y);
                }
                if (right < left || top < bottom) throw new InvalidDataException("Empty map addition: " + name);
                int cropWidth = right - left + 1, cropHeight = top - bottom + 1;
                float scale = cutoutLongSide > 0 ? Mathf.Min(1f, (float)cutoutLongSide / Mathf.Max(cropWidth, cropHeight)) : 1f;
                int spriteWidth = Mathf.Max(1, Mathf.RoundToInt(cropWidth * scale));
                int spriteHeight = Mathf.Max(1, Mathf.RoundToInt(cropHeight * scale));
                // A transparent margin belongs to isolated sprites. Continuous terrain samples every texel.
                int margin = opaqueTexture ? 0 : 1;
                int width = spriteWidth + 2 * margin, height = spriteHeight + 2 * margin;
                var pixels = new Color32[width * height];
                for (int y = 0; y < spriteHeight; y++) for (int x = 0; x < spriteWidth; x++)
                {
                    int sampleX = left + (int)((x + .5f) * cropWidth / spriteWidth);
                    int sampleY = bottom + (int)((y + .5f) * cropHeight / spriteHeight);
                    Color32 pixel = all[(source.height - rect.yMax + sampleY) * source.width + rect.x + sampleX];
                    if (KeepPixel(pixel))
                        pixels[(y + margin) * width + x + margin] = pixel;
                }
                string outputPath = outputFolder + name + ".png";
                Directory.CreateDirectory(outputFolder);
                if (File.Exists(outputPath) && backupFolder != null)
                {
                    Directory.CreateDirectory(backupFolder);
                    File.Copy(outputPath, Path.Combine(backupFolder, name + ".png"), false);
                    if (File.Exists(outputPath + ".meta")) File.Copy(outputPath + ".meta", Path.Combine(backupFolder, name + ".png.meta"), false);
                }
                if (!File.Exists(outputPath) || backupFolder != null)
                {
                    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    try { texture.SetPixels32(pixels); texture.Apply(false); File.WriteAllBytes(outputPath, texture.EncodeToPNG()); }
                    finally { UnityEngine.Object.DestroyImmediate(texture); }
                }
                AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(outputPath);
                importer.textureType = opaqueTexture ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = !opaqueTexture; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048;
                if (opaqueTexture)
                    importer.alphaSource = TextureImporterAlphaSource.None;
                else
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 16;
                    var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, 0f);
                    settings.spriteGenerateFallbackPhysicsShape = false; importer.SetTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        // The approved atlas contains an opaque charcoal mat across the tree row. Preserve
        // the original chromatic pixels and the lower props that already have clean alpha.
        private static bool ForestSheetMatte(Color32 pixel)
            => pixel.r >= 45 && pixel.r <= 92 && pixel.g <= 86 && pixel.g <= pixel.r + 1 &&
                pixel.b >= pixel.g - 1 && Mathf.Abs(pixel.r - pixel.b) <= 9 && pixel.r - pixel.g <= 13;

        // Filter saturated remnants of the generated matte from opaque stone cutouts.
        private static bool SolidCutoutPixel(Color32 pixel)
            => pixel.a >= 128
                && !(pixel.r >= 175 && pixel.b >= 165 && pixel.g * 1.7f < Mathf.Min(pixel.r, pixel.b))
                && !(pixel.b > 190 && pixel.r < 48 && pixel.g < 72);

        [MenuItem("Mist Isle/Design Pack/Validate Art Additions")]
        public static void ValidateAdditions()
        {
            ValidateCrystalConduit();
            ValidateLighthouseCrossing();
            ValidateCampArrivalBerth();
            Validate("LighthouseLowerCliffWestV1");
            Validate("LighthouseLowerCliffEastV1");
            Validate("LighthouseFirstAscentApronV1");
            Validate("LighthouseLowerPlazaForkV1");
            Validate("LighthouseResonanceTerraceV1");
            Validate("LighthouseResonanceEastJoinV1");
            Validate("LighthouseGateEastAscentV1");
            ValidateLighthouseSummit();
            ValidateLighthouseSurf();
            ValidateRuinsArrival();
            Validate("RuinsSouthCausewayV1");
            Validate("RuinsCanalBankV1");
            Validate("RuinsTideCourtV1");
            ValidateForestSanctuary();
            Validate("TideSluiceHeadwallV1");
            Validate("TwinSealCausewayV1");
            ValidateForestWaterfall();
            Validate("ForestGroveTerraceV1");
            ValidateTidewindHeadwater();
            ValidateTidewindEasternRuins();
            foreach (string name in new[] { "SupplyShopV1", "StorageShedV1", "GuideStationV1", "ShellBankV1", "CrystalClusterV1", "AncientGroveTreeV1", "RootBridgeV1", "TideTempleColonnadeV1", "CrystalArchiveFacadeV1", "ThreeSealArchV1", "LighthouseTowerUnlitV2", "LighthouseCloisterArchV1", "TidewindFootbridgeV1", "TidewindLookoutScopeV1", "ForestSealGateV1", "TravelerHutBedV1", "TravelerHutDeskV1", "Lighthouse", "StoneArch", "Bridge", "Dock", "CoastalPatrolChest" })
                Validate(name);
            foreach (var prop in ForestProps) Validate(prop.Name);
            foreach (string art in SceneArtwork) Validate(art);
            ValidateHarborCamp();
            Validate("IslandSealPlatform");
            Validate("IslandStoneSteps");
            Validate("LighthouseEastScopeV1");
            Validate("LighthouseEastParapetV1");
            ValidateLighthouseWestCloister();
            Validate("ForestSouthLanternPierV1");
            Validate("ForestMeadowFlowerBankV1");
            Validate("ForestEastSpringHeadV1");
            Validate("WestGladeBrokenArchV1");
            Validate("WestGladeSeedBedV1");
            Validate("WayfinderMonumentV1");
            Validate("WayfinderPlinthV1");
            ValidateArchiveAndInventory();
            ValidateExperimentIcons();
            ValidateTideCanal();
            Debug.Log("MIST_ISLE_DESIGN_ADDITIONS_VALIDATED: independent sprites with actual clear alpha and point imports.");
        }

        private static void Validate(string name, string outputFolder = Output)
        {
                string path = outputFolder + name + ".png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (sprite == null || importer == null || importer.spritePixelsPerUnit != 16 || importer.filterMode != FilterMode.Point)
                    throw new InvalidDataException("Missing or incompatible map addition sprite: " + name);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false)) throw new InvalidDataException(path);
                    Color32[] pixels = texture.GetPixels32(); int clear = 0, solid = 0;
                    foreach (var pixel in pixels)
                        if (pixel.a == 0) { clear++; if (pixel.r != 0 || pixel.g != 0 || pixel.b != 0) throw new InvalidDataException("Hidden background RGB: " + name); }
                        else solid++;
                    if (clear == 0 || solid == 0) throw new InvalidDataException("Addition has no usable alpha: " + name);
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
#endif

using System.Collections.Generic;
using System.Linq;
using MistIsle.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private int selectedMap = -1;
        private bool showCenterMap;
        private RuinsChamber shownChamber;
        private int mapCacheRevision = -1;
        private readonly Dictionary<string, RenderTexture> mapTextures = new Dictionary<string, RenderTexture>();
        private Camera chartCamera;
        private GUIStyle mapPinLabel;
        private Color LighthouseUpperCacheColor => Session.LighthouseUpperCacheTaken
            ? new Color(.76f, .79f, .81f) : new Color(1f, .65f, .84f);
        private static readonly Color HabitatPinColor = new Color(.83f, .66f, 1f);
        private static readonly Color ReturnTrailColor = new Color(.77f, .58f, 1f);
        private static readonly Color WaypointPinColor = new Color(1f, .56f, .44f);
        private static readonly Color SurveyTrailColor = new Color(.62f, .94f, .91f);
        private static readonly Color FerryRouteColor = new Color(.43f, .76f, 1f);
        private static readonly Color RuinsTempleRouteColor = new Color(.36f, .87f, 1f);
        private static readonly Color RuinsArchiveRouteColor = new Color(.85f, .65f, 1f);
        private static readonly Color TwinSealBridgeColor = new Color(1f, .82f, .47f);
        private static readonly Color RuinsNorthAscentColor = new Color(1f, .68f, .36f);
        private static readonly Color ForestClearingTrailColor = new Color(.98f, .68f, .83f);
        private static readonly Color ForestLookoutTrailColor = new Color(.50f, .82f, 1f);
        private static readonly Color TidewindShortcutColor = new Color(.99f, .79f, .43f);
        private static readonly Color TidewindBlockedTrailColor = new Color(.65f, .57f, .59f);
        private static readonly Color TidewindHeadwaterColor = new Color(.47f, .79f, 1f);
        private static readonly Color TidewindForestTrailColor = new Color(.67f, .92f, .62f);
        private static readonly Color TidewindRuinsTrailColor = new Color(.92f, .8f, .61f);
        private const string WaypointLegend = "橙色菱形：已登记的巡路锚点";
        private const string TidewindCreekCache = "M01_TREASURE";
        private const string RuinsCausewayCache = "M03_CAUSEWAY_CACHE";
        private const string RuinsTideShellBed = DesignPackRuinsGeometry.BackwaterShells;
        private const string RuinsRestoredPrism = "M03_CRYSTAL_RESTORED_PRISM";
        private const string ForestEastSpringDew = DesignPackForestGeometry.EastSpringDew;
        private static readonly Vector2[] RuinsTempleTrail = {
            DesignPackRuinsGeometry.ArrivalCompass, new Vector2(20.5f, 41.65f),
            DesignPackRuinsGeometry.TempleForkStair + Vector2.up * 1.63f, new Vector2(28.5f, 51.5f)
        };
        private static readonly Vector2[] RuinsArchiveTrail = {
            DesignPackRuinsGeometry.ArrivalCompass, new Vector2(19.85f, 38.55f), new Vector2(24f, 35f)
        };
        private static readonly Vector2[] RuinsCacheTrail = {
            new Vector2(42f, 30f), new Vector2(44f, 25.5f), new Vector2(44f, 23f)
        };
        private static readonly Vector2[] RuinsWestQuayWalk = {
            new Vector2(42.25f, 50.2f), new Vector2(42.25f, 48.45f), new Vector2(44.15f, 47.1f),
            new Vector2(44.15f, 45.9f), new Vector2(46.2f, 45.9f), new Vector2(46.2f, 43.4f),
            new Vector2(48.3f, 43.4f), DesignPackRuinsGeometry.WestPier
        };
        private static readonly Vector2[] RuinsEastQuayReturn = {
            DesignPackRuinsGeometry.TwinSealCrossing[0], new Vector2(70.6f, 44.45f), new Vector2(68.9f, 43.4f),
            new Vector2(65.55f, 43.65f), new Vector2(62.65f, 42.55f), DesignPackRuinsGeometry.EastPier
        };
        private static readonly Vector2[] RuinsNorthBankWalk = {
            RuinsWestQuayWalk[0], new Vector2(43.35f, 51.85f), new Vector2(44.55f, 53.70f), new Vector2(44.55f, 57.75f),
            new Vector2(40.2f, 59.75f), DesignPackRuinsGeometry.NorthPass[0]
        };
        private static readonly Vector2[] RuinsTempleNorthWalk = {
            RuinsTempleTrail[^1], new Vector2(31.3f, 53.5f), new Vector2(31.3f, 57.85f),
            new Vector2(35.25f, 58.2f), RuinsNorthBankWalk[^2]
        };
        private static readonly Vector2[] RuinsCausewayNorthReturn = {
            DesignPackRuinsGeometry.ArrivalCompass, new Vector2(22f, 36f), new Vector2(28f, 35f),
            DesignPackRuinsGeometry.SouthArchiveWalk[0]
        };
        private static readonly Vector2[] RuinsCausewayArchiveReturn = {
            DesignPackRuinsGeometry.SouthArchiveWalk[^1], new Vector2(85f, 33f),
            new Vector2(91f, 32f), new Vector2(93.3f, 31.8f), new Vector2(95.55f, 33.45f),
            DesignPackRuinsGeometry.ConduitRoute[1]
        };
        private static readonly Vector2[] FireflyMeadowTrail = {
            new Vector2(39f, 19f), new Vector2(32f, 22f), new Vector2(24f, 23f)
        };

        private void DrawWorldMap()
        {
            BeginWindow("雾屿航图 · M / Esc 返回");
            if (selectedMap < 0) selectedMap = DesignPackCatalog.GetMap(Session.Progress.roomId).Index;
            var maps = DesignPackCatalog.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                var map = maps[i];
                bool visited = Session.Progress.visitedMapIds.Contains(map.RoomId);
                if (GUI.Button(new Rect(156 + i * 194, 196, 184, 49), map.Name + (visited ? " · 已抵达" : " · 未抵达"), button))
                { selectedMap = i; showCenterMap = false; shownChamber = null; }
            }
            var selectedRegion = maps[selectedMap];
            bool revealed = Session.Progress.visitedMapIds.Contains(selectedRegion.RoomId);
            bool tidewindRevealed = selectedRegion.Id == "M01" && revealed;
            bool surveyedTidewind = tidewindRevealed && Session.TidewindLookoutSurveyed;
            bool vineTrailOpen = tidewindRevealed && Session.World.IsFieldOpen(DesignPackTidewindGeometry.VineShortcut);
            bool rockTrailOpen = tidewindRevealed && Session.World.IsFieldOpen(DesignPackTidewindGeometry.RockShortcut);
            bool tidewindRoutesKnown = surveyedTidewind || vineTrailOpen || rockTrailOpen;
            bool tidewindForkKnown = tidewindRevealed && Session.Progress.storyFlags.Contains(DesignPackNarrative.TidewindForkSign);
            bool headwaterKnown = tidewindRevealed && Session.Progress.storyFlags.Contains(DesignPackNarrative.TidewindHeadwaterMark);
            bool forestChart = selectedRegion.Id == "M02";
            bool forestRevealed = forestChart && revealed;
            bool surveyedForest = forestRevealed && Session.Progress.storyFlags.Contains(DesignPackNarrative.ForestSouthEntry);
            bool forestBridgeOpen = forestRevealed && Session.World.IsFieldOpen(DesignPackForestGeometry.RootBridge);
            bool forestReturnOpen = forestRevealed && Session.World.IsFieldOpen(DesignPackForestGeometry.ReturnGate);
            bool forestLookoutShortcutOpen = forestRevealed && Session.World.IsFieldOpen(DesignPackForestGeometry.LookoutShortcutGate);
            bool forestLookoutKnown = forestRevealed && Session.Progress.storyFlags.Contains(DesignPackNarrative.ForestWaterfallLookout);
            bool forestKnown = surveyedForest || forestBridgeOpen || forestReturnOpen;
            bool forestNurseryKnown = forestRevealed && Session.ForestNurseryUnlocked;
            bool forestCacheTaken = forestRevealed && Session.Progress.openedChestIds.Contains(DesignPackNarrative.ForestHiddenCache);
            bool forestClearingFound = forestNurseryKnown || forestCacheTaken
                || forestRevealed && Session.Progress.storyFlags.Contains(DesignPackNarrative.ForestHiddenClearing);
            bool lighthouseChart = selectedRegion.Id == "M04";
            bool returnOpen = lighthouseChart && revealed && Session.World.IsFieldOpen(DesignPackLighthouseGeometry.Shortcut);
            bool westStairKnown = lighthouseChart && revealed
                && (Session.Progress.storyFlags.Contains(DesignPackLighthouseGeometry.SouthEntry)
                    || Session.Progress.storyFlags.Contains(DesignPackLighthouseGeometry.HalfwayCamp)
                    || Session.LighthouseCampPrepared || Session.IsWaypointUnlocked("midway") || Session.LighthouseWestRelayInscriptionRead);
            if (selectedMap == 0 && Session.Progress.visitedMapIds.Contains(DesignPackCompanionCenter.RoomId))
            {
                if (GUI.Button(new Rect(163, 579, 264, 39), showCenterMap ? "查看海岸营地" : "查看伙伴中心", button)) showCenterMap = !showCenterMap;
            }
            else showCenterMap = false;
            bool campGathering = selectedMap == 0 && revealed && !showCenterMap
                && Session.Progress.openingStage == (int)OpeningStage.GatherIngredients;
            if (selectedRegion.Id == "M03")
            {
                int x = 162;
                foreach (var chamber in DesignPackRuinsInterior.Chambers)
                {
                    if (Session.Progress.visitedMapIds.Contains(chamber.Id)
                        && GUI.Button(new Rect(x, 579, 183, 39), chamber == shownChamber ? "返回遗迹图" : chamber.Name, button))
                        shownChamber = chamber == shownChamber ? null : chamber;
                    x += 189;
                }
            }
            else shownChamber = null;
            bool surveyedRuins = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.Progress.storyFlags.Contains(DesignPackRuinsGeometry.ArrivalSurvey);
            bool readCrystalHabitat = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.Progress.storyFlags.Contains("M03_CRYSTAL_ARCHIVE");
            bool conduitOpen = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.Progress.completedFieldIds.Contains(DesignPackRuinsGeometry.Conduit);
            bool readTideHabitat = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.Progress.storyFlags.Contains("M03_TIDE_TEMPLE");
            bool sluiceOpen = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.Progress.completedFieldIds.Contains(DesignPackRuinsGeometry.WaterGate);
            bool twinSealCrossingOpen = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.World.IsFieldOpen(DesignPackRuinsGeometry.TwinSealCrossingGate);
            bool northBoundRuins = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && Session.HasThreeSeals && !Session.Progress.chapterCompleted;
            bool ferryChart = surveyedRuins || readTideHabitat || sluiceOpen || northBoundRuins;
            bool northPassChart = revealed && selectedRegion.Id == "M03" && shownChamber == null
                && (Session.HasThreeSeals || Session.Progress.storyFlags.Contains(DesignPackRuinsGeometry.NorthPassRecord));
            bool ruinsCacheTaken = surveyedRuins && Session.Progress.openedChestIds.Contains(RuinsCausewayCache);
            var waypoints = revealed && !showCenterMap && shownChamber == null
                ? DesignPackWaypoints.ForRoom(selectedRegion.RoomId) : null;
            var (habitat, species, habitatHint) = revealed && !showCenterMap && shownChamber == null
                ? RecordedHabitat(selectedRegion.Id) : (null, null, null);
            if (lighthouseChart) DrawLighthouseChartNotes(revealed, returnOpen, westStairKnown);
            else
            {
                string subtitle = twinSealCrossingOpen
                    ? "两印石桥已通\n" + (Session.HasThreeSeals ? "三印齐全，北门通灯塔" : "北门仍需森印")
                    : surveyedRuins ? "罗盘前庭 · 分路记录\n北侧阶道通往灯塔庭院"
                    : selectedRegion.Id == "M03" ? "潮汐神殿与晶簇档案馆\n北侧阶道通往灯塔庭院"
                    : campGathering ? "海岸营地 · 捕获准备\n拾光工作台南边有采集点"
                    : forestChart ? surveyedForest ? "辉光林地 · 南门巡路记\n西岔去萤火草甸，北路到古树"
                        : forestBridgeOpen ? "辉光林地 · 东岸泉畔\n过根桥沿小径往东南走" : "辉光林地\n从南入口进入林地"
                    : tidewindForkKnown ? "潮风小径 · 溪桥岔口\n沿溪往北，沿坡脚往东"
                    : tidewindRoutesKnown || headwaterKnown ? "潮风小径 · 巡路勘记\n向北进林地，向东进遗迹"
                    : "营地 ↔ 潮风小径\n小径向北接林地，向东接遗迹";
                GUI.Label(new Rect(163, 263, 388, 75), shownChamber?.Name ?? (showCenterMap ? "海岸伙伴中心\n储物棚前往院馆" : subtitle), body);
                string regionNote = surveyedRuins
                    ? "蓝线 · 北阶去潮汐神殿\n紫线 · 经南桥去晶簇档案馆\n西桥头补给箱 · " + (ruinsCacheTaken ? "已领" : "未取")
                    : habitat != null ? habitatHint : surveyedTidewind
                    ? "沿虚线下望台往南，读背风坡补给牌，再去石坡脚下采露草。\n进新区域后可展开那一带的航图。"
                    : Session.HasThreeSeals
                    ? "三处守护已经回应，遗迹北口通往灯塔。"
                    : "林地与遗迹可以自由选择先后。\n森印、潮印与晶印齐全后，灯塔通路开启。";
                if (readCrystalHabitat)
                    regionNote += "\n晶簇栖地 Lv.6–9" + (habitat != null ? "　晶角蜗牛喜莓果团" : "");
                if (readTideHabitat || sluiceOpen)
                {
                    regionNote = "浮台 · " + TideFerryChartLabel(sluiceOpen) + (sluiceOpen
                        ? "\n乘浮台去蟹王，南石桥通档案馆。" : "\n到神殿东侧的控水台调水。南石桥可通行。");
                    if (surveyedRuins) regionNote += "\n南桥补给箱 · " + (ruinsCacheTaken ? "已领" : "未取");
                    if (readCrystalHabitat) regionNote += (surveyedRuins ? "　" : "\n") + "晶簇栖地 · Lv.6–9";
                    if (habitat != null) regionNote += "\n晶角蜗牛喜欢莓果团。";
                }
                if (northBoundRuins)
                {
                    regionNote = Session.RuinsNorthRouteGuidance();
                    if (Session.CanReturnToRuinsCourtAnchor && (sluiceOpen || conduitOpen))
                        regionNote += "\n也可从航图返回已登记的前庭锚点。";
                }
                if (forestReturnOpen)
                    regionNote = forestBridgeOpen ? "沿圆庭东缘走到南阶，经泉边回古树。"
                        : "森印已回应。南阶已开放，谷地的树根桥仍可修复。";
                else if (forestBridgeOpen)
                    regionNote = "沿古树北边的石阶前往守卫圆台。";
                else if (surveyedForest)
                    regionNote = Session.ForestRootBridgeGuidance();
                if (forestLookoutShortcutOpen)
                    regionNote += "\n古树西侧近路通瀑布观景台。";
                else if (forestLookoutKnown && !forestBridgeOpen && !forestReturnOpen && !surveyedForest)
                    regionNote = "瀑布观景台可走西崖石阶往返。";
                if (forestBridgeOpen)
                    regionNote += "\n泉边露草 · " + (Session.NodeAvailable(ForestEastSpringDew) ? "可采" : "恢复中");
                if (forestLookoutKnown || forestLookoutShortcutOpen)
                    regionNote += (forestBridgeOpen ? "　" : "\n")
                        + (surveyedForest && !forestBridgeOpen && !forestReturnOpen ? "西崖石阶通观景台 · " : "")
                        + "瀑雾孢粉 · "
                        + (Session.NodeAvailable(DesignPackForestSporeCluster.ResourceId) ? "可采" : "恢复中");
                if (tidewindRoutesKnown)
                {
                    if (surveyedTidewind || rockTrailOpen)
                    {
                        bool taken = Session.Progress.openedChestIds.Contains(TidewindCreekCache);
                        regionNote = "沿崖脚可绕到溪边宝箱 · " + (taken ? "已取" : "未取")
                            + "\n碎石径 · " + (rockTrailOpen ? "通行" : "需晶能伙伴");
                        if (surveyedTidewind || vineTrailOpen)
                            regionNote += "　藤径 · " + (vineTrailOpen ? "通行" : "需苔藓伙伴");
                        if (rockTrailOpen)
                            regionNote += "\n石阶晶屑 · " + (Session.NodeAvailable(DesignPackTidewindGeometry.RockLedgeCrystal) ? "可采" : "恢复中");
                    }
                    else regionNote = "藤径已通，穿过坡口就能到草甸。\n原草甸绕路也可往返。";
                }
                if (headwaterKnown && !tidewindRoutesKnown)
                    regionNote = "北路西侧可沿双瀑东岸走一圈。\n溪心水深，可从木桥过溪。";
                if (tidewindForkKnown && !tidewindRoutesKnown && !headwaterKnown)
                    regionNote = "贴着溪岸往北，抵达辉光林地。\n顺坡脚宽路往东，抵达潮汐遗迹。\n坡上的灯照向瞭望高台。";
                if (campGathering)
                    regionNote = $"已准备 野莓 {Mathf.Min(2, Session.Inventory.GetCount("berry"))}/2、露水 {Mathf.Min(1, Session.Inventory.GetCount("dew"))}/1\n材料齐了，到中央篝火搓一份莓果团。";
                string chartStatus = surveyedTidewind
                    ? (headwaterKnown ? "东回环、上游水位刻石已记" : "高台东回环已记")
                    : (headwaterKnown ? "上游水位刻石 · 已记" : null);
                if (forestClearingFound)
                {
                    if (!forestKnown && !forestLookoutKnown) regionNote = "从草甸北缘沿苔径回花圃。";
                    string clearing = forestNurseryKnown ? "育苗已记录" : forestReturnOpen ? "花圃已返青" : "花圃已找到";
                    chartStatus = clearing + (forestCacheTaken ? "　补给箱已取" : "　补给箱未取");
                }
                else if (forestReturnOpen)
                    chartStatus = "草甸北缘有返青花圃的线索。";
                bool ruinsSidebar = selectedRegion.Id == "M03" && shownChamber == null;
                Rect noteRect = ruinsSidebar ? new Rect(163, 326, 388, 118)
                    : new Rect(163, 351, 388, chartStatus == null ? 106 : 88);
                GUI.Label(noteRect, shownChamber?.Description ?? (showCenterMap
                    ? "西侧栖息庭，东侧苗圃。\n石阶上设有照护、训练和收藏服务。" : regionNote), body);
                if (chartStatus != null) GUI.Label(new Rect(163, 440, 388, 30), chartStatus, small);
                string mapLegend = waypoints != null && waypoints.Count > 0
                    ? WaypointLegend : "地图会随抵达区域展开。";
                if (habitat != null || surveyedForest || readCrystalHabitat || readTideHabitat) mapLegend += "\n淡紫色：已记录的伙伴栖地";
                if (tidewindRoutesKnown) mapLegend += "\n浅青线：勘路与绕路　金色线：已开捷径" + (surveyedTidewind ? "\n灰紫线：尚未开启" : "");
                if (tidewindForkKnown) mapLegend += "\n浅绿线：北林路　砂金线：遗迹路";
                if (headwaterKnown) mapLegend += "\n水蓝线：双瀑东岸回环";
                if (ferryChart) mapLegend += sluiceOpen ? "\n蓝色虚线：浮台水路" : "\n灰色虚线：浮台停运";
                if (twinSealCrossingOpen) mapLegend += "\n金色虚线：两座圆庭之间的石桥";
                if (northBoundRuins) mapLegend += "\n铜色虚线：通往遗迹北门的石路";
                if (forestReturnOpen) mapLegend += "\n紫色虚线：南阶回路";
                if (forestClearingFound) mapLegend += (forestReturnOpen ? "　" : "\n") + "粉色虚线：花圃支路";
                if (forestLookoutShortcutOpen) mapLegend += "\n浅蓝虚线：瀑布近路";
                var legendRect = ruinsSidebar ? new Rect(163, 447, 388, northBoundRuins ? 154 : 129) : chartStatus == null
                    ? new Rect(163, 465, 388, forestLookoutShortcutOpen || twinSealCrossingOpen ? 145 : 109)
                    : new Rect(163, 473, 388, 145);
                if (selectedRegion.Id == "M01") legendRect.yMax = 618f;
                string baseLegend = ruinsSidebar ? "金色：位置　蓝色：出入口　绿色：服务与补给\n"
                    : "金色：你的位置\n蓝色：出入口　绿色：服务与补给\n";
                GUI.Label(legendRect, baseLegend + mapLegend, small);
            }
            var area = new Rect(588, 266, 508, 317);
            GUI.Box(area, GUIContent.none, card);
            if (!revealed) GUI.Label(new Rect(618, 383, 450, 80), "尚未抵达这里\n沿路牌探索后，航图将记录地形。", body);
            else
            {
                Rect bounds = shownChamber?.Bounds ?? (showCenterMap ? DesignPackCompanionCenter.Bounds : selectedRegion.Bounds);
                string mapId = shownChamber?.Id ?? (showCenterMap ? DesignPackCompanionCenter.RoomId : selectedRegion.Id);
                float scale = Mathf.Min((area.width - 16) / bounds.width, (area.height - 16) / bounds.height);
                var mapRect = new Rect(area.center.x - bounds.width * scale * .5f, area.center.y - bounds.height * scale * .5f,
                    bounds.width * scale, bounds.height * scale);
                if (mapTextures.TryGetValue(mapId, out var texture) && texture.IsCreated())
                    GUI.DrawTexture(mapRect, texture, ScaleMode.StretchToFill, false);
                else GUI.Label(new Rect(618, 383, 450, 60), "正在绘制这一带的海岸和山路…", body);
                if (returnOpen) DrawLighthouseReturnTrail(mapRect, bounds, selectedRegion);
                if (surveyedTidewind) DrawTidewindSurvey(mapRect, bounds, selectedRegion);
                if (tidewindRoutesKnown)
                    DrawTidewindFieldRoutes(mapRect, bounds, selectedRegion, surveyedTidewind, vineTrailOpen, rockTrailOpen);
                if (tidewindForkKnown) DrawTidewindFork(mapRect, bounds, selectedRegion, surveyedTidewind);
                if (headwaterKnown && Event.current.type == EventType.Repaint)
                {
                    DrawChartPath(mapRect, bounds, selectedRegion.Origin, DesignPackTidewindScene.HeadwaterPath, TidewindHeadwaterColor);
                    if (DesignPackCatalog.TryGetInteraction(DesignPackNarrative.TidewindHeadwaterMark, out var headwaterMark))
                        DrawNamedPin(mapRect, bounds, headwaterMark.Position, "上游水位刻石", TidewindHeadwaterColor, -12f);
                }
                if (forestKnown) DrawForestSurvey(mapRect, bounds, selectedRegion, surveyedForest, forestBridgeOpen, forestReturnOpen);
                if (forestClearingFound || forestReturnOpen)
                    DrawForestClearingChart(mapRect, bounds, selectedRegion, forestClearingFound, forestReturnOpen, forestNurseryKnown);
                if (forestLookoutKnown || forestLookoutShortcutOpen)
                    DrawForestLookoutChart(mapRect, bounds, selectedRegion, forestLookoutKnown, forestLookoutShortcutOpen);
                if (surveyedRuins) DrawRuinsSurvey(mapRect, bounds, selectedRegion, ruinsCacheTaken);
                if (readCrystalHabitat || conduitOpen) DrawCrystalConduitChart(mapRect, bounds, selectedRegion, conduitOpen);
                if (twinSealCrossingOpen && Event.current.type == EventType.Repaint)
                {
                    var bridge = DesignPackRuinsGeometry.TwinSealCrossing;
                    DrawChartPath(mapRect, bounds, selectedRegion.Origin, bridge, TwinSealBridgeColor);
                    DrawNamedPin(mapRect, bounds, selectedRegion.Origin + bridge[bridge.Length / 2],
                        "两印石桥", TwinSealBridgeColor, -28f);
                }
                if (ferryChart) DrawTideFerryChart(mapRect, bounds, selectedRegion, sluiceOpen, northBoundRuins);
                if (northPassChart) DrawNorthPassChart(mapRect, bounds, selectedRegion, northBoundRuins, sluiceOpen, conduitOpen);

                var exits = shownChamber != null ? DesignPackCatalog.TravelExits(shownChamber.Id)
                    : showCenterMap ? DesignPackCatalog.TravelExits(DesignPackCompanionCenter.RoomId) : selectedRegion.Exits;
                foreach (var exit in exits) MapDot(mapRect, bounds, exit.TriggerRect.center, new Color(.4f, .83f, 1f), 7);
                if (shownChamber != null)
                    MapDot(mapRect, bounds, shownChamber.Record.Position, new Color(.54f, 1f, .63f), 6);
                else if (showCenterMap)
                {
                    foreach (var station in Session.World.Interactions.Where(target => target.Kind == "center-station"))
                        MapDot(mapRect, bounds, station.transform.position, new Color(.54f, 1f, .63f), 6);
                }
                else if (lighthouseChart) DrawLighthouseLandmarks(mapRect, bounds, westStairKnown);
                else
                {
                    foreach (var node in selectedRegion.Nodes.Where(n => n.Kind == "shop" || n.Kind == "campfire" || n.Id == "watcher" || n.Id == "shiguang"))
                        MapDot(mapRect, bounds, node.Position, new Color(.54f, 1f, .63f), 6);
                    if (selectedRegion.Id == "M01" && Session.TidewindSupplyKnown && !surveyedTidewind)
                        MapDot(mapRect, bounds, selectedRegion.Origin + DesignPackTidewindSupplies.Approach,
                            new Color(.54f, 1f, .63f), 7);
                    if (selectedRegion.Id == "M01" && Event.current.type == EventType.Repaint
                        && Session.Progress.storyFlags.Contains(DesignPackTidewindGeometry.MeadowTrailSign)
                        && DesignPackCatalog.TryGetInteraction(DesignPackTidewindGeometry.MeadowGrassSeed, out var grass))
                    {
                        bool ready = Session.NodeAvailable(grass.Id);
                        DrawNamedPin(mapRect, bounds, grass.ApproachPosition, ready ? "草籽 · 可采" : "草籽 · 恢复中",
                            ready ? new Color(.65f, .96f, .54f) : new Color(.77f, .82f, .85f), 18f);
                    }
                    if (selectedRegion.Id == "M03")
                        foreach (var chamber in DesignPackRuinsInterior.Chambers)
                            if (Session.Progress.visitedMapIds.Contains(chamber.Id))
                                MapDot(mapRect, bounds, selectedRegion.Origin + chamber.Entrance, new Color(.4f, .83f, 1f), 7);
                    if (selectedRegion.Id == "M00" && !campGathering && Event.current.type == EventType.Repaint
                        && DesignPackCatalog.TryGetInteraction(GameSession.CampNoticeId, out var notice))
                        DrawNamedPin(mapRect, bounds, notice.Position, "任务告示板", new Color(.54f, 1f, .63f));
                    if (campGathering && Event.current.type == EventType.Repaint)
                    {
                        if (Session.Inventory.GetCount("berry") < 2 && DesignPackCatalog.TryGetInteraction("berry-camp-0-0", out var berry))
                            DrawNamedPin(mapRect, bounds, berry.Position, "采野莓", new Color(.98f, .70f, .73f), 14f);
                        if (Session.Inventory.GetCount("dew") < 1 && DesignPackCatalog.TryGetInteraction("dew-camp-0-1", out var dew))
                            DrawNamedPin(mapRect, bounds, dew.Position, "取露水", new Color(.53f, .86f, 1f), -20f);
                    }
                    if (selectedRegion.Id == "M00" && Session.ShellCalmTrainingUnlocked && Event.current.type == EventType.Repaint
                        && DesignPackCatalog.TryGetInteraction("M00_GATHER_SHELL", out var shellSite))
                    {
                        bool shellReady = Session.NodeAvailable(shellSite.Id);
                        DrawNamedPin(mapRect, bounds, shellSite.ApproachPosition, shellReady ? "贝滩 · 可采" : "贝滩 · 恢复中",
                            shellReady ? new Color(.54f, 1f, .63f) : new Color(.77f, .82f, .85f), -19f);
                    }
                    if (selectedMap == 0 && Session.Progress.visitedMapIds.Contains(DesignPackCompanionCenter.RoomId)
                        && DesignPackCatalog.TryGetInteraction(DesignPackCompanionCenter.DoorIn, out var entrance))
                        MapDot(mapRect, bounds, entrance.ApproachPosition, new Color(.54f, 1f, .63f), 6);
                }
                if (habitat != null && Event.current.type == EventType.Repaint)
                    DrawNamedPin(mapRect, bounds, habitat.ApproachPosition, species, HabitatPinColor);
                if (readCrystalHabitat && Event.current.type == EventType.Repaint
                    && DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.CrystalHabitat, out var crystalHabitat))
                    DrawNamedPin(mapRect, bounds, crystalHabitat.ApproachPosition, "晶簇栖地", HabitatPinColor, 22f);
                if (readTideHabitat && Event.current.type == EventType.Repaint
                    && DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.TideHabitat, out var tideHabitat))
                    DrawNamedPin(mapRect, bounds, tideHabitat.ApproachPosition, "神殿浅湾", HabitatPinColor, 16f);
                if (sluiceOpen && Event.current.type == EventType.Repaint
                    && DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.SluiceShells, out var sluiceShells))
                {
                    bool ready = Session.NodeAvailable(sluiceShells.Id);
                    DrawNamedPin(mapRect, bounds, sluiceShells.ApproachPosition, ready ? "闸底贝屑" : "贝屑恢复中",
                        ready ? new Color(.54f, 1f, .63f) : new Color(.77f, .82f, .85f), -30f);
                }
                if (selectedRegion.Id == "M03" && shownChamber == null && Event.current.type == EventType.Repaint
                    && Session.Progress.seals.HasSeal("crystal-warden")
                    && DesignPackCatalog.TryGetInteraction(RuinsRestoredPrism, out var restoredPrism))
                {
                    bool ready = Session.NodeAvailable(restoredPrism.Id);
                    DrawNamedPin(mapRect, bounds, restoredPrism.ApproachPosition,
                        restoredPrism.DisplayName + (ready ? " · 可采" : " · 恢复中"),
                        ready ? new Color(.54f, 1f, .63f) : new Color(.77f, .82f, .85f), 8f);
                }
                if (shownChamber == null && !showCenterMap && focusedHabitat.Habitat?.Node.RoomId == selectedRegion.RoomId)
                {
                    GUI.Label(new Rect(163, 620, 407, 27), "追寻 " + focusedHabitat.SpeciesName + " · " + focusedHabitat.Habitat.Name, small);
                    if (Event.current.type == EventType.Repaint)
                        DrawNamedPin(mapRect, bounds, focusedHabitat.Habitat.ChartPosition,
                            focusedHabitat.SpeciesName, new Color(.86f, .65f, 1f), -22f);
                }
                if (waypoints != null && Event.current.type == EventType.Repaint)
                    foreach (var waypoint in waypoints)
                        if (Session.IsWaypointUnlocked(waypoint.Id))
                            DrawWaypointPin(mapRect, bounds, waypoint.Position);
                if (bounds.Contains(Session.PlayerTransform.position))
                    MapDot(mapRect, bounds, Session.PlayerTransform.position, new Color(1f, .83f, .26f), 8);
                else if (shownChamber == null && selectedRegion.Id == "M03"
                    && DesignPackRuinsInterior.ForRoom(Session.Progress.roomId) is RuinsChamber currentChamber)
                    MapDot(mapRect, bounds, selectedRegion.Origin + currentChamber.Entrance, new Color(1f, .83f, .26f), 8);
                else if (!showCenterMap && selectedMap == 0 && Session.Progress.roomId == DesignPackTravelerHut.RoomId)
                    MapDot(mapRect, bounds, DesignPackTravelerHut.CampDoor, new Color(1f, .83f, .26f), 8);
                else if (!showCenterMap && selectedMap == 0 && Session.Progress.roomId == DesignPackCompanionCenter.RoomId
                    && DesignPackCatalog.TryGetInteraction(DesignPackCompanionCenter.DoorIn, out var marked))
                    MapDot(mapRect, bounds, marked.ApproachPosition, new Color(1f, .83f, .26f), 8);
            }
            if (waypoints != null) DrawWaypointTravel(waypoints);
            CloseButton();
        }

        private void DrawTidewindSurvey(Rect mapRect, Rect bounds, DesignPackMap region)
        {
            if (Event.current.type != EventType.Repaint) return;

            DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindGeometry.LookoutPath, SurveyTrailColor);
            var eastLoop = DesignPackTidewindGeometry.LookoutEastLoop;
            DrawChartPath(mapRect, bounds, region.Origin, eastLoop, SurveyTrailColor);
            DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindSupplies.ApproachRoute, SurveyTrailColor);
            foreach (var exit in region.Exits)
            {
                string name = exit.TargetMap switch { "M02" => "北林门", "M03" => "遗迹东路", _ => null };
                if (name != null) DrawNamedPin(mapRect, bounds, exit.TriggerRect.center, name, new Color(.4f, .83f, 1f));
            }
            DrawNamedPin(mapRect, bounds, region.Origin + new Vector2(61f, 43f), "瞭望高台", SurveyTrailColor);
            DrawNamedPin(mapRect, bounds, region.Origin + eastLoop[6], "东回环", SurveyTrailColor, -22f);
            DrawNamedPin(mapRect, bounds, region.Origin + DesignPackTidewindSupplies.Approach, "背风坡补给牌", new Color(.54f, 1f, .63f));
            var anchor = DesignPackWaypoints.Find("east-bridge");
            if (!Session.IsWaypointUnlocked(anchor.Id))
                DrawNamedPin(mapRect, bounds, anchor.Position, "溪桥锚点 · 未登记", new Color(.77f, .82f, .85f), -23f);
        }

        private void DrawTidewindFieldRoutes(Rect mapRect, Rect bounds, DesignPackMap region, bool surveyed, bool vineOpen, bool rockOpen)
        {
            if (Event.current.type != EventType.Repaint) return;

            if (surveyed || vineOpen)
            {
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindGeometry.MeadowBypass, SurveyTrailColor);
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindGeometry.MeadowShortTrail,
                    vineOpen ? TidewindShortcutColor : TidewindBlockedTrailColor);
            }
            if (!surveyed && !rockOpen) return;

            DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindGeometry.RuinsFoothillRoute, SurveyTrailColor);
            DrawChartPath(mapRect, bounds, region.Origin, DesignPackTidewindGeometry.RockStairTrail,
                rockOpen ? TidewindShortcutColor : TidewindBlockedTrailColor);
            if (DesignPackCatalog.TryGetInteraction(TidewindCreekCache, out var cache))
            {
                bool taken = Session.Progress.openedChestIds.Contains(cache.Id);
                DrawNamedPin(mapRect, bounds, cache.Position, taken ? "溪边箱 · 已取" : "溪边箱",
                    taken ? new Color(.70f, .71f, .70f) : new Color(.54f, 1f, .63f), 18f);
            }
            if (rockOpen && DesignPackCatalog.TryGetInteraction(DesignPackTidewindGeometry.RockLedgeCrystal, out var crystal))
                MapDot(mapRect, bounds, crystal.Position,
                    Session.NodeAvailable(crystal.Id) ? HabitatPinColor : TidewindBlockedTrailColor, 7f);
        }

        private void DrawTidewindFork(Rect mapRect, Rect bounds, DesignPackMap region, bool surveyed)
        {
            if (Event.current.type != EventType.Repaint) return;

            var forest = DesignPackTidewindGeometry.ForkToForest;
            var ruins = DesignPackTidewindGeometry.ForkToRuins;
            DrawChartPath(mapRect, bounds, region.Origin, forest, TidewindForestTrailColor);
            DrawChartPath(mapRect, bounds, region.Origin, ruins, TidewindRuinsTrailColor);
            if (!surveyed)
            {
                DrawNamedPin(mapRect, bounds, region.Origin + forest[forest.Length - 1], "北林门", TidewindForestTrailColor);
                DrawNamedPin(mapRect, bounds, region.Origin + ruins[ruins.Length - 1], "遗迹东路", TidewindRuinsTrailColor);
            }
            if (DesignPackCatalog.TryGetInteraction(DesignPackNarrative.TidewindForkSign, out var sign))
                MapDot(mapRect, bounds, sign.Position, new Color(.83f, .74f, .55f), 7f);
        }

        private void DrawRuinsSurvey(Rect mapRect, Rect bounds, DesignPackMap region, bool cacheTaken)
        {
            if (Event.current.type != EventType.Repaint) return;

            Vector2 LocalPoint(Vector2 point) => MapPoint(mapRect, bounds, region.Origin + point);
            var crossing = DesignPackRuinsGeometry.SouthArchiveWalk;
            DrawChartPath(mapRect, bounds, region.Origin, RuinsArchiveTrail, RuinsArchiveRouteColor);
            DrawChartDashes(LocalPoint(RuinsArchiveTrail[RuinsArchiveTrail.Length - 1]), LocalPoint(crossing[0]), RuinsArchiveRouteColor);
            DrawChartPath(mapRect, bounds, region.Origin, crossing, RuinsArchiveRouteColor);
            DrawChartPath(mapRect, bounds, region.Origin, RuinsTempleTrail, RuinsTempleRouteColor);

            if (DesignPackCatalog.TryGetInteraction("M03_TIDE_TEMPLE", out var temple))
            {
                DrawChartDashes(LocalPoint(RuinsTempleTrail[RuinsTempleTrail.Length - 1]),
                    MapPoint(mapRect, bounds, temple.ApproachPosition), RuinsTempleRouteColor);
                DrawNamedPin(mapRect, bounds, temple.ApproachPosition, "潮汐神殿", RuinsTempleRouteColor);
            }
            if (DesignPackCatalog.TryGetInteraction("M03_CRYSTAL_ARCHIVE", out var archive))
            {
                DrawChartDashes(LocalPoint(crossing[crossing.Length - 1]),
                    MapPoint(mapRect, bounds, archive.ApproachPosition), RuinsArchiveRouteColor);
                DrawNamedPin(mapRect, bounds, archive.ApproachPosition, "晶簇档案馆", RuinsArchiveRouteColor);
            }
            if (DesignPackCatalog.TryGetInteraction(RuinsCausewayCache, out var cache))
            {
                var cacheColor = cacheTaken ? new Color(.77f, .82f, .85f) : new Color(.54f, 1f, .63f);
                DrawChartPath(mapRect, bounds, region.Origin, RuinsCacheTrail, cacheColor);
                DrawChartDashes(LocalPoint(RuinsCacheTrail[RuinsCacheTrail.Length - 1]),
                    MapPoint(mapRect, bounds, cache.ApproachPosition), cacheColor);
                DrawNamedPin(mapRect, bounds, cache.ApproachPosition, cacheTaken ? "补给箱 · 已领" : "补给箱 · 未取", cacheColor);
            }
        }

        private string TideFerryChartLabel(bool sluiceOpen)
        {
            if (!sluiceOpen) return "水位高过靠泊刻度";
            if (Session.LiveTideFerry is not { } ferry) return "水路已恢复";
            if (ferry.Moving) return "横渡中";
            return ferry.DockedAtWest ? "停靠西码头" : "停靠东码头";
        }

        private void DrawCrystalConduitChart(Rect mapRect, Rect bounds, DesignPackMap region, bool conduitOpen)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color crystal = new Color(.81f, .67f, 1f);
            var route = DesignPackRuinsGeometry.ConduitRoute;
            if (!conduitOpen)
            {
                DrawNamedPin(mapRect, bounds, region.Origin + route[0], "导能台", crystal, 22f);
                return;
            }

            DrawChartPath(mapRect, bounds, region.Origin, route, crystal);
            DrawNamedPin(mapRect, bounds, region.Origin + DesignPackRuinsGeometry.CrystalSpan.center,
                "晶桥 · 已通", crystal, 15f);
            if (DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.ConduitShards, out var shards))
            {
                bool available = Session.NodeAvailable(shards.Id);
                MapDot(mapRect, bounds, shards.Position, available ? crystal : new Color(.68f, .69f, .74f), 7f);
            }
        }

        private void DrawNorthPassChart(Rect mapRect, Rect bounds, DesignPackMap region, bool northBound, bool sluiceOpen, bool conduitOpen)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool open = Session.World.IsFieldOpen(DesignPackRuinsGeometry.NorthExit);
            var bronze = open ? RuinsNorthAscentColor : new Color(.73f, .71f, .64f);
            var route = DesignPackRuinsGeometry.NorthPass;
            if (northBound)
            {
                DrawChartPath(mapRect, bounds, region.Origin, RuinsTempleTrail, bronze);
                DrawChartPath(mapRect, bounds, region.Origin, RuinsTempleNorthWalk, bronze);
                DrawChartPath(mapRect, bounds, region.Origin, RuinsNorthBankWalk, bronze);
                if (!sluiceOpen && conduitOpen)
                {
                    DrawChartPath(mapRect, bounds, region.Origin, RuinsCausewayNorthReturn, bronze);
                    DrawChartPath(mapRect, bounds, region.Origin, DesignPackRuinsGeometry.SouthArchiveWalk, bronze);
                    DrawChartPath(mapRect, bounds, region.Origin, RuinsCausewayArchiveReturn, bronze);
                }
                DrawNamedPin(mapRect, bounds, region.Origin + RuinsNorthBankWalk[^2],
                    "神殿东侧 · 北岸阶", bronze, -15f);
            }
            DrawChartPath(mapRect, bounds, region.Origin, route, bronze);
            DrawNamedPin(mapRect, bounds, region.Origin + route[route.Length - 1],
                open ? "遗迹北门 · 已通" : "遗迹北门 · 验印", bronze, 9f);
        }

        private void DrawTideFerryChart(Rect mapRect, Rect bounds, DesignPackMap region, bool sluiceOpen, bool northBound)
        {
            if (Event.current.type != EventType.Repaint) return;

            Vector2 WestToMap(Vector2 point) => MapPoint(mapRect, bounds, region.Origin + point);
            Vector2 west = region.Origin + DesignPackRuinsGeometry.WestPier;
            Vector2 east = region.Origin + DesignPackRuinsGeometry.EastPier;
            var path = RuinsWestQuayWalk;
            bool hasControl = DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.WaterGate, out var control);
            if (hasControl)
                DrawChartDashes(MapPoint(mapRect, bounds, control.ApproachPosition), WestToMap(path[0]), SurveyTrailColor);
            for (int i = 1; i < path.Length; i++)
                DrawChartDashes(WestToMap(path[i]), WestToMap(path[i - 1]),
                    northBound && sluiceOpen ? RuinsNorthAscentColor : SurveyTrailColor);
            if (northBound && sluiceOpen)
                DrawChartPath(mapRect, bounds, region.Origin, RuinsEastQuayReturn, RuinsNorthAscentColor);

            Color inactive = new Color(.68f, .76f, .81f);
            Color route = sluiceOpen ? FerryRouteColor : inactive;
            DrawChartDashes(MapPoint(mapRect, bounds, west), MapPoint(mapRect, bounds, east), route);
            DrawNamedPin(mapRect, bounds, west, sluiceOpen ? northBound ? "西码头 · 登岸" : "西码头" : "西码头 · 停运", route, 15f);
            DrawNamedPin(mapRect, bounds, east, northBound && sluiceOpen ? "东码头 · 向西" : "东码头", route, -14f);
            if (!sluiceOpen && hasControl)
                DrawNamedPin(mapRect, bounds, control.ApproachPosition, "控水台", route, -14f);
            if (sluiceOpen && Session.LiveTideFerry is { } ferry)
                MapDot(mapRect, bounds, ferry.Position, new Color(.86f, .97f, 1f), 8f);

            if (sluiceOpen && Session.Progress.seals.HasSeal("tidal-warden")
                && DesignPackCatalog.TryGetInteraction(RuinsTideShellBed, out var shellBed))
            {
                Vector2 sideLanding = WestToMap(new Vector2(62.45f, 42.15f));
                DrawChartDashes(MapPoint(mapRect, bounds, east), sideLanding, SurveyTrailColor);
                DrawChartDashes(sideLanding, MapPoint(mapRect, bounds, shellBed.Position), SurveyTrailColor);
                bool ready = Session.NodeAvailable(shellBed.Id);
                DrawNamedPin(mapRect, bounds, shellBed.Position, ready ? "回水湾贝床 · 可采" : "回水湾贝床 · 恢复中",
                    ready ? new Color(.54f, 1f, .63f) : inactive, -44f);
                if (DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.BackwaterCoral, out var coral))
                {
                    Vector2 stairFoot = WestToMap(new Vector2(66.15f, 39.65f));
                    DrawChartDashes(MapPoint(mapRect, bounds, shellBed.Position), stairFoot, SurveyTrailColor);
                    DrawChartDashes(stairFoot, MapPoint(mapRect, bounds, coral.Position), SurveyTrailColor);
                    bool hasBranch = Session.NodeAvailable(coral.Id);
                    DrawNamedPin(mapRect, bounds, coral.Position, hasBranch ? "回水珊枝 · 可拾" : "回水珊枝 · 等待退潮",
                        hasBranch ? new Color(1f, .66f, .53f) : inactive, 21f);
                }
            }
        }

        private void DrawForestSurvey(Rect mapRect, Rect bounds, DesignPackMap region, bool surveyed, bool bridgeOpen, bool returnOpen)
        {
            if (Event.current.type != EventType.Repaint) return;

            const int groveIndex = 5;
            var mainPath = region.Routes[0];
            if (surveyed)
            {
                DrawChartPath(mapRect, bounds, region.Origin, mainPath, SurveyTrailColor, groveIndex);
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackForestGeometry.GroveStairFromSouth, SurveyTrailColor);
                DrawChartPath(mapRect, bounds, region.Origin, FireflyMeadowTrail, SurveyTrailColor);
                if (DesignPackCatalog.TryGetInteraction(DesignPackNarrative.ForestSouthEntry, out var entry))
                    DrawNamedPin(mapRect, bounds, entry.ApproachPosition, "南门巡路牌", SurveyTrailColor);
                if (DesignPackCatalog.TryGetInteraction("M02_FIREFLY_MEADOW", out var meadow))
                    DrawNamedPin(mapRect, bounds, meadow.Position, "萤火草甸 · 藤角鹿", HabitatPinColor, 12f);
                if (DesignPackCatalog.TryGetInteraction("M02_POLLEN", out var pollen))
                    DrawNamedPin(mapRect, bounds, pollen.Position, "萤火花粉", new Color(.54f, 1f, .63f), -13f);
            }
            DrawChartLandmark(mapRect, bounds, "M02_ANCIENT_GROVE", SurveyTrailColor);

            Vector2 Plot(Vector2 localPoint) => MapPoint(mapRect, bounds, region.Origin + localPoint);
            Vector2 grove = mainPath[groveIndex];
            if (DesignPackCatalog.TryGetInteraction(DesignPackForestGeometry.RootBridge, out var bridge))
                DrawNamedPin(mapRect, bounds, bridge.Position, bridgeOpen ? "树根桥 · 已接" : "树根桥 · 待修", SurveyTrailColor);
            if (Session.World.IsFieldOpen(DesignPackForestGeometry.SealGate))
            {
                var north = DesignPackForestGeometry.NorthApproach;
                DrawChartDashes(Plot(grove), Plot(north[0]), SurveyTrailColor);
                DrawChartPath(mapRect, bounds, region.Origin, north, SurveyTrailColor);
                DrawChartLandmark(mapRect, bounds, DesignPackForestGeometry.SealGate, SurveyTrailColor);
            }
            var east = DesignPackForestGeometry.EastReturn;
            if (bridgeOpen)
            {
                Color branchColor = returnOpen ? ReturnTrailColor : SurveyTrailColor;
                var crossing = DesignPackForestGeometry.BridgeApproach;
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackForestGeometry.GroveStairToBridge, branchColor);
                DrawChartPath(mapRect, bounds, region.Origin, crossing, branchColor);
                DrawChartDashes(Plot(crossing[crossing.Length - 1]), Plot(east[0]), branchColor);
                if (DesignPackCatalog.TryGetInteraction(ForestEastSpringDew, out var spring))
                {
                    DrawChartDashes(Plot(east[0]), MapPoint(mapRect, bounds, spring.Position), branchColor);
                    bool ready = Session.NodeAvailable(spring.Id);
                    DrawNamedPin(mapRect, bounds, spring.Position, ready ? "泉边露草 · 可采" : "泉边露草 · 恢复中",
                        ready ? new Color(.54f, 1f, .63f) : new Color(.77f, .82f, .85f), 15f);
                }
            }
            if (returnOpen)
            {
                DrawChartPath(mapRect, bounds, region.Origin, east, ReturnTrailColor);
                DrawNamedPin(mapRect, bounds, region.Origin + DesignPackForestGeometry.SouthThreshold.center,
                    "南阶回路", ReturnTrailColor);
            }
        }

        private void DrawForestLookoutChart(Rect mapRect, Rect bounds, DesignPackMap region, bool lookoutKnown, bool shortcutOpen)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (lookoutKnown)
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackForestGeometry.LookoutAscent, SurveyTrailColor);
            if (shortcutOpen)
                DrawChartPath(mapRect, bounds, region.Origin, DesignPackForestGeometry.LookoutShortcut, ForestLookoutTrailColor);
            if (DesignPackCatalog.TryGetInteraction(DesignPackForestSporeCluster.ResourceId, out var spores))
            {
                bool ready = Session.NodeAvailable(spores.Id);
                DrawNamedPin(mapRect, bounds, spores.Position, ready ? "观景台 · 孢粉可采" : "观景台 · 孢粉恢复中",
                    ready ? new Color(.54f, 1f, .63f) : new Color(.77f, .82f, .85f), -14f);
            }
        }

        private void DrawForestClearingChart(Rect mapRect, Rect bounds, DesignPackMap region, bool found, bool restored,
            bool nurseryKnown)
        {
            if (Event.current.type != EventType.Repaint) return;

            var clearingPath = DesignPackForestGeometry.ClearingPath;
            if (!found)
            {
                DrawNamedPin(mapRect, bounds, region.Origin + clearingPath[0], "草甸北缘 · 返青线索", ForestClearingTrailColor, -13f);
                return;
            }

            // Stop at the keeper's record instead of continuing to the waterfall stairs.
            DrawChartPath(mapRect, bounds, region.Origin, region.Routes[1], ForestClearingTrailColor, 3);
            DrawChartPath(mapRect, bounds, region.Origin, clearingPath, ForestClearingTrailColor, clearingPath.Length - 1);
            if (!DesignPackCatalog.TryGetInteraction(DesignPackNarrative.ForestHiddenClearing, out var record)) return;

            string label = nurseryKnown ? "护苗花圃 · 育苗已记" : restored ? "护苗花圃 · 可读笔记" : "护苗花圃";
            DrawNamedPin(mapRect, bounds, record.ApproachPosition, label, ForestClearingTrailColor, -18f);
        }

        private static void DrawChartPath(Rect mapRect, Rect bounds, Vector2 origin, IReadOnlyList<Vector2> path, Color color,
            int pointCount = int.MaxValue)
        {
            int count = Mathf.Min(path.Count, pointCount);
            for (int i = 1; i < count; i++)
                DrawChartDashes(MapPoint(mapRect, bounds, origin + path[i - 1]), MapPoint(mapRect, bounds, origin + path[i]), color);
        }

        private (DesignPackNode node, string species, string hint) RecordedHabitat(string mapId)
        {
            // The real field record unlocks the chart pin, as opposed to merely entering the region.
            (string sign, string encounter, string species, string hint) = mapId switch
            {
                "M01" => ("M01_FOREST_SCOUT_SIGN", "M01_ENCOUNTER_GRASS", "露栗团鼠",
                    "露栗团鼠 · 苔藓系\n它在北路指引东北的高草活动。\n结伴后可帮忙接根桥。"),
                "M03" => (DesignPackRuinsGeometry.ArrivalSnailSign, "M03_CRYSTAL_SNAIL_SIGHTING", "晶角蜗牛",
                    "晶角蜗牛 · 晶能系\n罗盘前庭东北，喜欢莓果团。"),
                _ => (null, null, null, null)
            };
            if (sign == null || !Session.Progress.storyFlags.Contains(sign)
                || !DesignPackCatalog.TryGetInteraction(encounter, out var node)) return (null, null, null);
            return (node, species, hint);
        }

        private void DrawWaypointTravel(IReadOnlyList<WorldWaypoint> waypoints)
        {
            if (waypoints.Count == 0) return;
            if (!Session.CanUseWaypoints)
            {
                GUI.Label(new Rect(588, 589, 319, 63), "完成捕获教学并向 Watcher 回报后，\n可以登记巡路锚点。", small);
                return;
            }
            for (int i = 0; i < waypoints.Count; i++)
            {
                var waypoint = waypoints[i];
                var row = new Rect(588, 589 + i * 33, 319, 30);
                if (!Session.IsWaypointUnlocked(waypoint.Id))
                    GUI.Label(row, waypoint.Name + " · 靠近后按 E 登记", small);
                else if (!Session.CanTravelToWaypoint(waypoint.Id))
                    GUI.Label(row, waypoint.Name + " · 暂不可前往", small);
                else if (GUI.Button(row, "前往 " + waypoint.Name, button) && Session.TravelToWaypoint(waypoint.Id))
                    return;
            }
        }

        private static void DrawWaypointPin(Rect mapRect, Rect bounds, Vector2 waypoint)
        {
            Vector2 point = MapPoint(mapRect, bounds, waypoint);
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, point);
            DrawRule(new Rect(point.x - 6f, point.y - 6f, 12f, 12f), new Color(.16f, .11f, .18f));
            DrawRule(new Rect(point.x - 4f, point.y - 4f, 8f, 8f), WaypointPinColor);
            GUI.matrix = matrix;
        }

        private void DrawLighthouseChartNotes(bool revealed, bool returnOpen, bool westStairKnown)
        {
            GUI.Label(new Rect(163, 263, 388, 60), revealed
                ? returnOpen ? "灯塔庭院\n东崖回梯已通" : "灯塔庭院\n南阶通共鸣广场，西岔通半山营地"
                : "灯塔庭院\n入口在潮汐遗迹北侧", body);

            if (revealed)
            {
                int placed = Session.LighthouseInsertedSeals;
                for (int i = 0; i < GameSession.LighthouseSealNames.Count; i++)
                {
                    bool next = i == placed && Session.HasThreeSeals;
                    string status = i < placed ? "已归位" : next ? "下一枚" : "待放入";
                    Color paper = i < placed ? new Color(.73f, .85f, .74f)
                        : next ? new Color(.95f, .80f, .54f) : new Color(.85f, .85f, .81f);
                    var badge = new Rect(163 + i * 131, 323, 126, 26);
                    DrawRule(badge, paper);
                    GUI.Label(new Rect(badge.x + 8, badge.y, badge.width - 10, badge.height),
                        GameSession.LighthouseSealNames[i] + " · " + status, growthLabel);
                }
            }

            string route;
            if (!revealed)
                route = Session.HasThreeSeals ? "遗迹北口已经开启，沿上行石阶前往灯塔。"
                    : "集齐森印、潮印和晶印后，可以从遗迹北口登岛。";
            else if (returnOpen)
                route = Session.LighthouseReturnGuidance();
            else if (Session.World.IsFieldOpen(DesignPackLighthouseGeometry.Threshold))
                route = "观测者已让开前庭的通道。沿中央石阶前往塔顶战台。";
            else if (Session.World.IsFieldOpen(DesignPackLighthouseGeometry.Gate))
                route = "三印门已开启。穿过石门，在前庭接受观测者的试炼。";
            else
                route = Session.LighthouseRestSuggestion ?? (Session.Progress.roomId == "lighthouse-0"
                    ? Session.Objective : "到共鸣广场放入三印，再沿中央石阶走到门前。");
            bool knowWesternGallery = revealed && Session.LighthouseWestRelayInscriptionRead;
            GUI.Label(new Rect(163, 351, 388, 78), route, body);
            if (revealed && !returnOpen)
                GUI.Label(new Rect(163, 429, 388, 27), Session.LighthouseCampPrepared
                    ? "已登记半山回返点 · 灯塔败退时回到这里" : "半山篝火休息可恢复伙伴，并登记败退回返点", small);

            if (knowWesternGallery)
            {
                string relay = Session.LighthouseWestRelayRestored ? "西廊回讯已接通" : "西廊回讯标待校准";
                bool collected = Session.Progress.openedChestIds.Contains("M04_WEST_CLOISTER_CACHE");
                GUI.Label(new Rect(163, 453, 388, 29), relay + (collected ? "　西廊补给已取" : "　西廊补给未取"), small);
            }
            if (revealed)
                GUI.Label(new Rect(163, 486, 388, 109), "金色：你的位置　蓝色：南入口\n绿色：半山营地"
                    + (returnOpen ? "　紫色虚线：东阶回程" : "")
                    + (westStairKnown ? "\n橙色虚线 · " + (knowWesternGallery ? "半山石阶与西廊旧路" : "半山通往西廊的石阶") : "")
                    + "\n" + WaypointLegend, small);
            if (revealed && Session.LighthouseUpperCacheKnown)
            {
                DrawRule(new Rect(165, 601, 12, 12), ink);
                DrawRule(new Rect(167, 603, 8, 8), LighthouseUpperCacheColor);
                GUI.Label(new Rect(184, 592, 367, 30), "前庭东侧 · 守灯人遗物箱 · "
                    + (Session.LighthouseUpperCacheTaken ? "已领" : "未取"), small);
            }
        }

        private void DrawLighthouseLandmarks(Rect mapRect, Rect bounds, bool westStairKnown)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color surveyed = new Color(.95f, .90f, .75f);
            Color camp = new Color(.54f, 1f, .63f);
            if (!Session.Progress.chapterCompleted)
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseGeometry.HalfwayCampTrail, camp);
            if (Session.Progress.storyFlags.Contains(DesignPackLighthouseGeometry.SouthEntry))
            {
                var landingTrail = DesignPackLighthouseGeometry.SouthLandingTrail;
                DrawChartPath(mapRect, bounds, bounds.min, landingTrail, surveyed, landingTrail.Length - 1);
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseGeometry.LowerPlazaTrail, surveyed);
                DrawChartLandmark(mapRect, bounds, "M04_ASCENT", surveyed);
                if (DesignPackCatalog.TryGetInteraction(DesignPackLighthouseGeometry.LandingCache, out var supply))
                {
                    bool taken = Session.Progress.openedChestIds.Contains(supply.Id);
                    DrawNamedPin(mapRect, bounds, supply.Position, taken ? "路边补给 · 已取" : "路边补给",
                        taken ? new Color(.76f, .79f, .81f) : camp, 14f);
                }
            }
            var galleryColor = new Color(.98f, .71f, .43f);
            if (westStairKnown)
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseCloister.CampToWestCloister, galleryColor);
            if (Session.LighthouseWestRelayInscriptionRead)
            {
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseGeometry.WestCloisterTrail, galleryColor);
                DrawNamedPin(mapRect, bounds, bounds.min + DesignPackLighthouseGeometry.WestRelayMarker,
                    Session.LighthouseWestRelayRestored ? "西廊 · 已接通" : "西廊回讯标", galleryColor, -24f);
                if (DesignPackCatalog.TryGetInteraction("M04_WEST_CLOISTER_CACHE", out var westCache))
                    MapDot(mapRect, bounds, westCache.Position,
                        Session.Progress.openedChestIds.Contains(westCache.Id) ? new Color(.72f, .68f, .62f) : galleryColor, 6f);
            }
            if (DesignPackCatalog.TryGetInteraction(DesignPackLighthouseGeometry.HalfwayCamp, out var halfway))
                DrawNamedPin(mapRect, bounds, halfway.Position, Session.LighthouseCampPrepared && !Session.Progress.chapterCompleted
                    ? "半山回返点" : "半山营地", camp);
            int seals = Session.LighthouseInsertedSeals;
            bool doorOpen = Session.World.IsFieldOpen(DesignPackLighthouseGeometry.Gate);
            if (seals > 0 || Session.Progress.storyFlags.Contains(DesignPackLighthouseGeometry.SouthEntry))
            {
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseGeometry.GateEastAscent, surveyed);
                DrawChartPath(mapRect, bounds, bounds.min, DesignPackLighthouseGeometry.GateApproach,
                    seals == 3 ? new Color(.98f, .79f, .45f) : surveyed);
            }
            if (DesignPackCatalog.TryGetInteraction(DesignPackLighthouseGeometry.Plaza, out var plaza))
                DrawNamedPin(mapRect, bounds, plaza.Position, "共鸣广场 · " + seals + "/3", surveyed, 15f);
            if (DesignPackCatalog.TryGetInteraction(DesignPackLighthouseGeometry.Gate, out var gate))
                DrawNamedPin(mapRect, bounds, gate.Position, doorOpen ? "三印之门 · 已开启"
                    : seals == 3 ? "三印之门 · 可开启" : "三印之门", surveyed, Session.LighthouseUpperCacheKnown ? -2f : -12f);
            if (doorOpen && DesignPackCatalog.TryGetInteraction(DesignPackNarrative.LighthouseForecourt, out var forecourt))
                DrawNamedPin(mapRect, bounds, forecourt.Position, forecourt.DisplayName, surveyed, westOfPin: Session.LighthouseUpperCacheKnown);
            if (Session.World.IsFieldOpen(DesignPackLighthouseGeometry.Threshold))
                DrawChartLandmark(mapRect, bounds, "M04_FINAL_ARENA", surveyed);
            if (Session.Progress.storyFlags.Contains(DesignPackNarrative.LighthouseEastLookout)
                && DesignPackCatalog.TryGetInteraction("M04_EAST_LOOKOUT_CACHE", out var cache))
            {
                bool taken = Session.Progress.openedChestIds.Contains(cache.Id);
                var cacheColor = taken ? new Color(.77f, .82f, .85f) : new Color(.54f, 1f, .63f);
                DrawNamedPin(mapRect, bounds, cache.Position, taken ? "东瞭望台补给 · 已领" : "东瞭望台补给 · 未取", cacheColor);
            }
            if (Session.LighthouseUpperCacheKnown && DesignPackCatalog.TryGetInteraction(DesignPackNarrative.LighthouseUpperCache, out var relic))
            {
                MapDot(mapRect, bounds, relic.Position, ink, 10f);
                MapDot(mapRect, bounds, relic.Position, LighthouseUpperCacheColor, 6f);
            }
        }

        private void DrawChartLandmark(Rect mapRect, Rect bounds, string id, Color color)
        {
            if (!DesignPackCatalog.TryGetInteraction(id, out var landmark)) return;
            DrawNamedPin(mapRect, bounds, landmark.Position, landmark.DisplayName, color);
        }

        private void DrawNamedPin(Rect mapRect, Rect bounds, Vector2 point, string name, Color color, float labelShiftY = 0f,
            bool westOfPin = false)
        {
            if (mapPinLabel == null)
                mapPinLabel = new GUIStyle(small) {
                    fontSize = 14, wordWrap = false, alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(.99f, .95f, .85f) }
                };
            Vector2 pixel = MapPoint(mapRect, bounds, point);
            var label = new GUIContent(name);
            float width = mapPinLabel.CalcSize(label).x + 10f;
            float x = westOfPin ? pixel.x - 8f - width : pixel.x + 8f;
            var backing = new Rect(Mathf.Clamp(x, mapRect.xMin, mapRect.xMax - width),
                Mathf.Clamp(pixel.y - 10f + labelShiftY, mapRect.yMin, mapRect.yMax - 20f), width, 20f);
            DrawRule(backing, new Color(.095f, .12f, .17f, .91f));
            GUI.Label(new Rect(backing.x + 5f, backing.y, backing.width - 5f, backing.height), label, mapPinLabel);
            MapDot(mapRect, bounds, point, color, 6f);
        }

        private void DrawLighthouseReturnTrail(Rect mapRect, Rect bounds, DesignPackMap region)
        {
            if (Event.current.type != EventType.Repaint) return;
            var summitStair = new Vector2(40f, 58f);
            Vector2 previous = MapPoint(mapRect, bounds, region.Origin + new Vector2(40f, 56f));
            DrawChartDashes(MapPoint(mapRect, bounds, region.Origin + new Vector2(40f, 61f)), previous, ReturnTrailColor);
            foreach (Vector2 waypoint in DesignPackLighthouseGeometry.ReturnTrail)
            {
                Vector2 next = MapPoint(mapRect, bounds, region.Origin + waypoint);
                DrawChartDashes(previous, next, ReturnTrailColor);
                previous = next;
            }
            var landing = MapPoint(mapRect, bounds, region.Origin + DesignPackLighthouseGeometry.SouthLandingTrail[1]);
            DrawChartDashes(previous, landing, ReturnTrailColor);
            DrawChartDashes(landing, MapPoint(mapRect, bounds, region.Spawn), ReturnTrailColor);
            DrawNamedPin(mapRect, bounds, region.Origin + summitStair, "塔顶南阶", ReturnTrailColor,
                Session.LighthouseUpperCacheKnown ? -12f : 16f, westOfPin: Session.LighthouseUpperCacheKnown);
            DrawNamedPin(mapRect, bounds, region.Origin + DesignPackLighthouseGeometry.ReturnTrail[2],
                "东崖回梯", ReturnTrailColor, -16f);
        }

        private static void DrawChartDashes(Vector2 from, Vector2 to, Color color)
        {
            Vector2 span = to - from;
            float length = span.magnitude;
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg, from);
            for (float start = 0f; start < length; start += 10f)
            {
                float width = Mathf.Min(6f, length - start);
                DrawRule(new Rect(from.x + start, from.y - 2f, width, 4f), new Color(.20f, .13f, .33f));
                DrawRule(new Rect(from.x + start, from.y - 1f, width, 2f), color);
            }
            GUI.matrix = matrix;
        }

        private void LateUpdate()
        {
            // OnGUI runs during URP submission in the player. Render the chart before that pass.
            if (Session == null || Session.Panel != GamePanel.WorldMap) return;
            if (selectedMap < 0) selectedMap = DesignPackCatalog.GetMap(Session.Progress.roomId).Index;
            var region = DesignPackCatalog.Maps[selectedMap];
            if (shownChamber != null && Session.Progress.visitedMapIds.Contains(shownChamber.Id))
                RenderTerrainMap(shownChamber.Id, shownChamber.Name, shownChamber.Bounds);
            else if (showCenterMap && Session.Progress.visitedMapIds.Contains(DesignPackCompanionCenter.RoomId))
                RenderTerrainMap(DesignPackCompanionCenter.RoomId, "海岸伙伴中心", DesignPackCompanionCenter.Bounds);
            else if (Session.Progress.visitedMapIds.Contains(region.RoomId)) RenderTerrainMap(region.Id, region.Name, region.Bounds);
        }

        private void RenderTerrainMap(string mapId, string mapName, Rect bounds)
        {
            int revision = Session.Progress.completedFieldIds.Count * 12 + Session.Progress.seals.Count * 2
                + (Session.Progress.chapterCompleted ? 1 : 0);
            if (mapCacheRevision != revision)
            {
                foreach (var old in mapTextures.Values) if (old != null) Destroy(old);
                mapTextures.Clear(); mapCacheRevision = revision;
            }
            if (mapTextures.TryGetValue(mapId, out var cached))
            {
                if (cached.IsCreated()) return;
                Destroy(cached);
                mapTextures.Remove(mapId);
            }
            if (chartCamera == null)
            {
                var host = new GameObject("Offscreen nautical chart camera", typeof(Camera));
                host.transform.SetParent(transform, false);
                chartCamera = host.GetComponent<Camera>();
                chartCamera.enabled = false;
                chartCamera.orthographic = true;
                chartCamera.clearFlags = CameraClearFlags.SolidColor;
                chartCamera.backgroundColor = new Color(.08f, .16f, .21f);
                chartCamera.transparencySortMode = TransparencySortMode.CustomAxis;
                chartCamera.transparencySortAxis = Vector3.up;
                chartCamera.GetUniversalAdditionalCameraData().SetRenderer(0);
            }
            chartCamera.orthographicSize = bounds.height * .5f;
            chartCamera.aspect = bounds.width / bounds.height;
            chartCamera.transform.position = new Vector3(bounds.center.x, bounds.center.y, -10f);
            int width = Mathf.RoundToInt(bounds.width * 10), height = Mathf.RoundToInt(bounds.height * 10);
            var buffer = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = mapName + "图", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            try
            {
                RenderPipeline.SubmitRenderRequest(chartCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
            }
            catch
            {
                Destroy(buffer);
                throw;
            }
            mapTextures.Add(mapId, buffer);
        }
        private static Vector2 MapPoint(Rect rect, Rect bounds, Vector2 point)
        {
            Vector2 local = point - bounds.min;
            return new Vector2(rect.x + local.x / bounds.width * rect.width, rect.yMax - local.y / bounds.height * rect.height);
        }

        private static void MapDot(Rect rect, Rect bounds, Vector2 point, Color color, float size)
        {
            Vector2 pixel = MapPoint(rect, bounds, point);
            DrawRule(new Rect(pixel.x - size * .5f, pixel.y - size * .5f, size, size), color);
        }
    }
}

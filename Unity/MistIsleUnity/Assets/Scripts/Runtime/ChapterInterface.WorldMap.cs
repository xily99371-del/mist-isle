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
            if (selectedMap == 0 && Session.Progress.visitedMapIds.Contains(DesignPackCompanionCenter.RoomId))
            {
                if (GUI.Button(new Rect(163, 579, 264, 39), showCenterMap ? "查看海岸营地" : "查看伙伴中心", button)) showCenterMap = !showCenterMap;
            }
            else showCenterMap = false;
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
            string subtitle = selectedRegion.Id == "M03" ? "潮汐神殿与晶簇档案馆\n北侧阶道通往灯塔庭院" : "营地 ↔ 潮风小径\n小径向北接林地，向东接遗迹";
            GUI.Label(new Rect(163, 263, 388, 75), shownChamber?.Name ?? (showCenterMap ? "海岸伙伴中心\n储物棚前往院馆" : subtitle), body);
            GUI.Label(new Rect(163, 351, 388, 106), shownChamber?.Description ?? (showCenterMap ? "西侧栖息庭，东侧苗圃。\n石阶上设有照护、训练和收藏服务。" : Session.HasThreeSeals
                ? "三处守护已经回应，遗迹北口通往灯塔。"
                : "林地与遗迹可以自由选择先后。\n森印、潮印与晶印齐全后，灯塔通路开启。"), body);
            GUI.Label(new Rect(163, 478, 388, 91), "金色：你的位置\n蓝色：出入口　绿色：营地服务\n地图会随抵达区域展开。", small);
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
                else
                {
                    foreach (var node in selectedRegion.Nodes.Where(n => n.Kind == "shop" || n.Kind == "campfire" || n.Id == "watcher" || n.Id == "shiguang"))
                        MapDot(mapRect, bounds, node.Position, new Color(.54f, 1f, .63f), 6);
                    if (selectedRegion.Id == "M03")
                        foreach (var chamber in DesignPackRuinsInterior.Chambers)
                            if (Session.Progress.visitedMapIds.Contains(chamber.Id))
                                MapDot(mapRect, bounds, selectedRegion.Origin + chamber.Entrance, new Color(.4f, .83f, 1f), 7);
                    if (selectedMap == 0 && Session.Progress.visitedMapIds.Contains(DesignPackCompanionCenter.RoomId)
                        && DesignPackCatalog.TryGetInteraction(DesignPackCompanionCenter.DoorIn, out var entrance))
                        MapDot(mapRect, bounds, entrance.ApproachPosition, new Color(.54f, 1f, .63f), 6);
                }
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
            CloseButton();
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
        private static void MapDot(Rect rect, Rect bounds, Vector2 point, Color color, float size)
        {
            Vector2 local = point - bounds.min;
            float x = rect.x + local.x / bounds.width * rect.width, y = rect.yMax - local.y / bounds.height * rect.height;
            Color previous = GUI.color; GUI.color = color;
            GUI.DrawTexture(new Rect(x - size * .5f, y - size * .5f, size, size), Texture2D.whiteTexture); GUI.color = previous;
        }
    }
}

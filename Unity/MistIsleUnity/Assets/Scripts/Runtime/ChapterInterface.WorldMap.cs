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
                if (GUI.Button(new Rect(156 + i * 194, 196, 184, 49), map.Name + (visited ? " · 已抵达" : " · 未抵达"), button)) selectedMap = i;
            }
            var selectedRegion = maps[selectedMap];
            bool revealed = Session.Progress.visitedMapIds.Contains(selectedRegion.RoomId);
            GUI.Label(new Rect(163, 263, 388, 75), "营地 ↔ 潮风小径\n小径向北接林地，向东接遗迹", body);
            GUI.Label(new Rect(163, 351, 388, 106), Session.HasThreeSeals
                ? "三处守护已经回应，遗迹北口通往灯塔。"
                : "林地与遗迹可以自由选择先后。\n森印、潮印与晶印齐全后，灯塔通路开启。", body);
            GUI.Label(new Rect(163, 478, 388, 91), "金色：你的位置\n蓝色：出入口　绿色：营地服务\n地图会随抵达区域展开。", small);
            var area = new Rect(588, 266, 508, 317);
            GUI.Box(area, GUIContent.none, card);
            if (!revealed) GUI.Label(new Rect(618, 383, 450, 80), "尚未抵达这里\n沿路牌探索后，航图将记录地形。", body);
            else
            {
                float scale = Mathf.Min((area.width - 16) / selectedRegion.Width, (area.height - 16) / selectedRegion.Height);
                var mapRect = new Rect(area.center.x - selectedRegion.Width * scale * .5f, area.center.y - selectedRegion.Height * scale * .5f,
                    selectedRegion.Width * scale, selectedRegion.Height * scale);
                if (mapTextures.TryGetValue(selectedRegion.Id, out var texture) && texture.IsCreated())
                    GUI.DrawTexture(mapRect, texture, ScaleMode.StretchToFill, false);
                else GUI.Label(new Rect(618, 383, 450, 60), "正在绘制这一带的海岸和山路…", body);
                foreach (var exit in selectedRegion.Exits) MapDot(mapRect, selectedRegion, exit.TriggerRect.center, new Color(.4f, .83f, 1f), 7);
                foreach (var node in selectedRegion.Nodes.Where(n => n.Kind == "shop" || n.Kind == "campfire" || n.Id == "watcher" || n.Id == "shiguang"))
                    MapDot(mapRect, selectedRegion, node.Position, new Color(.54f, 1f, .63f), 6);
                if (Session.Progress.roomId == selectedRegion.RoomId)
                    MapDot(mapRect, selectedRegion, Session.PlayerTransform.position, new Color(1f, .83f, .26f), 8);
                else if (selectedRegion.RoomId == DesignPackTravelerHut.CampRoom && Session.Progress.roomId == DesignPackTravelerHut.RoomId)
                    MapDot(mapRect, selectedRegion, DesignPackTravelerHut.CampDoor, new Color(1f, .83f, .26f), 8);
            }
            CloseButton();
        }

        private void LateUpdate()
        {
            // OnGUI runs during URP submission in the player. Render the chart before that pass.
            if (Session == null || Session.Panel != GamePanel.WorldMap) return;
            if (selectedMap < 0) selectedMap = DesignPackCatalog.GetMap(Session.Progress.roomId).Index;
            var region = DesignPackCatalog.Maps[selectedMap];
            if (Session.Progress.visitedMapIds.Contains(region.RoomId)) RenderTerrainMap(region);
        }

        private void RenderTerrainMap(DesignPackMap region)
        {
            int revision = Session.Progress.completedFieldIds.Count * 12 + Session.Progress.seals.Count * 2
                + (Session.Progress.chapterCompleted ? 1 : 0);
            if (mapCacheRevision != revision)
            {
                foreach (var old in mapTextures.Values) if (old != null) Destroy(old);
                mapTextures.Clear(); mapCacheRevision = revision;
            }
            if (mapTextures.TryGetValue(region.Id, out var cached))
            {
                if (cached.IsCreated()) return;
                Destroy(cached);
                mapTextures.Remove(region.Id);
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
            chartCamera.orthographicSize = region.Height * .5f;
            chartCamera.aspect = (float)region.Width / region.Height;
            chartCamera.transform.position = new Vector3(region.Bounds.center.x, region.Bounds.center.y, -10f);
            int width = region.Width * 10, height = region.Height * 10;
            var buffer = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = region.Name + "图", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            try
            {
                RenderPipeline.SubmitRenderRequest(chartCamera, new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
            }
            catch
            {
                Destroy(buffer);
                throw;
            }
            mapTextures.Add(region.Id, buffer);
        }
        private static void MapDot(Rect rect, DesignPackMap map, Vector2 point, Color color, float size)
        {
            Vector2 local = point - map.Origin;
            float x = rect.x + local.x / map.Width * rect.width, y = rect.yMax - local.y / map.Height * rect.height;
            Color previous = GUI.color; GUI.color = color;
            GUI.DrawTexture(new Rect(x - size * .5f, y - size * .5f, size, size), Texture2D.whiteTexture); GUI.color = previous;
        }
    }
}

using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private const string WaypointFlag = "waypoint:";

        public bool CanUseWaypoints => OpeningPhase == OpeningStage.Complete
            || (OpeningPhase == OpeningStage.None && Party.Count > 0);

        public bool IsWaypointUnlocked(string id)
        {
            var waypoint = DesignPackWaypoints.Find(id);
            return waypoint != null && IsWaypointUnlocked(waypoint);
        }

        public bool CanTravelToWaypoint(string id) => CanTravelToWaypoint(DesignPackWaypoints.Find(id));

        public bool TravelToWaypoint(string id)
        {
            var waypoint = DesignPackWaypoints.Find(id);
            if (!CanTravelToWaypoint(waypoint) || !ChangeRoom(waypoint.RoomId, false, null, waypoint)) return false;
            SetPanel(GamePanel.Explore);
            Notify("已抵达" + waypoint.Name + "。");
            Save(false);
            return true;
        }

        private bool CanTravelToWaypoint(WorldWaypoint waypoint)
            => waypoint != null && Panel == GamePanel.WorldMap && CanUseWaypoints && !IsWorldInputPaused
                && CanAccessWaypoint(waypoint) && IsWaypointUnlocked(waypoint);

        private bool CanAccessWaypoint(WorldWaypoint waypoint)
            => Progress.visitedMapIds.Contains(waypoint.RoomId)
                && (waypoint.RoomId != "lighthouse-0" || HasThreeSeals);

        private bool IsWaypointUnlocked(WorldWaypoint waypoint)
            => Progress.storyFlags.Contains(WaypointFlag + waypoint.Id);

        private void UseWaypoint(string id)
        {
            var waypoint = DesignPackWaypoints.Find(id);
            if (waypoint == null || waypoint.RoomId != Progress.roomId || !CanAccessWaypoint(waypoint)) return;
            // Normal E input also checks the clear line of sight to the same trigger.
            float reach = WorldInteractionRadius + DesignPackWaypoints.TriggerRadius;
            if (Vector2.SqrMagnitude((Vector2)motor.transform.position - waypoint.Position) > reach * reach) return;
            if (!CanUseWaypoints)
            {
                Notify("向 Watcher 回报首次捕获后，再来登记巡路锚点。");
                return;
            }
            if (IsWaypointUnlocked(waypoint))
            {
                SetPanel(GamePanel.WorldMap);
                return;
            }

            Progress.storyFlags.Add(WaypointFlag + waypoint.Id);
            RefreshWaypointMarkers(waypoint.Id);
            Notify(waypoint.Name + "已点亮。按 M 打开航图，即可返回这里。");
            Save(false);
        }

        private void RefreshWaypointMarkers(string activatedId = null)
        {
            foreach (var marker in GetComponentsInChildren<WorldWaypointMarker>(true))
                marker.SetRegistered(IsWaypointUnlocked(marker.WaypointId), marker.WaypointId == activatedId);
            foreach (var target in World.Interactions)
                if (target.Kind == DesignPackWaypoints.Kind && DesignPackWaypoints.Find(target.Id) is WorldWaypoint waypoint)
                    target.SetPrompt(IsWaypointUnlocked(waypoint) ? "打开航图" : "登记" + waypoint.Name);
        }
    }
}

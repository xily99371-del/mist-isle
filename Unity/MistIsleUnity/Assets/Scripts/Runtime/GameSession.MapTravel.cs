using System.Linq;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private CapsuleCollider2D TravelerFeet => motor.GetComponent<CapsuleCollider2D>();

        private DesignPackExit TravelConnection(string sourceRoom, string targetRoom)
            => !string.IsNullOrEmpty(sourceRoom) && World.RoomIds.Contains(sourceRoom)
                ? DesignPackCatalog.GetExit(sourceRoom, targetRoom) : null;

        private bool ClearMapPosition(string roomId, Vector2 point)
            => PlayerFootprintSafety.IsClear(TravelerFeet, point, World.GetBounds(roomId));

        private bool OverlapsMapExit(string roomId, Vector2 point)
        {
            Rect feet = PlayerFootprintSafety.BoundsAt(TravelerFeet, point);
            return DesignPackCatalog.TravelExits(roomId).Any(exit => feet.Overlaps(exit.TriggerRect));
        }

        private static bool NearExitApproach(DesignPackExit exit, Vector2 point)
        {
            // Covers the real 1.8-unit E sensor and boundary entry. Remote scripted jumps do not record false departures.
            Rect approach = exit.TriggerRect;
            approach.position -= Vector2.one * 2f; approach.size += Vector2.one * 4f;
            return approach.Contains(point);
        }

        private void RememberMapDeparture(DesignPackExit outgoing)
        {
            if (outgoing == null || Progress.roomId != outgoing.SourceRoom) return;
            Vector2 position = motor.transform.position;
            if (!NearExitApproach(outgoing, position) || !ClearMapPosition(outgoing.SourceRoom, position)) return;
            Vector2 local = position - World.GetBounds(outgoing.SourceRoom).min;
            var existing = Progress.mapReturnPoints.FirstOrDefault(point => point.roomId == outgoing.SourceRoom
                && point.sourceExitId == outgoing.SourceExitId);
            if (existing == null)
            {
                existing = new MapReturnPoint { roomId = outgoing.SourceRoom, sourceExitId = outgoing.SourceExitId };
                Progress.mapReturnPoints.Add(existing);
            }
            existing.localX = local.x; existing.localY = local.y;
        }

        private bool TryRememberedArrival(DesignPackExit incoming, out Vector2 point)
        {
            point = default;
            var memory = Progress.mapReturnPoints.LastOrDefault(value => value.roomId == incoming.TargetRoom
                && value.sourceExitId == incoming.TargetEntryId);
            if (memory == null) return false;
            var entry = DesignPackCatalog.TravelExits(incoming.TargetRoom).FirstOrDefault(exit => exit.SourceExitId == incoming.TargetEntryId);
            if (entry == null) return false;
            Vector2 candidate = World.GetBounds(incoming.TargetRoom).min + new Vector2(memory.localX, memory.localY);
            if (!PlayerFootprintSafety.IsFinite(candidate) || !NearExitApproach(entry, candidate)) return false;
            return TrySafeMapPosition(incoming.TargetRoom, candidate, out point);
        }

        private bool TrySafeMapPosition(string roomId, Vector2 candidate, out Vector2 point)
        {
            point = candidate;
            if (!PlayerFootprintSafety.IsFinite(candidate)) return false;
            foreach (var exit in DesignPackCatalog.TravelExits(roomId))
            {
                Rect feet = PlayerFootprintSafety.BoundsAt(TravelerFeet, point);
                if (!feet.Overlaps(exit.TriggerRect)) continue;
                // The reverse connection supplies the authoritative direction into this map.
                var incoming = DesignPackCatalog.GetExit(exit.TargetRoom, roomId);
                if (incoming != null && incoming.TargetEntryId != exit.SourceExitId) return false;
                if (incoming == null) return false;
                const float margin = .1f;
                Vector2 direction = incoming.Facing;
                if (direction.x > .5f) point.x += Mathf.Max(0f, exit.TriggerRect.xMax + margin - feet.xMin);
                else if (direction.x < -.5f) point.x -= Mathf.Max(0f, feet.xMax - exit.TriggerRect.xMin + margin);
                else if (direction.y > .5f) point.y += Mathf.Max(0f, exit.TriggerRect.yMax + margin - feet.yMin);
                else point.y -= Mathf.Max(0f, feet.yMax - exit.TriggerRect.yMin + margin);
            }
            return ClearMapPosition(roomId, point) && !OverlapsMapExit(roomId, point);
        }

        private bool TryRoomArrival(string roomId, DesignPackExit incoming, out Vector2 point)
        {
            if (incoming != null && TryRememberedArrival(incoming, out point)) return true;
            Vector2 canonical = incoming != null ? incoming.Spawn : World.GetSpawn(roomId);
            if (TrySafeMapPosition(roomId, canonical, out point)) return true;
            // A moving NPC may occupy the exact authored spawn. Stay in its entrance corridor, never choose another exit.
            if (incoming == null) return false;
            for (float distance = .4f; distance <= 2.01f; distance += .4f)
                if (TrySafeMapPosition(roomId, canonical + incoming.Facing * distance, out point)) return true;
            return false;
        }

        private void RestoreSavedMapPosition()
        {
            if (!Progress.hasPosition) return;
            string roomId = Progress.roomId;
            var saved = new Vector2(Progress.playerX, Progress.playerY);
            if (TrySafeMapPosition(roomId, saved, out var point))
            {
                PlaceTravelerFoot(point);
                return;
            }

            Vector2 origin = World.GetBounds(roomId).min;
            Vector2 local = saved - origin;
            Vector2 recovery;
            if (roomId == "tidal-0" && Progress.seals.HasSeal("tidal-warden")
                && DesignPackRuinsGeometry.BackwaterCliffFootprints.Contains(local))
            {
                recovery = DesignPackRuinsGeometry.BackwaterSafeStair;
            }
            else if (roomId == "lighthouse-0" && DesignPackLighthouseGeometry.EastStairLegacyFootprints.Contains(local))
            {
                // An old foot inside a new stair rim can resume at the adjacent tread.
                Vector2 inner = DesignPackLighthouseGeometry.EastStairInnerFoot;
                Vector2 path = DesignPackLighthouseGeometry.EastStairOuterFoot - inner;
                float along = Mathf.Clamp01(Vector2.Dot(local - inner, path) / path.sqrMagnitude);
                recovery = inner + along * path;
            }
            else if (roomId != "lighthouse-0" || (!DesignPackLighthouseGeometry.TryRecoverGateStairFoot(local, out recovery)
                && !DesignPackLighthouseGeometry.TryRecoverLowerStairFoot(local, out recovery))) return;

            if (TrySafeMapPosition(roomId, origin + recovery, out point)) PlaceTravelerFoot(point);
        }

        private void PlaceTravelerFoot(Vector2 position)
        {
            var body = motor.GetComponent<Rigidbody2D>();
            body.linearVelocity = Vector2.zero;
            body.position = position;
            motor.transform.position = position;
            Physics2D.SyncTransforms();
        }
    }
}

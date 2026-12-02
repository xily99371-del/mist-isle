using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    internal sealed class WorldWaypoint
    {
        internal string Id { get; }
        internal string Name { get; }
        internal string RoomId => Map.RoomId;
        internal int RegionIndex => Map.Index;
        internal Vector2 LocalPosition { get; }
        internal Vector2 Position => Map.Origin + LocalPosition;
        internal Vector2 Arrival => Map.Origin + LocalArrival;
        private DesignPackMap Map { get; }
        internal Vector2 LocalArrival { get; }

        internal WorldWaypoint(string mapId, string id, string name, Vector2 localPosition, Vector2 localArrival)
        {
            Map = DesignPackCatalog.GetMap(mapId);
            Id = id;
            Name = name;
            LocalPosition = localPosition;
            LocalArrival = localArrival;
        }
    }

    internal static class DesignPackWaypoints
    {
        internal const string Kind = "waypoint";
        internal const float TriggerRadius = .58f;
        private static readonly WorldWaypoint[] Sites =
        {
            new WorldWaypoint("M00", "campfire", "营火巡路锚点", new Vector2(34.5f, 26.25f), new Vector2(34.5f, 25f)),
            new WorldWaypoint("M01", "east-bridge", "溪桥东岸锚点", new Vector2(46f, 28.6f), new Vector2(46f, 27.22f)),
            new WorldWaypoint("M02", "ancient-grove", "古树外庭锚点", new Vector2(42.2f, 36.5f), new Vector2(42.2f, 35.2f)),
            new WorldWaypoint("M03", "ruins-court", "遗迹前庭锚点", new Vector2(20.6f, 38.8f), new Vector2(20.6f, 37.55f)),
            new WorldWaypoint("M04", "midway", "灯塔半山锚点", new Vector2(14.95f, 33.00f), new Vector2(14.95f, 31.77f))
        };
        private static readonly Dictionary<string, WorldWaypoint[]> ByRoom = CreateRoomLookup();

        internal static WorldWaypoint Find(string id) => Array.Find(Sites, site => site.Id == id);

        internal static IReadOnlyList<WorldWaypoint> ForRoom(string roomId)
            => ByRoom.TryGetValue(roomId, out var waypoints) ? waypoints : Array.Empty<WorldWaypoint>();

        private static Dictionary<string, WorldWaypoint[]> CreateRoomLookup()
        {
            var lookup = new Dictionary<string, WorldWaypoint[]>();
            foreach (var waypoint in Sites) lookup.Add(waypoint.RoomId, new[] { waypoint });
            return lookup;
        }

        internal static void Attach(Transform mapRoot, DesignPackMap map, CoastalWorldLayout layout,
            Material spriteMaterial, Action<string, string> onInteract)
        {
            var triggerLayer = mapRoot.Find("Triggers");
            foreach (var waypoint in ForRoom(map.RoomId))
            {
                WorldWaypointMarker.Attach(mapRoot, waypoint, spriteMaterial);
                // The standing monument has a solid foot. The paving and south steps are walkable.
                var footing = DesignPackWorldBuilder.Box(mapRoot.Find("Collision"), "Foundation-巡路锚点石座",
                    waypoint.LocalPosition + Vector2.up * .28f, new Vector2(1.24f, .56f));
                var trigger = DesignPackWorldBuilder.Interaction(triggerLayer, layout, Kind, waypoint.Id,
                    "登记" + waypoint.Name, waypoint.LocalPosition, TriggerRadius, onInteract);
                trigger.RegisterInteractionBody(footing);
            }
        }
    }
}

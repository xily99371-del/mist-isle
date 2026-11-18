using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class RuinsChamber
    {
        internal readonly string Id, Name, Description, DoorIn, DoorOut;
        internal readonly Rect Bounds;
        internal readonly Vector2 Entrance;
        internal readonly DesignPackNode Record, Resource;

        internal RuinsChamber(string id, string name, string description, string door, string exit, Rect bounds, Vector2 entrance,
            string recordId, string recordTitle, Vector2 recordPosition, string resourceId, string resourceName, string item, Vector2 resourcePosition)
        {
            Id = id;
            Name = name;
            Description = description;
            DoorIn = door;
            DoorOut = exit;
            Bounds = bounds;
            Entrance = entrance;
            Record = Node(recordId, recordTitle, recordPosition, "story", "");
            Resource = Node(resourceId, resourceName, resourcePosition, "resource", item);
        }

        private DesignPackNode Node(string id, string name, Vector2 localPosition, string kind, string item)
        {
            Vector2 position = Bounds.min + localPosition;
            return new DesignPackNode {
                Id = id, SourceId = id, MapId = "M03", RoomId = Id, Type = kind, Kind = kind,
                DisplayName = name, Position = position, ApproachPosition = position, Footprint = Vector2.one,
                IsNarrativeRecord = kind == "story", ItemId = item, Amount = 2, RespawnSeconds = 180,
                EncounterSpeciesIds = Array.Empty<string>(), Requires = Array.Empty<string>()
            };
        }

        internal DesignPackExit Enter()
            => DesignPackExit.CampDoor(DoorIn, DesignPackRuinsInterior.RuinsRoom, Id, DoorOut,
                DesignPackRuinsInterior.RuinsOrigin + Entrance, Bounds.min + DesignPackRuinsInterior.Spawn,
                Vector2.up, "M03");

        internal DesignPackExit Leave()
            => DesignPackExit.CampDoor(DoorOut, Id, DesignPackRuinsInterior.RuinsRoom, DoorIn,
                Bounds.min + DesignPackRuinsInterior.ReturnDoor, DesignPackRuinsInterior.RuinsOrigin + Entrance + Vector2.down * .82f,
                Vector2.down, "M03");
    }

    /// <summary>Two optional rooms connected to the existing outdoor temple and archive.</summary>
    internal sealed class DesignPackRuinsInterior : MonoBehaviour
    {
        internal const string RuinsRoom = "tidal-0";
        internal const string CisternId = "tidal-cistern";
        internal const string IndexId = "tidal-index";
        internal static readonly Vector2 RuinsOrigin = new Vector2(768f, 0f);
        internal static readonly Vector2 Spawn = new Vector2(15f, 3.7f);
        internal static readonly Vector2 ReturnDoor = new Vector2(15f, 2.25f);

        internal static readonly RuinsChamber Cistern = new RuinsChamber(
            CisternId, "神殿蓄水厅", "两座水池之间的石阶通向潮汐记录，东廊可以采集花粉。",
            "M03_CISTERN_DOOR", "M03_CISTERN_EXIT", new Rect(1376, 0, 30, 24), new Vector2(28.5f, 59.55f),
            "M03_CISTERN_RECORD", "潮汐记录", DesignPackTideTempleInterior.RecordPosition,
            "M03_CISTERN_POLLEN", "水廊花粉", "pollen", DesignPackTideTempleInterior.GatherPosition);

        internal static readonly RuinsChamber Index = new RuinsChamber(
            IndexId, "档案馆晶灯室", "从书架间上行可查导能记录，侧廊可以采集晶屑。",
            "M03_INDEX_DOOR", "M03_INDEX_EXIT", new Rect(1416, 0, 30, 24), new Vector2(91f, 37.05f),
            "M03_INDEX_RECORD", "导能记录", DesignPackArchiveInterior.RecordPosition,
            "M03_INDEX_CRYSTAL", "晶灯晶屑", "crystal", DesignPackArchiveInterior.GatherPosition);

        internal static readonly RuinsChamber[] Chambers = { Cistern, Index };

        private static readonly Color[] StoneTints = {
            new Color(.83f,.88f,.93f), new Color(.58f,.77f,.91f),
            new Color(.77f,.67f,.89f), new Color(.93f,.84f,.70f)
        };

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private RuinsChamber layoutData;
        private CoastalWorldLayout world;
        private Action<string, string> onInteract;
        private Material stone, wall, water, shade, mosaic, spriteLit;
        private int floorOrder = -31990;
        internal Transform Root => transform;

        internal static RuinsChamber ForRoom(string roomId) => Array.Find(Chambers, chamber => chamber.Id == roomId);
        internal static bool TryDoor(string id, out DesignPackExit door)
        {
            foreach (var chamber in Chambers)
            {
                if (chamber.DoorIn == id) { door = chamber.Enter(); return true; }
                if (chamber.DoorOut == id) { door = chamber.Leave(); return true; }
            }
            door = null;
            return false;
        }

        internal static void Attach(Transform parent, Transform outdoor, CoastalWorldLayout world, Material lit, Action<string, string> onInteract)
        {
            foreach (var chamber in Chambers)
            {
                var host = new GameObject(chamber.Name).AddComponent<DesignPackRuinsInterior>();
                host.transform.SetParent(parent, false);
                host.transform.position = chamber.Bounds.min;
                host.layoutData = chamber;
                host.world = world;
                host.spriteLit = lit;
                host.onInteract = onInteract;
                world.AddRoom(chamber.Id, chamber.Name, chamber.Bounds.min + Spawn, chamber.Bounds);
                host.Build();

                var pad = outdoor.Find("Triggers");
                DesignPackWorldBuilder.Interaction(pad, world, "ruins-door", chamber.DoorIn, "进入" + chamber.Name,
                    chamber.Entrance, .58f, onInteract);
                DesignPackWorldBuilder.Interaction(host.Root, world, "ruins-door", chamber.DoorOut, "返回潮汐遗迹",
                    ReturnDoor, .62f, onInteract);
            }
        }

        private void Build()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            var paving = Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_026");
            var slate = Resources.Load<Texture2D>("Art/MapDesignAdditions/CoastalSlateFaceV1");
            stone = Surface(shader, paving, 2, "Lamplit flagstone");
            wall = Surface(shader, slate, 6, "Ashlar wall faces");
            water = Surface(shader, paving, 8, "Moving cistern");
            shade = Surface(shader, paving, 13, "Subtle contact shadows");
            mosaic = Surface(shader, paving, 3, "Chamber floor inlay");

            int variant = layoutData == Cistern ? 1 : 2;
            Draw("Deep stone below the chamber", new Rect(0, 0, 30, 24), stone,
                new Color(.19f,.22f,.30f), -32000);
            Floor("Inset masonry foundation", new Rect(1.95f, 1.95f, 26.1f, 20.08f), variant);
            Wall("Cornered west curtain wall", new Rect(0, 1.55f, 2f, 21.8f), variant);
            Wall("Cornered east curtain wall", new Rect(28, 1.55f, 2f, 21.8f), variant);
            Wall("Raised north stone wall", new Rect(2, 22, 26, 2), variant);
            Wall("South threshold masonry", new Rect(2, .12f, 26, 1.88f), variant);
            Floor("Lamp-lit exit threshold", new Rect(13.6f, 1.98f, 2.8f, .67f), 3);
            Prop("West exit lantern", "Environment/Lantern", new Vector2(12.7f, 2.18f), 1.2f);
            Prop("East exit lantern", "Environment/Lantern", new Vector2(17.3f, 2.18f), 1.2f);
            Lamp("Threshold lamplight", new Vector2(15f, 3.9f), new Color(1f,.77f,.46f), 6.3f, .28f);
            if (layoutData == Cistern) DesignPackTideTempleInterior.Build(this);
            else DesignPackArchiveInterior.Build(this);
        }

        internal void Own(UnityEngine.Object asset) => owned.Add(asset);

        internal void Floor(string name, Rect area, int variant = 0)
            => Draw(name, area, stone, StoneTints[variant], floorOrder++);

        internal void Wall(string name, Rect area, int variant = 0)
        {
            var face = Rect.MinMaxRect(area.xMin, Mathf.Max(0f, area.yMin - .42f), area.xMax, area.yMax);
            if (area.height > 7f && area.height > area.width * 2f)
            {
                var segments = new DesignPackSurfaceMesh();
                const float span = 2.25f;
                for (float y = face.yMin; y < face.yMax; y += span)
                    segments.Rect(Rect.MinMaxRect(face.xMin, y, face.xMax, Mathf.Min(y + span, face.yMax)), StoneTints[variant]);
                Draw(name + " stone face", segments, wall, -31730);
            }
            else Draw(name + " stone face", face, wall, StoneTints[variant], -31730);
            var cap = Rect.MinMaxRect(area.xMin, Mathf.Max(area.yMin, area.yMax - .3f), area.xMax, area.yMax);
            Draw(name + " dressed coping", cap, stone, StoneTints[variant] * .84f, -31729);
            Box(name, area.center, area.size);
        }

        internal void Inlay(string name, Rect area, int variant = 0)
        {
            var disk = new DesignPackSurfaceMesh();
            disk.Disc(area.center, area.size * .5f, StoneTints[variant]);
            Draw(name, disk, mosaic, -30872);
        }

        internal void Stairs(string name, Rect area, int variant = 0)
        {
            var treads = new DesignPackSurfaceMesh();
            var risers = new DesignPackSurfaceMesh();
            const int count = 7;
            float pitch = area.height / count;
            for (int step = 0; step < count; step++)
            {
                float y = area.yMin + pitch * step;
                float rim = step * .035f;
                treads.Rect(new Rect(area.xMin + rim, y + pitch * .28f, area.width - rim * 2f, pitch * .72f), StoneTints[variant]);
                risers.Rect(new Rect(area.xMin + rim, y, area.width - rim * 2f, pitch * .28f), StoneTints[variant] * .62f);
            }
            Draw(name + " tread", treads, stone, -30871);
            Draw(name + " riser", risers, stone, -30870);
        }

        internal void Water(string name, Rect area)
        {
            Draw(name, area, water, Color.white, -31848);
            Box(name, area.center, area.size);
        }

        internal void Box(string name, Vector2 center, Vector2 size)
            => DesignPackWorldBuilder.Box(Root, "Foundation-" + name, center, size);

        internal void Prop(string name, string resource, Vector2 foot, float height, Vector2 footprint = default)
        {
            var sprite = Resources.Load<Sprite>("Art/" + resource);
            if (sprite == null) throw new InvalidOperationException("Missing ruins chamber sprite " + resource);
            Prop(name, sprite, foot, height, footprint);
        }

        internal void Prop(string name, Sprite sprite, Vector2 foot, float height, Vector2 footprint = default)
        {
            DesignPackWorldBuilder.Prop(Root, name, sprite, foot, height, spriteLit);
            if (footprint.x <= 0f || footprint.y <= 0f) return;
            Vector2 contact = foot + Vector2.up * (footprint.y * .44f);
            Box(name, contact, footprint);
            var shadow = new DesignPackSurfaceMesh();
            shadow.Disc(contact + new Vector2(.16f, -.08f), footprint * .7f + new Vector2(.24f, .16f),
                new Color(.046f,.052f,.075f,.54f));
            Draw(name + " contact shade", shadow, shade, -30600);
        }

        internal void Record(string id, Vector2 foot)
        {
            if (layoutData == Cistern)
                Prop(layoutData.Record.DisplayName, "Environment/Signpost", foot + Vector2.up * .47f, 1.18f,
                    new Vector2(.42f, .31f));
            DesignPackWorldBuilder.Interaction(Root, world, "story", id, "查看" + layoutData.Record.DisplayName,
                foot, .56f, onInteract);
        }

        internal void Gather(string id, Vector2 foot, string resource)
        {
            var sprite = Resources.Load<Sprite>("Art/" + resource);
            if (sprite == null) throw new InvalidOperationException("Missing chamber gathering sprite " + resource);
            GameObject visual = DesignPackWorldBuilder.Prop(Root, layoutData.Resource.DisplayName, sprite, foot, .94f, spriteLit);
            DesignPackWorldBuilder.Interaction(Root, world, "resource", id, "采集" + layoutData.Resource.DisplayName,
                foot, .55f, onInteract, visual);
        }

        internal void Lamp(string name, Vector2 position, Color color, float radius, float intensity)
        {
            var host = new GameObject(name, typeof(Light2D));
            host.transform.SetParent(Root, false);
            host.transform.localPosition = position;
            var light = host.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
            light.falloffIntensity = .72f;
        }

        private Material Surface(Shader shader, Texture texture, int mode, string name)
        {
            var material = new Material(shader) { name = name };
            material.SetTexture("_Stone", texture);
            material.SetFloat("_Mode", mode);
            Own(material);
            return material;
        }

        private void Draw(string name, Rect rect, Material material, Color tint, int order)
        {
            var geometry = new DesignPackSurfaceMesh();
            geometry.Rect(rect, tint);
            Draw(name, geometry, material, order);
        }

        private void Draw(string name, DesignPackSurfaceMesh geometry, Material material, int order)
        {
            var mesh = geometry.Create(name);
            Own(mesh);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(Root, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
                if (Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
        }
    }
}

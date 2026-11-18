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
        internal const string ReadingLedger = "M03_INDEX_READING_LEDGER";
        internal const string SpecimenLabel = "M03_INDEX_SPECIMEN_LABEL";
        internal const string ArchiveLabelKind = "archive-label";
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
            new Color(.86f,.88f,.92f), new Color(.68f,.77f,.87f),
            new Color(.81f,.76f,.88f), new Color(.93f,.84f,.70f)
        };
        private static readonly Color[] ArchiveStoneTints = {
            new Color(.88f, .84f, .92f), new Color(.79f, .82f, .91f),
            new Color(.88f, .84f, .94f), new Color(.91f, .84f, .86f)
        };

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private RuinsChamber layoutData;
        private CoastalWorldLayout world;
        private Action<string, string> onInteract;
        private Material stone, water, shade, mosaic, spriteLit;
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
            stone = Surface(shader, paving, 2, "Lamplit flagstone");
            water = Surface(shader, paving, 8, "Moving cistern");
            shade = Surface(shader, paving, 13, "Subtle contact shadows");
            mosaic = Surface(shader, paving, 3, "Chamber floor inlay");

            int variant = layoutData == Cistern ? 1 : 2;
            Draw("Deep stone below the chamber", new Rect(0, 0, 30, 24), stone,
                new Color(.19f,.22f,.30f), -32000);
            Floor("Inset masonry foundation", new Rect(1.95f, 1.95f, 26.1f, 20.08f), variant);
            BuildEnclosure(variant);
            if (layoutData == Cistern) DesignPackTideTempleInterior.Build(this);
            else DesignPackArchiveInterior.Build(this);
        }

        private void BuildEnclosure(int variant)
        {
            Color ashlar = Color.Lerp(StoneTint(variant), StoneTint(0), .62f);
            BuildSideWall("West", 0f, false, ashlar);
            BuildSideWall("East", 28f, true, ashlar);
            Box("South threshold masonry", new Vector2(15, 1.06f), new Vector2(26, 1.88f));

            if (layoutData == Cistern) BuildCisternRearWall(ashlar);

            // The front wall is sectioned to keep the traveler and exit prompt visible.
            var lower = new DesignPackSurfaceMesh();
            lower.Rect(new Rect(2, .05f, 10.9f, 1.73f), ashlar * .76f);
            lower.Rect(new Rect(17.1f, .05f, 10.9f, 1.73f), ashlar * .76f);
            lower.Rect(new Rect(2, 1.78f, 10.9f, .25f), ashlar);
            lower.Rect(new Rect(17.1f, 1.78f, 10.9f, .25f), ashlar);
            Draw("South wall cutaway ashlar and coping", lower, stone, -31756);
            Draw("Recessed return passage", new Rect(12.9f, .03f, 4.2f, 1.93f), stone, ashlar * .45f, -31754);
            Pilaster("West doorway jamb", 12.96f, .04f, .88f, 2.01f, ashlar, -31752);
            Pilaster("East doorway jamb", 17.04f, .04f, .88f, 2.01f, ashlar, -31752);
            Draw("Worn door saddle", new Rect(13.40f, 1.66f, 3.2f, .42f), stone, ashlar * .82f, -30876);
            Draw("Lamplit threshold step", new Rect(13.53f, 2.06f, 2.94f, .37f), stone, ashlar * .98f, -30875);
            Prop("West threshold lamp", "Environment/Lantern", new Vector2(12.43f, 2.18f), 1.71f);
            Prop("East threshold lamp", "Environment/Lantern", new Vector2(17.57f, 2.18f), 1.71f);
            Lamp("Threshold lamplight", new Vector2(15f, 3.9f), new Color(1f,.77f,.46f), 6.3f, .39f);
        }

        private void BuildCisternRearWall(Color ashlar)
        {
            Box("Raised north stone wall", new Vector2(15, 23), new Vector2(26, 2));
            Draw("Rear ashlar wall", new Rect(2, 21.58f, 26, 2.42f), stone, ashlar * .79f, -31762);
            Draw("Continuous rear wall footing", new Rect(2, 21.57f, 26, .42f), stone, ashlar * .60f, -31759);
            Draw("Rear wall impost course", new Rect(2, 23.75f, 26, .25f), stone, ashlar * 1.04f, -31758);
            foreach (float x in new[] { 3.7f, 9.3f, 20.7f, 26.3f })
                Pilaster("Rear buttress", x, 21.61f, .86f, 2.39f, ashlar, -31757);
            foreach (float x in new[] { 6.50f, 23.50f })
                Recess("Recessed blind arch", new Vector2(x, 22.03f), 1.7f, 1.03f, ashlar);
        }

        private void BuildSideWall(string side, float x, bool east, Color ashlar)
        {
            var area = new Rect(x, 1.55f, 2f, 21.8f);
            Box(side + " curtain wall", area.center, area.size);
            Draw(side + " limewashed masonry wall", area, stone, ashlar * .75f, -31766);
            var courses = new DesignPackSurfaceMesh();
            float edge = east ? x : x + 2f;
            for (int bay = 0; bay < 5; bay++)
            {
                float y = 2.16f + bay * 4.13f;
                float left = east ? edge + .39f : edge - 1.67f;
                courses.Rect(new Rect(left, y, 1.28f, 3.47f), ashlar * .61f);
                courses.Rect(new Rect(left + .18f, y + .25f, .92f, 3.05f), ashlar * .71f);
                Pilaster(side + " ashlar return", east ? edge + .61f : edge - .61f,
                    y + 3.46f, .92f, .54f, ashlar, -31763);
            }
            Draw(side + " recessed masonry courses", courses, stone, -31765);
            Draw(side + " continuous wall foot moulding",
                new Rect(east ? edge : edge - .27f, 1.55f, .27f, 21.8f), stone, ashlar, -31762);
        }

        private void Pilaster(string name, float centre, float y, float width, float height, Color ashlar, int order)
        {
            var profile = new DesignPackSurfaceMesh();
            profile.Rect(new Rect(centre - width * .5f, y, width, height), ashlar * .81f);
            profile.Rect(new Rect(centre - width * .35f, y + .11f, width * .51f, height - .21f), ashlar * .93f);
            profile.Rect(new Rect(centre - width * .54f, y, width * 1.08f, Mathf.Min(.21f, height * .24f)), ashlar);
            profile.Rect(new Rect(centre - width * .54f, y + height - .14f, width * 1.08f, .14f), ashlar);
            Draw(name, profile, stone, order);
        }

        internal void Vault(string name, Vector2 spring, float halfWidth, float rise, int variant)
            => DrawVault(name, spring, halfWidth, rise, Color.Lerp(StoneTint(variant), StoneTint(0), .62f), -30630);

        private void Recess(string name, Vector2 spring, float halfWidth, float rise, Color ashlar)
        {
            var pocket = new DesignPackSurfaceMesh();
            const int slices = 14;
            for (int i = 0; i < slices; i++)
            {
                float a = Mathf.PI * i / slices;
                float b = Mathf.PI * (i + 1) / slices;
                Vector2 from = ArcPoint(spring, a, halfWidth, rise);
                Vector2 to = ArcPoint(spring, b, halfWidth, rise);
                pocket.Quad(from, to, new Vector2(to.x, spring.y), new Vector2(from.x, spring.y), ashlar * .45f);
            }
            Draw(name + " shadowed pocket", pocket, stone, -31755);
            DrawVault(name, spring, halfWidth, rise, ashlar * .89f, -31754);
        }

        private void DrawVault(string name, Vector2 spring, float halfWidth, float rise, Color ashlar, int order)
        {
            var courses = new DesignPackSurfaceMesh();
            var bevel = new DesignPackSurfaceMesh();
            const int blocks = 15;
            for (int index = 0; index < blocks; index++)
            {
                float a = Mathf.PI * index / blocks;
                float b = Mathf.PI * (index + 1) / blocks;
                Vector2 innerA = ArcPoint(spring, a, halfWidth, rise);
                Vector2 innerB = ArcPoint(spring, b, halfWidth, rise);
                courses.Quad(innerA, innerB, ArcPoint(spring, b, halfWidth + .46f, rise + .48f),
                    ArcPoint(spring, a, halfWidth + .46f, rise + .48f), ashlar * (index % 3 == 0 ? .91f : 1f));
                bevel.Quad(ArcPoint(spring, a, halfWidth - .15f, rise - .135f),
                    ArcPoint(spring, b, halfWidth - .15f, rise - .135f), innerB, innerA, ashlar * .56f);
            }
            Draw(name + " interlocking voussoirs", courses, stone, order);
            Draw(name + " inner dressed stone bevel", bevel, stone, order + 1);
        }

        private static Vector2 ArcPoint(Vector2 spring, float angle, float width, float rise)
            => spring + new Vector2(Mathf.Cos(angle) * width, Mathf.Sin(angle) * rise);

        internal void Casework(string name, Rect area, int variant = 0)
        {
            Color ashlar = Color.Lerp(StoneTint(variant), StoneTint(0), .5f);
            Draw(name + " inset ashlar", area, stone, ashlar * .72f, -30760);
            Draw(name + " stone footing", new Rect(area.xMin - .08f, area.yMin, area.width + .16f, .32f),
                stone, ashlar * .92f, -30759);
            Draw(name + " crown moulding", new Rect(area.xMin - .08f, area.yMax - .23f, area.width + .16f, .23f),
                stone, ashlar, -30759);
            Pilaster(name + " left pilaster", area.xMin + .26f, area.yMin, .52f, area.height, ashlar, -30758);
            Pilaster(name + " right pilaster", area.xMax - .26f, area.yMin, .52f, area.height, ashlar, -30758);
        }

        internal void Own(UnityEngine.Object asset) => owned.Add(asset);

        private Color StoneTint(int variant) => (layoutData == Index ? ArchiveStoneTints : StoneTints)[variant];

        internal void Masonry(string name, Rect area, Color tint, int sortingOrder)
            => Draw(name, area, stone, tint, sortingOrder);

        internal void SurfaceShade(string name, Vector2 center, Vector2 radii, Color tint, int sortingOrder)
        {
            var geometry = new DesignPackSurfaceMesh();
            geometry.Disc(center, radii, tint);
            Draw(name, geometry, shade, sortingOrder);
        }

        internal void Floor(string name, Rect area, int variant = 0)
            => Masonry(name, area, StoneTint(variant), floorOrder++);

        internal void Wall(string name, Rect area, int variant = 0)
        {
            Color ashlar = Color.Lerp(StoneTint(variant), StoneTint(0), .44f);
            var face = Rect.MinMaxRect(area.xMin, Mathf.Max(0f, area.yMin - .52f), area.xMax, area.yMax);
            Draw(name + " solid ashlar riser", face, stone, ashlar * .68f, -31730);
            Draw(name + " footing", new Rect(face.x, face.y, face.width, .14f), stone, ashlar * .53f, -31729);
            var cap = Rect.MinMaxRect(area.xMin, Mathf.Max(area.yMin, area.yMax - .22f), area.xMax, area.yMax);
            Draw(name + " dressed coping", cap, stone, ashlar * .99f, -31728);
            Box(name, area.center, area.size);
        }

        internal void Inlay(string name, Rect area, int variant = 0)
        {
            var disk = new DesignPackSurfaceMesh();
            disk.Disc(area.center, area.size * .5f, StoneTint(variant));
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
                treads.Rect(new Rect(area.xMin + rim, y + pitch * .28f, area.width - rim * 2f, pitch * .72f), StoneTint(variant));
                risers.Rect(new Rect(area.xMin + rim, y, area.width - rim * 2f, pitch * .28f), StoneTint(variant) * .62f);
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
            FurnishingContact(name, foot, footprint);
        }

        internal void CutoutProp(string name, Mesh mesh, Material material, Vector2 foot, float height, int? sortingOrder = null)
        {
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(Root, false);
            host.transform.localPosition = foot;
            host.transform.localScale = Vector3.one * height;
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder ?? Mathf.RoundToInt(-(Root.position.y + foot.y) * 100f);
        }

        private void FurnishingContact(string name, Vector2 foot, Vector2 footprint)
        {
            if (footprint.x <= 0f || footprint.y <= 0f) return;
            Vector2 contact = foot + Vector2.up * (footprint.y * .44f);
            Box(name, contact, footprint);
            SurfaceShade(name + " contact shade", contact + new Vector2(.16f, -.08f),
                footprint * .7f + new Vector2(.24f, .16f), new Color(.046f,.052f,.075f,.54f), -30600);
        }

        internal void ArchiveLabel(string id, string title, Vector2 foot)
            => DesignPackWorldBuilder.Interaction(Root, world, ArchiveLabelKind, id, "查看" + title,
                foot, .48f, onInteract);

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

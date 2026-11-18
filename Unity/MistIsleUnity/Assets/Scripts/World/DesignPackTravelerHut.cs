using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackTravelerHut : MonoBehaviour
    {
        internal const string RoomId = "camp-hut";
        internal const string CampRoom = "camp-0";
        internal const string DoorIn = "M00_TRAVELER_HUT";
        internal const string DoorOut = "M00_HUT_EXIT";
        internal const string Journal = "M00_HUT_JOURNAL";
        internal const string Chart = "M00_HUT_CHART";
        internal static readonly Rect RoomBounds = new Rect(1280f, 0f, 18f, 12f);
        private static readonly Vector2 Spawn = RoomBounds.min + new Vector2(9f, 2.55f);
        private static readonly Vector2 LocalDoor = new Vector2(9f, 1.22f);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material spriteLit;
        private Transform furniture;
        private Transform collision;

        internal static Vector2 CampDoor
        {
            get
            {
                if (!DesignPackCatalog.TryGetInteraction(DoorIn, out var node))
                    throw new InvalidOperationException("The traveler hut needs its authored entrance.");
                return node.ApproachPosition;
            }
        }

        internal static DesignPackExit DoorFrom(string room)
        {
            switch (room)
            {
                case CampRoom:
                    return Door(DoorIn, CampRoom, RoomId, DoorOut, CampDoor, Spawn, Vector2.up);
                case RoomId:
                    return Door(DoorOut, RoomId, CampRoom, DoorIn, RoomBounds.min + LocalDoor, CampDoor + Vector2.down * 1.05f, Vector2.down);
                default:
                    return null;
            }
        }

        private static DesignPackExit Door(string id, string from, string to, string otherDoor, Vector2 position, Vector2 arrival, Vector2 facing)
        {
            return new DesignPackExit
            {
                Id = id, SourceRoom = from, TargetRoom = to,
                SourceMap = "M00", TargetMap = "M00", SourceExitId = id, TargetEntryId = otherDoor,
                TriggerRect = new Rect(position - new Vector2(.51f, .29f), new Vector2(1.02f, .58f)),
                Spawn = arrival, Facing = facing, Requires = Array.Empty<string>()
            };
        }

        internal static void Attach(Transform parent, CoastalWorldLayout layout, Material material, Action<string, string> onInteract)
        {
            Transform root = Child(parent, "Interior — 旅人小屋");
            root.position = RoomBounds.min;
            layout.AddRoom(RoomId, "旅人小屋", Spawn, RoomBounds);
            var interior = root.gameObject.AddComponent<DesignPackTravelerHut>();
            interior.Build(material);
            Transform interactions = Child(root, "Interactions");
            DesignPackWorldBuilder.Interaction(interactions, layout, "hut-door", DoorOut, "返回海岸营地", LocalDoor, .62f, onInteract);
            DesignPackWorldBuilder.Interaction(interactions, layout, "hut-journal", Journal, "翻看求援航单", new Vector2(5.3f, 5.99f), .61f, onInteract);
            DesignPackWorldBuilder.Interaction(interactions, layout, "hut-chart", Chart, "打开航图", new Vector2(14.88f, 8.32f), .61f, onInteract);
        }

        private void Build(Material material)
        {
            spriteLit = material;
            furniture = Child(transform, "Furnishings");
            collision = Child(transform, "Physical walls and furniture");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            if (shader == null) throw new InvalidOperationException("Missing traveler hut materials.");
            Place("Weathered plank floor", "TravelerHutFloorV1", new Rect(.52f, .48f, 16.96f, 8.62f), -31995);
            Place("Woven nautical rug", "TravelerHutCompassRugV1", new Rect(7.02f, 2.68f, 3.96f, 4.52f), -31100);
            BuildWalls();
            BuildFurnishings();
            BuildFurnitureShade(shader);
        }

        private void BuildWalls()
        {
            Place("Sea-facing timber wall with patrol journals", "TravelerHutBackWallV1", new Rect(.46f, 8.66f, 17.08f, 2.76f), -30800);
            var sill = Place("Entry plank sill", "TravelerHutFloorV1", new Rect(7.72f, .39f, 2.56f, .48f), -31890);
            sill.color = new Color(.78f, .68f, .55f);
            AddLight("Light from the sea window", new Vector2(9, 8.55f), new Color(.54f, .77f, 1f), 5.7f, .32f);
            Solid("Back wall", new Vector2(9f, 9.02f), new Vector2(16.55f, .46f));
            Solid("West wall", new Vector2(.77f, 4.95f), new Vector2(.46f, 8.9f));
            Solid("East wall", new Vector2(17.23f, 4.95f), new Vector2(.46f, 8.9f));
            Solid("South sill", new Vector2(9f, .67f), new Vector2(17f, .45f));
        }

        private void BuildFurnishings()
        {
            var desk = Prop("Desk with the unfinished passage log", "MapDesignAdditions/TravelerHutDeskV1", new Vector2(5.25f, 6.33f), 2.46f);
            Solid("Writing desk feet", new Vector2(5.25f, 6.65f), new Vector2(desk.bounds.size.x * .79f, .69f));
            var bed = Prop("Single bed with blue patchwork quilt", "MapDesignAdditions/TravelerHutBedV1", new Vector2(12.99f, 5.18f), 3.58f);
            Solid("Bed and headboard", new Vector2(12.99f, 6.38f), new Vector2(bed.bounds.size.x * .77f, 2.32f));
            Prop("Water barrel", "Environment/Barrel", new Vector2(15.84f, 2.02f), 1.38f);
            Solid("Water barrel feet", new Vector2(15.84f, 2.24f), new Vector2(.83f, .46f));
            Prop("Travelling crate", "Environment/Crate", new Vector2(2.48f, 2.37f), 1.19f);
            Solid("Travelling crate", new Vector2(2.48f, 2.56f), new Vector2(1.01f, .49f));
            AddLight("Reading lamp", new Vector2(4.35f, 8.19f), new Color(1f, .69f, .36f), 5.24f, .37f);
            AddLight("Bedside lamplight", new Vector2(15, 7.15f), new Color(1f, .79f, .48f), 4.88f, .26f);
        }

        private void BuildFurnitureShade(Shader shader)
        {
            var shadow = new DesignPackSurfaceMesh();
            var tint = new Color(.13f, .086f, .061f, .34f);
            shadow.Disc(new Vector2(5.44f, 6.59f), new Vector2(1.65f, .61f), tint);
            shadow.Disc(new Vector2(13.18f, 6.33f), new Vector2(1.42f, 1.49f), tint);
            shadow.Disc(new Vector2(16.03f, 2.22f), new Vector2(.74f, .45f), tint);
            shadow.Disc(new Vector2(2.72f, 2.52f), new Vector2(.85f, .41f), tint);
            Draw("Furniture contact shade", shadow, AddMaterial(shader, 13, "Room contact shade"), -31094);
        }

        private SpriteRenderer Prop(string name, string key, Vector2 point, float height)
        {
            var sprite = Resources.Load<Sprite>("Art/" + key);
            if (sprite == null) throw new InvalidOperationException("Missing hut furnishing " + key);
            return DesignPackWorldBuilder.Prop(furniture, name, sprite, point, height, spriteLit).GetComponent<SpriteRenderer>();
        }

        private SpriteRenderer Place(string name, string asset, Rect area, int order)
            => DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/" + asset, area, spriteLit, order);

        private void Solid(string name, Vector2 centre, Vector2 dimensions)
            => DesignPackWorldBuilder.Box(collision, "Foundation-" + name, centre, dimensions);

        private void AddLight(string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = Child(transform, name);
            host.localPosition = point;
            var light = host.gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
        }

        private Material AddMaterial(Shader shader, int mode, string name)
        {
            var mat = new Material(shader) { name = name };
            mat.SetFloat("_Mode", mode);
            owned.Add(mat);
            return mat;
        }

        private void Draw(string name, DesignPackSurfaceMesh geometry, Material material, int order)
        {
            var host = Child(transform, name);
            var mesh = geometry.Create(name);
            owned.Add(mesh);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private static Transform Child(Transform parent, string name)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            return host;
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
                if (Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
        }
    }
}

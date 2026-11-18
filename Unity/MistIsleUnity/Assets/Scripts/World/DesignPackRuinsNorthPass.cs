using System;
using System.Collections.Generic;
using MistIsle.Runtime;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    /// <summary>Stone terraces and seal gate on the north road out of M03.</summary>
    [DisallowMultipleComponent]
    internal sealed class DesignPackRuinsNorthPass : MonoBehaviour
    {
        private const string HostName = "North three-seal pass";
        private const float GateCenter = 56f;
        private const float GateFoot = 77.6f;
        private const int StairOrder = -30880;
        private const int GateOrder = -7760;
        private static readonly string[] GuardianIds = { "tidal-warden", "crystal-warden", "glowglade-warden" };
        private static readonly Color[] SealColors =
        {
            new Color(.44f, .88f, 1f), new Color(.77f, .59f, 1f), new Color(1f, .84f, .48f)
        };
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly SpriteRenderer[] emblems = new SpriteRenderer[3];
        private readonly Light2D[] sealLamps = new Light2D[3];
        private GameObject exitBarrier;
        private GameSession session;
        private SpriteRenderer gateFrame;
        private Transform westShutter, eastShutter;
        private float gateTravel;
        private Material spriteLit;
        private Tilemap water;

        internal static void Attach(Transform mapRoot, Material artMaterial)
        {
            if (mapRoot.Find(HostName) != null) return;
            var pass = new GameObject(HostName).AddComponent<DesignPackRuinsNorthPass>();
            pass.transform.SetParent(mapRoot, false);
            pass.session = mapRoot.GetComponentInParent<GameSession>();
            pass.spriteLit = artMaterial;
            pass.exitBarrier = mapRoot.Find("Triggers/ExitBarrier-C03_04").gameObject;
            pass.water = mapRoot.Find("Water").GetComponent<Tilemap>();
            pass.BuildCascadeTerraces();
            pass.BuildGateApproach(mapRoot.Find("Collision"));
            pass.RefreshGateVisual(true);
        }

        private void BuildCascadeTerraces()
        {
            // Back layers are on either side of the reach to C03_04. The original trigger stays twelve tiles wide.
            var westCrest = Art("West terraced headland", "CoastalSlateFaceV1", new Rect(28.8f, 74.1f, 24.1f, 5.3f), -31010);
            var eastCrest = Art("East terraced headland", "CoastalSlateFaceV1", new Rect(59.2f, 74.7f, 25.8f, 5.5f), -31011);
            westCrest.color = new Color(.79f, .89f, .99f);
            eastCrest.color = new Color(.82f, .89f, 1f);
            eastCrest.flipX = true;

            var stone = Resources.Load<Texture2D>("Art/MapDesignAdditions/CoastalSlateFaceV1");
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            if (stone == null || shader == null) throw new InvalidOperationException("M03 north pass needs authored slate and the ruins shader.");
            var faces = new DesignPackSurfaceMesh();
            faces.Quad(new Vector2(31.8f, 71.05f), new Vector2(48.95f, 70.7f),
                new Vector2(49.45f, 75.0f), new Vector2(32f, 74.45f), new Color(.78f, .9f, 1f));
            faces.Quad(new Vector2(63.55f, 69.1f), new Vector2(84.8f, 70.35f),
                new Vector2(85f, 75.3f), new Vector2(63.15f, 74.9f), new Color(.81f, .9f, 1f));
            Surface("Deep undercuts beneath the upper ledges", faces, shader, stone, 6, -31015);
            var drops = new DesignPackSurfaceMesh();
            var basins = new DesignPackSurfaceMesh();
            AddCascade(new Vector2(45.2f, 70.32f), 1.55f, 4.3f, drops, basins);
            AddCascade(new Vector2(67.05f, 65.52f), 2.33f, 7.95f, drops, basins);
            AddCascade(new Vector2(77.45f, 68.2f), 1.4f, 5.5f, drops, basins);
            Surface("Ceaseless spill from the north rock basins", drops, shader, stone, 4, -31013);
            Surface("Foam lit beneath the falling water", basins, shader, stone, 13, -31014);

            // The overgrowth sits against the rear rock so the player's central stair has a clear silhouette.
            Prop("Western cliff oak", "MapDesignAdditions/ForestOak", new Vector2(35.1f, 76.8f), 5.1f, -31017,
                new Color(.79f, .87f, .97f));
            Prop("Eastern cliff oak", "MapDesignAdditions/ForestAmberOak", new Vector2(72.3f, 77.55f), 4.85f, -31018,
                new Color(.78f, .88f, .99f));
            Prop("Pine over the far falls", "MapDesignAdditions/ForestFir", new Vector2(81f, 76.7f), 4.55f, -31016,
                new Color(.75f, .85f, 1f));
            Prop("Flowers beside the western spill", "MapDesignAdditions/ForestGlowFlowers", new Vector2(44.06f, 74.64f), .92f,
                -31009, Color.white);
            Prop("Eastern cliff fern", "MapDesignAdditions/ForestShrub", new Vector2(69.5f, 74.75f), 1.15f,
                -31008, new Color(.85f, .94f, 1f));
        }

        private void AddCascade(Vector2 basin, float width, float fall, DesignPackSurfaceMesh drops, DesignPackSurfaceMesh basins)
        {
            // Basins are actual water cells, so animated spray never marks an accessible route as a pool.
            if (!water.HasTile(Vector3Int.FloorToInt(basin))) return;

            Vector2 top = basin + new Vector2(.13f, fall);
            drops.Quad(basin + new Vector2(-width * .56f, -.55f), basin + new Vector2(width * .6f, -.55f),
                top + new Vector2(width * .36f, 0), top + new Vector2(-width * .36f, 0), new Color(1, 1, 1, .94f));
            basins.Disc(basin + Vector2.down * .17f, new Vector2(width * 1.12f, .76f), new Color(.32f, .78f, .98f, .69f));
            Art("Mossed spillway head", "IslandStoneColumnV1", new Rect(top.x - width * .65f, top.y - .04f, .62f, 2.65f), -31008);
            Art("Mossed spillway head", "IslandStoneColumnV1", new Rect(top.x + width * .36f, top.y - .04f, .62f, 2.65f), -31008);
        }

        private void BuildGateApproach(Transform solids)
        {
            Art("Long flight up to the seal gate", "IslandStoneSteps", new Rect(53.48f, 71.3f, 5.05f, 6.38f), StairOrder);
            BuildRecess("West", 50.8f, new Color(.75f, .86f, 1f));
            BuildRecess("East", 61.2f, new Color(.86f, .9f, 1f));
            gateFrame = Art("Great north arch with lighthouse crest", "ThreeSealArchV1",
                new Rect(49.3f, GateFoot, 13.4f, 7.18f), GateOrder);
            var bronze = new Color(.84f, .9f, 1f);
            westShutter = Art("West sliding bronze seal shutter", "ThreeSealGateLeafV1",
                new Rect(53.82f, GateFoot + .1f, 2.2f, 4.75f), GateOrder - 1).transform;
            westShutter.GetComponent<SpriteRenderer>().color = bronze;
            eastShutter = Art("East sliding bronze seal shutter", "ThreeSealGateLeafV1",
                new Rect(56.02f, GateFoot + .1f, 2.2f, 4.75f), GateOrder - 1).transform;
            var east = eastShutter.GetComponent<SpriteRenderer>();
            east.color = bronze;
            east.flipX = true;

            // Permanent jambs stop outside x=53.85 and x=58.15. The walk to the exit trigger stays down the axis.
            DesignPackWorldBuilder.Box(solids, "Foundation-West north gate jamb", new Vector2(51.6f, 78.01f), new Vector2(4.5f, .7f));
            DesignPackWorldBuilder.Box(solids, "Foundation-East north gate jamb", new Vector2(60.4f, 78.01f), new Vector2(4.5f, .7f));
            Prop("Lantern at the west stair landing", "Environment/Lantern", new Vector2(52.95f, 74.6f), 1.55f, -7460, Color.white);
            Prop("Lantern at the east stair landing", "Environment/Lantern", new Vector2(59.05f, 74.85f), 1.57f, -7485, Color.white);
            Lamp("Warm light across the first steps", new Vector2(53.18f, 75.47f), new Color(1f, .77f, .41f), 3.95f, .23f);
            Lamp("Warm light across the top steps", new Vector2(58.83f, 75.72f), new Color(1f, .77f, .41f), 3.95f, .23f);
            BuildEmblems(westShutter.GetComponent<SpriteRenderer>().sprite);
        }

        private void BuildRecess(string side, float x, Color stoneTint)
        {
            Art(side + " sealed bronze niche", "ThreeSealGateLeafV1", new Rect(x - 1f, 76.55f, 2f, 3.6f), GateOrder - 4)
                .color = new Color(.46f, .57f, .72f);
            Art(side + " recessed gate vault", "LighthouseCloisterArchV1", new Rect(x - 2.32f, 76.45f, 4.64f, 4.82f),
                GateOrder - 3).color = stoneTint;
        }

        private void BuildEmblems(Sprite door)
        {
            // These plaques crop the actual carved symbols in the approved door art.
            var windows = new[] { new Vector2(51.07f, 78.8f), new Vector2(56f, 82.45f), new Vector2(60.95f, 78.8f) };
            var sourceRows = new[] { .473f, .312f, .916f };
            Rect source = door.rect;
            for (int index = 0; index < windows.Length; index++)
            {
                float width = source.width * .47f;
                float height = source.height * .122f;
                Rect artwork = new Rect(source.center.x - width * .5f, source.y + source.height * sourceRows[index] - height * .5f,
                    width, height);
                var plaque = Sprite.Create(door.texture, artwork, new Vector2(.5f, .5f), door.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                plaque.name = GuardianIds[index] + " carved seal";
                owned.Add(plaque);
                var renderer = DesignPackWorldBuilder.Prop(transform, plaque.name, plaque, windows[index], 1.25f, spriteLit)
                    .GetComponent<SpriteRenderer>();
                renderer.sortingOrder = GateOrder + 3;
                emblems[index] = renderer;
                sealLamps[index] = Lamp(plaque.name + " reflected glow", windows[index] + Vector2.up * .56f, SealColors[index], 2.7f, .32f);
            }
        }

        private void LateUpdate()
        {
            RefreshGateVisual(false);
        }

        private void RefreshGateVisual(bool immediate)
        {
            bool open = !exitBarrier.activeSelf;
            float travel = immediate ? (open ? 1f : 0f) : Mathf.MoveTowards(gateTravel, open ? 1f : 0f, Time.deltaTime / .78f);
            if (immediate || travel != gateTravel)
            {
                float delta = (Mathf.SmoothStep(0f, 1f, travel) - Mathf.SmoothStep(0f, 1f, gateTravel)) * 2.4f;
                westShutter.localPosition += Vector3.left * delta;
                eastShutter.localPosition += Vector3.right * delta;
                westShutter.gameObject.SetActive(travel < .999f);
                eastShutter.gameObject.SetActive(travel < .999f);
                gateTravel = travel;
            }

            Vector2? feet = session != null && session.PlayerTransform != null
                ? (Vector2)transform.InverseTransformPoint(session.PlayerTransform.position) : null;
            bool behind = open && feet.HasValue && Mathf.Abs(feet.Value.x - GateCenter) < 2.3f
                && feet.Value.y > GateFoot + .18f && feet.Value.y < 80.1f;
            Color frame = gateFrame.color;
            frame.a = immediate ? 1f : Mathf.MoveTowards(frame.a, behind ? .54f : 1f, Time.deltaTime * 6f);
            gateFrame.color = frame;
            for (int index = 0; index < emblems.Length; index++)
            {
                bool earned = open || session != null && session.Progress.seals.HasSeal(GuardianIds[index]);
                emblems[index].color = earned ? SealColors[index] : Color.Lerp(SealColors[index], new Color(.44f, .46f, .52f), .7f);
                sealLamps[index].enabled = earned;
            }
        }

        private SpriteRenderer Art(string name, string key, Rect area, int order)
            => DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/" + key, area, spriteLit, order);

        private void Prop(string name, string key, Vector2 foot, float height, int order, Color tint)
        {
            var sprite = Resources.Load<Sprite>("Art/" + key);
            if (sprite == null) throw new InvalidOperationException("M03 north pass is missing " + key);
            var renderer = DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, spriteLit).GetComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            renderer.color = tint;
        }

        private Light2D Lamp(string name, Vector2 point, Color tint, float radius, float intensity)
        {
            var host = new GameObject(name, typeof(Light2D));
            host.transform.SetParent(transform, false);
            host.transform.localPosition = point;
            var light = host.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = tint;
            light.pointLightInnerRadius = radius * .12f;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
            return light;
        }

        private void Surface(string name, DesignPackSurfaceMesh surface, Shader shader, Texture stone, int mode, int order)
        {
            if (surface.IsEmpty) return;
            var material = new Material(shader) { name = name };
            material.SetFloat("_Mode", mode);
            material.SetTexture("_Stone", stone);
            var mesh = surface.Create(name);
            owned.Add(material);
            owned.Add(mesh);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
            {
                if (Application.isPlaying) Destroy(asset);
                else DestroyImmediate(asset);
            }
        }
    }
}

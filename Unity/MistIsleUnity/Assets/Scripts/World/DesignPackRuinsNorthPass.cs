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
    public sealed partial class DesignPackRuinsNorthPass : MonoBehaviour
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
        private readonly GameObject[] awakenedSeals = new GameObject[3];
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
            Transform solids = mapRoot.Find("Collision");
            pass.BuildCascadeTerraces();
            pass.BuildNorthClimb(solids);
            pass.BuildGateApproach(solids);
            pass.RefreshGateVisual(true);
        }

        private void BuildGateApproach(Transform solids)
        {
            BuildRecess("West", 49.55f, new Color(.81f, .90f, .99f));
            BuildRecess("East", 62.45f, new Color(.89f, .92f, 1f));
            gateFrame = Art("Great north arch with lighthouse crest", "ThreeSealArchV1",
                new Rect(48.75f, GateFoot, 14.5f, 8.18f), GateOrder);
            var bronze = new Color(.84f, .9f, 1f);
            westShutter = Art("West sliding bronze seal shutter", "ThreeSealGateLeafV1",
                new Rect(53.82f, GateFoot + .1f, 2.2f, 5.50f), GateOrder - 1).transform;
            westShutter.GetComponent<SpriteRenderer>().color = bronze;
            eastShutter = Art("East sliding bronze seal shutter", "ThreeSealGateLeafV1",
                new Rect(56.02f, GateFoot + .1f, 2.2f, 5.50f), GateOrder - 1).transform;
            var east = eastShutter.GetComponent<SpriteRenderer>();
            east.color = bronze;
            east.flipX = true;

            // Permanent jambs stop outside x=53.85 and x=58.15. The walk to the exit trigger stays down the axis.
            DesignPackWorldBuilder.Box(solids, "Foundation-West north gate jamb", new Vector2(51.6f, 78.01f), new Vector2(4.5f, .7f));
            DesignPackWorldBuilder.Box(solids, "Foundation-East north gate jamb", new Vector2(60.4f, 78.01f), new Vector2(4.5f, .7f));
            Lamp("Warm light across the first steps", new Vector2(51.48f, 76.23f), new Color(1f, .77f, .41f), 4.30f, .27f);
            Lamp("Warm light across the top steps", new Vector2(60.52f, 76.14f), new Color(1f, .77f, .41f), 4.30f, .26f);
            BuildEmblems(westShutter.GetComponent<SpriteRenderer>().sprite);
        }

        private void BuildRecess(string side, float x, Color stoneTint)
        {
            Art(side + " sealed bronze niche", "ThreeSealGateLeafV1", new Rect(x - 1.05f, 76.67f, 2.1f, 3.66f), GateOrder - 4)
                .color = new Color(.36f, .43f, .52f);
            Art(side + " recessed gate vault", "LighthouseCloisterArchV1", new Rect(x - 2.51f, 76.45f, 5.02f, 5.15f),
                GateOrder - 3).color = stoneTint;
        }

        private void BuildEmblems(Sprite door)
        {
            var windows = new[] { new Vector2(49.55f, 80.58f), new Vector2(56f, 84.29f), new Vector2(62.45f, 80.58f) };
            var reliefs = new[] { new Rect(.326f, .396f, .352f, .1215f), new Rect(.326f, .539f, .352f, .1215f),
                new Rect(.434f, .050f, .132f, .132f) };
            Sprite forest = Resources.Load<Sprite>("Art/MapDesignAdditions/ForestSealGateV1");
            Shader shader = Resources.Load<Shader>("Art/MapDesignAdditions/ResonanceCarving");
            if (forest == null || shader == null) throw new InvalidOperationException("Missing authored north gate seal carvings.");
            for (int index = 0; index < windows.Length; index++)
            {
                string name = GuardianIds[index] + " carved seal";
                Sprite source = index == 2 ? forest : door;
                float diameter = index == 1 ? 1.42f : 1.09f;
                PlaceRelief(name, source, reliefs[index], windows[index], diameter, new Color(.61f, .63f, .69f), shader, 0f);
                awakenedSeals[index] = PlaceRelief(name + " awakened", source, reliefs[index], windows[index], diameter,
                    SealColors[index], shader, .34f);
                sealLamps[index] = Lamp(name + " reflected glow", windows[index], SealColors[index], 3.15f, .47f);
            }
        }

        private GameObject PlaceRelief(string name, Sprite source, Rect crop, Vector2 centre, float diameter,
            Color tint, Shader shader, float emission)
        {
            Rect artwork = source.rect;
            Vector2 start = new Vector2(artwork.xMin + artwork.width * crop.xMin, artwork.yMax - artwork.height * crop.yMax);
            Vector2 end = new Vector2(artwork.xMin + artwork.width * crop.xMax, artwork.yMax - artwork.height * crop.yMin);
            var textureSize = new Vector2(source.texture.width, source.texture.height);
            start /= textureSize;
            end /= textureSize;
            float edge = diameter * .5f;
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(-edge, -edge), new Vector3(edge, -edge), new Vector3(edge, edge), new Vector3(-edge, edge) };
            mesh.uv = new[] { start, new Vector2(end.x, start.y), end, new Vector2(start.x, end.y) };
            mesh.uv2 = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.colors = new[] { tint, tint, tint, tint };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var material = new Material(shader) { name = name };
            material.SetTexture("_Stone", source.texture);
            material.SetFloat("_Circular", 1f);
            material.SetFloat("_Recolor", emission > 0f ? 1f : .56f);
            material.SetFloat("_Emission", emission);
            owned.Add(mesh);
            owned.Add(material);
            var host = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.transform.localPosition = centre;
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = GateOrder + (emission > 0f ? 4 : 3);
            return host;
        }

        private void LateUpdate()
        {
            RefreshGateVisual(false);
        }

        private void RefreshGateVisual(bool immediate)
        {
            bool open = !exitBarrier.activeSelf;
            MoveShutters(open, immediate);
            Vector2? feet = session != null && session.PlayerTransform != null
                ? (Vector2)transform.InverseTransformPoint(session.PlayerTransform.position) : null;
            bool behind = open && feet.HasValue && Mathf.Abs(feet.Value.x - GateCenter) < 2.3f
                && feet.Value.y > GateFoot + .18f && feet.Value.y < 80.1f;
            Color frame = gateFrame.color;
            frame.a = immediate ? 1f : Mathf.MoveTowards(frame.a, behind ? .54f : 1f, Time.deltaTime * 6f);
            gateFrame.color = frame;
            for (int index = 0; index < GuardianIds.Length; index++)
                SetSealRelief(index, open || session != null && session.Progress.seals.HasSeal(GuardianIds[index]));
        }

        public void ApplySealStatePreview(bool tide, bool crystal, bool forest, bool open)
        {
            MoveShutters(open, true);
            SetSealRelief(0, open || tide);
            SetSealRelief(1, open || crystal);
            SetSealRelief(2, open || forest);
        }

        private void MoveShutters(bool open, bool immediate)
        {
            float target = open ? 1f : 0f;
            float travel = immediate ? target : Mathf.MoveTowards(gateTravel, target, Time.deltaTime / .78f);
            if (immediate || travel != gateTravel)
            {
                float delta = (Mathf.SmoothStep(0f, 1f, travel) - Mathf.SmoothStep(0f, 1f, gateTravel)) * 2.4f;
                westShutter.localPosition += Vector3.left * delta;
                eastShutter.localPosition += Vector3.right * delta;
                westShutter.gameObject.SetActive(travel < .999f);
                eastShutter.gameObject.SetActive(travel < .999f);
                gateTravel = travel;
            }
        }

        private void SetSealRelief(int index, bool lit)
        {
            if (awakenedSeals[index].activeSelf != lit) awakenedSeals[index].SetActive(lit);
            sealLamps[index].enabled = lit;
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

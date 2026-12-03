using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackLighthouseSealCircuit : MonoBehaviour
    {
        private const string Art = "MapDesignAdditions/LighthouseSeal";
        private const int InlayOrder = -30954;
        private static readonly Rect PlazaInlay = new Rect(35.40f, 33.86f, 9.20f, 7.74f);
        private static readonly Rect GateFloorInlay = new Rect(37.94f, 35.38f, 2.78f, 7.54f);
        private static readonly Rect GateStairInlay = new Rect(39.68f, 42.84f, .64f, 5.59f);
        private static readonly Color GateLight = new Color(1f, .80f, .44f);
        private static readonly Vector2 Knot = new Vector2(40f, 35.55f);
        private static readonly Vector2[][] SealPaths = {
            new[] { DesignPackLighthouseGeometry.ResonancePillars[0], new Vector2(36.82f, 35.93f),
                new Vector2(36.98f, 35.61f), new Vector2(37.37f, 35.15f), new Vector2(37.94f, 34.84f),
                new Vector2(38.64f, 34.77f), new Vector2(39.30f, 35.04f), Knot },
            new[] { DesignPackLighthouseGeometry.ResonancePillars[1], new Vector2(40f, 37.89f),
                new Vector2(40.08f, 37.31f), new Vector2(40.22f, 36.82f), new Vector2(40.21f, 36.38f),
                new Vector2(40.09f, 35.86f), Knot },
            new[] { DesignPackLighthouseGeometry.ResonancePillars[2], new Vector2(43.18f, 35.93f),
                new Vector2(43.02f, 35.61f), new Vector2(42.63f, 35.15f), new Vector2(42.06f, 34.84f),
                new Vector2(41.36f, 34.77f), new Vector2(40.70f, 35.04f), Knot }
        };
        private static readonly Vector2[] NorthCircuit = {
            Knot, new Vector2(39.45f, 35.88f), new Vector2(38.88f, 36.52f), new Vector2(38.57f, 37.06f),
            new Vector2(38.57f, 38.98f), new Vector2(38.77f, 39.64f), new Vector2(39.30f, 40.60f),
            new Vector2(40f, 41.55f), new Vector2(40f, 42.84f), new Vector2(40f, 48.18f)
        };
        private static readonly string[] Seals = { "Forest", "Tide", "Crystal" };
        private readonly GameObject[] litBranches = new GameObject[Seals.Length];
        private Color[] sealColors;
        private GameObject gateApproach;
        private Light2D movingLight;
        private Vector2[] pulseRoute;
        private float started, duration, distance;

        internal static DesignPackLighthouseSealCircuit Build(DesignPackLighthouseScene scene, Material lit, Color[] colors)
        {
            var circuit = new GameObject("M04 seal circuit").AddComponent<DesignPackLighthouseSealCircuit>();
            circuit.transform.SetParent(scene.StageRoot, false);
            circuit.sealColors = colors;
            circuit.BuildInlays(lit);
            return circuit;
        }

        private void BuildInlays(Material lit)
        {
            DesignPackWorldBuilder.PlaceArt(transform, "Weathered brass and stone seal inlay", Art + "InlayBaseV1",
                PlazaInlay, lit, InlayOrder);
            DesignPackWorldBuilder.PlaceArt(transform, "Brass channel to the north stair", Art + "GateFloorBaseV1",
                GateFloorInlay, lit, InlayOrder);
            DesignPackWorldBuilder.PlaceArt(transform, "Seated brass markers in the stone treads", Art + "GateStairsBaseV1",
                GateStairInlay, lit, InlayOrder);
            for (int i = 0; i < litBranches.Length; i++)
            {
                string seal = Seals[i];
                var branch = Child(seal + " seal lit circuit");
                DesignPackWorldBuilder.PlaceArt(branch, seal + " lit mineral inlay", Art + "Inlay" + seal + "V1",
                    PlazaInlay, lit, InlayOrder + 1);
                DesignPackLighthouseScene.PointLight(branch, "Reflected light beside the stone inlay",
                    Vector2.Lerp(SealPaths[i][1], Knot, .32f), sealColors[i], 1.65f, .23f);
                litBranches[i] = branch.gameObject;
            }

            var gate = Child("Three-seal gate lit approach");
            DesignPackWorldBuilder.PlaceArt(gate, "Gold light between the seal knot and the first stair", Art + "GateFloorLitV1",
                GateFloorInlay, lit, InlayOrder + 1);
            DesignPackWorldBuilder.PlaceArt(gate, "Gold light on the north stair treads", Art + "GateStairsLitV1",
                GateStairInlay, lit, InlayOrder + 1);
            DesignPackLighthouseScene.PointLight(gate, "Reflected light on the last steps", new Vector2(40f, 46.82f),
                GateLight, 3.65f, .52f);
            DesignPackLighthouseScene.PointLight(gate, "Three seals reflected in the bronze shutters", new Vector2(40f, 49.10f),
                GateLight, 4.45f, .42f);
            gateApproach = gate.gameObject;
            movingLight = DesignPackLighthouseScene.PointLight(transform, "Ritual light moving along the grooves", Knot,
                GateLight, 2.64f, .0f);
            Restore(0);
        }

        internal void Restore(int count)
        {
            for (int i = 0; i < litBranches.Length; i++)
                litBranches[i].SetActive(i < count);
            gateApproach.SetActive(count >= litBranches.Length);
            pulseRoute = null;
            movingLight.gameObject.SetActive(false);
        }

        internal void AnimatePlacement(int index)
        {
            Restore(index + 1);
            var source = SealPaths[index];
            bool complete = index == litBranches.Length - 1;
            if (complete)
            {
                // Both paths share the mosaic, so join them at that point without repeating it.
                pulseRoute = new Vector2[source.Length + NorthCircuit.Length - 1];
                source.CopyTo(pulseRoute, 0);
                System.Array.Copy(NorthCircuit, 1, pulseRoute, source.Length, NorthCircuit.Length - 1);
            }
            else pulseRoute = source;
            started = Time.unscaledTime;
            duration = complete ? 2.6f : 1.45f;
            distance = 0f;
            for (int i = 1; i < pulseRoute.Length; i++)
                distance += Vector2.Distance(pulseRoute[i - 1], pulseRoute[i]);
            movingLight.color = sealColors[index];
            movingLight.gameObject.SetActive(true);
            AdvancePulse();
        }

        private void LateUpdate()
        {
            if (pulseRoute != null) AdvancePulse();
        }

        private void AdvancePulse()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - started) / duration);
            movingLight.transform.localPosition = PointOnRoute(distance * t);
            movingLight.intensity = .22f + .72f * Mathf.Sin(t * Mathf.PI);
            if (t < 1f) return;
            pulseRoute = null;
            movingLight.gameObject.SetActive(false);
        }

        private Vector2 PointOnRoute(float along)
        {
            for (int i = 1; i < pulseRoute.Length; i++)
            {
                var start = pulseRoute[i - 1];
                var end = pulseRoute[i];
                float leg = Vector2.Distance(start, end);
                if (along <= leg) return Vector2.Lerp(start, end, along / leg);
                along -= leg;
            }
            return pulseRoute[pulseRoute.Length - 1];
        }

        private Transform Child(string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(transform, false);
            return child;
        }
    }
}

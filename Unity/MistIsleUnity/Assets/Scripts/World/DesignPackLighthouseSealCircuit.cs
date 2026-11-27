using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackLighthouseSealCircuit : MonoBehaviour
    {
        private const int GrooveOrder = -30954;
        private static readonly Vector2 Knot = new Vector2(40f, 35.5f);
        private static readonly Vector2[] NorthCircuit = {
            Knot, new Vector2(38.35f, 35.79f), new Vector2(38.35f, 39.67f),
            new Vector2(39.12f, 40.70f), new Vector2(40f, 41.55f), new Vector2(40f, 48.18f)
        };
        private static readonly string[] Branches = {
            "Forest seal lit circuit", "Tide seal lit circuit", "Crystal seal lit circuit"
        };
        private readonly GameObject[] litBranches = new GameObject[3];
        private readonly Vector2[][] sourcePaths = new Vector2[3][];
        private Color[] sealColors;
        private GameObject gateApproach;
        private Light2D movingLight;
        private Vector2[] pulseRoute;
        private float started, duration, distance;

        internal static DesignPackLighthouseSealCircuit Build(DesignPackLighthouseScene scene, Color[] colors)
        {
            var circuit = new GameObject("M04 seal circuit").AddComponent<DesignPackLighthouseSealCircuit>();
            circuit.transform.SetParent(scene.StageRoot, false);
            circuit.sealColors = colors;
            circuit.BuildRoutes(scene);
            return circuit;
        }

        private void BuildRoutes(DesignPackLighthouseScene scene)
        {
            var pillars = DesignPackLighthouseGeometry.ResonancePillars;
            sourcePaths[0] = new[] { pillars[0], new Vector2(36.82f, 35.34f), new Vector2(37.61f, 34.72f),
                new Vector2(39.12f, 34.74f), Knot };
            sourcePaths[1] = new[] { pillars[1], new Vector2(40f, 36.42f), Knot };
            sourcePaths[2] = new[] { pillars[2], new Vector2(43.18f, 35.34f), new Vector2(42.39f, 34.72f),
                new Vector2(40.88f, 34.74f), Knot };
            Color dormant = new Color(.52f, .47f, .45f, .48f);
            var sockets = new DesignPackSurfaceMesh();
            for (int i = 0; i < litBranches.Length; i++)
            {
                Stroke(sockets, sourcePaths[i], .078f, dormant);
                var branch = Child(Branches[i]);
                var lit = new DesignPackSurfaceMesh();
                Stroke(lit, sourcePaths[i], .033f, Color.Lerp(sealColors[i], Color.white, .12f));
                scene.Draw(branch, "Light in the plaza groove", lit, 7, GrooveOrder + 1);
                DesignPackLighthouseScene.PointLight(branch, "Reflected light beside the stone inlay",
                    Vector2.Lerp(sourcePaths[i][1], Knot, .32f), sealColors[i], 1.65f, .23f);
                litBranches[i] = branch.gameObject;
            }
            StrokeGateApproach(sockets, .088f, dormant);
            scene.Draw(transform, "Grooves in the stone between the seal pillars", sockets, 2, GrooveOrder);

            var gate = Child("Three-seal gate lit approach");
            var north = new DesignPackSurfaceMesh();
            Color gold = new Color(1f, .80f, .44f);
            StrokeGateApproach(north, .044f, gold);
            scene.Draw(gate, "Warm light sent from the plaza to the door", north, 7, GrooveOrder + 1);
            DesignPackLighthouseScene.PointLight(gate, "Reflected light on the last steps", new Vector2(40f, 46.82f), gold, 3.65f, .52f);
            DesignPackLighthouseScene.PointLight(gate, "Three seals reflected in the bronze shutters", new Vector2(40f, 49.10f),
                gold, 4.45f, .42f);
            gateApproach = gate.gameObject;
            movingLight = DesignPackLighthouseScene.PointLight(transform, "Ritual light moving along the grooves", Knot, gold, 2.64f, .0f);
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
            var source = sourcePaths[index];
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

        private static void Stroke(DesignPackSurfaceMesh mesh, Vector2[] path, float width, Color tint)
        {
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 direction = (path[i] - path[i - 1]).normalized;
                Vector2 side = Vector2.Perpendicular(direction) * (width * .5f);
                Vector2 from = path[i - 1] - direction * .024f;
                Vector2 end = path[i] + direction * .024f;
                mesh.Quad(from - side, end - side, end + side, from + side, tint);
            }
        }

        private static void StrokeGateApproach(DesignPackSurfaceMesh mesh, float width, Color tint)
        {
            const float stairStart = 42.84f;
            var landing = new Vector2[NorthCircuit.Length];
            NorthCircuit.CopyTo(landing, 0);
            landing[landing.Length - 1] = new Vector2(40f, stairStart);
            Stroke(mesh, landing, width, tint);

            // Individual stone treads carry short inserts instead of a stripe laid across their risers.
            for (float y = stairStart + .09f; y < NorthCircuit[NorthCircuit.Length - 1].y; y += .29f)
                mesh.Rect(new Rect(40f - width * .5f, y, width, .105f), tint);
        }
    }
}

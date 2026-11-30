using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildSouthCausewayWater()
        {
            var waterGlow = new SurfaceMesh();
            var flow = new SurfaceMesh();
            AddCausewayCurrent(waterGlow, flow, new Vector2(50.90f, 23.24f), 3.68f, .12f);
            AddCausewayCurrent(waterGlow, flow, new Vector2(54.98f, 23.08f), 3.89f, .48f);
            AddCausewayCurrent(waterGlow, flow, new Vector2(59.39f, 22.98f), 3.77f, .78f);

            var wash = new Color(.64f, .87f, .94f, .67f);
            flow.Quad(new Vector2(48.01f, 17.86f), new Vector2(49.67f, 19.58f),
                new Vector2(49.40f, 20.1f), new Vector2(47.50f, 18.29f), wash, .4f, 1.07f);
            flow.Quad(new Vector2(63.32f, 23.8f), new Vector2(67.77f, 25.36f),
                new Vector2(67.22f, 25.88f), new Vector2(63.28f, 24.48f), wash, .56f, 1.28f);
            flow.Quad(new Vector2(49.5f, 28.95f), new Vector2(54.68f, 29.12f),
                new Vector2(54.54f, 29.58f), new Vector2(49.23f, 29.57f), wash, .36f, 1.06f);
            flow.Quad(new Vector2(55.99f, 29.01f), new Vector2(61.78f, 29.16f),
                new Vector2(61.60f, 29.74f), new Vector2(55.72f, 29.48f), wash, .8f, 1.48f);

            Render(transform, "Soft water reflections cast through the three arches", waterGlow, contactShade, CourtOrder - 16);
            Render(transform, "Moving foam in the arch openings and against the banks", flow,
                CreateRuinsFoam("Salt current beneath the southern ruins bridge"), CourtOrder - 15);
        }

        private Material CreateRuinsFoam(string name)
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/LighthouseSea");
            var current = new Material(shader) { name = name };
            current.SetTexture("_TerrainMask", shoreline);
            current.SetTexture("_FoamArt", Resources.Load<Texture2D>("Art/MapDesignAdditions/LighthouseBreakerFoamV1"));
            current.SetFloat("_BeachBreakers", 1f);
            current.SetVector("_BreakerWaterExtent", new Vector4(shoreline.width, shoreline.height, 0f, 0f));
            owned.Add(current);
            return current;
        }

        private static void AddCausewayCurrent(SurfaceMesh reflections, SurfaceMesh foam, Vector2 mouth,
            float width, float phase)
        {
            var reflection = new Color(.13f, .67f, .81f, .35f);
            reflections.Disc(mouth + new Vector2(.24f, -.94f), new Vector2(width * .46f, 1.19f), reflection);
            var crest = new Color(.68f, .89f, .96f, .74f);
            float halfWidth = width * .5f;
            foam.Quad(mouth + new Vector2(-halfWidth, -.94f), mouth + new Vector2(halfWidth, -.63f),
                mouth + new Vector2(halfWidth * .74f, .41f), mouth + new Vector2(-halfWidth * .88f, .12f),
                crest, phase, phase + .80f);
            foam.Quad(mouth + new Vector2(-halfWidth * .52f, -1.79f), mouth + new Vector2(halfWidth, -1.59f),
                mouth + new Vector2(halfWidth * .78f, -1.14f), mouth + new Vector2(-halfWidth * .57f, -1.26f),
                crest * new Color(1f, 1f, 1f, .58f), phase + .34f, phase + .92f);
        }
    }
}

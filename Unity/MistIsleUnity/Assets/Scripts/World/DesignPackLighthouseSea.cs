using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseSea
    {
        private const string SeaArt = "Art/MapDesignAdditions/";
        private const int WaterOrder = -31900;
        private static readonly Rect SeaBounds = new Rect(-12f, -9f, 104f, 97f);
        private static readonly int TerrainMaskId = Shader.PropertyToID("_TerrainMask");
        private static readonly int CliffFeetId = Shader.PropertyToID("_CliffFeet");
        private static readonly int FoamArtId = Shader.PropertyToID("_FoamArt");
        private static readonly int BeachBreakers = Shader.PropertyToID("_BeachBreakers");

        internal static void Build(DesignPackLighthouseScene scene, Material spriteLit, Texture2D terrainMask,
            Vector2[] west, Vector2[] east, Vector2[] plunges)
        {
            var shader = Resources.Load<Shader>(SeaArt + "LighthouseSea");
            var foamArt = Resources.Load<Texture2D>(SeaArt + "LighthouseBreakerFoamV1");
            var depthTable = CliffFeet(west, east);
            var water = new Material(shader) { name = "Lighthouse shelf water" };
            water.SetTexture(TerrainMaskId, terrainMask);
            water.SetTexture(CliffFeetId, depthTable);
            scene.TrackAsset(depthTable);
            scene.TrackAsset(water);
            var sea = new DesignPackSurfaceMesh();
            sea.Rect(SeaBounds, Color.white);
            scene.Draw(scene.StageRoot, "Deep channels and shallow shelves around the lighthouse", sea, water, WaterOrder);

            var breakingSurf = new Material(shader) { name = "Lighthouse authored breaking surf" };
            breakingSurf.SetTexture(FoamArtId, foamArt);
            breakingSurf.SetFloat(BeachBreakers, 1f);
            scene.TrackAsset(breakingSurf);
            var foam = new DesignPackSurfaceMesh();
            LineBreakers(foam, west, -1, 0f);
            LineBreakers(foam, east, 1, .39f);
            scene.Draw(scene.StageRoot, "Breaking surf following the exposed cliff feet", foam, breakingSurf, -31021);

            var wake = new DesignPackSurfaceMesh();
            foreach (Vector2 foot in plunges)
                wake.Rect(new Rect(foot.x - 2.41f, foot.y - 1.40f, 4.82f, 1.58f), new Color(.86f, .99f, 1f, .82f));
            scene.Draw(scene.StageRoot, "Moving whitewater in the three waterfall pools", wake, breakingSurf, -30991);

            var washes = new DesignPackSurfaceMesh();
            AddSkerry(scene, spriteLit, washes, new Vector2(5.62f, 56.88f), 4.12f, 2.48f, true);
            AddSkerry(scene, spriteLit, washes, new Vector2(72.04f, 63.58f), 4.85f, 2.88f, false);
            AddSkerry(scene, spriteLit, washes, new Vector2(76.56f, 60.91f), 2.74f, 1.37f, true);
            AddSkerry(scene, spriteLit, washes, new Vector2(75.24f, 19.22f), 3.68f, 1.94f, false);
            AddSkerry(scene, spriteLit, washes, new Vector2(8.61f, 14.34f), 3.31f, 1.63f, true);
            scene.Draw(scene.StageRoot, "Whitewater below natural offshore rocks", washes, breakingSurf, -31015);
        }

        private static void AddSkerry(DesignPackLighthouseScene scene, Material lit, DesignPackSurfaceMesh washes,
            Vector2 foot, float width, float height, bool flip)
        {
            var rock = DesignPackWorldBuilder.PlaceArt(scene.StageRoot, "Offshore slate skerry",
                "MapDesignAdditions/LighthouseSlateSkerryV1", new Rect(foot.x - width * .5f, foot.y, width, height),
                lit, -31016);
            rock.flipX = flip;
            rock.color = new Color(.86f, .94f, 1f);
            washes.Rect(new Rect(foot.x - width * .61f, foot.y - .42f, width * 1.22f, .69f),
                new Color(.82f, .97f, .99f, .62f));
        }

        private static Texture2D CliffFeet(Vector2[] west, Vector2[] east)
        {
            int rows = Mathf.CeilToInt(SeaBounds.height);
            var samples = new Color[rows];
            for (int row = 0; row < rows; row++)
            {
                float y = SeaBounds.yMin + row + .5f;
                float westCoverage = Coverage(west, y);
                float eastCoverage = Coverage(east, y);
                samples[row] = new Color((FootAt(west, y) - SeaBounds.xMin) / SeaBounds.width,
                    (FootAt(east, y) - SeaBounds.xMin) / SeaBounds.width, westCoverage, eastCoverage);
            }

            var texture = new Texture2D(1, rows, TextureFormat.RGBA32, false, true)
            {
                name = "Mapped west and east headland toes",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(samples);
            texture.Apply(false, true);
            return texture;
        }

        private static float Coverage(Vector2[] shore, float y)
        {
            float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shore[0].y - 5f, shore[0].y, y));
            float upper = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shore[^1].y + 8f, shore[^1].y, y));
            return lower * upper;
        }

        internal static float FootAt(Vector2[] shore, float y)
        {
            for (int i = 1; i < shore.Length; i++)
            {
                if (y > shore[i].y) continue;
                float t = Mathf.InverseLerp(shore[i - 1].y, shore[i].y, y);
                return Mathf.Lerp(shore[i - 1].x, shore[i].x, t);
            }
            return shore[^1].x;
        }

        private static void LineBreakers(DesignPackSurfaceMesh foam, Vector2[] feet, int side, float offset)
        {
            var near = new Vector2[feet.Length];
            var far = new Vector2[feet.Length];
            for (int i = 0; i < feet.Length; i++)
            {
                Vector2 axis = feet[Mathf.Min(i + 1, feet.Length - 1)] - feet[Mathf.Max(i - 1, 0)];
                Vector2 face = Vector2.Lerp(Vector2.right * side, new Vector2(axis.y, -axis.x).normalized * side, .58f).normalized;
                near[i] = feet[i] + face * .27f;
                far[i] = feet[i] + face * (1.94f + .40f * Mathf.Sin(i * .29f + offset)) - Vector2.up * .21f;
            }

            float u = offset;
            for (int i = 1; i < feet.Length; i++)
            {
                float nextU = u + Vector2.Distance(feet[i - 1], feet[i]) / 8.8f;
                float legFade = Mathf.Min(i, feet.Length - i) / 4f;
                var tint = new Color(.85f, .97f, 1f, Mathf.Lerp(.25f, .86f, Mathf.Clamp01(legFade)));
                foam.Quad(far[i - 1], far[i], near[i], near[i - 1], tint, u, nextU);
                u = nextU;
            }
        }
    }
}

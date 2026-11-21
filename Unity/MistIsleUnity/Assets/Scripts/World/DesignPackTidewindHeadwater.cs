using MistIsle.Player;
using UnityEngine;

namespace MistIsle.World
{
    internal sealed partial class DesignPackTidewindScene
    {
        internal const string HeadwaterMark = "M01_HEADWATER_MARK";
        private const string HeadwaterArt = "MapDesignAdditions/";
        private const int HeadwaterOrder = TerrainOrder + 127;
        private const int FallArtMaterial = 16;
        private static readonly Vector2 UpperLip = new Vector2(28.00f, 51.57f);
        private static readonly Vector2 UpperFoot = new Vector2(29.10f, 48.52f);
        private static readonly Vector2 LowerLip = new Vector2(30.04f, 46.42f);
        private static readonly Vector2 LowerFoot = new Vector2(31.72f, 43.51f);
        internal static readonly Vector2[] HeadwaterPath = {
            new Vector2(39.85f, 42.45f), new Vector2(39.37f, 43.8f), new Vector2(38.35f, 44.55f),
            new Vector2(37.47f, 44.55f), new Vector2(37.50f, 46.05f), new Vector2(37.65f, 48.8f),
            new Vector2(39.7f, 49.6f)
        };

        private void BuildHeadwater(WorldInteraction marker)
        {
            var banks = new DesignPackSurfaceMesh();
            banks.Disc(new Vector2(27.3f, 53.72f), new Vector2(2.09f, 1.21f), new Color(.19f, .73f, .65f, .41f));
            banks.Disc(new Vector2(29.61f, 49.34f), new Vector2(2.32f, 1.06f), new Color(.13f, .64f, .65f, .34f));
            banks.Disc(UpperFoot, new Vector2(2.62f, .68f), new Color(.10f, .21f, .28f, .65f));
            banks.Disc(LowerFoot, new Vector2(2.8f, .80f), new Color(.09f, .25f, .27f, .63f));
            Draw("Headwater spring basin and wet rock contact shadows", banks, 13, HeadwaterOrder - 2);

            PlaceHeadwaterShelf("Upper west slate shoulder", "TidewindHeadwaterUpperWestV1", new Rect(20.41f, 48.35f, 6.30f, 5.00f));
            PlaceHeadwaterShelf("Upper east slate shoulder", "TidewindHeadwaterUpperEastV1", new Rect(29.52f, 48.46f, 4.36f, 4.89f));
            PlaceHeadwaterShelf("Lower west slate shoulder", "TidewindHeadwaterLowerWestV1", new Rect(22.60f, 43.45f, 5.91f, 4.42f));
            PlaceHeadwaterShelf("Lower east slate shoulder", "TidewindHeadwaterLowerEastV1", new Rect(31.72f, 43.60f, 4.96f, 4.37f));
            BuildHeadwaterFalls();

            PlaceHeadwaterReed(new Vector2(24.75f, 53.37f), .82f, false);
            PlaceHeadwaterReed(new Vector2(29.80f, 53.40f), .70f, true);
            PlaceHeadwaterReed(new Vector2(26.34f, 49.56f), .79f, true);
            PlaceHeadwaterReed(new Vector2(31.45f, 49.48f), .91f, false);
            PlaceHeadwaterReed(new Vector2(27.53f, 47.84f), .75f, false);
            PlaceHeadwaterReed(new Vector2(32.78f, 47.56f), .66f, true);
            PlaceHeadwaterReed(new Vector2(29.10f, 43.04f), .89f, false);
            PlaceHeadwaterReed(new Vector2(34.11f, 42.92f), .93f, true);
            Place("Flowers rooted at the spring rock", HeadwaterArt + "ForestGlowFlowers", new Vector2(23.1f, 52.1f), .74f);
            Place("Moss bloom beside the lower plunge pool", HeadwaterArt + "ForestGlowFlowers", new Vector2(32.99f, 44.36f), .71f);
            PlaceHeadwaterMarker(marker);
            DesignPackLighthouseScene.PointLight(transform, "Reflected light from the headwater", new Vector2(29.4f, 47.65f),
                new Color(.67f, .89f, 1f), 4.55f, .105f);
        }

        private void BuildHeadwaterFalls()
        {
            var curtains = new DesignPackSurfaceMesh();
            AddHeadwaterCurtain(curtains, UpperLip + Vector2.up * .21f, UpperFoot - Vector2.up * .42f, 3.73f, 3.28f, Color.white);
            AddHeadwaterCurtain(curtains, LowerLip + Vector2.up * .20f, LowerFoot - Vector2.up * .51f, 3.97f, 3.61f, Color.white);
            var material = new Material(surfaces[13]) { name = "Painted headwater waterfall" };
            material.SetFloat("_Mode", 14f);
            material.SetTexture("_Stone", Sprite(HeadwaterArt + "TidewindHeadwaterFallV1").texture);
            surfaces.Add(FallArtMaterial, material);
            owned.Add(material);
            Draw("Painted waterfall curtains", curtains, FallArtMaterial, HeadwaterOrder + 1);

            var veins = new DesignPackSurfaceMesh();
            var current = new Color(.91f, 1f, 1f, .36f);
            AddHeadwaterVeins(veins, UpperLip, UpperFoot, current);
            AddHeadwaterVeins(veins, LowerLip, LowerFoot, current);
            Draw("Descending currents in the two headwater curtains", veins, 4, HeadwaterOrder + 2);

            var spray = new DesignPackSurfaceMesh();
            var foam = new Color(.66f, .93f, 1f, .27f);
            spray.Disc(UpperFoot + new Vector2(.26f, -.11f), new Vector2(1.87f, .43f), foam);
            spray.Disc(UpperFoot + new Vector2(-.90f, -.25f), new Vector2(.96f, .33f), foam);
            spray.Disc(LowerFoot + new Vector2(-.21f, -.18f), new Vector2(1.77f, .55f), foam);
            spray.Disc(LowerFoot + new Vector2(1.06f, -.37f), new Vector2(1.16f, .35f), foam);
            Draw("Fall spray on the lower water surfaces", spray, 13, HeadwaterOrder + 3);
        }

        private void PlaceHeadwaterShelf(string name, string key, Rect area)
            => DesignPackWorldBuilder.PlaceArt(transform, name, HeadwaterArt + key, area, spriteLit, HeadwaterOrder);

        private static void AddHeadwaterVeins(DesignPackSurfaceMesh water, Vector2 lip, Vector2 foot, Color color)
        {
            AddHeadwaterCurtain(water, lip + new Vector2(-.90f, -.08f), foot + new Vector2(-.98f, .16f), 1.03f, 1.17f, color);
            AddHeadwaterCurtain(water, lip + new Vector2(.05f, .04f), foot + new Vector2(-.04f, -.13f), 1.36f, 1.49f, color);
            AddHeadwaterCurtain(water, lip + new Vector2(.98f, -.17f), foot + new Vector2(1.08f, .22f), .91f, 1.11f, color);
        }

        private static void AddHeadwaterCurtain(DesignPackSurfaceMesh water, Vector2 lip, Vector2 foot,
            float lipWidth, float footWidth, Color color)
        {
            Vector2 top = Vector2.right * (lipWidth * .5f);
            Vector2 bottom = Vector2.right * (footWidth * .5f);
            water.Quad(foot - bottom, foot + bottom, lip + top, lip - top, color);
        }

        private void PlaceHeadwaterReed(Vector2 foot, float visibleHeight, bool flip)
        {
            Sprite reed = Sprite(HeadwaterArt + "TidewindEncounterGrassV1");
            Rect artwork = ActorVisualSizing.GetVisibleLocalBounds(reed);
            float scale = visibleHeight / artwork.height;
            Vector2 offset = (artwork.center - (Vector2)reed.bounds.center) * scale;
            offset.y = (artwork.yMin - reed.bounds.min.y) * scale;
            if (flip) offset.x = -offset.x;
            var renderer = DesignPackWorldBuilder.Prop(transform, "Tidewind headwater reed", reed,
                foot - offset, reed.bounds.size.y * scale, spriteLit).GetComponent<SpriteRenderer>();
            renderer.flipX = flip;
            renderer.color = new Color(.76f, .86f, .74f);
            renderer.sortingOrder = Mathf.RoundToInt(-(transform.position.y + foot.y) * 100f);
        }

        private void PlaceHeadwaterMarker(WorldInteraction marker)
        {
            // Reuse the carved plinth from the original masonry as a small survey stone.
            Sprite column = Sprite(HeadwaterArt + "IslandStoneColumnV1");
            Rect plinth = column.rect;
            plinth.height *= .158f;
            var gauge = UnityEngine.Sprite.Create(column.texture, plinth, new Vector2(.5f, 0f), column.pixelsPerUnit);
            gauge.name = "Headwater survey stone";
            owned.Add(gauge);
            var foot = new Vector2(36.68f, 44.39f);
            var renderer = DesignPackWorldBuilder.Prop(transform, "Old carved headwater survey stone", gauge,
                foot, .85f, spriteLit).GetComponent<SpriteRenderer>();
            renderer.color = new Color(.80f, .90f, .93f);
            var footing = DesignPackWorldBuilder.Box(solids, "Foundation-Headwater survey stone",
                foot + Vector2.up * .27f, new Vector2(.82f, .43f));
            marker.RegisterInteractionBody(footing);
            Place("Small violet at the survey stone foot", HeadwaterArt + "ForestGlowFlowers", new Vector2(36.12f, 44.43f), .49f);
        }

        private static float HeadwaterTrail(Vector2 point, float trail)
        {
            float distance = HeadwaterPathDistance(point);
            if (distance >= 1.12f) return trail;
            float shoulder = .44f + Mathf.Sin(point.x * .65f + point.y * 1.08f) * .13f;
            float worn = .77f * (1 - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shoulder, shoulder + .55f, distance)));
            return Mathf.Max(trail, worn);
        }

        private static float HeadwaterPathDistance(Vector2 point)
        {
            if (point.x < 36.45f || point.x > 41f || point.y < 41.45f || point.y > 50.67f)
                return float.PositiveInfinity;
            float distance = float.PositiveInfinity;
            for (int i = 1; i < HeadwaterPath.Length; i++)
            {
                Vector2 start = HeadwaterPath[i - 1];
                Vector2 segment = HeadwaterPath[i] - start;
                float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
                distance = Mathf.Min(distance, Vector2.Distance(point, start + t * segment));
            }
            return distance;
        }

        private static float HeadwaterBank(Vector2 point, float bank)
        {
            if (point.y < 53f || point.x < 23.9f || point.x > 31.15f) return bank;
            // Close the source into the existing north rock wall so it reads as a spring.
            float springHead = 54.94f - Mathf.Pow((point.x - 27.10f) * .56f, 2f) * .53f;
            springHead += Mathf.Sin(point.x * 3.4f) * .12f;
            return Mathf.Min(bank, (springHead - point.y) * 1.7f);
        }

        private static float HeadwaterDepth(Vector2 point)
        {
            if (point.y < 48.2f || point.x < 24f || point.x > 34f) return 1f;
            float pool = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(48.2f, 49.3f, point.y));
            return Mathf.Lerp(1f, .66f, pool);
        }

        private static float HeadwaterCliffEnd(Rect shelf)
        {
            if (shelf.yMin == 51f && shelf.xMin == 4f) return 20.75f;
            if (shelf.yMin == 46f && shelf.xMin == 4f) return 23.35f;
            if (shelf.yMin == 46f && shelf.xMin == 32f) return shelf.xMin;
            return shelf.xMax;
        }

        private static bool OnHeadwaterBank(Vector2 point)
        {
            if (point.y < 43.5f || point.y > 54.5f) return false;
            Vector2 stream = DesignPackTidewindGeometry.Stream(point.y);
            return Mathf.Abs(point.x - stream.x) < stream.y + 2.25f;
        }
    }
}

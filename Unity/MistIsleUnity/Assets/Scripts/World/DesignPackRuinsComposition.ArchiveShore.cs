using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildArchiveEastShore()
        {
            const int firstRow = 26, lastRow = 44;
            const int bankOrder = -31887;
            var edgeByRow = new int[lastRow - firstRow + 1];
            for (int row = firstRow; row <= lastRow; row++)
            {
                int edge = 111;
                while (edge > 96 && (Wet(edge - 1, row) || !Wet(edge, row))) edge--;
                edgeByRow[row - firstRow] = edge;
            }

            const float low = 26.95f, high = 44.62f;
            var cliff = new SurfaceMesh();
            var crest = new SurfaceMesh();
            var waterline = new SurfaceMesh();
            (Vector2 Crown, Vector2 Toe, Vector2 Flags, Vector2 Swell, float Opacity) Course(float y)
            {
                int sample = Mathf.Clamp(Mathf.FloorToInt(y - .5f) - firstRow, 0, edgeByRow.Length - 2);
                float blend = Mathf.Clamp01(y - (firstRow + sample + .5f));
                float wetEdge = Mathf.Lerp(edgeByRow[sample], edgeByRow[sample + 1], blend);
                float strata = Mathf.PerlinNoise(y * .54f, .83f);
                float x = wetEdge - .15f + (strata - .5f) * .24f;
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min((y - low) / 1.65f, (high - y) / 1.82f));
                var rim = new Vector2(x, y);
                var toe = rim + new Vector2(.76f + strata * .78f, -.54f - strata * .91f) * fade;
                return (rim, toe, rim + new Vector2(-.40f - .27f * strata, .12f) * fade,
                    toe + new Vector2(.76f + .36f * strata, -.13f) * fade, fade);
            }

            var previous = Course(low);
            for (int segment = 1; segment <= 64; segment++)
            {
                var next = Course(Mathf.Lerp(low, high, segment / 64f));
                float opacity = (previous.Opacity + next.Opacity) * .5f;
                cliff.Quad(previous.Toe, next.Toe, next.Crown, previous.Crown,
                    new Color(.84f, .87f, 1f, opacity));
                crest.Quad(previous.Crown, next.Crown, next.Flags, previous.Flags,
                    new Color(.97f, .93f, .97f, opacity));
                waterline.Quad(previous.Toe - new Vector2(.08f, 0f), next.Toe - new Vector2(.08f, 0f),
                    next.Swell, previous.Swell, new Color(.60f, .88f, .98f, opacity));
                previous = next;
            }
            var slate = new Material(surfaces[6]) { name = "Archive coastal violet slate laid across the east slopes" };
            slate.SetFloat("_Mode", 19);
            owned.Add(slate);
            var cap = new Material(surfaces[2]) { name = "Archive east flags feathered into weathered stone" };
            cap.SetFloat("_Mode", 20);
            owned.Add(cap);
            var swell = new Material(surfaces[5]) { name = "Filtered tidal wash at the foot of the archive cliff" };
            swell.SetFloat("_Mode", 21);
            owned.Add(swell);
            Render(transform, "Archive east waterline fading into open water", waterline, swell, bankOrder - 1);
            Render(transform, "Joined east foundation of the archive island", cliff, slate, bankOrder);
            Render(transform, "Broken limestone lip joining the archive paving", crest, cap, bankOrder + 1);

            var lower = DesignPackWorldBuilder.PlaceArt(transform, "Mossed shore blocks under the east archive buttress",
                "MapDesignAdditions/TidewindHeadwaterLowerEastV1", new Rect(106.65f, 33.71f, 2.68f, 2.77f),
                spriteLit, bankOrder + 2);
            lower.color = new Color(.82f, .88f, 1f);
            var upper = DesignPackWorldBuilder.PlaceArt(transform, "Shore blocks bonded to the north end of the archive",
                "MapDesignAdditions/TidewindHeadwaterLowerWestV1", new Rect(104.99f, 38.00f, 2.70f, 2.57f),
                spriteLit, bankOrder + 2);
            upper.color = new Color(.83f, .84f, .99f);
        }
    }
}

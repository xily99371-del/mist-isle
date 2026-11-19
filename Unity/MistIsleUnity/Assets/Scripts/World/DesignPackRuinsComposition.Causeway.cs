using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildSouthCauseway()
        {
            const float southEdge = 25.46f;
            const float northEdge = 28.47f;
            var masonry = new SurfaceMesh();
            var archRings = new SurfaceMesh();
            var deck = new SurfaceMesh();
            var rails = new SurfaceMesh();
            var banks = new SurfaceMesh();
            var shadows = new SurfaceMesh();
            var shadedStone = new Color(.64f, .72f, .81f);

            deck.Rect(Rect.MinMaxRect(47.35f, southEdge, 62.78f, northEdge), Limestone);
            deck.Quad(new Vector2(42f, 28.53f), new Vector2(47.35f, southEdge),
                new Vector2(48.3f, northEdge), new Vector2(42.29f, 31.18f), Limestone);
            deck.Quad(new Vector2(61.98f, southEdge), new Vector2(68.15f, 27.31f),
                new Vector2(67.8f, 30.1f), new Vector2(62.78f, northEdge), Limestone);
            rails.Rect(new Rect(47.35f, southEdge - .1f, 15.43f, .39f), Limestone);
            rails.Rect(new Rect(48.15f, northEdge - .25f, 13.99f, .26f), Limestone * .87f);

            foreach (float pier in new[] { 47.73f, 52.55f, 57.45f, 62.36f })
            {
                float width = pier < 48f || pier > 62f ? 1.54f : 1.26f;
                masonry.Quad(new Vector2(pier - width * .65f, 21.86f), new Vector2(pier + width * .65f, 21.9f),
                    new Vector2(pier + width * .5f, southEdge), new Vector2(pier - width * .5f, southEdge), shadedStone);
                archRings.Rect(new Rect(pier - width * .67f, 22.08f, width * 1.34f, .34f), TideStone * .82f);
                shadows.Disc(new Vector2(pier, 22.29f), new Vector2(width * 1.22f, .58f), new Color(.07f, .18f, .23f, .61f));
            }

            foreach (float crossing in new[] { 50.14f, 55f, 59.91f })
            {
                const float spring = 22.64f;
                const float innerRun = 1.88f;
                const float lift = 2.12f;
                const int joints = 12;
                var previous = new Vector2(crossing - innerRun, spring);
                for (int joint = 1; joint <= joints; ++joint)
                {
                    float angle = Mathf.PI * (1f - joint / (float)joints);
                    var next = new Vector2(crossing + Mathf.Cos(angle) * innerRun, spring + Mathf.Sin(angle) * lift);
                    masonry.Quad(previous, next, new Vector2(next.x, southEdge), new Vector2(previous.x, southEdge), shadedStone);
                    archRings.Quad(previous, next, next + Vector2.up * .38f, previous + Vector2.up * .38f,
                        Color.Lerp(Limestone, TideStone, .34f * (joint % 2)));
                    previous = next;
                }
            }

            // The original supply spur rests on a small bluff beneath the west approach. Its walking notch is open.
            deck.Quad(new Vector2(42.5f, 23.69f), new Vector2(45.31f, 23.61f),
                new Vector2(46.28f, 27.27f), new Vector2(43.78f, 28.11f), Limestone * .93f);
            deck.Quad(new Vector2(41.81f, 19.73f), new Vector2(46.18f, 19.92f),
                new Vector2(45.41f, 24.34f), new Vector2(42.43f, 24.39f), Limestone * .89f);
            ArcFace(banks, new Vector2(44, 20.72f), new Vector2(2.32f, 1.08f), 1.52f, TideStone * .84f);
            Render(transform, "South causeway rock tied into the west supply bluff", banks, 6, CourtOrder - 9);
            Render(transform, "South causeway under-pier contact shadow", shadows, contactShade, CourtOrder - 8);
            Render(transform, "South causeway three open masonry spans", masonry, 2, CourtOrder - 7);
            Render(transform, "South causeway dressed arch ring and stone pier inset", archRings, 2, CourtOrder - 6);
            Render(transform, "South causeway continuous stone deck and supply spur", deck, 2, CourtOrder - 5);
            Render(transform, "South causeway exposed coping", rails, 2, CourtOrder - 4);

            AddSteps(transform, new Vector2(44.06f, 23.18f), 2.54f, 2.25f, TideStone);
            AddArch("Broken causeway arch", new Vector2(68.5f, 29.1f), 4.7f);
            Pillar(transform, "West bridge threshold pier", new Vector2(47.7f, 28.76f), .79f, 3.68f, Limestone, false);
            Pillar(transform, "East bridge threshold pier", new Vector2(62.19f, 28.68f), .83f, 3.88f, Limestone, false);
            SpriteProp(transform, "Old supplies lantern", "Environment/Lantern", new Vector2(45.36f, 21.38f), 1.59f);
            ForecourtBorder("Moss on the west supply bluff", "MapDesignAdditions/ForestShrub", new Vector2(42.08f, 22.82f), 1.15f);
            ForecourtBorder("Shells below the old stone steps", "MapDesignAdditions/ShellBankV1", new Vector2(45.17f, 20.17f), .72f);
        }
    }
}

using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        /// <summary>Low shores around the wadeable bay; the terrain owner supplies its water and ripples.</summary>
        private void BuildTideHabitat()
        {
            Transform shore = Child(transform, "Temple shallow bay grounded reef banks");
            var faces = new SurfaceMesh();
            var coping = new SurfaceMesh();
            var shade = new SurfaceMesh();
            Color wetSlate = new Color(.61f, .76f, .80f);
            Color paleCoping = Color.Lerp(Limestone, TideStone, .48f);

            // Low, broken ledges flank the two wet columns. Their inner edges never cross x24.8.
            TideReefLedge(faces, coping, shade, new Vector2(23.30f, 49.68f),
                new Vector2(23.74f, 51.12f), .37f, .42f, wetSlate);
            TideReefLedge(faces, coping, shade, new Vector2(23.48f, 52.08f),
                new Vector2(23.70f, 53.42f), .42f, .49f, wetSlate * .94f);
            TideReefLedge(faces, coping, shade, new Vector2(23.38f, 54.11f),
                new Vector2(23.76f, 55.48f), .40f, .43f, wetSlate);
            TideReefLedge(faces, coping, shade, new Vector2(26.30f, 49.84f),
                new Vector2(26.76f, 51.32f), .43f, .45f, wetSlate);
            TideReefLedge(faces, coping, shade, new Vector2(26.18f, 52.31f),
                new Vector2(26.68f, 53.62f), .41f, .43f, wetSlate * .94f);
            TideReefLedge(faces, coping, shade, new Vector2(26.25f, 54.33f),
                new Vector2(26.59f, 55.66f), .38f, .35f, wetSlate);

            // A small ashlar landing lets the north bank meet the existing temple apron.
            coping.Quad(new Vector2(23.59f, 56.32f), new Vector2(25.94f, 56.32f),
                new Vector2(26.30f, 57.52f), new Vector2(23.42f, 57.52f), paleCoping);
            Render(shore, "Bay low slate faces with feet in the shallows", faces, 6, CourtOrder - 9);
            Render(shore, "Bay pale rock shoulders and temple landing", coping, 2, CourtOrder - 7);
            Render(shore, "Bay rock feet contact shade", shade, contactShade, CourtOrder - 5);

            // These are walkable surfaces, below the actors' sorting layer, with no stair collider.
            TideBayThreshold(shore, new Vector2(24.8f, 48.6f));
            var upperStep = DesignPackWorldBuilder.PlaceArt(shore, "Shallow bay north low stone stair",
                "MapDesignAdditions/CampHutStoneStairV1", new Rect(23.58f, 56.45f, 2.44f, 1.24f),
                spriteLit, CourtOrder - 1);
            upperStep.color = new Color(.83f, .91f, .94f);

            TideBayRock(shore, "Southwest water-worn reef", new Vector2(23.34f, 49.86f), .76f, false);
            TideBayRock(shore, "Mid-bay western low reef", new Vector2(23.38f, 52.27f), .82f, true);
            TideBayRock(shore, "Northwest submerged stone foot", new Vector2(23.36f, 54.70f), .66f, false);
            TideBayRock(shore, "East shore limestone in the tidal flags", new Vector2(26.62f, 50.76f), .77f, false);
            TideBayRock(shore, "East bank broken low reef", new Vector2(26.58f, 53.33f), .85f, false);
            TideBayRock(shore, "Temple-side shallow bank foot", new Vector2(26.55f, 55.52f), .62f, false);

            // The existing low moss cutout is tucked into the wet edge, rather than standing in the path.
            TideBayMoss(shore, new Vector2(23.75f, 50.76f), .42f, true);
            TideBayMoss(shore, new Vector2(23.72f, 53.69f), .48f, true);
            TideBayMoss(shore, new Vector2(26.05f, 51.72f), .43f, true);
            TideBayMoss(shore, new Vector2(26.13f, 54.39f), .48f, true);
            TideBayMoss(shore, new Vector2(23.33f, 55.31f), .59f, false);
            TideBayMoss(shore, new Vector2(26.67f, 49.85f), .55f, false);
            var shells = SpriteProp(shore, "Shells stranded on the dry south bay lip",
                "MapDesignAdditions/ShellBankV1", new Vector2(26.40f, 48.77f), .44f);
            shells.color = new Color(.84f, .92f, .91f);
        }

        private static void TideReefLedge(SurfaceMesh faces, SurfaceMesh coping, SurfaceMesh shade,
            Vector2 south, Vector2 north, float width, float depth, Color tint)
        {
            var side = Vector2.right * width * .5f;
            Vector2 a = south - side, b = north - side, c = north + side, d = south + side;
            faces.Quad(a - Vector2.up * depth, d - Vector2.up * depth, d, a, tint);
            faces.Quad(d - Vector2.up * depth, c - Vector2.up * depth * .55f, c, d, tint * .88f);
            coping.Quad(a, d, c, b, Color.Lerp(Limestone, TideStone, .54f));
            shade.Disc(south + new Vector2(.09f, -.10f), new Vector2(width * 1.1f, depth * .83f),
                new Color(.06f, .17f, .20f, .42f));
        }

        private void TideBayThreshold(Transform shore, Vector2 start)
        {
            var treads = new SurfaceMesh();
            var risers = new SurfaceMesh();
            // Three weathered, low ashlar courses descend from the southern dry shore.
            for (int step = 0; step < 3; ++step)
            {
                float y = start.y + step * .24f;
                float halfWidth = 1.17f - step * .10f;
                treads.Quad(new Vector2(start.x - halfWidth, y), new Vector2(start.x + halfWidth, y),
                    new Vector2(start.x + halfWidth - .07f, y + .23f),
                    new Vector2(start.x - halfWidth + .07f, y + .23f), TideStone * (1f - step * .045f));
                risers.Rect(new Rect(start.x - halfWidth, y - .085f, halfWidth * 2f, .085f),
                    new Color(.61f, .72f, .76f));
            }
            Render(shore, "Shallow bay south low stone stair treads", treads, 2, CourtOrder - 2);
            Render(shore, "Shallow bay south low stone risers", risers, 2, CourtOrder - 1);
        }

        private void TideBayRock(Transform shore, string name, Vector2 foot, float height, bool solid)
        {
            var rock = SpriteProp(shore, name, "Environment/RockLarge", foot, height);
            rock.color = new Color(.70f, .82f, .85f);
            // Only a small western perimeter foot is solid; neither wet column nor either exit is obstructed.
            if (solid) Foundation(name, foot + new Vector2(-.13f, .17f), new Vector2(.46f, .32f));
        }

        private void TideBayMoss(Transform shore, Vector2 foot, float height, bool submerged)
        {
            var moss = SpriteProp(shore, submerged ? "Moss visible through the shallow bay edge" : "Moss in the dry reef joint",
                "MapDesignAdditions/ForestShrub", foot, height);
            moss.color = submerged ? new Color(.34f, .65f, .55f, .76f) : new Color(.66f, .79f, .64f);
            if (submerged) moss.sortingOrder = CourtOrder - 3;
        }
    }
}

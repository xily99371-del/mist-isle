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
            // Low rock shelves interrupt the edge while leaving the two wading columns open.
            TideBayShelf(shore, new Vector2(23.66f, 49.13f), new Vector2(1.04f, .61f), false);
            TideBayShelf(shore, new Vector2(23.50f, 51.60f), new Vector2(1.25f, .72f), false);
            TideBayShelf(shore, new Vector2(23.57f, 54.20f), new Vector2(1.14f, .76f), false);
            TideBayShelf(shore, new Vector2(26.36f, 49.72f), new Vector2(.98f, .66f), true);
            TideBayShelf(shore, new Vector2(26.37f, 52.78f), new Vector2(1.22f, .69f), true);
            TideBayShelf(shore, new Vector2(26.44f, 55.13f), new Vector2(.91f, .55f), true);

            DesignPackWorldBuilder.PlaceArt(shore, "Low ashlar landing at the north of the shallows",
                "MapDesignAdditions/TidewindCacheTerraceV1", new Rect(23.60f, 56.76f, 2.67f, 1.12f),
                spriteLit, CourtOrder - 3).color = new Color(.83f, .91f, .94f);

            // These are walkable surfaces, below the actors' sorting layer, with no stair collider.
            TideBayThreshold(shore, new Vector2(24.8f, 48.6f));
            var upperStep = DesignPackWorldBuilder.PlaceArt(shore, "Shallow bay north low stone stair",
                "MapDesignAdditions/CampHutStoneStairV1", new Rect(23.57f, 55.87f, 2.52f, 1.40f),
                spriteLit, CourtOrder - 1);
            upperStep.color = new Color(.83f, .91f, .94f);

            TideBayRock(shore, "Mid-bay western low reef", new Vector2(23.38f, 52.27f), .82f, true);
            TideBayRock(shore, "East bank broken low reef", new Vector2(26.58f, 53.33f), .85f, false);
            var shells = SpriteProp(shore, "Shells stranded on the dry south bay lip",
                "MapDesignAdditions/ShellBankV1", new Vector2(26.40f, 48.77f), .44f);
            shells.color = new Color(.84f, .92f, .91f);
        }

        private void TideBayShelf(Transform shore, Vector2 foot, Vector2 size, bool east)
        {
            string sprite = east ? "TidewindHeadwaterLowerEastV1" : "TidewindHeadwaterLowerWestV1";
            var shelf = DesignPackWorldBuilder.PlaceArt(shore, "Water-worn rock at the wading edge",
                "MapDesignAdditions/" + sprite, new Rect(foot.x - size.x * .5f, foot.y, size.x, size.y),
                spriteLit, CourtOrder - 3);
            shelf.color = new Color(.70f, .80f, .84f);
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

    }
}

using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseGateApproach
    {
        private const string Art = "MapDesignAdditions/";
        private static readonly Rect EastFlight = new Rect(41.15f, 43.02f, 8.10f, 4.06f);

        internal static void Build(DesignPackLighthouseScene scene, Material spriteLit, SpriteRenderer mainFlight, int order)
        {
            Transform stage = scene.StageRoot;
            var paving = new DesignPackSurfaceMesh();
            Color wornStone = new Color(.84f, .85f, .86f, .88f);
            paving.Quad(new Vector2(48.56f, 38.73f), new Vector2(52.34f, 37.86f),
                new Vector2(52.39f, 39.31f), new Vector2(48.09f, 40.66f), wornStone);
            paving.Quad(new Vector2(47.50f, 39.74f), new Vector2(49.70f, 39.52f),
                new Vector2(49.38f, 44.80f), new Vector2(46.88f, 43.92f), wornStone);
            // The approach is below the raised plaza and its east door sill.
            scene.Draw(stage, "Worn stepping stones leading to the east switchback", paving, 18, order - 36);

            var shadow = new DesignPackSurfaceMesh();
            shadow.Disc(new Vector2(47.92f, 43.46f), new Vector2(2.23f, .63f), new Color(.22f, .25f, .34f, .49f));
            shadow.Disc(new Vector2(44.92f, 43.74f), new Vector2(2.37f, .64f), new Color(.21f, .23f, .30f, .40f));
            scene.Draw(stage, "Contact shadow beneath the switchback's bearing stones", shadow, 13, order - 8);

            var lowLanding = DesignPackWorldBuilder.PlaceArt(stage, "Slate bearing and flags at the foot of the east gate ramp",
                Art + "TidewindCacheTerraceV1", new Rect(46.40f, 42.63f, 3.80f, 2.08f), spriteLit, order - 7);
            lowLanding.color = new Color(.87f, .89f, .95f);

            OpenMidwayLanding(scene, mainFlight);
            var stair = DesignPackWorldBuilder.PlaceArt(stage, "Eastern switchback bonded into the main stairs at the middle landing",
                Art + "LighthouseGateEastAscentV1", EastFlight, spriteLit, order + 2);
            stair.color = new Color(.89f, .91f, .97f);
            SeatEastLanding(scene, stair);
            BuildStoneRims(scene);
        }

        private static void OpenMidwayLanding(DesignPackLighthouseScene scene, SpriteRenderer mainFlight)
        {
            Sprite source = mainFlight.sprite;
            Vector3 origin = mainFlight.transform.localPosition;
            Vector3 scale = mainFlight.transform.localScale;
            Rect pixels = source.rect;
            int east = Mathf.RoundToInt(source.pivot.x + (41.75f - origin.x) * source.pixelsPerUnit / scale.x);
            int lower = Mathf.RoundToInt(source.pivot.y + (45.55f - origin.y) * source.pixelsPerUnit / scale.y);
            int upper = Mathf.RoundToInt(source.pivot.y + (46.73f - origin.y) * source.pixelsPerUnit / scale.y);

            // Keep the main treads and the seal inlay. Only the east cheek across the junction is cut away.
            scene.KeepSpriteSection(mainFlight, "Main gate stair treads and west cheek", new Rect(0, 0, east, pixels.height));
            scene.KeepSpriteSection(mainFlight, "East cheek below the switchback junction", new Rect(east, 0, pixels.width - east, lower));
            scene.KeepSpriteSection(mainFlight, "East cheek above the switchback junction",
                new Rect(east, upper, pixels.width - east, pixels.height - upper));
            mainFlight.enabled = false;
        }

        private static void SeatEastLanding(DesignPackLighthouseScene scene, SpriteRenderer stair)
        {
            Rect pixels = stair.sprite.rect;
            int cheek = Mathf.RoundToInt(pixels.width * (42.62f - EastFlight.xMin) / EastFlight.width);
            int shelf = Mathf.RoundToInt(pixels.height * (45.80f - EastFlight.yMin) / EastFlight.height);

            // The western end shares the main landing's foundation. Its fascia belongs outside the lower treads.
            scene.KeepSpriteSection(stair, "East switchback flags seated into the common landing",
                new Rect(0, shelf, cheek, pixels.height - shelf));
            scene.KeepSpriteSection(stair, "Complete switchback and its outer bearing courses",
                new Rect(cheek, 0, pixels.width - cheek, pixels.height));
            stair.enabled = false;
        }

        private static void BuildStoneRims(DesignPackLighthouseScene scene)
        {
            scene.StoneRim("East gate switchback upper stone rim", new Vector2(42.60f, 46.68f), new Vector2(43.88f, 46.26f),
                new Vector2(45.58f, 45.70f), new Vector2(47.02f, 45.13f), new Vector2(47.66f, 44.73f));
            scene.StoneRim("East gate switchback lower stone rim", new Vector2(42.48f, 45.48f), new Vector2(43.84f, 45.10f),
                new Vector2(45.52f, 44.47f), new Vector2(46.97f, 43.86f));

            scene.StoneRim("Main gate stair west stone rim", new Vector2(37.02f, 43.49f), new Vector2(37.18f, 44.73f),
                new Vector2(37.72f, 45.90f), new Vector2(38.03f, 47.67f));
            scene.StoneRim("Main gate stair east lower stone rim", new Vector2(43.05f, 43.49f), new Vector2(42.81f, 44.56f),
                new Vector2(42.43f, 45.48f));
            scene.StoneRim("Main gate stair east upper stone rim", new Vector2(42.45f, 46.68f), new Vector2(42.03f, 47.67f));
        }
    }
}

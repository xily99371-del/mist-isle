using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseEffects
    {
        internal static void BuildThreshold(DesignPackLighthouseScene scene, Transform sealedPath,
            Transform revealedPath)
        {
            var opening = DesignPackLighthouseGeometry.FinalOpening;
            var vapor = new DesignPackSurfaceMesh();
            vapor.Rect(new Rect(opening.xMin - .18f, opening.yMin - .43f, opening.width + .36f, 2.88f),
                new Color(.53f, .39f, .78f, .92f));
            scene.Draw(sealedPath, "Salt mist caught in the fourth seal", vapor, 17, -5640);
            DesignPackLighthouseScene.PointLight(sealedPath, "Violet reflection across the blocked stair",
                opening.center, new Color(.60f, .46f, .96f), 4.65f, .38f);

            foreach (float x in new[] { 37.45f, 42.55f })
            {
                // Both lamps stand on the upper landing, behind the front coping.
                var foot = new Vector2(x, 59.28f);
                scene.SpriteProp("Threshold stair lantern", "MapDesignAdditions/ForestSouthLanternPierV1", foot, 1.62f);
                scene.Foundation("Threshold lantern base", foot + Vector2.up * .11f, new Vector2(.50f, .23f));
                DesignPackLighthouseScene.PointLight(revealedPath, "Lantern reveals the summit steps",
                    foot + Vector2.up * 1.18f, new Color(1f, .78f, .45f), 3.65f, .58f);
            }
        }

        internal static void BuildBeaconSpill(DesignPackLighthouseScene scene, Transform restored)
        {
            var spill = new DesignPackSurfaceMesh();
            spill.Disc(new Vector2(40f, 60.87f), new Vector2(7.12f, 2.92f), new Color(1f, .81f, .46f, .34f));
            scene.Draw(restored, "Beacon warmth falling into the compass inlay", spill, 13, -30898);
            DesignPackLighthouseScene.PointLight(restored, "Warm limestone at the tower entrance",
                new Vector2(40f, 62.52f), new Color(1f, .79f, .48f), 6.8f, .58f);
        }
    }
}

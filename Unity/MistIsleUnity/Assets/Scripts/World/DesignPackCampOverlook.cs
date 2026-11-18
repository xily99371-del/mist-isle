using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The elevated, fenced lawn west of the hut in the M00 blueprint.</summary>
    internal static class DesignPackCampOverlook
    {
        private static readonly Rect Site = new Rect(10.2f, 31.05f, 11.8f, 11.1f);
        // Trimmed bounds of CampNorthwestLookoutV1-source.png. Collision vertices below are in source pixels.
        private static readonly RectInt ArtCrop = new RectInt(54, 121, 1211, 947);

        internal static void Attach(Transform map, Material material)
        {
            var overlook = new GameObject("Northwest lookout terrace").transform;
            overlook.SetParent(map, false);
            DesignPackWorldBuilder.PlaceArt(overlook, "M00_WEST_LOOKOUT_Art", "MapDesignAdditions/CampNorthwestLookoutV1", Site, material, -29925);
            Cliff(overlook, "Foundation-West lookout rock face", new[] {
                new Vector2(66, 881), new Vector2(132, 653), new Vector2(213, 420),
                new Vector2(253, 388), new Vector2(297, 507), new Vector2(448, 582),
                new Vector2(643, 604), new Vector2(816, 577), new Vector2(847, 665),
                new Vector2(925, 808), new Vector2(1016, 954), new Vector2(1029, 1035),
                new Vector2(882, 1022), new Vector2(647, 1006), new Vector2(414, 993),
                new Vector2(224, 956), new Vector2(98, 935)
            });
            Cliff(overlook, "Foundation-East lookout rock face", new[] {
                new Vector2(950, 547), new Vector2(1030, 456), new Vector2(1120, 532),
                new Vector2(1222, 719), new Vector2(1252, 878), new Vector2(1197, 942),
                new Vector2(1183, 992), new Vector2(1106, 948), new Vector2(1044, 812), new Vector2(979, 670)
            });
            var backRail = new[] {
                new Vector2(253, 388), new Vector2(355, 280), new Vector2(478, 247),
                new Vector2(687, 217), new Vector2(837, 266), new Vector2(961, 333), new Vector2(1030, 456)
            };
            for (int i = 1; i < backRail.Length; i++)
            {
                Vector2 from = Project(backRail[i - 1]);
                Vector2 to = Project(backRail[i]);
                Vector2 edge = to - from;
                var rail = DesignPackWorldBuilder.Box(overlook, "Lookout back rail", (from + to) * .5f,
                    new Vector2(edge.magnitude + .15f, .19f));
                rail.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
            }

            Plant(overlook, material, "ForestShrub", new Vector2(11.4f, 32.35f), 1.65f);
            Plant(overlook, material, "ForestGlowFlowers", new Vector2(12.2f, 31.95f), .73f);
            Plant(overlook, material, "ForestShrub", new Vector2(16.7f, 31.29f), 1.32f);
            Plant(overlook, material, "ForestGlowFlowers", new Vector2(17.7f, 31.05f), .76f);
            Plant(overlook, material, "ForestGlowFlowers", new Vector2(21.6f, 32.23f), .63f);
        }

        private static Vector2 Project(Vector2 sourcePixel) => new Vector2(
            Site.xMin + (sourcePixel.x - ArtCrop.xMin) * Site.width / ArtCrop.width,
            Site.yMin + (ArtCrop.yMax - sourcePixel.y) * Site.height / ArtCrop.height);

        private static void Cliff(Transform parent, string name, Vector2[] sourcePath)
        {
            var host = new GameObject(name, typeof(PolygonCollider2D));
            host.transform.SetParent(parent, false);
            for (int i = 0; i < sourcePath.Length; i++) sourcePath[i] = Project(sourcePath[i]);
            host.GetComponent<PolygonCollider2D>().points = sourcePath;
        }

        private static void Plant(Transform parent, Material material, string key, Vector2 foot, float height)
        {
            var sprite = Resources.Load<Sprite>("Art/MapDesignAdditions/" + key);
            DesignPackWorldBuilder.Prop(parent, "Lookout cliffside " + key, sprite, foot, height, material);
        }
    }
}

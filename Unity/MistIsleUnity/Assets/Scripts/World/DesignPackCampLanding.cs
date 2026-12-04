using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Timber landing and tidal shelves around the surveyed M00 spawn.</summary>
    internal sealed class DesignPackCampLanding : MonoBehaviour
    {
        private const string Art = "MapDesignAdditions/";
        private const int DeckOrder = -31500;
        internal static readonly Rect Pier = new Rect(8, 4, 7, 3);
        internal static readonly Rect Finger = new Rect(12, 3, 3, 1);
        internal static readonly Rect Neck = new Rect(9, 7, 3, 2);
        internal static readonly Rect Ramp = new Rect(10, 9, 4, 2);

        internal static class Deck
        {
            internal static bool Contains(Vector2 point)
                => Pier.Contains(point) || Finger.Contains(point) || Neck.Contains(point) || Ramp.Contains(point);
        }

        internal static float WaterDepth(Vector2 point) => ShoreHeight(point.x) - point.y;
        internal static bool IsWater(Vector2 point) => WaterDepth(point) > 0f;

        internal static bool IsWadingCell(Vector2 center)
        {
            bool westernShelf = center.x > 15f && center.x < 21f;
            bool shellShelves = center.x > 50f && center.x < 59f && (center.x < 54f || center.x > 56f);
            float depth = WaterDepth(center);
            return (westernShelf || shellShelves) && !Deck.Contains(center) && depth > 0f && depth <= 1.25f;
        }

        private static float ShoreHeight(float x)
        {
            float shelf = 8f + Mathf.Sin(x * .12f) * 1.6f;
            // Sandy pockets recessed into the stone bank. The shell POI stays on the dry shelf at (55,7).
            shelf += Mathf.Max(0f, 1f - Mathf.Abs(x - 18.5f) / 5f) * 1.65f;
            return Mathf.Lerp(shelf, 5.75f, Mathf.SmoothStep(0f, 1f, (x - 48f) / 6f));
        }

        private Sprite rampPile;
        private Transform skiff;
        private Vector3 mooredPosition;

        internal static void Attach(Transform parent, Material material)
        {
            var dock = new GameObject("South landing and tidal berth").AddComponent<DesignPackCampLanding>();
            dock.transform.SetParent(parent, false);
            dock.Build(material);
        }

        private void Build(Material material)
        {
            BuildBerth(material);
            DesignPackWorldBuilder.PlaceArt(transform, "M00_SPAWN_DOCK_Art", Art + "CampWharfJoinV1",
                new Rect(8.98f, 6.93f, 5.38f, 4.31f), material, -31487);
            DesignPackWorldBuilder.Edge(transform, "West narrow wharf rail",
                new Vector2(9.06f, 7.1f), new Vector2(9.14f, 8.88f));
            DesignPackWorldBuilder.Edge(transform, "East narrow wharf rail",
                new Vector2(11.94f, 7.1f), new Vector2(11.82f, 8.86f));
            DesignPackWorldBuilder.Edge(transform, "West upper landing rail",
                new Vector2(9.42f, 9.1f), new Vector2(9.68f, 10.75f));
            DesignPackWorldBuilder.Edge(transform, "East upper landing rail",
                new Vector2(14.13f, 9.08f), new Vector2(14.03f, 10.75f));

            var originalDock = Resources.Load<Sprite>("Art/MapDesignAdditions/Dock");
            Rect source = originalDock.rect;
            // The lower deck has its own beams. The original pile supports the overhanging shore ramp.
            rampPile = Sprite.Create(originalDock.texture, new Rect(source.x + 86, source.y + 2, 18, 80),
                new Vector2(.5f, 0f), originalDock.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            foreach (var foot in new[] { new Vector2(10.12f, 8.02f), new Vector2(13.99f, 8.51f) })
            {
                var support = DesignPackWorldBuilder.Prop(transform, "Timber pile beneath the shore ramp", rampPile, foot, 1.46f, material);
                support.GetComponent<SpriteRenderer>().sortingOrder = DeckOrder - 4;
            }

            var rail = new Vector2(13.45f, 6.82f);
            DesignPackWorldBuilder.PlaceArt(transform, "Eastern berth rail", "Environment/FenceTimber",
                new Rect(12.29f, rail.y, 2.32f, .57f), material, WorldOrder(rail.y));
            DesignPackWorldBuilder.Box(transform, "Berth rail contact", rail + Vector2.up * .12f, new Vector2(2.3f, .18f));

            Place("Lantern at the shore end of the dock", "Lantern", new Vector2(13.28f, 11.31f), 1.28f, material);
            Place("Harbour berth sign", "Signpost", new Vector2(16.24f, 11.44f), 1.15f, material);
            var barrel = new Vector2(15.03f, 11.08f);
            Place("Landing freight barrel", "Barrel", barrel, .82f, material);
            DesignPackWorldBuilder.Box(transform, "Foundation-Landing freight barrel", barrel + Vector2.up * .18f,
                new Vector2(.46f, .35f));
        }

        private void BuildBerth(Material material)
        {
            // Fit both sides of the same deck texture to the inside corner of the collision footprint.
            DesignPackWorldBuilder.PlaceArt(transform, "Western landing deck and front beam", Art + "CampArrivalDeckWestV1",
                new Rect(7.96f, 2.64f, 4.07f, 4.42f), material, DeckOrder);
            DesignPackWorldBuilder.PlaceArt(transform, "Eastern landing deck with the continuous finger pier", Art + "CampArrivalDeckEastV1",
                new Rect(11.99f, 1.94f, 3.06f, 5.12f), material, DeckOrder + 1);

            var boat = DesignPackWorldBuilder.PlaceArt(transform, "Arrival skiff", Art + "CampArrivalSkiffV1",
                new Rect(12.52f, 6.94f, 2.47f, 1.61f), material, DeckOrder - 1);
            boat.flipX = true;
            skiff = boat.transform;
            mooredPosition = skiff.localPosition;
            DesignPackWorldBuilder.PlaceArt(transform, "Tether from the berth cleat to the skiff", Art + "CampArrivalMooringV1",
                new Rect(13.67f, 6.82f, 1.18f, .76f), material, WorldOrder(6.81f));

            AddWash("Water at the moored hull", new Vector2(13.58f, 7.15f), 2.34f, .29f, .43f);
            AddWash("Water at the west deck pile", new Vector2(8.25f, 3.17f), .70f, .20f, .53f);
            AddWash("Water at the middle deck pile", new Vector2(10.08f, 3.14f), .64f, .18f, .47f);
            AddWash("Water at the inner finger pile", new Vector2(12.19f, 2.04f), .66f, .19f, .49f);
            AddWash("Water at the outer finger pile", new Vector2(14.80f, 2.05f), .72f, .21f, .54f);

            void AddWash(string label, Vector2 point, float width, float height, float alpha)
            {
                var wash = DesignPackWorldBuilder.PlaceArt(transform, label, Art + "LighthouseBreakerFoamV1",
                    new Rect(point.x - width * .5f, point.y - height * .5f, width, height), material, DeckOrder - 3);
                wash.color = new Color(.72f, .90f, 1f, alpha);
            }
        }

        private int WorldOrder(float localY) => Mathf.RoundToInt(-(transform.position.y + localY) * 100f);

        private SpriteRenderer Place(string name, string key, Vector2 foot, float height, Material material)
        {
            var sprite = Resources.Load<Sprite>("Art/Environment/" + key);
            return DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, material).GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (skiff != null) skiff.localPosition = mooredPosition + Vector3.up * (Mathf.Sin(Time.time * 1.64f) * .04f);
        }

        private void OnDestroy()
        {
            if (rampPile == null) return;
            if (Application.isPlaying) Destroy(rampPile);
            else DestroyImmediate(rampPile);
        }
    }
}

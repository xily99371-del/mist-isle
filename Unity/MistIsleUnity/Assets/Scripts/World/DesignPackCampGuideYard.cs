using UnityEngine;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    internal sealed class DesignPackCampGuideYard : MonoBehaviour
    {
        private const string HostName = "Guide and storage shared courtyard";
        private const string AwningSprite = "MapDesignAdditions/GuideDryingAwningV1";
        private const int PavingOrder = -30928;
        private const float DryingFootY = 29.42f;
        private static readonly Rect AwningArea = new Rect(50.45f, DryingFootY, 4.45f, 4.45f * 228f / 384f);

        internal static void Attach(Transform camp, Material spriteLit)
        {
            if (camp.Find(HostName) != null) return;
            var yard = new GameObject(HostName).AddComponent<DesignPackCampGuideYard>();
            yard.transform.SetParent(camp, false);
            yard.BuildYardPaving(spriteLit);
            yard.BuildDryingAwning(camp.Find("Collision"), spriteLit);
        }

        private void BuildYardPaving(Material spriteLit)
        {
            DesignPackWorldBuilder.PlaceArt(transform, "Worn courtyard stones leading to the storage shed",
                "MapDesignAdditions/GuideYardWornPavingV1", new Rect(40.7f, 27.2f, 15.15f, 8.20f), spriteLit, PavingOrder);
            DesignPackWorldBuilder.PlaceArt(transform, "Forage verge around the coastal growing beds",
                "MapDesignAdditions/GuideYardForageVergeV1", new Rect(35.84f, 19.31f, 10.23f, 2.60f), spriteLit, PavingOrder);
        }

        private void BuildDryingAwning(Transform collision, Material spriteLit)
        {
            DesignPackWorldBuilder.PlaceArt(transform, "East drying awning and preparation bench", AwningSprite,
                AwningArea, spriteLit, Mathf.RoundToInt(-DryingFootY * 100f));
            var postSize = new Vector2(.34f, .30f);
            foreach (var (name, position) in new[] { ("west", .06f), ("middle", .50f), ("east", .94f) })
                DesignPackWorldBuilder.Box(collision, "Guide drying awning " + name + " foot",
                    new Vector2(AwningArea.xMin + AwningArea.width * position, DryingFootY + .15f), postSize);
            // The front board and the rack share the same compact footprint. The roof has no collider.
            DesignPackWorldBuilder.Box(collision, "Guide drying cabinet footprint",
                new Vector2(AwningArea.center.x, DryingFootY + .42f), new Vector2(3.75f, .42f));
        }

    }
}

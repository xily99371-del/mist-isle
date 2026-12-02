using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const string ConduitArt = "MapDesignAdditions/";
        private const float ConduitWakeDuration = 2.35f;
        private static readonly Vector2 ConduitReceiver = new Vector2(91f, 34f);
        private static readonly Vector2 ArchiveSocket = new Vector2(87.15f, 34.42f);
        private static readonly Vector2 TideSocket = new Vector2(94.85f, 34.42f);
        private static readonly Vector2 LowerGalleryRelay = new Vector2(98.19f, 35.52f);
        private static readonly Vector2 ArcadeRelay = new Vector2(102.70f, 39.24f);
        private static readonly Vector2 UpperGalleryRelay = new Vector2(94.04f, 44.05f);
        private static readonly Color ConduitStone = new Color(.83f, .80f, .96f);
        private static readonly Color ConduitViolet = new Color(.74f, .57f, 1f);
        private static readonly Color ConduitInlayStone = new Color(.69f, .65f, .79f);
        private static readonly Color ConduitFastener = new Color(.97f, .91f, .80f);
        private static readonly Vector2[] ArchiveTrialPath = {
            ArchiveSocket, new Vector2(87.72f, 35.09f), new Vector2(88.92f, 35.44f), new Vector2(89.24f, 36.35f)
        };
        private static readonly Vector2[] TideTrialPath = {
            TideSocket, new Vector2(95.62f, 34.24f), new Vector2(96.86f, 33.92f), new Vector2(98.48f, 33.65f)
        };
        private static readonly Vector2[] GalleryInlay = BuildGalleryInlay();

        private GameObject conduitReceiverGlow;
        private GameObject conduitGalleryGlow;
        private GameObject conduitBridgeGlow;
        private Light2D conduitPulse;
        private SpriteRenderer archiveFacade;
        private Vector2[] conduitPulsePath;
        private float conduitPulseStarted;
        private float conduitPulseDuration;
        private float conduitPulseLength;
        private bool conduitWaking;

        private static Vector2[] BuildGalleryInlay()
        {
            var west = DesignPackRuinsGeometry.ArchiveEastRelayWestCheek;
            var route = DesignPackRuinsGeometry.ConduitRoute;
            Vector2 coping = Vector2.right * .12f;
            return new[] {
                ConduitReceiver, new Vector2(96.70f, 34.74f), LowerGalleryRelay + new Vector2(-.05f, -.09f),
                west[0] + coping, west[1] + coping, west[2] + coping, west[3] + coping,
                new Vector2(99.75f, 38.44f), new Vector2(101.45f, 38.61f),
                ArcadeRelay + new Vector2(-.14f, -.11f), route[2], route[3], UpperGalleryRelay, route[4], route[5]
            };
        }

        private void BuildCrystalConduitMasonry()
        {
            var masonry = Child(transform, "Archive conduit forecourt and east gallery");
            poweredBridge = Child(transform, "Powered crystal bridge").gameObject;
            var forecourtGlow = Child(masonry, "Powered conduit receiver");
            var galleryGlow = Child(masonry, "Powered east gallery relays");
            var bridgeGlow = Child(poweredBridge.transform, "Powered bridge landing relays");
            conduitReceiverGlow = forecourtGlow.gameObject;
            conduitGalleryGlow = galleryGlow.gameObject;
            conduitBridgeGlow = bridgeGlow.gameObject;

            BuildConduitReceiver(masonry, forecourtGlow);
            BuildConduitGallery(masonry, galleryGlow);
            BuildSupportedConduitSpan(masonry, bridgeGlow);
            conduitPulse = Light(masonry, "Moving crystal surge", ConduitReceiver, ConduitViolet, 3.25f, .0f);
            SetConduitPowered(false);
        }

        private void BuildConduitReceiver(Transform masonry, Transform glow)
        {
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(ConduitReceiver + new Vector2(.13f, -.34f), new Vector2(4.44f, 1.24f), new Color(.27f, .25f, .35f, .22f));
            shade.Disc(ConduitReceiver + new Vector2(.23f, -.22f), new Vector2(2.88f, .88f), new Color(.18f, .14f, .26f, .66f));
            shade.Disc(ArchiveSocket + new Vector2(.22f, -.19f), new Vector2(.95f, .39f), new Color(.18f, .15f, .25f, .47f));
            shade.Disc(TideSocket + new Vector2(.22f, -.19f), new Vector2(.95f, .39f), new Color(.18f, .15f, .25f, .47f));
            Render(masonry, "Contact shade under the receiver and trial sockets", shade, contactShade, CourtOrder - 3);

            PlaceConduitArt(masonry, "Dressed stone conduit receiver", "CrystalConduitReceiverV1",
                new Rect(88.65f, 33.52f, 4.70f, 3.00f), ConduitReceiver.y, Color.white);
            Foundation("Conduit receiver masonry", ConduitReceiver + new Vector2(0, .16f), new Vector2(1.92f, .53f));
            BuildConduitSocket(masonry, "West archive diversion socket", ArchiveSocket, new Color(.85f, .78f, .96f));
            BuildConduitSocket(masonry, "East tide gauge diversion socket", TideSocket, new Color(.76f, .86f, .96f));

            var channels = new DesignPackSurfaceMesh();
            var fittings = new DesignPackSurfaceMesh();
            AddConduitChannel(channels, ArchiveTrialPath, ArchiveTrialPath.Length - 1, .070f, ConduitInlayStone);
            AddConduitChannel(channels, TideTrialPath, TideTrialPath.Length - 1, .070f, ConduitInlayStone);
            AddConduitFittings(fittings, ArchiveTrialPath, ArchiveTrialPath.Length - 1);
            AddConduitFittings(fittings, TideTrialPath, TideTrialPath.Length - 1);
            Render(masonry, "Two recessed trial channels set into the terrace", channels, 2, CourtOrder - 2);
            Render(masonry, "Weathered stone and brass inserts along the trial joints", fittings, 2, CourtOrder - 1);
            Light(glow, "Central prism casts lilac light across the conduit flags", ConduitReceiver + new Vector2(0, 1.27f),
                ConduitViolet, 4.52f, .64f);
        }

        private void BuildConduitSocket(Transform masonry, string name, Vector2 foot, Color tint)
        {
            PlaceConduitArt(masonry, name + " stone plinth", "TidewindCacheTerraceV1",
                new Rect(foot.x - .78f, foot.y - .26f, 1.56f, .75f), foot.y + .08f, tint);
            PlaceConduitArt(masonry, name, "FerryMooringPierV1",
                new Rect(foot.x - .40f, foot.y + .04f, .80f, 1.88f), foot.y, tint);
            Foundation(name, foot + Vector2.up * .20f, new Vector2(.73f, .38f));
        }

        private void BuildConduitGallery(Transform masonry, Transform glow)
        {
            var route = GalleryInlay;
            var retainingStone = new DesignPackSurfaceMesh();
            var coping = new DesignPackSurfaceMesh();
            BuildArchiveRetainingWing(new Vector2(98.55f, 42.87f), new Vector2(100.85f, 42.48f),
                new Vector2(102.43f, 41.65f), retainingStone, coping);
            Render(masonry, "Terraced archive retaining stone beside the crystal route", retainingStone, 6, CourtOrder - 6);
            Render(masonry, "Ashlar caps on the archive relay terraces", coping, 2, CourtOrder - 5);

            var channels = new DesignPackSurfaceMesh();
            AddConduitChannel(channels, route, route.Length - 2, .086f, ConduitInlayStone);
            Render(masonry, "Dark inset silver channel around the east archive gallery", channels, 2, CourtOrder - 1);
            var fittings = new DesignPackSurfaceMesh();
            AddConduitFittings(fittings, route, route.Length - 2);
            Render(masonry, "Small stone and brass spacers sunk into the gallery joint", fittings, 2, CourtOrder);
            var activeChannel = new DesignPackSurfaceMesh();
            AddConduitChannel(activeChannel, route, route.Length - 2, .042f, new Color(.79f, .64f, .98f, .79f));
            var luminescence = new Material(surfaces[2]) { name = "Lit crystal conduit grooves" };
            luminescence.SetFloat("_Mode", 7);
            owned.Add(luminescence);
            Render(glow, "Lit inlay around the archive's east ground", activeChannel, luminescence, CourtOrder + 1);

            BuildGalleryRelay(masonry, glow, "Lower east terrace relay", LowerGalleryRelay, 1.0f,
                stairBearing: new Rect(96.99f, 35.03f, 2.28f, 1.21f));
            BuildGalleryRelay(masonry, glow, "East arcade wall relay", ArcadeRelay, .89f, true);
            BuildGalleryRelay(masonry, glow, "Upper relay in the north landing", UpperGalleryRelay, .82f);
        }

        private void BuildGalleryRelay(Transform masonry, Transform glow, string name, Vector2 foot, float scale,
            bool mirrored = false, Rect? stairBearing = null)
        {
            if (stairBearing is Rect bearing)
            {
                PlaceConduitArt(masonry, name + " masonry joined to the stair cheek", "TidewindCacheTerraceV1",
                    bearing, ConduitStone, CourtOrder - 3);
            }
            else
            {
                var shade = new DesignPackSurfaceMesh();
                shade.Disc(foot + new Vector2(.10f, -.12f), new Vector2(.95f, .50f) * scale, new Color(.15f, .13f, .24f, .55f));
                Render(masonry, name + " contact shade", shade, contactShade, CourtOrder - 3);
                PlaceConduitArt(masonry, name + " footing", "TidewindCacheTerraceV1",
                    new Rect(foot.x - .93f * scale, foot.y - .28f * scale, 1.86f * scale, .77f * scale), foot.y + .11f, ConduitStone);
            }
            var fixture = PlaceConduitArt(masonry, name, "WayfinderMonumentV1",
                new Rect(foot.x - .44f * scale, foot.y + .02f, .88f * scale, 1.92f * scale), foot.y, ConduitStone);
            fixture.flipX = mirrored;
            Light(glow, name + " purple reflection", foot + Vector2.up * (1.19f * scale), ConduitViolet, 3.06f, .47f);
        }

        private void BuildSupportedConduitSpan(Transform masonry, Transform glow)
        {
            var span = DesignPackRuinsGeometry.CrystalSpan;
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(span.center.x + .08f, span.yMin - .02f), new Vector2(2.18f, .38f),
                new Color(.08f, .10f, .22f, .36f));
            shade.Disc(new Vector2(91.13f, 51.91f), new Vector2(2.54f, .61f), new Color(.08f, .10f, .22f, .48f));
            Render(masonry, "Permanent bridge abutment shadows over the canal", shade, contactShade, CourtOrder);

            // The permanent stone landing includes the south steps. The powered span seats over its north lip.
            var southLanding = new Rect(span.center.x - 3.16f, span.yMin - 2.52f, 6.32f, 2.51f);
            PlaceConduitArt(masonry, "Recessed stone steps and south landing of the crystal bridge", "WayfinderPlinthV1",
                southLanding, new Color(.94f, .91f, .99f), CourtOrder - 2);
            PlaceConduitArt(poweredBridge.transform, "Supported raised crystal causeway", "CrystalConduitBridgeV1",
                new Rect(span.xMin - .07f, span.yMin - .22f, span.width + .14f, span.height + .49f), Color.white, CourtOrder + 3);
            Light(glow, "South bridge bearings lit by the routed crystal surge", new Vector2(91f, 45.64f), ConduitViolet, 3.95f, .47f);
            Light(glow, "North bridge bearings lit by the routed crystal surge", new Vector2(91f, 51.68f), ConduitViolet, 3.17f, .43f);
        }

        private SpriteRenderer PlaceConduitArt(Transform parent, string name, string asset, Rect rect, float footY, Color tint)
            => PlaceConduitArt(parent, name, asset, rect, tint, Mathf.RoundToInt(-(parent.position.y + footY) * 100f));

        private SpriteRenderer PlaceConduitArt(Transform parent, string name, string asset, Rect rect, Color tint, int order)
        {
            var renderer = DesignPackWorldBuilder.PlaceArt(parent, name, ConduitArt + asset, rect, spriteLit, order);
            renderer.color = tint;
            return renderer;
        }

        private static void AddConduitChannel(DesignPackSurfaceMesh mesh, Vector2[] path, int end, float width, Color tint)
        {
            for (int i = 0; i < end; i++)
            {
                Vector2 direction = (path[i + 1] - path[i]).normalized;
                Vector2 perpendicular = Vector2.Perpendicular(direction) * width * .5f;
                // The slight overlap keeps the masonry groove closed at its corners.
                Vector2 seam = direction * width * .25f;
                mesh.Quad(path[i] - perpendicular - seam, path[i + 1] - perpendicular + seam,
                    path[i + 1] + perpendicular + seam, path[i] + perpendicular - seam, tint);
            }
        }

        private static void AddConduitFittings(DesignPackSurfaceMesh mesh, Vector2[] path, int end)
        {
            for (int i = 0; i < end; i++)
            {
                Vector2 leg = path[i + 1] - path[i];
                Vector2 direction = leg.normalized;
                Vector2 lip = Vector2.Perpendicular(direction) * .058f;
                int count = Mathf.Max(1, Mathf.RoundToInt(leg.magnitude / 1.35f));
                for (int joint = 0; joint < count; joint++)
                {
                    Vector2 midpoint = path[i] + leg * ((joint + .52f) / count);
                    Vector2 contact = direction * ((joint + i) % 2 == 0 ? .077f : .12f);
                    mesh.Quad(midpoint - contact, midpoint + contact, midpoint + contact + lip, midpoint - contact + lip, ConduitFastener);
                }
            }
        }

        internal void SetConduitPowered(bool powered)
        {
            poweredBridge.SetActive(powered);
            conduitReceiverGlow.SetActive(powered);
            conduitGalleryGlow.SetActive(powered);
            conduitBridgeGlow.SetActive(powered);
            conduitWaking = false;
            conduitPulsePath = null;
            conduitPulse.gameObject.SetActive(false);
        }

        internal void PreviewConduitRoute(bool archiveBranch)
        {
            if (poweredBridge.activeSelf) return;
            Color color = archiveBranch ? new Color(.82f, .68f, 1f) : new Color(.57f, .84f, 1f);
            BeginConduitPulse(archiveBranch ? ArchiveTrialPath : TideTrialPath, color, 1.45f);
        }

        internal void PlayConduitWake()
        {
            if (!poweredBridge.activeSelf) return;
            conduitGalleryGlow.SetActive(false);
            conduitBridgeGlow.SetActive(false);
            conduitWaking = true;
            BeginConduitPulse(GalleryInlay, ConduitViolet, ConduitWakeDuration);
        }

        private void BeginConduitPulse(Vector2[] path, Color color, float duration)
        {
            conduitPulsePath = path;
            conduitPulseDuration = duration;
            conduitPulseStarted = Time.unscaledTime;
            conduitPulseLength = 0f;
            for (int i = 1; i < path.Length; i++)
                conduitPulseLength += Vector2.Distance(path[i - 1], path[i]);
            conduitPulse.color = color;
            conduitPulse.gameObject.SetActive(true);
            UpdateConduitPresentation();
        }

        private void UpdateConduitPresentation()
        {
            if (conduitPulsePath == null) return;
            float progress = Mathf.Clamp01((Time.unscaledTime - conduitPulseStarted) / conduitPulseDuration);
            if (conduitWaking)
            {
                if (progress >= .30f && !conduitGalleryGlow.activeSelf) conduitGalleryGlow.SetActive(true);
                if (progress >= .78f && !conduitBridgeGlow.activeSelf) conduitBridgeGlow.SetActive(true);
            }
            conduitPulse.transform.localPosition = ConduitPulsePosition(conduitPulseLength * progress);
            conduitPulse.intensity = Mathf.Sin(progress * Mathf.PI) * (conduitWaking ? .92f : .72f);
            if (progress < 1f) return;

            conduitPulse.gameObject.SetActive(false);
            conduitPulsePath = null;
            conduitWaking = false;
        }

        private Vector2 ConduitPulsePosition(float distance)
        {
            for (int index = 1; index < conduitPulsePath.Length; index++)
            {
                Vector2 start = conduitPulsePath[index - 1];
                Vector2 end = conduitPulsePath[index];
                float leg = Vector2.Distance(start, end);
                if (distance <= leg) return Vector2.Lerp(start, end, distance / leg);
                distance -= leg;
            }
            return conduitPulsePath[conduitPulsePath.Length - 1];
        }

        private void UpdateArchiveOcclusion(Vector2 foot)
        {
            if (archiveFacade == null) return;
            var bounds = archiveFacade.bounds;
            bool behind = foot.y > bounds.min.y + 1.1f && foot.y < bounds.max.y + .12f
                && foot.x > bounds.min.x && foot.x < bounds.max.x;
            var tint = archiveFacade.color;
            float target = behind ? .29f : 1f;
            if (Mathf.Approximately(tint.a, target)) return;
            tint.a = Mathf.MoveTowards(tint.a, target, Time.unscaledDeltaTime * 5.5f);
            archiveFacade.color = tint;
        }
    }
}

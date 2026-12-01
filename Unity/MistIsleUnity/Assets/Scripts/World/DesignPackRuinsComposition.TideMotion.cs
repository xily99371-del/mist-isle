using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const float DrainDuration = 1.05f;
        private const float RoutePreviewDuration = 1.4f;
        private Transform sluiceDrain;
        private Light2D sluiceProbe;
        private float drainStarted;
        private float routePreviewStarted;
        private bool previewWest;
        private Transform tideTraveler;
        private Transform tideGuardian;
        private SpriteRenderer tideGuardianSprite;
        private Func<bool> isExploringTideCourt;
        private float tideGuardianAlpha;
        private bool inShallows;
        private Vector2 lastWaterStep;
        private Vector4 latestRipple;

        internal void WatchTideShallows(Transform traveler, Transform guardian, Func<bool> isExploring)
        {
            tideTraveler = traveler;
            tideGuardian = guardian;
            tideGuardianSprite = guardian != null ? guardian.GetComponentInChildren<SpriteRenderer>() : null;
            isExploringTideCourt = isExploring;
            if (tideGuardianSprite != null) tideGuardianAlpha = tideGuardianSprite.color.a;
        }

        private void BuildPaintedSluiceSpills()
        {
            var paintedWater = new Material(surfaces[4]) { name = "Painted sluice flow" };
            paintedWater.SetFloat("_Mode", 16f);
            paintedWater.SetTexture("_Stone", Resources.Load<Sprite>("Art/MapDesignAdditions/TidewindHeadwaterFallV1").texture);
            owned.Add(paintedWater);

            var mouths = new DesignPackSurfaceMesh();
            var depth = new Color(.24f, .32f, .45f);
            foreach (float x in new[] { 34.34f, 38f, 41.65f })
                mouths.Rect(new Rect(x - 1.38f, 54.67f, 2.76f, 4.41f), depth);
            Render(transform, "Dark water chambers recessed inside the stone arches", mouths, 2, CourtOrder + 1);

            var curtains = new DesignPackSurfaceMesh();
            AddSluiceSpill(curtains, new Vector2(34.34f, 58.69f), new Vector2(35.03f, 52.11f), 2.65f, 2.73f, new Color(.83f, .96f, 1f));
            AddSluiceSpill(curtains, new Vector2(38f, 58.77f), new Vector2(38.09f, 51.87f), 2.81f, 3.12f, Color.white);
            AddSluiceSpill(curtains, new Vector2(41.65f, 58.59f), new Vector2(40.9f, 52.05f), 2.58f, 2.52f, new Color(.85f, .94f, 1f));
            Render(highWater.transform, "Three streams fed through the sluice arches", curtains, paintedWater, CourtOrder + 2);

            var foam = new DesignPackSurfaceMesh();
            var spray = new Color(.61f, .88f, .95f, .48f);
            foam.Disc(new Vector2(35.01f, 52.25f), new Vector2(1.34f, .50f), spray);
            foam.Disc(new Vector2(38.09f, 52.08f), new Vector2(1.61f, .69f), spray);
            foam.Disc(new Vector2(40.83f, 52.20f), new Vector2(1.38f, .54f), spray);
            Render(highWater.transform, "Spill foam meets the basin below the weir", foam, contactShade, CourtOrder + 1);

            var runoff = new DesignPackSurfaceMesh();
            var seep = new Color(.72f, .90f, .96f, .72f);
            AddSluiceSpill(runoff, new Vector2(34.52f, 55.8f), new Vector2(34.22f, 52.92f), .47f, .67f, seep);
            AddSluiceSpill(runoff, new Vector2(41.52f, 56.24f), new Vector2(41.72f, 53.08f), .51f, .66f, seep);
            Render(lowBed.transform, "Side drains keep running after the walkable bed is exposed", runoff, paintedWater, CourtOrder + 8);
        }

        private static void AddSluiceSpill(DesignPackSurfaceMesh mesh, Vector2 lip, Vector2 foot, float lipWidth, float footWidth, Color color)
        {
            var top = Vector2.right * (lipWidth * .5f);
            var bottom = Vector2.right * (footWidth * .5f);
            mesh.Quad(foot - bottom, foot + bottom, lip + top, lip - top, color);
        }

        private void BuildSluiceDrain()
        {
            sluiceDrain = Child(transform, "Moving waterline as the sluice drains");
            sluiceDrain.localPosition = new Vector3(38, 52.06f, 0);
            var sheet = new DesignPackSurfaceMesh();
            sheet.Rect(new Rect(-3.82f, 0, 7.64f, 3.99f), new Color(.80f, .93f, 1f, .94f));
            Render(sluiceDrain, "Receding water above the stone bed", sheet, 4, CourtOrder + 11);
            sluiceProbe = Light(transform, "Moving reflection from the temporary sluice test", new Vector2(38, 54f),
                new Color(.54f, .89f, 1f), 3.1f, .4f);
            sluiceProbe.gameObject.SetActive(false);
        }

        internal void PreviewSluiceRoute(bool west)
        {
            if (!highWater.activeSelf) return;
            previewWest = west;
            routePreviewStarted = Time.unscaledTime;
            sluiceProbe.color = west ? new Color(.49f, .85f, 1f) : new Color(.54f, .93f, .98f);
            sluiceProbe.gameObject.SetActive(true);
            UpdateSluicePreview();
        }

        internal void PlaySluiceDrain()
        {
            sluiceProbe.gameObject.SetActive(false);
            drainStarted = Time.unscaledTime;
            sluiceDrain.localScale = Vector3.one;
            sluiceDrain.gameObject.SetActive(true);
        }

        private void UpdateSluicePreview()
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - routePreviewStarted) / RoutePreviewDuration);
            if (progress >= 1f || !highWater.activeSelf)
            {
                sluiceProbe.gameObject.SetActive(false);
                return;
            }
            var from = previewWest ? new Vector2(35.18f, 54.34f) : new Vector2(40.55f, 54f);
            var to = previewWest ? new Vector2(32.55f, 52.75f) : new Vector2(43.1f, 55.42f);
            sluiceProbe.transform.localPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, progress));
            sluiceProbe.intensity = .12f + Mathf.Sin(progress * Mathf.PI) * .67f;
        }

        private void LateUpdate()
        {
            UpdateConduitPresentation();
            if (sluiceProbe.gameObject.activeSelf) UpdateSluicePreview();
            if (sluiceDrain.gameObject.activeSelf)
            {
                float transition = Mathf.Clamp01((Time.unscaledTime - drainStarted) / DrainDuration);
                sluiceDrain.localScale = new Vector3(1, 1 - Mathf.SmoothStep(0f, 1f, transition), 1);
                if (transition >= 1f) sluiceDrain.gameObject.SetActive(false);
            }

            UpdateTideGuardianOcclusion();
            if (tideTraveler == null) return;
            UpdateArchiveOcclusion(tideTraveler.position);
            Vector2 position = transform.InverseTransformPoint(tideTraveler.position);
            if (!DesignPackRuinsGeometry.TideShallows.Contains(position)) { inShallows = false; return; }
            if (inShallows && (position - lastWaterStep).sqrMagnitude < .18f) return;

            inShallows = true;
            lastWaterStep = position;
            surfaces[5].SetVector("_TideStepB", latestRipple);
            latestRipple = new Vector4(position.x, position.y + .09f, Time.time, .9f);
            surfaces[5].SetVector("_TideStepA", latestRipple);
        }

        private void UpdateTideGuardianOcclusion()
        {
            if (tideGuardianSprite == null) return;
            if (!TideRecovered || !isExploringTideCourt() || tideTraveler == null)
            {
                SetTideGuardianAlpha(tideGuardianAlpha);
                return;
            }

            Vector2 foot = tideTraveler.position;
            Bounds silhouette = tideGuardianSprite.bounds;
            bool behind = foot.y > tideGuardian.position.y + .18f && foot.y < silhouette.max.y
                && foot.x > silhouette.min.x - .25f && foot.x < silhouette.max.x + .25f;
            float target = behind ? tideGuardianAlpha * .30f : tideGuardianAlpha;
            SetTideGuardianAlpha(Mathf.MoveTowards(tideGuardianSprite.color.a, target, Time.unscaledDeltaTime * 6f));
        }

        private void SetTideGuardianAlpha(float alpha)
        {
            Color tint = tideGuardianSprite.color;
            if (tint.a == alpha) return;
            tint.a = alpha;
            tideGuardianSprite.color = tint;
        }

        private void OnDisable()
        {
            if (tideGuardianSprite != null) SetTideGuardianAlpha(tideGuardianAlpha);
        }
    }
}

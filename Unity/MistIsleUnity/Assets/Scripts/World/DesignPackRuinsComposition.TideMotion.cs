using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const float DrainDuration = 1.05f;
        private Transform sluiceDrain;
        private float drainStarted;
        private Transform tideTraveler;
        private bool inShallows;
        private Vector2 lastWaterStep;
        private Vector4 latestRipple;

        internal void WatchTideShallows(Transform traveler) => tideTraveler = traveler;

        private void BuildSluiceDrain()
        {
            sluiceDrain = Child(transform, "Moving waterline as the sluice drains");
            sluiceDrain.localPosition = new Vector3(38, 52.06f, 0);
            var sheet = new DesignPackSurfaceMesh();
            sheet.Rect(new Rect(-3.82f, 0, 7.64f, 3.99f), new Color(.80f, .93f, 1f, .94f));
            Render(sluiceDrain, "Receding water above the stone bed", sheet, 4, CourtOrder + 4);
        }

        internal void PlaySluiceDrain()
        {
            drainStarted = Time.unscaledTime;
            sluiceDrain.localScale = Vector3.one;
            sluiceDrain.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (sluiceDrain.gameObject.activeSelf)
            {
                float transition = Mathf.Clamp01((Time.unscaledTime - drainStarted) / DrainDuration);
                sluiceDrain.localScale = new Vector3(1, 1 - Mathf.SmoothStep(0f, 1f, transition), 1);
                if (transition >= 1f) sluiceDrain.gameObject.SetActive(false);
            }

            if (tideTraveler == null) return;
            Vector2 position = transform.InverseTransformPoint(tideTraveler.position);
            if (!DesignPackRuinsGeometry.TideShallows.Contains(position)) { inShallows = false; return; }
            if (inShallows && (position - lastWaterStep).sqrMagnitude < .18f) return;

            inShallows = true;
            lastWaterStep = position;
            surfaces[5].SetVector("_TideStepB", latestRipple);
            latestRipple = new Vector4(position.x, position.y + .09f, Time.time, .9f);
            surfaces[5].SetVector("_TideStepA", latestRipple);
        }
    }
}

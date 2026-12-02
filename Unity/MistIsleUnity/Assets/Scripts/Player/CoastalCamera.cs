using UnityEngine;

namespace MistIsle.Player
{
    public sealed class CoastalCamera : MonoBehaviour
    {
        private const float LandmarkLead = 1.45f;
        public Transform Target;
        public Rect Bounds;
        public Vector2? FocusPoint;
        public float? FocusSize;
        public bool RevealLighthouseSummit;
        public bool RevealRuinsGate;
        internal SpriteRenderer[] GuardianSubjects = System.Array.Empty<SpriteRenderer>();
        internal Vector2? WaypointLandmark;
        private float normalSize;
        private Bounds? challengeBounds;
        // Normalized camera viewport. The speaker portrait occupies the left and dialogue begins at GUI y=460/720.
        private static readonly Rect GuardianDialogueArea = Rect.MinMaxRect(.255f, .39f, .955f, .94f);
        private void Awake() => normalSize = GetComponent<Camera>().orthographicSize;

        internal void FrameGuardian(SpriteRenderer guardian, SpriteRenderer traveler)
        {
            var silhouette = guardian.bounds;
            if (traveler != null && silhouette.SqrDistance(traveler.bounds.center) <= 16f)
                silhouette.Encapsulate(traveler.bounds);
            challengeBounds = silhouette;
            Snap();
        }

        public void ClearFocus()
        {
            challengeBounds = null;
            if (!FocusPoint.HasValue && !FocusSize.HasValue) return;
            FocusPoint = null;
            FocusSize = null;
            GetComponent<Camera>().orthographicSize = normalSize;
        }
        public void Snap()
        {
            UpdateViewport();
            if (Target != null) transform.position = Desired();
        }
        private void UpdateViewport()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            const float canvasAspect = 1280f / 720f;
            float windowAspect = Screen.width / (float)Screen.height;
            Rect viewport;
            if (windowAspect > canvasAspect)
            {
                float width = canvasAspect / windowAspect;
                viewport = new Rect((1f - width) * .5f, 0f, width, 1f);
            }
            else
            {
                float height = windowAspect / canvasAspect;
                viewport = new Rect(0f, (1f - height) * .5f, 1f, height);
            }
            var camera = GetComponent<Camera>();
            if (camera.rect == viewport) return;
            camera.rect = viewport;
            camera.ResetAspect();
        }
        private Vector3 Desired()
        {
            var camera = GetComponent<Camera>();
            if (challengeBounds is Bounds encounter)
            {
                float aspect = Mathf.Max(.1f, camera.aspect);
                float halfHeight = Mathf.Max(normalSize, Mathf.Max(encounter.extents.y / GuardianDialogueArea.height,
                    encounter.extents.x / (GuardianDialogueArea.width * aspect)));
                Vector2 offset = GuardianDialogueArea.center - Vector2.one * .5f;
                FocusSize = halfHeight;
                FocusPoint = (Vector2)encounter.center - Vector2.Scale(offset, new Vector2(2f * halfHeight * aspect, 2f * halfHeight));
            }
            Vector2 center = FocusPoint ?? (Vector2)Target.position;
            bool playerFollow = !FocusPoint.HasValue && !FocusSize.HasValue;
            float localY = center.y - Bounds.yMin;
            float summit = RevealLighthouseSummit
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(52f, 61f, localY)) : 0f;
            float gate = RevealRuinsGate && playerFollow
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(69f, 76f, localY)) : 0f;
            if (playerFollow)
                center.y += LandmarkLead * Mathf.Max(Mathf.Max(summit, gate), NearbyLandmark(center));

            camera.orthographicSize = FocusSize ?? normalSize;
            float h = camera.orthographicSize;
            float w = h * camera.aspect;
            float x = Bounds.width > w * 2f ? Mathf.Clamp(center.x, Bounds.xMin + w, Bounds.xMax - w) : Bounds.center.x;
            // Tall scenery can extend above these northern map edges without changing the traveler's scale.
            float y = Bounds.height > h * 2f
                ? Mathf.Clamp(center.y, Bounds.yMin + h, Bounds.yMax + summit * 13.5f + gate * 6.2f - h)
                : Bounds.center.y;
            return new Vector3(x, y, -10f);
        }

        private float NearbyLandmark(Vector2 traveler)
        {
            float approach = WaypointLandmark is Vector2 waypoint
                ? Approach(Vector2.Distance(traveler, waypoint), 1.55f, 5.3f) : 0f;
            if (RevealRuinsGate)
            {
                Vector2 local = traveler - Bounds.min;
                var archiveDistance = new Vector2((local.x - 91f) / 8f, (local.y - 35.4f) / 5.1f);
                approach = Mathf.Max(approach, Approach(archiveDistance.magnitude, .38f, 1.04f));
            }

            foreach (var subject in GuardianSubjects)
            {
                if (subject == null || !subject.gameObject.activeInHierarchy) continue;
                var silhouette = subject.bounds;
                var feet = new Vector2(silhouette.center.x, silhouette.min.y);
                if (!Bounds.Contains(feet)) continue;
                approach = Mathf.Max(approach, Approach(Vector2.Distance(traveler, feet), 2.2f, 6f));
            }
            return approach;
        }

        private static float Approach(float distance, float near, float far)
            => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(near, far, distance));

        private void LateUpdate()
        {
            if (Target == null) return;
            UpdateViewport();
            Vector3 desired = Desired();
            transform.position = challengeBounds.HasValue ? desired : Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }
}

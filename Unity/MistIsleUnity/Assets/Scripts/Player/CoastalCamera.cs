using UnityEngine;

namespace MistIsle.Player
{
    public sealed class CoastalCamera : MonoBehaviour
    {
        public Transform Target;
        public Rect Bounds;
        public Vector2? FocusPoint;
        public float? FocusSize;
        public bool RevealLighthouseSummit;
        public bool RevealRuinsGate;
        internal SpriteRenderer[] GuardianSubjects = System.Array.Empty<SpriteRenderer>();
        private float normalSize;
        private void Awake() => normalSize = GetComponent<Camera>().orthographicSize;
        public void ClearFocus() { FocusPoint = null; FocusSize = null; }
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
            Vector2 p = FocusPoint ?? (Vector2)Target.position;
            float summit = RevealLighthouseSummit && !FocusPoint.HasValue
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(52f, 61f, p.y - Bounds.yMin)) : 0f;
            float size = FocusSize ?? (normalSize + summit * 2.4f);
            if (!FocusPoint.HasValue && !RevealLighthouseSummit) FrameGuardian(ref p, ref size);
            camera.orthographicSize = size;
            float h = camera.orthographicSize;
            float w = h * camera.aspect;
            float x = Bounds.width > w * 2f ? Mathf.Clamp(p.x, Bounds.xMin + w, Bounds.xMax - w) : Bounds.center.x;
            float gate = RevealRuinsGate && !FocusPoint.HasValue
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(69f, 76f, p.y - Bounds.yMin)) : 0f;
            float y = Bounds.height > h * 2f
                ? Mathf.Clamp(p.y + summit * 4.25f + gate * 2f, Bounds.yMin + h, Bounds.yMax + summit * 11f + gate * 6.2f - h)
                : Bounds.center.y;
            return new Vector3(x, y, -10f);
        }

        private void FrameGuardian(ref Vector2 focus, ref float size)
        {
            SpriteRenderer nearest = null;
            float distance = 8.5f;
            foreach (var subject in GuardianSubjects)
            {
                if (subject == null || !subject.gameObject.activeInHierarchy) continue;
                UnityEngine.Bounds silhouette = subject.bounds;
                var feet = new Vector2(silhouette.center.x, silhouette.min.y);
                if (!Bounds.Contains(feet)) continue;
                float next = Vector2.Distance(focus, feet);
                if (next >= distance) continue;
                distance = next;
                nearest = subject;
            }
            if (nearest == null) return;
            var bounds = nearest.bounds;
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.2f, 8.5f, distance));
            float bottom = Mathf.Min(focus.y - .6f, bounds.min.y - 1.4f);
            float top = Mathf.Max(focus.y + 2.1f, bounds.max.y + (RevealRuinsGate ? 5.25f : .85f));
            focus = Vector2.Lerp(focus, new Vector2(Mathf.Lerp(focus.x, bounds.center.x, .52f), (bottom + top) * .5f), blend);
            size = Mathf.Lerp(size, Mathf.Max(size + .65f, (top - bottom) * .55f), blend);
        }
        private void LateUpdate()
        {
            if (Target == null) return;
            UpdateViewport();
            transform.position = Vector3.Lerp(transform.position, Desired(), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }
}

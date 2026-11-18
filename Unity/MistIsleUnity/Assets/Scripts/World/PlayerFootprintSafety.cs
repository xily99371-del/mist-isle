using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Checks the same capsule that moves the traveler, rather than an enlarged approximation.</summary>
    public static class PlayerFootprintSafety
    {
        public static bool IsFinite(Vector2 point)
            => !float.IsNaN(point.x) && !float.IsInfinity(point.x) && !float.IsNaN(point.y) && !float.IsInfinity(point.y);

        private static void Geometry(CapsuleCollider2D feet, Vector2 position, out Vector2 centre, out Vector2 size, out float angle)
        {
            centre = position + (Vector2)feet.transform.TransformVector(feet.offset);
            Vector3 scale = feet.transform.lossyScale;
            size = Vector2.Scale(feet.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            angle = feet.transform.eulerAngles.z;
        }

        public static Rect BoundsAt(CapsuleCollider2D feet, Vector2 position)
        {
            Geometry(feet, position, out var centre, out var size, out float angle);
            float radius = Mathf.Min(size.x, size.y) * .5f;
            float halfSegment = Mathf.Max(size.x, size.y) * .5f - radius;
            float radians = (angle + (feet.direction == CapsuleDirection2D.Vertical ? 90f : 0f)) * Mathf.Deg2Rad;
            var extent = new Vector2(Mathf.Abs(Mathf.Cos(radians)) * halfSegment + radius,
                Mathf.Abs(Mathf.Sin(radians)) * halfSegment + radius);
            return new Rect(centre - extent, extent * 2f);
        }

        public static bool IsClear(CapsuleCollider2D feet, Vector2 position, Rect mapBounds)
        {
            if (feet == null || !IsFinite(position)) return false;
            Rect bounds = BoundsAt(feet, position);
            if (bounds.xMin < mapBounds.xMin || bounds.yMin < mapBounds.yMin
                || bounds.xMax > mapBounds.xMax || bounds.yMax > mapBounds.yMax) return false;
            Geometry(feet, position, out var centre, out var size, out float angle);
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true,
                layerMask = Physics2D.GetLayerCollisionMask(feet.gameObject.layer) };
            var hits = new List<Collider2D>(8);
            Physics2D.OverlapCapsule(centre, size, feet.direction, angle, filter, hits);
            float contactSkin = Physics2D.defaultContactOffset * .5f + .0001f;
            List<Collider2D> insetHits = null;
            foreach (var hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(feet.transform)
                    || feet.attachedRigidbody != null && hit.attachedRigidbody == feet.attachedRigidbody
                    || Physics2D.GetIgnoreCollision(feet, hit)) continue;
                // Unity's hypothetical-pose distance overload requires both bodies.
                // For implicit static colliders, test the same capsule's solid core
                // instead; no live transforms or collision bodies need to move.
                if (feet.attachedRigidbody == null || hit.attachedRigidbody == null)
                {
                    if (insetHits == null)
                    {
                        insetHits = new List<Collider2D>(8);
                        var core = Vector2.Max(size - Vector2.one * (2f * contactSkin), Vector2.one * .0001f);
                        Physics2D.OverlapCapsule(centre, core, feet.direction, angle, filter, insetHits);
                    }
                    if (insetHits.Contains(hit)) return false;
                    continue;
                }
                // OverlapCapsule includes the physics contact skin. A capsule resting
                // against a wall can therefore be reported even at a legal solver pose.
                // Check the candidate pose explicitly; the live traveler may still be
                // at the default spawn while a saved position is being restored.
                var distance = Physics2D.Distance(feet, position, angle,
                    hit, hit.transform.position, hit.transform.eulerAngles.z);
                if (!distance.isValid || distance.distance < -contactSkin) return false;
            }
            return true;
        }
    }
}

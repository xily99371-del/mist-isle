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
            foreach (var hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(feet.transform)
                    || feet.attachedRigidbody != null && hit.attachedRigidbody == feet.attachedRigidbody
                    || Physics2D.GetIgnoreCollision(feet, hit)) continue;
                return false;
            }
            return true;
        }
    }
}

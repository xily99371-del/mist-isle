using System;
using UnityEngine;

namespace MistIsle.World
{
    internal readonly struct DefeatedGuardianOcclusion
    {
        private readonly Transform traveler;
        private readonly Transform guardian;
        private readonly SpriteRenderer sprite;
        private readonly Func<bool> isExploring;
        private readonly float originalAlpha;

        internal DefeatedGuardianOcclusion(Transform traveler, Transform guardian, Func<bool> isExploring)
        {
            this.traveler = traveler;
            this.guardian = guardian;
            this.isExploring = isExploring;
            sprite = guardian != null ? guardian.GetComponentInChildren<SpriteRenderer>() : null;
            originalAlpha = sprite != null ? sprite.color.a : 1f;
        }

        internal void Update(bool defeated)
        {
            if (sprite == null) return;
            if (!defeated || traveler == null || !isExploring())
            {
                Restore();
                return;
            }

            Vector2 foot = traveler.position;
            Bounds silhouette = sprite.bounds;
            bool behind = foot.y > guardian.position.y + .18f && foot.y < silhouette.max.y
                && foot.x > silhouette.min.x - .25f && foot.x < silhouette.max.x + .25f;
            float target = behind ? originalAlpha * .30f : originalAlpha;
            SetAlpha(Mathf.MoveTowards(sprite.color.a, target, Time.unscaledDeltaTime * 6f));
        }

        internal void Restore()
        {
            if (sprite != null) SetAlpha(originalAlpha);
        }

        private void SetAlpha(float alpha)
        {
            Color tint = sprite.color;
            if (tint.a == alpha) return;
            tint.a = alpha;
            sprite.color = tint;
        }
    }
}

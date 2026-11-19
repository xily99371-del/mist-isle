using MistIsle.Player;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Presentation only: existing grass-zone sensors own all encounters.</summary>
    [DisallowMultipleComponent]
    public sealed class DesignPackEncounterGrassSway : MonoBehaviour
    {
        private static TopDownPlayerMotor traveler;
        private float phase, bend, bendVelocity;
        public Vector2 GroundPoint => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedPlayer() => traveler = null;

        public void Configure(float offset) => phase = offset;

        private void LateUpdate()
        {
            if (traveler == null) traveler = FindFirstObjectByType<TopDownPlayerMotor>();
            float pressed = 0f, direction = 1f;
            if (traveler != null)
            {
                Vector2 delta = (Vector2)traveler.transform.position - GroundPoint;
                pressed = Mathf.Clamp01(1f - Mathf.Abs(delta.x) / 1.13f)
                    * Mathf.Clamp01(1f - Mathf.Abs(delta.y) / .70f);
                direction = delta.x < 0 ? -1f : 1f;
                pressed *= traveler.IsMoving ? 6.5f : 2f;
            }
            float target = Mathf.Sin(Time.time * 1.35f + phase) * .65f + direction * pressed;
            bend = Mathf.SmoothDampAngle(bend, target, ref bendVelocity, .11f);
            transform.localRotation = Quaternion.Euler(0, 0, bend);
        }
    }
}

using UnityEngine;

namespace MistIsle.Player
{
    [DefaultExecutionOrder(100)]
    public sealed class TravelerPresentation : MonoBehaviour
    {
        public Sprite[] Down;
        public Sprite[] Left;
        public Sprite[] Right;
        public Sprite[] Up;
        private TopDownPlayerMotor motor;
        private SpriteRenderer visual;
        private SpriteFrameAnimator frameAnimator;
        private Vector2 previous;
        internal float WalkFps = 8f;
        internal bool GuidedSteps { get; set; }

        private void Awake()
        {
            motor = GetComponent<TopDownPlayerMotor>();
            visual = GetComponentInChildren<SpriteRenderer>();
            previous = transform.position;
        }

        private void Update()
        {
            if (visual == null || motor == null) return;
            if (frameAnimator == null && Down != null && Left != null && Right != null && Up != null)
            {
                var frames = new System.Collections.Generic.List<Sprite>();
                frames.AddRange(Down); frames.AddRange(Left); frames.AddRange(Right); frames.AddRange(Up);
                frameAnimator = GetComponent<SpriteFrameAnimator>();
                if (frameAnimator == null) frameAnimator = gameObject.AddComponent<SpriteFrameAnimator>();
                frameAnimator.Configure(visual, frames.ToArray(), Down.Length, WalkFps, false,
                    Down.Length == 4 ? CharacterSpritePack.WalkingColumns : null);
            }
            Vector2 position = transform.position;
            float distance = Vector2.Distance(position, previous);
            previous = position;
            bool walking = (motor.IsMoving || GuidedSteps) && distance > .001f && distance < .75f;
            if (frameAnimator != null) frameAnimator.SetMotion(motor.Facing, walking);
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }
    }
}

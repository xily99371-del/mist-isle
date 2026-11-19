using UnityEngine;

namespace MistIsle.Runtime
{
    public enum BattleFlankPhase { Stagger, Flank, Bracing, Exposed, Recovery, Complete }

    public sealed class BattleFlankSequence
    {
        private const float FlankOpens = .20f;
        private const float FlankCloses = .94f;
        private const float WeakPointOpens = 1.10f;
        private const float WeakPointCloses = 1.52f;
        private const float SequenceEnds = 1.88f;
        private const float MoveSpeed = 3.7f;
        private const float FlankReach = .80f;

        private float elapsed;

        public float Direction { get; }
        public float Position { get; private set; }
        public bool ReachedFlank { get; private set; }
        public bool StrikeAttempted { get; private set; }
        public bool HitWeakPoint { get; private set; }
        public float StrikeAt { get; private set; } = float.PositiveInfinity;
        public int Hits => (ReachedFlank ? 1 : 0) + (HitWeakPoint ? 1 : 0);

        public BattleFlankPhase Phase => elapsed < FlankOpens ? BattleFlankPhase.Stagger
            : elapsed < FlankCloses ? BattleFlankPhase.Flank
            : elapsed < WeakPointOpens ? BattleFlankPhase.Bracing
            : elapsed < WeakPointCloses ? BattleFlankPhase.Exposed
            : elapsed < SequenceEnds ? BattleFlankPhase.Recovery
            : BattleFlankPhase.Complete;

        public float PhaseProgress => Phase switch
        {
            BattleFlankPhase.Stagger => Mathf.InverseLerp(0f, FlankOpens, elapsed),
            BattleFlankPhase.Flank => Mathf.InverseLerp(FlankOpens, FlankCloses, elapsed),
            BattleFlankPhase.Bracing => Mathf.InverseLerp(FlankCloses, WeakPointOpens, elapsed),
            BattleFlankPhase.Exposed => Mathf.InverseLerp(WeakPointOpens, WeakPointCloses, elapsed),
            BattleFlankPhase.Recovery => Mathf.InverseLerp(WeakPointCloses, SequenceEnds, elapsed),
            _ => 1f
        };

        public BattleFlankSequence(bool fromLeft) => Direction = fromLeft ? -1f : 1f;

        public void Advance(float time, float axis, bool pressedStrike)
        {
            if (time < elapsed || Phase == BattleFlankPhase.Complete) return;

            float moveTime = Mathf.Min(time, FlankCloses) - Mathf.Max(elapsed, FlankOpens);
            if (moveTime > 0f && !ReachedFlank)
            {
                Position = Mathf.Clamp(Position + Mathf.Clamp(axis, -1f, 1f) * moveTime * MoveSpeed, -1f, 1f);
                ReachedFlank = Position * Direction >= FlankReach;
            }

            elapsed = time;
            if (!pressedStrike || StrikeAttempted || elapsed < FlankOpens || elapsed >= WeakPointCloses) return;
            StrikeAttempted = true;
            StrikeAt = elapsed;
            HitWeakPoint = Phase == BattleFlankPhase.Exposed;
        }
    }
}

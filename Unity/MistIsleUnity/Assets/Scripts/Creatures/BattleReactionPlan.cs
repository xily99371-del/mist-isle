using System;
using System.Collections.Generic;

namespace MistIsle.Creatures
{
    public enum BattleReactionResponse { Miss, Dodge, Parry }

    /// <summary>Absolute unscaled seconds from the start of one complete reaction sequence.</summary>
    public readonly struct BattleReactionHit
    {
        public int Index { get; }
        public float StartTime { get; }
        public float ImpactTime { get; }
        public float DodgeOpen { get; }
        public float DodgeClose { get; }
        public float ParryOpen { get; }
        public float ParryClose { get; }
        public float DamageWeight { get; }
        public string Cue { get; }
        public bool SweepsLane { get; }
        public float WindupSeconds => ImpactTime - StartTime;

        internal BattleReactionHit(int index, float start, float impact, float dodgeWidth, float parryWidth,
            float damageWeight, string cue, bool sweepsLane)
        {
            Index = index; StartTime = start; ImpactTime = impact; DamageWeight = damageWeight;
            Cue = cue;
            SweepsLane = sweepsLane;
            DodgeOpen = impact - dodgeWidth * .84f;
            DodgeClose = impact + dodgeWidth * .16f;
            ParryOpen = impact - parryWidth * .65f;
            ParryClose = impact + parryWidth * .35f;
        }

        public bool IsInside(BattleAction action, float elapsed)
        {
            if (float.IsNaN(elapsed) || float.IsInfinity(elapsed)) return false;
            return action == BattleAction.Dodge ? elapsed >= DodgeOpen && elapsed <= DodgeClose
                : action == BattleAction.Parry && elapsed >= ParryOpen && elapsed <= ParryClose;
        }
    }

    /// <summary>Deterministic tells preserve capture RNG and remain fixed while the player reads a combo.</summary>
    public sealed class BattleReactionPlan
    {
        public string Id { get; }
        public string AttackName { get; }
        public string Cue { get; }
        public IReadOnlyList<BattleReactionHit> Hits { get; }
        public float TotalSeconds { get; }

        private BattleReactionPlan(string id, string name, string cue, float[] intervals,
            float dodgeWidth, float parryWidth, bool startsWithSweep)
        {
            Id = id; AttackName = name; Cue = cue;
            var hits = new BattleReactionHit[intervals.Length];
            float impact = 0f;
            float[] weights = intervals.Length == 2 ? new[] { .44f, .56f } : new[] { .27f, .30f, .43f };
            for (int index = 0; index < intervals.Length; index++)
            {
                float start = index == 0 ? 0f : impact + .055f;
                impact += intervals[index];
                string tell = intervals[index] >= .84f ? "蓄势未落 · 等重心下沉"
                    : intervals[index] <= .42f ? "追击很快 · 留意下一拍" : "短促起势 · 看准接触";
                bool sweepsLane = (index % 2 == 0) == startsWithSweep;
                tell = (sweepsLane ? "横扫覆盖 · " : "锁定落点 · ") + tell;
                hits[index] = new BattleReactionHit(index, start, impact,
                    Math.Max(.105f, dodgeWidth - index * .008f), Math.Max(.060f, parryWidth - index * .005f), weights[index], tell, sweepsLane);
            }
            Hits = Array.AsReadOnly(hits);
            TotalSeconds = impact + .15f;
        }

        public static BattleReactionPlan Create(string speciesId, int round, bool tideWave = false)
        {
            int variant = Math.Max(0, (round - 2) / 3) % 3;
            bool observer = speciesId == "lighthouse-warden" || speciesId == "final-boss";
            bool crystal = speciesId == "crystal-warden";
            bool tide = speciesId == "tidal-warden";
            string family = observer ? "回响" : crystal ? "折光" : tide ? "潮击" : "枝角";
            float dodge = observer ? .135f : crystal ? .145f : tide ? .16f : .17f;
            float parry = observer ? .075f : crystal ? .080f : tide ? .09f : .10f;
            float[] intervals;
            string name, cue;
            if (tideWave)
            {
                intervals = variant == 0 ? new[] { .59f, .94f, .36f }
                    : variant == 1 ? new[] { 1.02f, .35f, .67f } : new[] { .48f, .42f, 1.04f };
                name = "回潮三叠";
                cue = "浪头交替锁定落点与横扫站位。移开落点，或迎着横扫翻滚、近身格开冲击。";
            }
            else if (observer || crystal || variant == 2)
            {
                intervals = variant == 0 ? new[] { .50f, .37f, .91f }
                    : variant == 1 ? new[] { 1.00f, .34f, .45f } : new[] { .62f, 1.08f, .32f };
                name = family + "错拍三连";
                cue = "锁位与横扫交错。移动绕开落点，近身时也能格开追击；慢拍后仍有快击。";
            }
            else if (variant == 1)
            {
                intervals = new[] { 1.14f, .37f };
                name = family + "迟落追击";
                cue = "第一击刻意停顿，落下后紧接第二击，覆盖方式也会变化。留出走位和翻滚的空间。";
            }
            else
            {
                intervals = new[] { .57f, .40f };
                name = family + "疾进二连";
                cue = "两段短拍接近，锁位与横扫交替。第一击过后，继续调整站位或准备近身防反。";
            }
            return new BattleReactionPlan((speciesId ?? "guardian") + ":" + round + (tideWave ? ":wave" : ":aim"),
                name, cue, intervals, dodge, parry, crystal ? variant % 2 == 0 : variant % 2 == 1);
        }
    }
}

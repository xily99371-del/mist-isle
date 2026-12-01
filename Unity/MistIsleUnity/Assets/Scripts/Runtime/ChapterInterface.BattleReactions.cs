using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private const float ReactionLaneCenter = 640f;
        private const float ReactionLaneRadius = 136f;
        private const float ReactionStrikeRadius = 51f;
        private const float ReactionNearLimit = -18f;
        private const float ReactionRollLength = .19f;
        private const float ReactionRollRecovery = .39f;
        private const string ReactionControls = "A / D 或 ← / → 走位     Space 翻滚     F 近身防反";

        private BattleSession reactingBattle;
        private CreatureInstance reactingCompanion;
        private BattleReactionPlan reactionPlan;
        private BattleReactionResponse[] reactionResponses;
        private float[] reactionTargets;
        private int reactionHitIndex;
        private int reactionLocksDone;
        private float reactionStart, reactionPosition, reactionFacing, reactionRollDirection;
        private float reactionRollAt, reactionParryAt, reactionLastTick, reactionWalkDelta, reactionWalkDistance;
        private GUIStyle battleReactionBeatStyle;

        private bool ReactionActive => reactingBattle != null && Session?.Battle == reactingBattle
            && reactingBattle.CurrentActor == reactingCompanion && reactingBattle.CanTimeReaction;
        private float ReactionElapsed => Time.unscaledTime - reactionStart;

        private string ReactionPrompt(BattleSession battle)
        {
            if (ReactionActive || FollowUpActive || battle.ReactionPlan is not BattleReactionPlan plan) return null;
            return "应战 · 首击" + ReactionPositioning(plan.Hits[0]) + "\n" + ReactionControls;
        }

        private static string ReactionPositioning(BattleReactionHit hit) => hit.SweepsLane
            ? "横扫整条路线。翻滚穿过，或先靠近守卫再防反。"
            : "锁定落点。等地上红光固定后走出范围，或先靠近守卫再防反。";

        private void DrawReactionButtons(BattleSession battle)
        {
            if (!battle.CanTimeReaction) return;
            if (GUI.Button(new Rect(641, 530, 340, 54), "应战\n走位、翻滚或防反", battleUiCommand))
                StartReaction(battle);
        }

        private void StartReaction(BattleSession battle)
        {
            var plan = battle.ReactionPlan;
            if (plan == null || BattleEffectsBusy) return;
            reactingBattle = battle;
            reactingCompanion = battle.CurrentActor;
            reactionPlan = plan;
            reactionStart = Time.unscaledTime;
            reactionPosition = -30f;
            reactionFacing = 1f;
            reactionRollDirection = 1f;
            reactionRollAt = float.NegativeInfinity;
            reactionParryAt = float.NegativeInfinity;
            reactionResponses = new BattleReactionResponse[plan.Hits.Count];
            reactionTargets = new float[plan.Hits.Count];
            reactionHitIndex = reactionLocksDone = 0;
            reactionLastTick = 0f;
            reactionWalkDelta = reactionWalkDistance = 0f;
        }

        private void UpdateBattleReactionControls()
        {
            if (!ReactionActive)
            {
                reactingBattle = null;
                return;
            }

            float elapsed = ReactionElapsed;
            float delta = elapsed - reactionLastTick;
            float direction = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            if (direction != 0f) reactionFacing = direction;

            float rollSeconds = Mathf.Max(0f, Mathf.Min(elapsed, reactionRollAt + ReactionRollLength)
                - Mathf.Max(reactionLastTick, reactionRollAt));
            float walkSeconds = Mathf.Max(0f, delta - rollSeconds);
            float rollPosition = Mathf.Clamp(reactionPosition + reactionRollDirection * rollSeconds * 650f,
                -ReactionLaneRadius, ReactionLaneRadius);
            reactionPosition = Mathf.Clamp(rollPosition + direction * walkSeconds * 265f, -ReactionLaneRadius, ReactionLaneRadius);
            reactionWalkDelta = reactionPosition - rollPosition;
            reactionWalkDistance += Mathf.Abs(reactionWalkDelta);

            while (reactionLocksDone < reactionPlan.Hits.Count)
            {
                var hit = reactionPlan.Hits[reactionLocksDone];
                if (elapsed < ReactionLockTime(hit)) break;
                reactionTargets[reactionLocksDone++] = reactionPosition;
            }
            while (reactionHitIndex < reactionPlan.Hits.Count)
            {
                var hit = reactionPlan.Hits[reactionHitIndex];
                if (elapsed < hit.ImpactTime) break;
                bool inStrike = hit.SweepsLane
                    || Mathf.Abs(reactionPosition - reactionTargets[reactionHitIndex]) <= ReactionStrikeRadius;
                float rollAge = hit.ImpactTime - reactionRollAt;
                bool rollInvulnerable = rollAge >= .024f && rollAge <= .151f;
                bool parry = reactionPosition >= ReactionNearLimit && hit.IsInside(BattleAction.Parry, reactionParryAt)
                    && reactionParryAt <= hit.ImpactTime && !rollInvulnerable;
                reactionResponses[reactionHitIndex++] = !inStrike || rollInvulnerable ? BattleReactionResponse.Dodge
                    : parry ? BattleReactionResponse.Parry : BattleReactionResponse.Miss;
            }

            // Input after an impact applies only to later hits.
            if (Input.GetKeyDown(KeyCode.Space) && elapsed >= reactionRollAt + ReactionRollRecovery)
            {
                reactionRollAt = elapsed;
                reactionRollDirection = reactionFacing;
                PlayBattleEffectAudio("dash", .22f);
            }
            if (Input.GetKeyDown(KeyCode.F) && elapsed >= reactionParryAt + .27f
                && elapsed >= reactionRollAt + ReactionRollLength)
                reactionParryAt = elapsed;

            reactionLastTick = elapsed;
            if (elapsed < reactionPlan.TotalSeconds) return;
            reactingBattle = null;
            Session.Act(BattleAction.Dodge, reactionResponses: reactionResponses);
        }

        private static float ReactionLockTime(BattleReactionHit hit)
            => hit.ImpactTime - Mathf.Min(.24f, hit.WindupSeconds * .61f);

        private BattleReactionHit CurrentReactionHit(float elapsed)
        {
            int index = 0;
            while (index + 1 < reactionPlan.Hits.Count && elapsed >= reactionPlan.Hits[index + 1].StartTime)
                index++;
            return reactionPlan.Hits[index];
        }

        private bool DrawTimedReaction(BattleSession battle)
        {
            if (!ReactionActive || battle != reactingBattle) return false;
            float elapsed = ReactionElapsed;
            var hit = CurrentReactionHit(elapsed);
            var gold = new Color(.96f, .76f, .42f);
            var success = new Color(.63f, .91f, .73f);
            var failure = new Color(1f, .58f, .49f);
            GUI.Label(new Rect(132, 501, 720, 36), reactionPlan.AttackName + "  ·  " + reactingCompanion.nickname + "应战", battleUiText);
            GUI.Label(new Rect(132, 541, 750, 29), ReactionControls, battleUiSmall);
            for (int i = 0; i < reactionPlan.Hits.Count; i++)
            {
                var response = reactionResponses[i];
                bool resolved = i < reactionHitIndex;
                Color tone = resolved ? response == BattleReactionResponse.Miss ? failure : success
                    : i == hit.Index ? gold : new Color(.52f, .62f, .66f);
                string result = resolved ? response == BattleReactionResponse.Parry ? "格开"
                    : response == BattleReactionResponse.Dodge ? "躲开" : "中招"
                    : i == hit.Index ? "来袭" : "等待";
                float x = 132 + i * 139;
                battleReactionBeatStyle ??= new GUIStyle(battleUiSmall);
                battleReactionBeatStyle.normal.textColor = tone;
                GUI.Label(new Rect(x, 590, 131, 26), "第" + (i + 1) + "击 · " + result, battleReactionBeatStyle);
            }

            string footing = reactionPosition >= ReactionNearLimit ? "已进入防反距离" : "可以拉开距离";
            string roll = elapsed >= reactionRollAt + ReactionRollRecovery ? "翻滚就绪" : "翻滚恢复中";
            GUI.Label(new Rect(875, 541, 301, 31), footing + " · " + roll, battleUiSmall);
            GUI.Label(new Rect(550, 590, 622, 38), ReactionPositioning(hit), battleUiSmall);
            return true;
        }

        private bool IsReactionCompanion(CreatureInstance creature) => ReactionActive && creature == reactingCompanion;

        private BattleSpritePose ReadReactionSpritePose(CreatureInstance creature, bool enemy, out float progress, out bool reversed)
        {
            progress = 0f;
            reversed = false;
            if (!ReactionActive) return BattleSpritePose.Rest;
            float elapsed = ReactionElapsed;
            var hit = CurrentReactionHit(elapsed);
            float sinceContact = reactionHitIndex > 0 ? elapsed - reactionPlan.Hits[reactionHitIndex - 1].ImpactTime : float.PositiveInfinity;
            var lastResponse = reactionHitIndex > 0 ? reactionResponses[reactionHitIndex - 1] : BattleReactionResponse.Miss;
            if (enemy)
            {
                if (lastResponse == BattleReactionResponse.Parry && sinceContact < .19f)
                {
                    progress = sinceContact / .19f;
                    return BattleSpritePose.Hurt;
                }
                float release = hit.ImpactTime - Mathf.Min(.15f, hit.WindupSeconds * .43f);
                if (elapsed < release)
                {
                    progress = Mathf.InverseLerp(hit.StartTime, release, elapsed);
                    return BattleSpritePose.Windup;
                }
                if (elapsed < hit.ImpactTime + .14f)
                {
                    progress = Mathf.InverseLerp(release, hit.ImpactTime + .14f, elapsed);
                    return BattleSpritePose.Strike;
                }
                progress = Mathf.InverseLerp(hit.ImpactTime + .14f, hit.ImpactTime + .31f, elapsed);
                return BattleSpritePose.Recover;
            }
            if (!IsReactionCompanion(creature)) return BattleSpritePose.Rest;
            float rollAge = elapsed - reactionRollAt;
            if (rollAge < ReactionRollLength)
            {
                progress = rollAge / ReactionRollLength;
                reversed = reactionRollDirection < 0f;
                return BattleSpritePose.Roll;
            }
            if (elapsed - reactionParryAt < .14f)
            {
                progress = (elapsed - reactionParryAt) / .14f;
                return BattleSpritePose.Parry;
            }
            if (lastResponse == BattleReactionResponse.Parry && sinceContact < .34f)
            {
                progress = sinceContact / .19f;
                return sinceContact < .19f ? BattleSpritePose.Parry : BattleSpritePose.Recover;
            }
            if (lastResponse == BattleReactionResponse.Miss && sinceContact < .19f)
            {
                progress = sinceContact / .19f;
                return BattleSpritePose.Hurt;
            }
            if (Mathf.Abs(reactionWalkDelta) > .01f)
            {
                progress = Mathf.Repeat(reactionWalkDistance / 48f, 1f);
                reversed = reactionWalkDelta < 0f;
                return BattleSpritePose.Step;
            }
            return BattleSpritePose.Rest;
        }

        private Vector2 ReactionPreviewMotion(CreatureInstance creature, Rect area, bool enemy)
        {
            if (!ReactionActive) return Vector2.zero;
            float elapsed = ReactionElapsed;
            var hit = CurrentReactionHit(elapsed);
            float approach = hit.ImpactTime - Mathf.Min(.15f, hit.WindupSeconds * .43f);
            if (enemy)
            {
                float windup = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - hit.StartTime) / .16f));
                if (elapsed < approach) return new Vector2(25f * windup, -18f * windup);
                float strike = BattleDashProgress(elapsed, approach, hit.ImpactTime, hit.ImpactTime + .045f, hit.ImpactTime + .16f);
                float landing = hit.SweepsLane ? ReactionLaneCenter + 175f
                    : ReactionLaneCenter + reactionTargets[hit.Index] + 142f;
                return new Vector2((landing - area.center.x) * strike, -14f * Mathf.Sin(strike * Mathf.PI));
            }
            if (!IsReactionCompanion(creature)) return Vector2.zero;
            float entry = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .17f));
            float retreat = Mathf.SmoothStep(1f, 0f,
                Mathf.InverseLerp(reactionPlan.TotalSeconds - .11f, reactionPlan.TotalSeconds, elapsed));
            float jump = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed - reactionRollAt) / ReactionRollLength));
            return new Vector2(ReactionLaneCenter + reactionPosition - area.center.x, -8f - jump * 27f) * (entry * retreat);
        }

        private void DrawReactionGround()
        {
            if (!ReactionActive || Event.current.type != EventType.Repaint) return;
            float elapsed = ReactionElapsed;
            var hit = CurrentReactionHit(elapsed);
            bool locked = hit.Index < reactionLocksDone;
            float target = locked ? reactionTargets[hit.Index] : reactionPosition;
            float halfWidth = hit.SweepsLane ? ReactionLaneRadius + 30f : ReactionStrikeRadius;
            float center = ReactionLaneCenter + (hit.SweepsLane ? 0f : target);
            float glow = locked ? .77f : .32f;
            if (elapsed > hit.ImpactTime) glow *= Mathf.Clamp01(1f - (elapsed - hit.ImpactTime) / .15f);
            EnsureBattleEffectTextures();
            Color previous = GUI.color;
            GUI.color = new Color(1f, .17f, .12f, glow);
            GUI.DrawTexture(new Rect(center - halfWidth * 1.3f, 396, halfWidth * 2.6f, 43), battleGlow);
            GUI.color = previous;
            DrawRule(new Rect(center - halfWidth, 421, halfWidth * 2, 3), new Color(1f, .35f, .27f, glow));
            DrawRule(new Rect(center - halfWidth, 413, 2, 11), new Color(1f, .66f, .53f, glow));
            DrawRule(new Rect(center + halfWidth - 2f, 413, 2, 11), new Color(1f, .66f, .53f, glow));
        }

        private void DrawReactionPreview(BattleSession battle)
        {
            if (!ReactionActive || Event.current.type != EventType.Repaint) return;
            EnsureBattleEffectTextures();
            float elapsed = ReactionElapsed;
            var hit = CurrentReactionHit(elapsed);
            Color element = BattleElementColor(battle.WildSpecies.primaryElement);
            float release = hit.ImpactTime - Mathf.Min(.15f, hit.WindupSeconds * .43f);
            Vector2 start = battleOpponentAnchor.center + new Vector2(-65f, -15f);
            if (elapsed >= release && elapsed <= hit.ImpactTime + .045f)
            {
                float life = 1f - Mathf.Clamp01(Mathf.Abs(elapsed - hit.ImpactTime + .05f) / .15f);
                DrawBattleGlow(start + ReactionPreviewMotion(battle.Wild, battleOpponentAnchor, true), 88f,
                    new Color(element.r, element.g, element.b, life * .93f));
                Vector2 target = new Vector2(ReactionLaneCenter + (hit.SweepsLane ? 0f
                    : reactionTargets[hit.Index]), 415f);
                if (elapsed < hit.ImpactTime)
                    DrawBattleProjectile(start, target, battle.WildSpecies.primaryElement,
                        Mathf.InverseLerp(release, hit.ImpactTime, elapsed));
            }

            Vector2 partner = new Vector2(ReactionLaneCenter + reactionPosition, 350f);
            if (elapsed - reactionParryAt < .10f)
                DrawBattleShield(partner, new Vector2(54f, 42f), (elapsed - reactionParryAt) / .10f, new Color(.94f, .85f, .60f));
            for (int i = 0; i < reactionHitIndex; i++)
            {
                float age = elapsed - reactionPlan.Hits[i].ImpactTime;
                if (age < 0f || age > .19f) continue;
                float fade = 1f - age / .19f;
                var response = reactionResponses[i];
                if (response == BattleReactionResponse.Parry)
                    DrawBattleShield(partner, new Vector2(78f, 58f), age / .19f, new Color(1f, .82f, .47f));
                else if (response == BattleReactionResponse.Miss)
                    DrawBattleGlow(partner, 57f, new Color(1f, .48f, .37f, fade));
            }
        }
    }
}

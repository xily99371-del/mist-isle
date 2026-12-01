using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private const string FollowUpControls = "按住 A / D 绕到发亮的侧翼，等守卫露出破绽再按 F 或 Space 终击。";

        private BattleSession followUpBattle;
        private CreatureInstance followUpActor;
        private BattleFlankSequence followUp;
        private float followUpStart, followUpMovement;
        private GUIStyle followUpCueStyle;

        private bool FollowUpActive => followUpBattle != null && Session?.Battle == followUpBattle
            && followUpBattle.CurrentActor == followUpActor && followUpBattle.CanFollowUp;
        private float FollowUpAge => Time.unscaledTime - followUpStart;

        private string FollowUpPrompt(BattleSession battle) => battle.CanFollowUp && !ReactionActive && !FollowUpActive
            ? "破防追击 · " + FollowUpControls : null;

        private void DrawFollowUpButton(BattleSession battle)
        {
            if (!battle.CanFollowUp || BattleEffectsBusy) return;
            if (!GUI.Button(new Rect(995, 530, 163, 54), "破防追击\n绕位与终击", battleUiCommand)) return;
            followUpBattle = battle;
            followUpActor = battle.CurrentActor;
            followUp = new BattleFlankSequence((battle.ActionSequence + (int)battle.WildSpecies.primaryElement) % 2 == 0);
            followUpStart = Time.unscaledTime;
            followUpMovement = 0f;
        }

        private void UpdateBattleFollowUp()
        {
            if (!FollowUpActive)
            {
                followUpBattle = null;
                return;
            }

            float axis = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            bool strike = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space);
            bool reached = followUp.ReachedFlank;
            bool attempted = followUp.StrikeAttempted;
            float position = followUp.Position;
            followUp.Advance(FollowUpAge, axis, strike);
            followUpMovement = followUp.Position - position;
            if (!reached && followUp.ReachedFlank) PlayBattleEffectAudio("dash", .22f);
            if (!attempted && followUp.StrikeAttempted)
                PlayBattleEffectAudio(followUp.HitWeakPoint ? "attack" : "dash", .24f);
            if (followUp.Phase != BattleFlankPhase.Complete) return;

            followUpBattle = null;
            Session.Act(BattleAction.FollowUp, followUpHits: followUp.Hits);
        }

        private bool DrawFollowUpHud()
        {
            if (!FollowUpActive) return false;

            GUI.Label(new Rect(130, 500, 800, 34), "破防追击 · " + followUpActor.nickname, battleUiText);
            GUI.Label(new Rect(130, 544, 1040, 38), FollowUpControls, battleUiSmall);
            string flank = followUp.ReachedFlank ? "已绕到侧翼"
                : followUp.Phase is BattleFlankPhase.Stagger or BattleFlankPhase.Flank ? "寻找侧翼" : "未赶到侧翼";
            string strike = followUp.HitWeakPoint ? "锁定破绽" : followUp.StrikeAttempted ? "提前出手"
                : followUp.Phase == BattleFlankPhase.Recovery ? "错过破绽" : "观察守卫动作";
            GUI.Label(new Rect(130, 591, 900, 31), flank + "    ·    " + strike, battleUiSmall);
            return true;
        }

        private void DrawFollowUpWorldCue()
        {
            if (!FollowUpActive || Event.current.type != EventType.Repaint || battleOpponentAnchor.width <= 0f) return;

            followUpCueStyle ??= new GUIStyle(trialHeading) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };
            var area = battleOpponentAnchor;
            var phase = followUp.Phase;
            float direction = followUp.Direction;
            if (phase == BattleFlankPhase.Flank && !followUp.ReachedFlank)
            {
                var mark = new Vector2(area.center.x + direction * area.width * .27f, area.yMax - 18f);
                DrawBattleGlow(mark, 41f, new Color(.48f, .9f, 1f, .80f));
                DrawFollowUpCue(mark + new Vector2(direction * 66f, -103f), direction < 0f ? "←  按住 A" : "按住 D  →");
            }
            if (phase == BattleFlankPhase.Exposed && !followUp.StrikeAttempted)
            {
                var weakPoint = area.center + new Vector2(direction * area.width * .08f, area.height * .11f);
                DrawBattleGlow(weakPoint, 44f, new Color(1f, .81f, .40f, .97f));
                DrawBattleHalo(weakPoint, new Vector2(58f, 39f), Mathf.Repeat(FollowUpAge * 2.5f, 1f),
                    new Color(1f, .82f, .40f), true);
                DrawFollowUpCue(weakPoint + new Vector2(direction * 76f, -64f), "F / 空格");
            }
        }

        private void DrawFollowUpCue(Vector2 center, string caption)
        {
            var label = new Rect(center.x - 77f, center.y - 19f, 154f, 38f);
            DrawRule(label, new Color(.04f, .09f, .12f, .86f));
            GUI.Label(label, caption, followUpCueStyle);
        }

        private Vector2 FollowUpPreviewMotion(CreatureInstance creature, Rect area, bool enemy)
        {
            if (!FollowUpActive) return Vector2.zero;
            if (enemy)
                return new Vector2(15f * followUp.Direction * MotionEnvelope(FollowUpAge, 0f, .32f), 0f);
            if (creature != followUpActor || battleOpponentAnchor.width <= 0f) return Vector2.zero;

            float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(FollowUpAge / .27f));
            float recovery = followUp.Phase == BattleFlankPhase.Recovery ? followUp.PhaseProgress : 0f;
            float retreat = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.40f, 1f, recovery));
            var guardian = battleOpponentAnchor;
            var foot = new Vector2(guardian.center.x + followUp.Position * guardian.width * .32f,
                guardian.yMax + 32f - Mathf.Abs(followUp.Position) * 13f);
            return (foot - new Vector2(area.center.x, area.yMax)) * (approach * retreat);
        }

        private BattleSpritePose ReadFollowUpSpritePose(CreatureInstance creature, bool enemy, out float progress, out bool reversed)
        {
            progress = 0f;
            reversed = false;
            if (enemy)
            {
                progress = followUp.PhaseProgress;
                return followUp.Phase switch
                {
                    BattleFlankPhase.Bracing => BattleSpritePose.Windup,
                    BattleFlankPhase.Exposed => BattleSpritePose.Recover,
                    BattleFlankPhase.Recovery => BattleSpritePose.Rest,
                    _ => BattleSpritePose.Stagger
                };
            }
            if (creature != followUpActor) return BattleSpritePose.Rest;

            bool retreating = followUp.Phase == BattleFlankPhase.Recovery && followUp.PhaseProgress >= .40f;
            if (FollowUpAge < .27f || Mathf.Abs(followUpMovement) > .001f || retreating)
            {
                progress = Mathf.Repeat(FollowUpAge * 4f, 1f);
                reversed = retreating || FollowUpAge >= .27f && followUpMovement < 0f;
                return BattleSpritePose.Step;
            }
            if (followUp.HitWeakPoint)
            {
                progress = Mathf.Clamp01((FollowUpAge - followUp.StrikeAt) / .30f);
                return BattleSpritePose.Windup;
            }
            return followUp.Phase == BattleFlankPhase.Exposed ? BattleSpritePose.Parry : BattleSpritePose.Rest;
        }
    }
}

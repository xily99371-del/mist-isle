using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private BattleSession followUpBattle;
        private CreatureInstance followUpActor;
        private bool followUpFromLeft;
        private bool firstFollowUpAttempted, secondFollowUpAttempted;
        private bool firstFollowUpHit, secondFollowUpHit;
        private float followUpStart;
        private GUIStyle followUpCueStyle;
        private const float FlankAppears = .22f;
        private const float FlankCloses = .91f;
        private const float StrikeAppears = 1.04f;
        private const float StrikeCloses = 1.61f;

        private bool FollowUpActive => followUpBattle != null && Session?.Battle == followUpBattle
            && followUpBattle.CurrentActor == followUpActor && followUpBattle.CanFollowUp;
        private float FollowUpAge => Time.unscaledTime - followUpStart;

        private void DrawFollowUpButton(BattleSession battle)
        {
            if (!battle.CanFollowUp || BattleEffectsBusy) return;
            if (!GUI.Button(new Rect(995, 530, 163, 54), "破防追击\n绕位与终击", battleUiCommand)) return;
            followUpBattle = battle;
            followUpActor = battle.CurrentActor;
            // Direct the open flank with the guardian's stagger direction. Another battle can open the other side.
            followUpFromLeft = (battle.ActionSequence + (int)battle.WildSpecies.primaryElement) % 2 == 0;
            firstFollowUpAttempted = secondFollowUpAttempted = firstFollowUpHit = secondFollowUpHit = false;
            followUpStart = Time.unscaledTime;
        }

        private void UpdateBattleFollowUp()
        {
            if (!FollowUpActive)
            {
                followUpBattle = null;
                return;
            }

            float age = FollowUpAge;
            if (age >= FlankAppears && age < FlankCloses && !firstFollowUpAttempted)
            {
                bool left = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
                bool right = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
                if (left || right)
                {
                    firstFollowUpAttempted = true;
                    firstFollowUpHit = left != right && left == followUpFromLeft;
                    if (firstFollowUpHit) PlayBattleEffectAudio("dash", .22f);
                }
            }
            if (age >= StrikeAppears && age < StrikeCloses && !secondFollowUpAttempted
                && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space)))
            {
                secondFollowUpAttempted = true;
                secondFollowUpHit = true;
                PlayBattleEffectAudio("attack", .24f);
            }
            if (age < 1.76f) return;
            followUpBattle = null;
            int hits = (firstFollowUpHit ? 1 : 0) + (secondFollowUpHit ? 1 : 0);
            Session.Act(BattleAction.FollowUp, followUpHits: hits);
        }

        private bool DrawFollowUpHud()
        {
            if (!FollowUpActive) return false;
            float age = FollowUpAge;
            if (followUpCueStyle == null)
                followUpCueStyle = new GUIStyle(trialHeading) { alignment = TextAnchor.MiddleCenter, fontSize = 38 };

            GUI.Label(new Rect(130, 500, 800, 34), "破防追击 · " + followUpActor.nickname, battleUiText);
            GUI.Label(new Rect(130, 544, 1040, 38), "守卫失衡时找侧翼，再抓住露出的破绽。每次破防一次。", battleUiSmall);
            string flank = firstFollowUpHit ? "绕位成功" : age < FlankCloses && !firstFollowUpAttempted ? "准备绕位" : "绕位失误";
            string strike = secondFollowUpHit ? "命中破绽" : age < StrikeCloses ? "等待破绽" : "错过终击";
            GUI.Label(new Rect(130, 591, 900, 31), flank + "    ·    " + strike, battleUiSmall);

            string cue = age < FlankAppears ? "守卫失衡"
                : age < FlankCloses && !firstFollowUpAttempted ? followUpFromLeft ? "←   A  绕左" : "D  绕右   →"
                : age >= StrikeAppears && age < StrikeCloses && !secondFollowUpAttempted ? "F  /  Space   终击"
                : firstFollowUpHit || secondFollowUpHit ? "抓住破绽" : "瞄准破绽";
            DrawRule(new Rect(416, 150, 448, 67), new Color(.035f, .085f, .12f, .74f));
            GUI.Label(new Rect(426, 154, 428, 60), cue, followUpCueStyle);
            return true;
        }

        private Vector2 FollowUpPreviewMotion(CreatureInstance creature, Rect area, bool enemy)
        {
            if (!FollowUpActive) return Vector2.zero;
            float age = FollowUpAge;
            if (enemy) return new Vector2((followUpFromLeft ? 23f : -23f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 1.76f)),
                8f * MotionEnvelope(age, 0f, 1.76f));
            if (creature != followUpActor || !firstFollowUpHit) return Vector2.zero;
            float step = MotionEnvelope(age, FlankAppears, 1.54f);
            float flank = followUpFromLeft ? 620f : 723f;
            return new Vector2((flank - area.center.x) * step, -11f * step);
        }
    }
}

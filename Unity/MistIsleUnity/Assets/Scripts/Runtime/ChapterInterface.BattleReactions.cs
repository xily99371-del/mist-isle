using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private const float ReactionSeconds = 1.1f;
        private BattleSession reactingBattle;
        private BattleAction pendingReaction;
        private float reactionStart;

        private void DrawReactionButtons(BattleSession battle)
        {
            if (!battle.CanTimeReaction) return;
            if (GUI.Button(new Rect(641, 530, 163, 54), "闪避\n看准重击", button))
                StartReaction(battle, BattleAction.Dodge);
            if (GUI.Button(new Rect(818, 530, 163, 54), "防反\n减伤并破防", button))
                StartReaction(battle, BattleAction.Parry);
        }

        private void StartReaction(BattleSession battle, BattleAction action)
        {
            reactingBattle = battle;
            pendingReaction = action;
            reactionStart = Time.unscaledTime;
        }

        private bool DrawTimedReaction(BattleSession battle)
        {
            if (reactingBattle != battle || !battle.CanTimeReaction)
            {
                reactingBattle = null;
                return false;
            }

            float elapsed = (Time.unscaledTime - reactionStart) / ReactionSeconds;
            if (elapsed >= 1f)
            {
                FinishReaction(false);
                return true;
            }

            bool parry = pendingReaction == BattleAction.Parry;
            float opens = parry ? .61f : .46f;
            float closes = parry ? .79f : .81f;
            bool inside = elapsed >= opens && elapsed <= closes;
            var gold = new Color(.96f, .76f, .42f);
            DrawRule(new Rect(108, 491, 1063, 148), new Color(.026f, .064f, .091f, .97f));
            DrawRule(new Rect(108, 491, 1063, 2), gold);
            GUI.Label(new Rect(133, 502, 700, 34),
                (parry ? "防反" : "闪避") + " · " + battle.CurrentActor.nickname + "，指针进入亮区时出手", trialSmall);
            var rail = new Rect(134, 557, 700, 17);
            DrawRule(rail, new Color(.17f, .24f, .32f));
            DrawRule(new Rect(rail.x + opens * rail.width, rail.y, (closes - opens) * rail.width, rail.height),
                inside ? new Color(.68f, .92f, .60f) : gold);
            DrawRule(new Rect(rail.x + elapsed * rail.width - 3f, rail.y - 7f, 6f, rail.height + 14f), Color.white);

            bool confirm = GUI.Button(new Rect(862, 538, 281, 55), "出手 · Space", button);
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Space)
            {
                confirm = true;
                Event.current.Use();
            }
            if (confirm) FinishReaction(inside);
            return true;
        }

        private void FinishReaction(bool timed)
        {
            reactingBattle = null;
            Session.Act(pendingReaction, timed: timed);
        }
    }
}

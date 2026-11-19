using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private BattleSession revealedAwakening;
        private float awakeningRevealStarted;
        private bool awakeningRevealOpen;
        private Texture2D awakeningPortrait;

        private static Texture2D LoadAwakeningPortrait(string speciesId)
        {
            string portrait = speciesId switch
            {
                "moss-lumi" or "moss-lumi-evolved" => "AwakeningMossV1",
                "moatail" or "moatail-evolved" => "AwakeningTideV1",
                "crystal-gecko" or "crystal-gecko-evolved" => "AwakeningCrystalV1",
                _ => null
            };
            return portrait != null ? Resources.Load<Texture2D>("Art/Portraits/" + portrait) : null;
        }

        private bool DrawAwakeningReveal(BattleSession battle)
        {
            var starter = battle.AwakenedStarter;
            if (starter == null || battle.Outcome != BattleOutcome.Ongoing) return false;
            if (battle != revealedAwakening)
            {
                revealedAwakening = battle;
                awakeningRevealStarted = Time.unscaledTime;
                awakeningRevealOpen = true;
                awakeningPortrait = LoadAwakeningPortrait(starter.speciesId);
            }
            if (!awakeningRevealOpen) return false;

            float elapsed = Time.unscaledTime - awakeningRevealStarted;
            float appear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .8f));
            var glow = new Color(.48f, .78f, .97f);
            var warm = new Color(.96f, .78f, .48f);
            DrawRule(new Rect(0, 0, Width, Height), new Color(.026f, .056f, .095f, .86f));
            DrawRule(new Rect(106, 102, 1068, 516), new Color(.049f, .102f, .151f, .94f));
            DrawRule(new Rect(106, 102, 1068, 2), warm);
            DrawRule(new Rect(106, 616, 1068, 2), glow);
            DrawRule(new Rect(160, 302, 442, 1), new Color(.39f, .54f, .61f));

            GUI.Label(new Rect(158, 145, 442, 37), "灯塔终局 · 同行的回应", dialogueName);
            GUI.Label(new Rect(154, 192, 478, 82), starter.nickname,
                new GUIStyle(title) { fontSize = 49 });
            GUI.Label(new Rect(158, 256, 442, 45), "羁绊超进化", trialHeading);
            string response = Session.HasUnlitWick
                ? "手中的无焰灯芯亮了，照见那道熟悉的回声。最初的伙伴听见你的呼唤，唤醒了倒下的同伴。"
                : "旅人再次呼唤它。最初的伙伴接住回声，把倒下的同伴唤醒。";
            GUI.Label(new Rect(159, 321, 442, 124), response, dialogueBody);
            GUI.Label(new Rect(159, 448, 442, 67),
                "出战伙伴恢复至 65% 体力。初始伙伴率先行动，现可施展归航回响。", trialSmall);

            var portraitArea = new Rect(635, 130 + 14f * (1f - appear), 510, 451);
            if (appear > 0f)
            {
                DrawEchoRing(new Rect(684, 213, 424, 265), glow, .32f);
                Color previous = GUI.color;
                GUI.color = new Color(Mathf.Lerp(.37f, 1f, appear), Mathf.Lerp(.58f, 1f, appear), 1f, appear);
                DrawAwakeningPortrait(starter, portraitArea);
                GUI.color = previous;
            }

            if (elapsed >= .55f)
            {
                bool proceed = GUI.Button(new Rect(159, 540, 329, 51), "指挥反击 · Space / E", button);
                if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Space
                    || Event.current.keyCode == KeyCode.E || Event.current.keyCode == KeyCode.Return))
                {
                    proceed = true;
                    Event.current.Use();
                }
                if (proceed) awakeningRevealOpen = false;
            }
            return true;
        }

        private void DrawAwakeningPortrait(CreatureInstance starter, Rect area)
        {
            if (awakeningPortrait != null) GUI.DrawTexture(area, awakeningPortrait, ScaleMode.ScaleToFit, true);
            else DrawCreature(starter.speciesId, area, portrait: true);
        }
    }
}

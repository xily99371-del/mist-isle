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
        private Texture2D awakeningScene;
        private bool awakeningSceneOpen;

        private static string AwakeningFamily(string speciesId) => speciesId switch
        {
            "moss-lumi" or "moss-lumi-evolved" => "Moss",
            "moatail" or "moatail-evolved" => "Tide",
            "crystal-gecko" or "crystal-gecko-evolved" => "Crystal",
            _ => null
        };

        private static Texture2D LoadAwakeningPortrait(string speciesId)
        {
            string family = AwakeningFamily(speciesId);
            return family != null ? Resources.Load<Texture2D>("Art/Portraits/Awakening" + family + "V1") : null;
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
                string family = AwakeningFamily(starter.speciesId);
                awakeningScene = family != null ? Resources.Load<Texture2D>("Art/Cinematics/Awakening" + family + "CGV1") : null;
                awakeningSceneOpen = awakeningScene != null;
            }
            if (!awakeningRevealOpen) return false;

            float elapsed = Time.unscaledTime - awakeningRevealStarted;
            if (awakeningSceneOpen)
            {
                DrawAwakeningScene(starter, elapsed);
                return true;
            }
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
                ? "无焰灯芯亮了，照见熟悉的回声。\n伙伴听见你的呼唤，唤醒了倒下的同伴。"
                : "旅人再次呼唤它。\n最初的伙伴接住回声，唤醒了同伴。";
            GUI.Label(new Rect(159, 321, 442, 124), response, dialogueBody);
            GUI.Label(new Rect(159, 448, 442, 67),
                "出战伙伴恢复至 65% 体力。\n初始伙伴率先行动，可施展归航回响。", trialSmall);

            var portraitArea = new Rect(635, 130 + 14f * (1f - appear), 510, 451);
            if (appear > 0f)
            {
                DrawEchoRing(new Rect(684, 213, 424, 265), glow, .32f);
                Color previous = GUI.color;
                GUI.color = new Color(Mathf.Lerp(.37f, 1f, appear), Mathf.Lerp(.58f, 1f, appear), 1f, appear);
                DrawAwakeningPortrait(starter, portraitArea);
                GUI.color = previous;
            }

            if (elapsed >= .55f && ConfirmAwakening(new Rect(159, 540, 329, 51), "指挥反击 · Space / E"))
                awakeningRevealOpen = false;
            return true;
        }

        private void DrawAwakeningScene(CreatureInstance starter, float elapsed)
        {
            var canvas = new Rect(0, 0, Width, Height);
            float zoom = 1f + .033f * Mathf.SmoothStep(0f, 1f, elapsed / 4f);
            GUI.BeginGroup(canvas);
            GUI.DrawTexture(new Rect(Width * (1f - zoom) * .5f, Height * (1f - zoom) * .5f,
                Width * zoom, Height * zoom), awakeningScene, ScaleMode.ScaleAndCrop, false);
            GUI.EndGroup();
            DrawRule(new Rect(0, 591, Width, 129), new Color(.021f, .043f, .071f, .87f));
            DrawRule(new Rect(48, 601, 1184, 1), new Color(.88f, .75f, .50f, .8f));
            GUI.Label(new Rect(52, 610, 870, 36), "旅人  「" + starter.nickname + "，你听见了吗？」", dialogueName);
            GUI.Label(new Rect(52, 658, 870, 38), Session.HasUnlitWick
                ? "无焰灯芯映出一点微光。伙伴朝你抬起头，回应了呼唤。"
                : "在灯塔的静默里，最熟悉的声音终于得到回应。", dialogueBody);
            if (elapsed >= .9f && ConfirmAwakening(new Rect(959, 648, 272, 49), "继续 · Space / E"))
            {
                awakeningSceneOpen = false;
                awakeningScene = null;
                awakeningRevealStarted = Time.unscaledTime;
            }
            float fade = 1f - Mathf.SmoothStep(0f, 1f, elapsed / .82f);
            if (fade > 0f) DrawRule(canvas, new Color(.014f, .022f, .038f, fade));
        }

        private bool ConfirmAwakening(Rect bounds, string label)
        {
            if (GUI.Button(bounds, label, button)) return true;
            if (Event.current.type != EventType.KeyDown || (Event.current.keyCode != KeyCode.Space
                && Event.current.keyCode != KeyCode.E && Event.current.keyCode != KeyCode.Return)) return false;
            Event.current.Use();
            return true;
        }

        private void DrawAwakeningPortrait(CreatureInstance starter, Rect area)
        {
            if (awakeningPortrait != null) GUI.DrawTexture(area, awakeningPortrait, ScaleMode.ScaleToFit, true);
            else DrawCreature(starter.speciesId, area, portrait: true);
        }
    }
}

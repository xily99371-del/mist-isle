using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    /// <summary>A copy of one accepted action; later actions cannot rewrite its visual feedback.</summary>
    public sealed class BattleActionPresentation
    {
        public readonly BattleSession Battle;
        public readonly BattleAction Action;
        public readonly string ActorId, SpeciesId, SkillName;
        public readonly ElementType Element;
        public readonly int Sequence;
        public readonly BattleEffect[] Effects;
        public readonly bool IsSwap;

        public BattleActionPresentation(BattleSession battle, BattleAction action, CreatureInstance actor,
            string speciesId, ElementType element, bool isSwap = false, string skillName = null)
        {
            Battle = battle; Action = action; ActorId = actor?.instanceId;
            SpeciesId = speciesId; Element = element; IsSwap = isSwap; SkillName = skillName;
            Sequence = battle.ActionSequence;
            Effects = battle.LastEffects.ToArray();
        }
    }

    public sealed partial class ChapterInterface
    {
        private readonly Dictionary<string, Rect> battleActorAnchors = new Dictionary<string, Rect>();
        private GameSession battleEffectsSession;
        private BattleActionPresentation battlePresentation;
        private float battleEffectStarted;
        private Rect battleOpponentAnchor;
        private bool battleEffectSoundPlayed;
        private Texture2D battleGlow, battleRibbon;
        private GUIStyle battleEffectText, battleEffectCaption;
        private const float BattleEffectDuration = 1.24f;

        // Presentation gates only mouse/keyboard commands. Gameplay APIs remain synchronous for saves/tests.
        public bool BattleEffectsBusy => battlePresentation != null && Session != null
            && Session.Panel == GamePanel.Battle && battlePresentation.Battle == Session.Battle
            && Time.unscaledTime - battleEffectStarted < BattleEffectDuration;

        private bool BattleSkillCutInActive => BattleEffectsBusy && Time.unscaledTime - battleEffectStarted < .84f
            && (battlePresentation.Action == BattleAction.Skill || battlePresentation.Action == BattleAction.Resonance);

        private void Update()
        {
            if (battleEffectsSession != Session)
            {
                if (battleEffectsSession != null) battleEffectsSession.BattleActionPresented -= PresentBattleAction;
                battleEffectsSession = Session;
                if (battleEffectsSession != null) battleEffectsSession.BattleActionPresented += PresentBattleAction;
                battlePresentation = null;
                battleActorAnchors.Clear();
            }
            if (Session == null || Session.Panel != GamePanel.Battle
                || battlePresentation != null && battlePresentation.Battle != Session.Battle)
            { battlePresentation = null; battleActorAnchors.Clear(); return; }
            if (!BattleEffectsBusy || battleEffectSoundPlayed || Time.unscaledTime - battleEffectStarted < .15f) return;
            battleEffectSoundPlayed = true;
            if (!battlePresentation.Effects.Any(effect => effect.Kind == BattleEffectKind.Damage)) return;
            var source = Session.GetComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Art/Audio/attack");
            if (source != null && clip != null) source.PlayOneShot(clip, .42f);
        }

        private void OnDisable()
        {
            if (battleEffectsSession != null) battleEffectsSession.BattleActionPresented -= PresentBattleAction;
            battleEffectsSession = null;
            battlePresentation = null;
            battleActorAnchors.Clear();
            if (battleGlow != null) Destroy(battleGlow);
            if (battleRibbon != null) Destroy(battleRibbon);
            battleGlow = battleRibbon = null;
        }

        private void PresentBattleAction(BattleActionPresentation presentation)
        {
            if (battlePresentation != null && battlePresentation.Battle == presentation.Battle
                && battlePresentation.Sequence == presentation.Sequence) return;
            battlePresentation = presentation;
            battleEffectStarted = Time.unscaledTime;
            battleEffectSoundPlayed = false;
        }

        private void DrawAnimatedBattleOpponent(BattleSession battle, Rect area)
        {
            battleOpponentAnchor = area;
            DrawMovingBattleCreature(battle.Wild, area, false, true);
        }

        private void DrawAnimatedBattleCompanion(CreatureInstance creature, Rect area, bool awakened)
        {
            battleActorAnchors[creature.instanceId] = area;
            DrawMovingBattleCreature(creature, area, awakened, false);
        }

        private void DrawMovingBattleCreature(CreatureInstance creature, Rect area, bool awakened, bool enemy)
        {
            Color before = GUI.color;
            float clock = Time.unscaledTime;
            float age = clock - battleEffectStarted;
            float direction = enemy ? -1f : 1f;
            float lunge = 0f, recoil = 0f, evade = 0f, impactFlash = 0f;
            if (BattleEffectsBusy)
            {
                bool outgoing = !battlePresentation.IsSwap && battlePresentation.ActorId == creature.instanceId
                    && (battlePresentation.Action == BattleAction.Attack || battlePresentation.Action == BattleAction.Skill
                        || battlePresentation.Action == BattleAction.Resonance);
                if (outgoing) lunge = MotionEnvelope(age, 0f, .39f);
                foreach (var effect in battlePresentation.Effects)
                {
                    if (enemy && effect.Kind == BattleEffectKind.Damage && effect.SourceInstanceId == creature.instanceId)
                        lunge = Mathf.Max(lunge, MotionEnvelope(age, .45f, .32f));
                    if (effect.TargetInstanceId != creature.instanceId) continue;
                    float sinceHit = age - EffectDelay(effect);
                    if (effect.Kind == BattleEffectKind.Dodge)
                        evade = Mathf.Max(evade, MotionEnvelope(sinceHit, 0f, .44f));
                    if (effect.Kind == BattleEffectKind.Parry)
                        lunge = Mathf.Max(lunge, MotionEnvelope(sinceHit, 0f, .26f) * .64f);
                    if (effect.Kind != BattleEffectKind.Damage) continue;
                    recoil = Mathf.Max(recoil, MotionEnvelope(sinceHit, 0f, .29f));
                    if (sinceHit >= 0f && sinceHit < .24f) impactFlash = Mathf.Max(impactFlash, 1f - sinceHit / .24f);
                }
            }
            float idle = creature.currentHp > 0 ? Mathf.Sin(clock * 2.25f + (enemy ? 1.1f : area.x * .012f)) : 0f;
            area.y += idle * (enemy ? 2f : 1.35f);
            area.x += direction * (lunge * (enemy ? 27f : 37f) - recoil * 17f - evade * 42f);
            area.y -= lunge * 7f - evade * 14f;
            float stretch = 1f + lunge * .045f - recoil * .035f;
            area = ScaleBattleRect(area, stretch, 1f - lunge * .025f + recoil * .025f);
            if (lunge > .2f)
                for (int trail = 2; trail > 0; trail--)
                {
                    Rect echo = area; echo.x -= direction * trail * 11f * lunge;
                    GUI.color = new Color(before.r * .66f, before.g * .83f, before.b, before.a * .13f / trail);
                    DrawBattleCreatureImage(creature, echo, awakened);
                }
            if (impactFlash > 0f)
                GUI.color = new Color(before.r, before.g * (1f - .38f * impactFlash), before.b * (1f - .44f * impactFlash), before.a);
            else GUI.color = before;
            DrawBattleCreatureImage(creature, area, awakened);
            GUI.color = before;
        }

        private void DrawBattleCreatureImage(CreatureInstance creature, Rect area, bool awakened)
        {
            if (awakened) DrawAwakeningPortrait(creature, area);
            else DrawCreature(creature.speciesId, area);
        }

        private void DrawBattleActionEffects()
        {
            if (!BattleEffectsBusy || Event.current.type != EventType.Repaint) return;
            EnsureBattleEffectTextures();
            float age = Time.unscaledTime - battleEffectStarted;
            foreach (var effect in battlePresentation.Effects)
            {
                if (!TryBattleAnchor(effect.TargetInstanceId, out var target)) continue;
                float elapsed = age - EffectDelay(effect);
                if (elapsed < 0f || elapsed > .72f) continue;
                float t = elapsed / .72f;
                Color color = BattleElementColor(effect.Element);
                Vector2 hit = target.center;
                if (effect.Kind == BattleEffectKind.Damage)
                {
                    Vector2 from = TryBattleAnchor(effect.SourceInstanceId, out var origin) ? origin.center : hit + Vector2.left * 110f;
                    DrawBattleElementStrike(from, hit, effect.Element, t);
                    DrawBattleNumber(hit + new Vector2(0f, -target.height * .24f - t * 35f), "−" + effect.Amount,
                        new Color(1f, .93f, .76f, 1f - t * t));
                }
                else if (effect.Kind == BattleEffectKind.Heal || effect.Kind == BattleEffectKind.Awaken)
                {
                    color = effect.Kind == BattleEffectKind.Awaken ? new Color(1f, .85f, .47f) : new Color(.48f, 1f, .72f);
                    DrawBattleHalo(hit, new Vector2(target.width * .48f, target.height * .40f), t, color, true);
                    if (effect.Amount > 0) DrawBattleNumber(hit + new Vector2(0f, -target.height * .05f - t * 34f), "+" + effect.Amount,
                        new Color(color.r, color.g, color.b, 1f - t * t));
                }
                else if (effect.Kind == BattleEffectKind.Guard || effect.Kind == BattleEffectKind.Parry
                    || effect.Kind == BattleEffectKind.Dodge || effect.Kind == BattleEffectKind.GuardBreak)
                {
                    string feedback = effect.Kind switch
                    {
                        BattleEffectKind.Parry => "精准防反",
                        BattleEffectKind.Dodge => "闪避成功",
                        BattleEffectKind.GuardBreak => "架势击破",
                        _ => "护卫"
                    };
                    bool impactful = effect.Kind == BattleEffectKind.Parry || effect.Kind == BattleEffectKind.GuardBreak;
                    var reactionColor = impactful ? new Color(1f, .81f, .41f) : new Color(.56f, .87f, 1f);
                    DrawBattleHalo(hit, new Vector2(target.width * .48f, target.height * .48f), t, reactionColor, impactful);
                    DrawBattleNumber(hit + new Vector2(0f, target.height * .28f - 14f * t), feedback,
                        new Color(reactionColor.r, reactionColor.g, reactionColor.b, 1f - t));
                }
                else
                {
                    DrawBattleHalo(hit, new Vector2(target.width * .40f, target.height * .32f), t, color, false);
                    DrawBattleNumber(hit + new Vector2(0f, target.height * .24f - 15f * t),
                        effect.Kind == BattleEffectKind.Root ? "缠绕" : "弱化", new Color(color.r, color.g, color.b, 1f - t));
                }
            }
            if (battlePresentation.Action == BattleAction.Feed || battlePresentation.Action == BattleAction.Capture)
            {
                Vector2 from = TryBattleAnchor(battlePresentation.ActorId, out var feeder)
                    ? feeder.center : battleActorAnchors.Values.FirstOrDefault().center;
                Vector2 to = battleOpponentAnchor.center;
                float travel = Mathf.Clamp01(age / .5f);
                Vector2 point = Vector2.Lerp(from, to, travel) + Vector2.up * Mathf.Sin(travel * Mathf.PI) * 65f;
                DrawBattleGlow(point, 19f + 7f * Mathf.Sin(age * 13f), new Color(.98f, .79f, .44f, Mathf.Clamp01(1.1f - age)));
                if (age > .4f) DrawBattleHalo(to, new Vector2(74, 54), (age - .4f) / .76f, new Color(.99f, .83f, .53f), false);
            }
            if (battlePresentation.Action == BattleAction.Skill || battlePresentation.Action == BattleAction.Resonance)
                DrawBattleSkillCutIn(age);
            if (battlePresentation.Action == BattleAction.Resonance && age >= .12f
                && TryBattleAnchor(battlePresentation.ActorId, out var resonating))
            {
                float t = Mathf.Clamp01((age - .12f) / .94f);
                Color gold = new Color(1f, .84f, .43f, Mathf.Sin(t * Mathf.PI) * .88f);
                Vector2 from = resonating.center, to = battleOpponentAnchor.center;
                Vector2 span = to - from;
                Vector2 perpendicular = new Vector2(-span.normalized.y, span.normalized.x);
                for (int echo = -1; echo <= 1; echo += 2)
                {
                    Vector2 previous = from;
                    for (int segment = 1; segment <= 14; segment++)
                    {
                        float u = segment / 14f;
                        Vector2 point = Vector2.Lerp(from, to, u)
                            + perpendicular * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * 7f - t * 8f) * 26f * echo;
                        DrawBattleLightLine(previous, point, 11f, gold);
                        previous = point;
                    }
                }
                DrawBattleHalo(to, new Vector2(117, 77), t, new Color(1f, .87f, .51f), false);
            }
        }

        private void DrawBattleSkillCutIn(float age)
        {
            float opacity = Mathf.Clamp01(age / .10f) * Mathf.Clamp01((.84f - age) / .22f);
            if (opacity <= 0f) return;
            Color previous = GUI.color;
            Color tint = BattleElementColor(battlePresentation.Element);
            float slide = 16f * (1f - Mathf.Clamp01(age / .20f));
            var ribbon = new Rect(110, 178, 1048, 45);
            DrawRule(ribbon, new Color(.06f, .14f, .20f, opacity * .94f));
            DrawRule(new Rect(ribbon.x, ribbon.y, 3, ribbon.height), new Color(tint.r, tint.g, tint.b, opacity));
            Rect portrait = new Rect(128f - slide, 177f, 96f, 46f);
            DrawBattleGlow(portrait.center, 53f, new Color(tint.r, tint.g, tint.b, opacity * .36f));
            GUI.color = new Color(1f, 1f, 1f, opacity * .86f);
            var awakened = battlePresentation.Action == BattleAction.Resonance ? battlePresentation.Battle.AwakenedStarter : null;
            if (awakened != null) DrawAwakeningPortrait(awakened, portrait);
            else if (!string.IsNullOrEmpty(battlePresentation.SpeciesId)) DrawCreature(battlePresentation.SpeciesId, portrait, portrait: true);
            string label = battlePresentation.Action == BattleAction.Resonance ? "归航回响"
                : battlePresentation.SkillName ?? BattleSkillCaption(battlePresentation.Element);
            GUI.color = previous;
            if (battleEffectCaption == null) battleEffectCaption = new GUIStyle(heading) { fontSize = 25, alignment = TextAnchor.MiddleLeft };
            battleEffectCaption.normal.textColor = new Color(1f, .96f, .84f, opacity);
            GUI.Label(new Rect(230f - slide, 179f, 420f, 44f), label, battleEffectCaption);
        }

        private void DrawBattleElementStrike(Vector2 from, Vector2 hit, ElementType element, float t)
        {
            Color tint = BattleElementColor(element);
            float fade = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            if (t < .45f)
            {
                float head = Mathf.Clamp01(t / .28f);
                Vector2 tip = Vector2.Lerp(from, hit, head);
                Vector2 tail = Vector2.Lerp(from, hit, Mathf.Max(0f, head - .28f));
                Vector2 perpendicular = new Vector2(-(hit - from).normalized.y, (hit - from).normalized.x);
                for (int strand = 0; strand < (element == ElementType.Tide || element == ElementType.Verdant ? 3 : 1); strand++)
                {
                    Vector2 previous = tail;
                    for (int segment = 1; segment <= 8; segment++)
                    {
                        float u = segment / 8f;
                        Vector2 point = Vector2.Lerp(tail, tip, u) + perpendicular
                            * Mathf.Sin(u * Mathf.PI * 2f + t * 9f + strand * 2f) * (element == ElementType.Verdant ? 10f : 6f);
                        DrawBattleLightLine(previous, point, element == ElementType.Crystal ? 8f : 5f, new Color(tint.r, tint.g, tint.b, fade * .92f));
                        previous = point;
                    }
                }
            }
            DrawBattleGlow(hit, 26f + Mathf.Sin(t * Mathf.PI) * 42f, new Color(tint.r, tint.g, tint.b, fade * .55f));
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 2.39996f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 spark = hit + direction * (12f + 75f * t) + Vector2.up * (element == ElementType.Ember ? t * 33f : 0f);
                DrawBattleLightLine(spark - direction * (element == ElementType.Crystal ? 16f : 8f), spark,
                    element == ElementType.Verdant ? 7f : 4f, new Color(tint.r, tint.g, tint.b, fade * .86f));
            }
        }

        private void DrawBattleHalo(Vector2 center, Vector2 radii, float t, Color tint, bool rising)
        {
            float opacity = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            for (int i = 0; i < 22; i++)
            {
                float angle = i * Mathf.PI * 2f / 22f + t * 2.3f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y)
                    * (.82f + .25f * t);
                if (rising) point.y -= t * 24f;
                DrawBattleGlow(point, 10f, new Color(tint.r, tint.g, tint.b, opacity * .68f));
            }
        }

        private void DrawBattleNumber(Vector2 point, string text, Color tint)
        {
            if (battleEffectText == null) battleEffectText = new GUIStyle(heading) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            Rect area = new Rect(point.x - 70f, point.y - 21f, 140f, 42f);
            battleEffectText.normal.textColor = new Color(.04f, .08f, .12f, tint.a);
            GUI.Label(new Rect(area.x + 2, area.y + 2, area.width, area.height), text, battleEffectText);
            battleEffectText.normal.textColor = tint;
            GUI.Label(area, text, battleEffectText);
        }

        private bool TryBattleAnchor(string id, out Rect area)
        {
            area = default;
            if (Session?.Battle != null && id == Session.Battle.Wild.instanceId)
            { area = battleOpponentAnchor; return area.width > 0f; }
            return id != null && battleActorAnchors.TryGetValue(id, out area);
        }

        private float EffectDelay(BattleEffect effect) => battlePresentation != null
            && effect.SourceInstanceId == battlePresentation.Battle.Wild.instanceId ? .48f : .13f;

        private void EnsureBattleEffectTextures()
        {
            if (battleGlow != null) return;
            battleGlow = new Texture2D(48, 48, TextureFormat.RGBA32, false) { name = "Battle radial light", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            battleRibbon = new Texture2D(48, 12, TextureFormat.RGBA32, false) { name = "Battle soft light ribbon", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f)) / 24f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2.2f);
                battleGlow.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            for (int y = 0; y < 12; y++) for (int x = 0; x < 48; x++)
                battleRibbon.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Sin((x + .5f) / 48f * Mathf.PI)
                    * Mathf.Pow(Mathf.Sin((y + .5f) / 12f * Mathf.PI), 2f)));
            battleGlow.Apply(false, true); battleRibbon.Apply(false, true);
        }

        private void DrawBattleGlow(Vector2 center, float diameter, Color tint)
        {
            Color previous = GUI.color; GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - diameter * .5f, center.y - diameter * .5f, diameter, diameter), battleGlow);
            GUI.color = previous;
        }

        private void DrawBattleLightLine(Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 span = to - from;
            if (span.sqrMagnitude < .01f) return;
            Matrix4x4 matrix = GUI.matrix;
            Color previous = GUI.color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg, from);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(from.x, from.y - width * .5f, span.magnitude, width), battleRibbon);
            GUI.color = previous; GUI.matrix = matrix;
        }

        private static float MotionEnvelope(float age, float start, float length)
            => age < start || age > start + length ? 0f : Mathf.Sin((age - start) / length * Mathf.PI);
        private static Rect ScaleBattleRect(Rect area, float x, float y)
            => new Rect(area.center.x - area.width * x * .5f, area.yMax - area.height * y, area.width * x, area.height * y);
        private static string BattleSkillCaption(ElementType element) => element switch
        {
            ElementType.Verdant => "藤光", ElementType.Tide => "潮汐",
            ElementType.Crystal => "晶能爆发", ElementType.Ember => "焰火共鸣", ElementType.Gale => "风息共鸣",
            ElementType.Stone => "岩土共鸣", ElementType.Umbral => "幽影共鸣", ElementType.Radiant => "辉光共鸣", _ => "伙伴共鸣"
        };
        private static Color BattleElementColor(ElementType element) => element switch
        {
            ElementType.Verdant => new Color(.48f, .96f, .49f), ElementType.Tide => new Color(.42f, .85f, 1f),
            ElementType.Crystal => new Color(.85f, .65f, 1f), ElementType.Ember => new Color(1f, .53f, .22f),
            ElementType.Gale => new Color(.72f, 1f, .95f), ElementType.Stone => new Color(.91f, .74f, .49f),
            ElementType.Umbral => new Color(.68f, .49f, .92f), ElementType.Radiant => new Color(1f, .9f, .49f),
            _ => new Color(.98f, .94f, .82f)
        };
    }
}

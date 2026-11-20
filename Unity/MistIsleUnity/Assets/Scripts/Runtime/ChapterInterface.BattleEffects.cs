using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public enum BattlePresentationPhase { Idle, Windup, Launch, Impact, Return, OpponentWindup, OpponentLaunch, OpponentImpact, Recovery }

    public sealed class BattleVisualSnapshot
    {
        public readonly Dictionary<string, int> Health = new Dictionary<string, int>();
        public readonly Dictionary<string, int> Maximum = new Dictionary<string, int>();
        public readonly Dictionary<string, string> Species = new Dictionary<string, string>();
        public readonly Dictionary<string, int> Levels = new Dictionary<string, int>();
        public readonly BattleOutcome Outcome;
        public readonly FinalBossStage FinalStage;
        public readonly int Guard;

        private BattleVisualSnapshot(BattleSession battle)
        {
            Outcome = battle.Outcome;
            FinalStage = battle.FinalStage;
            Guard = battle.BossGuard;
        }
        public static BattleVisualSnapshot Capture(BattleSession battle, PartyRoster party,
            IReadOnlyDictionary<string, CreatureSpecies> catalog)
        {
            var snapshot = new BattleVisualSnapshot(battle);
            foreach (var creature in party.Members.Concat(new[] { battle.Wild }))
            {
                snapshot.Health[creature.instanceId] = creature.currentHp;
                snapshot.Maximum[creature.instanceId] = CreatureInstance.MaxHp(catalog[creature.speciesId], creature.level);
                snapshot.Species[creature.instanceId] = creature.speciesId;
                snapshot.Levels[creature.instanceId] = creature.level;
            }
            return snapshot;
        }
    }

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
        public readonly BattleVisualSnapshot Before;
        public readonly int ResponseEffectIndex;
        public readonly int LastResponseHit;
        public readonly float GuardChangesAt;
        public bool HasResponse => ResponseEffectIndex >= 0;
        public float Duration => HasResponse ? ResponseImpact(LastResponseHit) + .66f : 1.25f;
        public const float PlayerImpact = .61f;
        public const float OpponentImpact = 1.52f;
        public const float ResponseHitInterval = .24f;

        public BattleActionPresentation(BattleSession battle, BattleAction action, CreatureInstance actor,
            string speciesId, ElementType element, bool isSwap = false, string skillName = null, BattleVisualSnapshot before = null)
        {
            Battle = battle; Action = action; ActorId = actor?.instanceId;
            SpeciesId = speciesId; Element = element; IsSwap = isSwap; SkillName = skillName;
            Sequence = battle.ActionSequence;
            Effects = battle.LastEffects.ToArray();
            Before = before;
            ResponseEffectIndex = Array.FindIndex(Effects, effect =>
                effect.Kind == BattleEffectKind.Damage && effect.SourceInstanceId == battle.Wild.instanceId
                || effect.Kind == BattleEffectKind.Dodge || effect.Kind == BattleEffectKind.Parry);
            LastResponseHit = Mathf.Max(0, Effects.Select(effect => effect.ReactionHitIndex).DefaultIfEmpty(-1).Max());
            int guardBreak = Array.FindIndex(Effects, effect => effect.Kind == BattleEffectKind.GuardBreak);
            int firstParry = Array.FindIndex(Effects, effect => effect.Kind == BattleEffectKind.Parry);
            GuardChangesAt = guardBreak >= 0 ? ImpactAt(guardBreak)
                : before?.Guard == 0 && battle.BossGuard > 0 && HasResponse ? ResponseImpact(LastResponseHit) + .19f
                : firstParry >= 0 ? ImpactAt(firstParry) : PlayerImpact;
        }

        public static float ResponseImpact(int hitIndex) => OpponentImpact + Mathf.Max(0, hitIndex) * ResponseHitInterval;
        public float ImpactAt(int index) => HasResponse && index >= ResponseEffectIndex
            ? ResponseImpact(Effects[index].ReactionHitIndex) : PlayerImpact;
    }

    public sealed partial class ChapterInterface
    {
        private readonly Dictionary<string, Rect> battleActorAnchors = new Dictionary<string, Rect>();
        private GameSession battleEffectsSession;
        private BattleActionPresentation battlePresentation;
        private float battleEffectStarted;
        private Rect battleOpponentAnchor;
        private bool battleWindupSoundPlayed, battleImpactSoundPlayed, battleResponseSoundPlayed;
        private Texture2D battleGlow, battleRibbon, battleLeaf;
        private GUIStyle battleEffectText, battleEffectCaption;
        private float BattleEffectAge => Mathf.Max(0f, Time.unscaledTime - battleEffectStarted);

        // Presentation gates only mouse/keyboard commands. Gameplay APIs remain synchronous for saves/tests.
        public bool BattleEffectsBusy => battlePresentation != null && Session != null
            && Session.Panel == GamePanel.Battle && battlePresentation.Battle == Session.Battle
            && BattleEffectAge < battlePresentation.Duration;

        public BattleOutcome DisplayedBattleOutcome => BattleEffectsBusy
            ? battlePresentation.Before?.Outcome ?? BattleOutcome.Ongoing : Session?.Battle?.Outcome ?? BattleOutcome.Ongoing;

        private int DisplayedBattleGuard => BattleEffectsBusy && battlePresentation.Before != null
            && BattleEffectAge < battlePresentation.GuardChangesAt ? battlePresentation.Before.Guard : Session?.Battle?.BossGuard ?? 0;

        public FinalBossStage DisplayedBattleFinalStage => BattleEffectsBusy && battlePresentation.Before != null
            && BattleEffectAge < (battlePresentation.Battle.FinalStage == FinalBossStage.Silence
                ? BattleActionPresentation.OpponentImpact : BattleActionPresentation.PlayerImpact)
                ? battlePresentation.Before.FinalStage : Session?.Battle?.FinalStage ?? FinalBossStage.None;
        public BattlePresentationPhase PresentationPhase => !BattleEffectsBusy ? BattlePresentationPhase.Idle
            : BattleEffectAge < .24f ? BattlePresentationPhase.Windup
            : BattleEffectAge < .61f ? BattlePresentationPhase.Launch
            : BattleEffectAge < .73f ? BattlePresentationPhase.Impact
            : BattleEffectAge < 1.02f ? BattlePresentationPhase.Return
            : !battlePresentation.HasResponse ? BattlePresentationPhase.Recovery
            : BattleEffectAge < 1.25f ? BattlePresentationPhase.OpponentWindup
            : BattleEffectAge < 1.52f ? BattlePresentationPhase.OpponentLaunch
            : BattleEffectAge < 1.64f ? BattlePresentationPhase.OpponentImpact : BattlePresentationPhase.Recovery;

        public int DisplayedBattleHp(CreatureInstance creature)
        {
            if (creature == null) return 0;
            if (!BattleEffectsBusy || battlePresentation.Before == null
                || !battlePresentation.Before.Health.TryGetValue(creature.instanceId, out int health)) return creature.currentHp;
            for (int i = 0; i < battlePresentation.Effects.Length; i++)
            {
                var effect = battlePresentation.Effects[i];
                if (effect.TargetInstanceId != creature.instanceId || BattleEffectAge < battlePresentation.ImpactAt(i)) continue;
                if (effect.Kind == BattleEffectKind.Damage) health -= effect.Amount;
                else if (effect.Kind == BattleEffectKind.Heal) health += effect.Amount;
            }
            return Mathf.Clamp(health, 0, DisplayedBattleMaxHp(creature));
        }

        public int DisplayedBattleMaxHp(CreatureInstance creature)
        {
            if (creature == null || Session == null) return 0;
            return BattleEffectsBusy && battlePresentation.Before != null
                && battlePresentation.Before.Maximum.TryGetValue(creature.instanceId, out int maximum) ? maximum
                : CreatureInstance.MaxHp(Session.Catalog[creature.speciesId], creature.level);
        }

        public string DisplayedBattleSpeciesId(CreatureInstance creature) => BattleEffectsBusy && battlePresentation.Before != null
            && battlePresentation.Before.Species.TryGetValue(creature.instanceId, out var speciesId) ? speciesId : creature.speciesId;
        public int DisplayedBattleLevel(CreatureInstance creature) => BattleEffectsBusy && battlePresentation.Before != null
            && battlePresentation.Before.Levels.TryGetValue(creature.instanceId, out int level) ? level : creature.level;

        private bool BattleSkillCutInActive => BattleEffectsBusy && BattleEffectAge < .58f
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
            UpdateBattleReactionControls();
            UpdateBattleFollowUp();
            if (!BattleEffectsBusy) return;
            if (!battleWindupSoundPlayed && BattleEffectAge >= .20f)
            {
                battleWindupSoundPlayed = true;
                PlayBattleEffectAudio(battlePresentation.Action == BattleAction.ShellCalm ? "interact" : "dash", .15f);
            }
            if (!battleImpactSoundPlayed && BattleEffectAge >= BattleActionPresentation.PlayerImpact)
            {
                battleImpactSoundPlayed = true;
                PlayBattleEffectAudio(battlePresentation.Effects.Any(effect => effect.Kind == BattleEffectKind.Damage)
                    ? "attack" : "pickup", .36f);
            }
            if (battlePresentation.HasResponse && !battleResponseSoundPlayed && BattleEffectAge >= BattleActionPresentation.OpponentImpact)
            { battleResponseSoundPlayed = true; PlayBattleEffectAudio("hurt", .25f); }
        }

        private void PlayBattleEffectAudio(string key, float volume)
        {
            var source = Session.GetComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Art/Audio/" + key);
            if (source != null && clip != null) source.PlayOneShot(clip, volume);
        }

        private void OnDisable()
        {
            if (battleEffectsSession != null) battleEffectsSession.BattleActionPresented -= PresentBattleAction;
            battleEffectsSession = null;
            battlePresentation = null;
            battleActorAnchors.Clear();
            if (battleGlow != null) Destroy(battleGlow);
            if (battleRibbon != null) Destroy(battleRibbon);
            if (battleLeaf != null) Destroy(battleLeaf);
            battleGlow = battleRibbon = battleLeaf = null;
        }

        private void PresentBattleAction(BattleActionPresentation presentation)
        {
            if (battlePresentation != null && battlePresentation.Battle == presentation.Battle
                && battlePresentation.Sequence == presentation.Sequence) return;
            if (presentation.Effects.Length == 0 && (presentation.Action == BattleAction.Dodge || presentation.Action == BattleAction.Parry))
            {
                battlePresentation = null;
                return;
            }
            battlePresentation = presentation;
            battleEffectStarted = Time.unscaledTime;
            battleWindupSoundPlayed = battleImpactSoundPlayed = battleResponseSoundPlayed = false;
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
            if (Event.current.type != EventType.Repaint) return;
            Color before = GUI.color;
            float age = BattleEffectAge;
            float direction = enemy ? -1f : 1f;
            float lunge = 0f, recoil = 0f, evade = 0f, impactFlash = 0f, windup = 0f;
            Vector2 displacement = ReactionPreviewMotion(creature, area, enemy) + FollowUpPreviewMotion(creature, area, enemy);
            BattleSpritePose pose = FollowUpActive
                ? ReadFollowUpSpritePose(creature, enemy, out float poseProgress, out bool reversed)
                : ReadReactionSpritePose(creature, enemy, out poseProgress, out reversed);
            bool parryContact = false;
            bool parryRecovery = false;
            if (BattleEffectsBusy)
            {
                if (enemy && age >= BattleActionPresentation.PlayerImpact && age < 1.17f
                    && (battlePresentation.Action is BattleAction.Feed or BattleAction.ShellCalm
                        || battlePresentation.Action == BattleAction.Capture && battlePresentation.Battle.Outcome == BattleOutcome.Captured))
                {
                    pose = BattleSpritePose.Calm;
                    poseProgress = Mathf.InverseLerp(BattleActionPresentation.PlayerImpact, 1.05f, age);
                }
                bool outgoing = !battlePresentation.IsSwap && battlePresentation.ActorId == creature.instanceId
                    && (battlePresentation.Action == BattleAction.Attack || battlePresentation.Action == BattleAction.Skill
                        || battlePresentation.Action == BattleAction.Resonance || battlePresentation.Action == BattleAction.FollowUp);
                if (outgoing)
                {
                    if (age < .24f)
                    {
                        pose = BattleSpritePose.Windup;
                        poseProgress = age / .24f;
                    }
                    else if (age < .83f)
                    {
                        pose = BattleSpritePose.Strike;
                        poseProgress = Mathf.InverseLerp(.24f, .77f, age);
                    }
                    else if (age < 1.02f)
                    {
                        pose = BattleSpritePose.Recover;
                        poseProgress = Mathf.InverseLerp(.83f, 1.02f, age);
                    }
                    lunge = BattleDashProgress(age, .24f, .61f, .73f, 1.02f);
                    windup = MotionEnvelope(age, 0f, .24f);
                    bool closeAttack = battlePresentation.Action is BattleAction.Attack or BattleAction.FollowUp;
                    float distance = closeAttack && battleOpponentAnchor.width > 0f
                        ? Mathf.Max(54f, battleOpponentAnchor.center.x - battleOpponentAnchor.width * .25f
                            - area.width * .30f - area.center.x) : 38f;
                    displacement.x += lunge * distance - windup * 12f;
                    displacement.y += closeAttack ? lunge * (battleOpponentAnchor.yMax - area.yMax)
                        - Mathf.Sin(lunge * Mathf.PI) * 36f : -lunge * 11f;
                }
                if (enemy && battlePresentation.HasResponse)
                {
                    var hits = battlePresentation.Effects.Where(effect => effect.Kind == BattleEffectKind.Dodge
                        || effect.SourceInstanceId == creature.instanceId && effect.Kind == BattleEffectKind.Damage).ToArray();
                    bool sweep = hits.Length > 1 || creature.speciesId == "tidal-warden" || creature.speciesId == "crystal-warden";
                    if (hits.Length > 0)
                    {
                        int responseHit = Mathf.Clamp(Mathf.FloorToInt((age - 1.35f) /
                            BattleActionPresentation.ResponseHitInterval), 0, battlePresentation.LastResponseHit);
                        float beat = age - responseHit * BattleActionPresentation.ResponseHitInterval;
                        lunge = BattleDashProgress(beat, responseHit == 0 ? 1.25f : 1.35f, 1.52f, 1.64f, 1.98f);
                        windup = MotionEnvelope(beat, 1.02f, .23f);
                        if (beat >= 1.02f && beat < 1.25f)
                        {
                            pose = BattleSpritePose.Windup;
                            poseProgress = Mathf.InverseLerp(1.02f, 1.25f, beat);
                        }
                        else if (beat >= 1.25f && beat < 1.70f)
                        {
                            pose = BattleSpritePose.Strike;
                            poseProgress = Mathf.InverseLerp(1.25f, 1.70f, beat);
                        }
                        else if (beat >= 1.70f && beat < 1.98f)
                        {
                            pose = BattleSpritePose.Recover;
                            poseProgress = Mathf.InverseLerp(1.70f, 1.98f, beat);
                        }
                        float distance = 44f;
                        if (!sweep && TryBattleAnchor(hits[0].TargetInstanceId, out var victim))
                            distance = Mathf.Max(45f, area.center.x - victim.center.x - victim.width * .30f - area.width * .25f);
                        displacement.x -= lunge * distance - windup * 15f;
                        displacement.y -= Mathf.Sin(lunge * Mathf.PI) * (sweep ? 10f : 27f);
                    }
                }
                for (int i = 0; i < battlePresentation.Effects.Length; i++)
                {
                    var effect = battlePresentation.Effects[i];
                    float sinceHit = age - battlePresentation.ImpactAt(i);
                    if (effect.Kind == BattleEffectKind.Parry && sinceHit >= 0f && sinceHit < .34f
                        && (enemy || effect.TargetInstanceId == creature.instanceId))
                    {
                        parryContact |= sinceHit < .19f;
                        parryRecovery = !enemy;
                    }
                    if (effect.TargetInstanceId != creature.instanceId) continue;
                    if (effect.Kind == BattleEffectKind.Dodge)
                    {
                        evade = Mathf.Max(evade, MotionEnvelope(sinceHit + .12f, 0f, .55f));
                        if (sinceHit >= 0f && sinceHit < .19f)
                        {
                            pose = BattleSpritePose.Roll;
                            poseProgress = sinceHit / .19f;
                            reversed = reactionRollDirection < 0f;
                        }
                    }
                    if (effect.Kind == BattleEffectKind.Parry)
                        displacement.x += MotionEnvelope(sinceHit, 0f, .34f) * 29f;
                    if (effect.Kind != BattleEffectKind.Damage) continue;
                    if (sinceHit >= 0f && sinceHit < .34f)
                    {
                        float kick = sinceHit < .10f ? 1f : Mathf.Pow(1f - (sinceHit - .10f) / .24f, 2f);
                        recoil = Mathf.Max(recoil, kick);
                        impactFlash = Mathf.Max(impactFlash, 1f - sinceHit / .34f);
                        if (sinceHit < .19f)
                        {
                            pose = BattleSpritePose.Hurt;
                            poseProgress = sinceHit / .19f;
                        }
                    }
                }
            }
            if (parryContact)
            {
                pose = enemy ? BattleSpritePose.Hurt : BattleSpritePose.Parry;
                poseProgress = 1f;
                if (!enemy) impactFlash *= .35f;
            }
            else if (parryRecovery && pose == BattleSpritePose.Rest) pose = BattleSpritePose.Recover;
            if (enemy && !FollowUpActive && (pose == BattleSpritePose.Rest || pose == BattleSpritePose.Hurt)
                && Session.Battle.BossGuardMax > 0 && DisplayedBattleGuard == 0
                && LoadBattleSprite(DisplayedBattleSpeciesId(creature), BattleSpritePose.Stagger) != null)
            {
                pose = BattleSpritePose.Stagger;
                poseProgress = 0f;
            }
            if (pose == BattleSpritePose.Rest && DisplayedBattleHp(creature) > 0)
                poseProgress = Mathf.Repeat(Time.unscaledTime * 1.75f, 1f);
            area.x += displacement.x + direction * (-recoil * 29f - evade * 98f);
            EnsureBattleEffectTextures();
            GUI.color = new Color(.025f, .045f, .052f, before.a * (enemy ? .48f : .40f));
            float span = area.width * (enemy ? .73f : .54f);
            float floor = area.yMax + (FollowUpActive && creature == followUpActor ? displacement.y : 0f);
            GUI.DrawTexture(new Rect(area.center.x - span * .5f, floor - 15f, span, 30f), battleGlow);
            GUI.color = before;
            area.y += displacement.y - evade * 32f;
            if (impactFlash > 0f)
                GUI.color = new Color(before.r, before.g * (1f - .38f * impactFlash), before.b * (1f - .44f * impactFlash), before.a);
            else GUI.color = before;
            DrawBattleCreatureImage(creature, area, awakened, enemy, pose, poseProgress, reversed);
            GUI.color = before;
        }

        private int SampleBattleFrame(string speciesId, BattleSpritePose pose, float progress)
        {
            int count = BattleFrameCount(speciesId, pose);
            return Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(progress) * count), 0, Mathf.Max(0, count - 1));
        }

        private void DrawBattleCreatureImage(CreatureInstance creature, Rect area, bool awakened, bool enemy,
            BattleSpritePose pose, float progress, bool reversed)
        {
            string speciesId = DisplayedBattleSpeciesId(creature);
            bool awakeningHasLanded = !BattleEffectsBusy || battlePresentation.Action != BattleAction.Continue
                || BattleEffectAge >= BattleActionPresentation.PlayerImpact;
            if (awakened && awakeningHasLanded)
            {
                string awakenedId = BattleSpriteClips.AwakenedId(speciesId);
                if (awakenedId != null && BattleSpriteClips.GetFrames(awakenedId, BattleSpritePose.Rest).Length > 0)
                {
                    speciesId = awakenedId;
                    float height = area.height * 1.16f;
                    area = new Rect(area.x, area.yMax - height, area.width, height);
                }
                else
                {
                    DrawAwakeningPortrait(creature, area);
                    return;
                }
            }

            DrawBattleSprite(speciesId, area, enemy, pose, SampleBattleFrame(speciesId, pose, progress), reversed);
        }

        private void DrawBattleActionEffects()
        {
            if (!BattleEffectsBusy || Event.current.type != EventType.Repaint) return;
            EnsureBattleEffectTextures();
            float age = BattleEffectAge;
            DrawBattleLaunches(age);
            for (int effectIndex = 0; effectIndex < battlePresentation.Effects.Length; effectIndex++)
            {
                var effect = battlePresentation.Effects[effectIndex];
                if (!TryBattleAnchor(effect.TargetInstanceId, out var target)) continue;
                float elapsed = age - battlePresentation.ImpactAt(effectIndex);
                if (elapsed < 0f || elapsed > .64f) continue;
                float t = elapsed / .64f;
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
                    if (effect.Kind == BattleEffectKind.Dodge)
                        for (int echo = 0; echo < 4; echo++)
                            DrawBattleLightLine(hit + new Vector2(-35f - echo * 18f, -13f + echo * 13f),
                                hit + new Vector2(35f - echo * 18f, -13f + echo * 13f), 5f,
                                new Color(.7f, .94f, 1f, (1f - t) * .7f));
                    else DrawBattleShield(hit, new Vector2(target.width * .43f, target.height * .47f), t, reactionColor);
                    if (impactful)
                        DrawBattleElementStrike(hit + Vector2.left * 75f, hit, ElementType.Radiant, t);
                    DrawBattleNumber(hit + new Vector2(0f, target.height * .28f - 14f * t), feedback,
                        new Color(reactionColor.r, reactionColor.g, reactionColor.b, 1f - t));
                }
                else if (effect.Kind == BattleEffectKind.PrismRelay)
                {
                    var prismColor = new Color(.74f, .84f, 1f, 1f - t);
                    DrawBattleHalo(hit, new Vector2(target.width * .55f, target.height * .42f), t, prismColor, true);
                    DrawBattleNumber(hit + new Vector2(0f, target.height * .44f + 12f - t * 14f),
                        "棱镜协练 · 架势 −" + effect.Amount, prismColor);
                }
                else if (effect.Kind == BattleEffectKind.Calm)
                {
                    var tint = new Color(.93f, .80f, .57f, 1f - t);
                    DrawBattleHalo(hit, new Vector2(target.width * .42f, target.height * .34f), t, tint, false);
                    DrawBattleNumber(new Vector2(hit.x, target.y - 6f - 8f * t), "已安抚", tint);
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
                float travel = Mathf.Clamp01((age - .24f) / .37f);
                Vector2 point = Vector2.Lerp(from, to, travel) + Vector2.up * Mathf.Sin(travel * Mathf.PI) * 65f;
                if (age < .61f) DrawBattleGlow(point, 29f + 7f * Mathf.Sin(age * 13f), new Color(.98f, .79f, .44f, .92f));
                else DrawBattleHalo(to, new Vector2(74, 54), (age - .61f) / .64f, new Color(.99f, .83f, .53f), false);
            }
            if (battlePresentation.Action == BattleAction.ShellCalm && age < BattleActionPresentation.PlayerImpact
                && TryBattleAnchor(battlePresentation.ActorId, out var listener))
            {
                var sound = new Color(.98f, .81f, .56f, .85f);
                float travel = Mathf.InverseLerp(.17f, BattleActionPresentation.PlayerImpact, age);
                Vector2 point = Vector2.Lerp(listener.center, battleOpponentAnchor.center, travel);
                DrawBattleHalo(point, new Vector2(39f, 28f), travel * .72f, sound, false);
            }
            if (battlePresentation.Action == BattleAction.Skill || battlePresentation.Action == BattleAction.Resonance)
                DrawBattleSkillCutIn(age);
            if (battlePresentation.Action == BattleAction.Resonance && age >= .24f && age < 1.22f
                && TryBattleAnchor(battlePresentation.ActorId, out var resonating))
            {
                float t = Mathf.Clamp01((age - .24f) / .98f);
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
            float opacity = Mathf.Clamp01(age / .10f) * Mathf.Clamp01((.58f - age) / .17f);
            if (opacity <= 0f) return;
            Color previous = GUI.color;
            Color tint = BattleElementColor(battlePresentation.Element);
            float slide = 16f * (1f - Mathf.Clamp01(age / .20f));
            Rect portrait = new Rect(330f - slide, 145f, 145f, 128f);
            DrawBattleGlow(portrait.center, 136f, new Color(tint.r, tint.g, tint.b, opacity * .48f));
            GUI.color = new Color(1f, 1f, 1f, opacity * .86f);
            var awakened = battlePresentation.Action == BattleAction.Resonance ? battlePresentation.Battle.AwakenedStarter : null;
            if (awakened != null) DrawAwakeningPortrait(awakened, portrait);
            else if (!string.IsNullOrEmpty(battlePresentation.SpeciesId)) DrawCreature(battlePresentation.SpeciesId, portrait, portrait: true);
            string label = battlePresentation.Action == BattleAction.Resonance ? "归航回响"
                : battlePresentation.SkillName ?? BattleSkillCaption(battlePresentation.Element);
            GUI.color = previous;
            if (battleEffectCaption == null) battleEffectCaption = new GUIStyle(heading) { fontSize = 25, alignment = TextAnchor.MiddleLeft };
            battleEffectCaption.normal.textColor = new Color(1f, .96f, .84f, opacity);
            GUI.Label(new Rect(490f - slide, 181f, 390f, 70f), label, battleEffectCaption);
        }

        private void DrawBattleLaunches(float age)
        {
            if (TryBattleAnchor(battlePresentation.ActorId, out var actor) && age < .61f)
            {
                Color color = BattleElementColor(battlePresentation.Element);
                float charge = Mathf.Clamp01(age / .24f);
                DrawBattleHalo(actor.center, new Vector2(actor.width * .35f, actor.height * .35f), charge * .65f, color, true);
            }
            for (int i = 0; i < battlePresentation.Effects.Length; i++)
            {
                var effect = battlePresentation.Effects[i];
                bool dodge = effect.Kind == BattleEffectKind.Dodge;
                string sourceId = dodge ? battlePresentation.Battle.Wild.instanceId : effect.SourceInstanceId;
                if (effect.Kind != BattleEffectKind.Damage && !dodge || !TryBattleAnchor(sourceId, out var origin)
                    || !TryBattleAnchor(effect.TargetInstanceId, out var target)) continue;
                bool response = battlePresentation.HasResponse && i >= battlePresentation.ResponseEffectIndex;
                float impact = battlePresentation.ImpactAt(i);
                float launch = response ? impact - (effect.ReactionHitIndex > 0 ? .18f : .27f) : .24f;
                if (age < launch || age >= impact) continue;
                float t = (age - launch) / (impact - launch);
                bool physical = !response && (battlePresentation.Action is BattleAction.Attack or BattleAction.FollowUp)
                    || response && battlePresentation.Effects.Count(value => value.Kind == BattleEffectKind.Dodge || value.Kind == BattleEffectKind.Damage
                        && value.SourceInstanceId == battlePresentation.Battle.Wild.instanceId) == 1
                        && battlePresentation.Battle.Wild.speciesId != "tidal-warden"
                        && battlePresentation.Battle.Wild.speciesId != "crystal-warden";
                if (physical)
                {
                    Vector2 travel = Vector2.Lerp(origin.center, target.center, Mathf.SmoothStep(0f, 1f, t));
                    for (int streak = 0; streak < 4; streak++)
                        DrawBattleLightLine(travel + new Vector2(-68f, -36f + streak * 24f),
                            travel + new Vector2(-12f, -36f + streak * 24f), 4f,
                            new Color(.92f, .96f, 1f, Mathf.Sin(t * Mathf.PI) * .6f));
                }
                else DrawBattleProjectile(origin.center, target.center,
                    dodge ? battlePresentation.Battle.WildSpecies.primaryElement : effect.Element, t);
            }
        }

        private void DrawBattleProjectile(Vector2 from, Vector2 to, ElementType element, float t)
        {
            Color color = BattleElementColor(element);
            Vector2 span = to - from;
            Vector2 normal = new Vector2(-span.normalized.y, span.normalized.x);
            if (element == ElementType.Crystal)
            {
                Vector2 tip = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                DrawBattleLightLine(from, tip, 19f, new Color(color.r, color.g, color.b, .65f));
                DrawBattleLightLine(from, tip, 5f, new Color(1f, 1f, 1f, .96f));
                DrawBattleGlow(tip, 58f, color);
                return;
            }
            for (int trail = 0; trail < 9; trail++)
            {
                float along = Mathf.Max(0f, t - trail * .035f);
                Vector2 point = Vector2.Lerp(from, to, along);
                float swell = Mathf.Sin(along * Mathf.PI);
                point += normal * Mathf.Sin(along * 12f - t * 8f) * (element == ElementType.Tide ? 24f : 13f) * swell;
                if (element == ElementType.Verdant)
                    DrawBattleLeaf(point, 17f - trail * .7f, along * 280f, new Color(color.r, color.g, color.b, 1f - trail * .08f));
                else DrawBattleGlow(point, (element == ElementType.Tide ? 67f : 39f) - trail * 2f,
                    new Color(color.r, color.g, color.b, .85f - trail * .07f));
            }
            if (element == ElementType.Tide)
            {
                Vector2 crest = Vector2.Lerp(from, to, t);
                for (int strand = 0; strand < 3; strand++)
                {
                    Vector2 previous = crest + normal * -62f;
                    for (int segment = 1; segment <= 16; segment++)
                    {
                        float u = segment / 16f;
                        Vector2 point = crest + normal * Mathf.Lerp(-62f, 62f, u)
                            + span.normalized * Mathf.Sin(u * Mathf.PI) * (18f + strand * 13f);
                        DrawBattleLightLine(previous, point, 7f - strand, new Color(.65f, .94f, 1f, .85f));
                        previous = point;
                    }
                }
            }
        }

        private void DrawBattleElementStrike(Vector2 from, Vector2 hit, ElementType element, float t)
        {
            Color tint = BattleElementColor(element);
            float fade = Mathf.Pow(1f - Mathf.Clamp01(t), .75f);
            DrawBattleGlow(hit, 42f + t * 115f, new Color(tint.r, tint.g, tint.b, fade * .76f));
            if (t < .18f) DrawBattleGlow(hit, 46f, new Color(1f, 1f, .96f, 1f - t / .18f));
            if (element == ElementType.Verdant)
            {
                for (int vine = 0; vine < 2; vine++)
                {
                    Vector2 previous = hit + new Vector2(vine == 0 ? -53f : 53f, 57f);
                    for (int segment = 1; segment <= 24; segment++)
                    {
                        float u = segment / 24f;
                        Vector2 point = hit + new Vector2(Mathf.Sin(u * 9f + vine * Mathf.PI + t * 2f) * 55f,
                            Mathf.Lerp(57f, -68f, u));
                        DrawBattleLightLine(previous, point, 7f, new Color(.35f, .91f, .38f, fade));
                        if (segment % 4 == 0) DrawBattleLeaf(point + new Vector2(vine == 0 ? -10f : 10f, -3f), 19f,
                            vine * 110f + segment * 19f, new Color(.67f, 1f, .48f, fade));
                        previous = point;
                    }
                }
            }
            else if (element == ElementType.Tide)
            {
                for (int wave = 0; wave < 3; wave++)
                {
                    float radius = 25f + t * 110f + wave * 13f;
                    Vector2 previous = hit + new Vector2(-radius, wave * 13f);
                    for (int segment = 1; segment <= 22; segment++)
                    {
                        float u = segment / 22f;
                        Vector2 point = hit + new Vector2(Mathf.Lerp(-radius, radius, u),
                            Mathf.Sin(u * Mathf.PI * 3f - t * 6f) * 17f + wave * 13f);
                        DrawBattleLightLine(previous, point, 7f - wave, new Color(.55f, .93f, 1f, fade));
                        previous = point;
                    }
                }
            }
            else if (element == ElementType.Crystal)
            {
                DrawBattleLightLine(from, hit, 10f, new Color(.85f, .67f, 1f, fade));
                for (int crystal = 0; crystal < 7; crystal++)
                {
                    float angle = crystal * Mathf.PI * 2f / 7f + t;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 center = hit + direction * (24f + t * 87f);
                    Vector2 across = new Vector2(-direction.y, direction.x) * 8f;
                    Vector2 along = direction * (19f - t * 5f);
                    Color color = new Color(.91f, .80f, 1f, fade);
                    DrawBattleLightLine(center - along, center + across, 5f, color);
                    DrawBattleLightLine(center + across, center + along, 5f, color);
                    DrawBattleLightLine(center + along, center - across, 5f, color);
                    DrawBattleLightLine(center - across, center - along, 5f, color);
                }
            }
            else if (element == ElementType.Neutral)
            {
                for (int claw = 0; claw < 3; claw++)
                {
                    Vector2 offset = new Vector2(claw * 18f - 18f, 0f);
                    DrawBattleLightLine(hit + offset + new Vector2(-34f, 45f), hit + offset + new Vector2(34f, -45f),
                        13f * fade, new Color(1f, .97f, .87f, fade));
                }
            }
            else
            {
                for (int i = 0; i < 13; i++)
                {
                    float angle = i * 2.39996f;
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 spark = hit + direction * (15f + 90f * t);
                    if (element == ElementType.Ember) spark.y -= t * 68f;
                    else if (element == ElementType.Stone) spark.y += t * t * 94f;
                    else if (element == ElementType.Umbral) spark += new Vector2(Mathf.Sin(t * 8f + i) * 18f, 0f);
                    DrawBattleLightLine(spark - direction * 17f, spark, element == ElementType.Stone ? 10f : 6f,
                        new Color(tint.r, tint.g, tint.b, fade));
                }
            }
        }

        private void DrawBattleShield(Vector2 center, Vector2 radii, float t, Color tint)
        {
            Color color = new Color(tint.r, tint.g, tint.b, Mathf.Pow(1f - t, .6f));
            Vector2 previous = center + new Vector2(0f, -radii.y);
            for (int i = 1; i <= 30; i++)
            {
                float angle = -Mathf.PI * .5f + i / 30f * Mathf.PI * 2f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle) * radii.x, Mathf.Sin(angle) * radii.y);
                DrawBattleLightLine(previous, point, 7f, color);
                previous = point;
            }
            DrawBattleGlow(center, Mathf.Max(radii.x, radii.y) * 2f, new Color(tint.r, tint.g, tint.b, color.a * .30f));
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

        private void EnsureBattleEffectTextures()
        {
            if (battleGlow != null) return;
            battleGlow = new Texture2D(48, 48, TextureFormat.RGBA32, false) { name = "Battle radial light", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            battleRibbon = new Texture2D(48, 12, TextureFormat.RGBA32, false) { name = "Battle soft light ribbon", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            battleLeaf = new Texture2D(24, 40, TextureFormat.RGBA32, false) { name = "Battle living leaf light", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f)) / 24f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2.2f);
                battleGlow.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            for (int y = 0; y < 12; y++) for (int x = 0; x < 48; x++)
                battleRibbon.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Sin((x + .5f) / 48f * Mathf.PI)
                    * Mathf.Pow(Mathf.Sin((y + .5f) / 12f * Mathf.PI), 2f)));
            for (int y = 0; y < 40; y++) for (int x = 0; x < 24; x++)
            {
                float along = (y + .5f) / 40f * 2f - 1f;
                float across = (x + .5f) / 24f * 2f - 1f;
                float leafWidth = Mathf.Max(.01f, .86f * (1f - along * along));
                float alpha = Mathf.Clamp01((1f - Mathf.Abs(across) / leafWidth) * 5f);
                float vein = Mathf.Abs(across) < .075f ? 1f : .76f;
                battleLeaf.SetPixel(x, y, new Color(vein, 1f, vein, alpha));
            }
            battleGlow.Apply(false, true); battleRibbon.Apply(false, true); battleLeaf.Apply(false, true);
        }

        private void DrawBattleLeaf(Vector2 center, float size, float angle, Color tint)
        {
            Matrix4x4 matrix = GUI.matrix;
            Color previous = GUI.color;
            GUIUtility.RotateAroundPivot(angle, center);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - size * .38f, center.y - size * .65f, size * .76f, size * 1.3f), battleLeaf);
            GUI.color = previous; GUI.matrix = matrix;
        }

        private void DrawBattleGlow(Vector2 center, float diameter, Color tint)
        {
            if (diameter <= 0f || tint.a <= .001f) return;
            Color previous = GUI.color; GUI.color = tint;
            GUI.DrawTexture(new Rect(center.x - diameter * .5f, center.y - diameter * .5f, diameter, diameter), battleGlow);
            GUI.color = previous;
        }

        private void DrawBattleLightLine(Vector2 from, Vector2 to, float width, Color tint)
        {
            Vector2 span = to - from;
            if (span.sqrMagnitude < .01f || width <= 0f || tint.a <= .001f) return;
            Matrix4x4 matrix = GUI.matrix;
            Color previous = GUI.color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg, from);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(from.x, from.y - width * .5f, span.magnitude, width), battleRibbon);
            GUI.color = previous; GUI.matrix = matrix;
        }

        private static float MotionEnvelope(float age, float start, float length)
            => age < start || age > start + length ? 0f : Mathf.Sin((age - start) / length * Mathf.PI);
        private static float BattleDashProgress(float age, float launch, float impact, float release, float end)
        {
            if (age < launch || age >= end) return 0f;
            if (age < impact) return Mathf.SmoothStep(0f, 1f, (age - launch) / (impact - launch));
            if (age < release) return 1f; // A short contact hold gives the actual impact weight, without changing simulation time.
            return 1f - Mathf.SmoothStep(0f, 1f, (age - release) / (end - release));
        }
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

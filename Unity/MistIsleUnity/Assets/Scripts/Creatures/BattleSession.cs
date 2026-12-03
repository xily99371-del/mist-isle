using System;
using System.Collections.Generic;
using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Creatures
{
    public enum BattleAction { Attack, Defend, Capture, Feed, Flee, Continue, Skill, Resonance, HarborWard, Dodge, Parry, FollowUp, ShellCalm }
    public enum BattleOutcome { Ongoing, Victory, Defeat, Captured, Escaped }
    public enum BattleKind { Wild, Guardian, FinalBoss }
    public enum FinalBossStage { None, Charging, Silence, Awakened }
    public enum BattleEffectKind { Damage, Heal, Guard, Root, Weaken, Awaken, Dodge, Parry, GuardBreak, Calm, PrismRelay }

    public readonly struct BattleEffect
    {
        public readonly BattleEffectKind Kind;
        public readonly string SourceInstanceId;
        public readonly string TargetInstanceId;
        public readonly int Amount;
        public readonly ElementType Element;
        public readonly int ReactionHitIndex;
        public int HitIndex => ReactionHitIndex;
        public readonly int HitCount;

        internal BattleEffect(BattleEffectKind kind, string sourceInstanceId, string targetInstanceId, int amount, ElementType element,
            int hitIndex = -1, int hitCount = 1)
        {
            Kind = kind;
            SourceInstanceId = sourceInstanceId;
            TargetInstanceId = targetInstanceId;
            Amount = amount;
            Element = element;
            ReactionHitIndex = hitIndex; HitCount = hitCount;
        }
    }

    public readonly struct BattleActionResult
    {
        public readonly bool Success;
        public readonly string Message;
        public readonly BattleOutcome Outcome;
        public BattleActionResult(bool success, string message, BattleOutcome outcome)
        { Success = success; Message = message; Outcome = outcome; }
    }

    internal readonly struct BattleGrowthReward
    {
        internal readonly string CompanionName;
        internal readonly int Experience;
        internal readonly int Bond;
        internal readonly int PreviousLevel;
        internal readonly int Level;
        internal readonly string EvolvedName;

        internal BattleGrowthReward(string companionName, int experience, int bond, int previousLevel, int level, string evolvedName)
        {
            CompanionName = companionName;
            Experience = experience;
            Bond = bond;
            PreviousLevel = previousLevel;
            Level = level;
            EvolvedName = evolvedName;
        }
    }

    // Owns one encounter. UI chooses actions; only this class changes combat state.
    public sealed class BattleSession
    {
        private readonly PartyRoster party;
        private readonly IReadOnlyDictionary<string, CreatureSpecies> catalog;
        private readonly Inventory inventory;
        private readonly CompanionStorage storage;
        private readonly Func<float> rng;
        private readonly List<CreatureInstance> participants = new List<CreatureInstance>();
        private readonly List<CreatureInstance> contributors = new List<CreatureInstance>();
        private readonly List<CreatureInstance> pending = new List<CreatureInstance>();
        private readonly List<string> log = new List<string>();
        private readonly List<BattleEffect> lastEffects = new List<BattleEffect>();
        private readonly List<BattleGrowthReward> growthRewards = new List<BattleGrowthReward>();
        private readonly HashSet<string> guarding = new HashSet<string>();
        private readonly HashSet<string> dodging = new HashSet<string>();
        private readonly HashSet<string> parrying = new HashSet<string>();
        private readonly Dictionary<string, SubmittedReaction> submittedReactions = new Dictionary<string, SubmittedReaction>();
        private readonly Dictionary<string, int> skillReadyRound = new Dictionary<string, int>();
        private readonly HashSet<string> usedHarborWard = new HashSet<string>();
        private int round = 1;
        private int chargeRound;
        private int weakenedRounds;
        private bool rooted;
        private int rootRecoveryUntilRound;
        private float foodTrust;
        private bool rewardsGranted;
        private bool tideOpening;
        private CreatureInstance threatenedCompanion;
        private bool threatIntercepted;
        private CreatureInstance counterReadyCompanion;
        private int counterReadyRound;
        private int guardRecoversOnRound;
        private bool followUpSpent;
        private BattleReactionPlan roundReactionPlan;
        private int responseParryGuardRemaining;
        private CreatureInstance lastRelaySkillActor;
        private ElementType lastRelaySkillElement;
        private const int ResponseParryGuardBudget = 48;
        private const int SkillGuardDamage = 21;
        private const int AdvantageGuardBonus = 8;
        public const float ShellCalmCaptureBonus = .12f;
        public const string CoralWardName = "珊枝护航";
        public const int PrismRelayGuardBonus = 12;

        public CreatureInstance Wild { get; }
        public CreatureSpecies WildSpecies { get; }
        public BattleKind Kind { get; }
        public bool IsCaptureLesson { get; }
        public bool CaptureLessonWeakened => 1f - (float)Wild.currentHp / CreatureInstance.MaxHp(WildSpecies, Wild.level) >= .25f;
        public BattleOutcome Outcome { get; private set; }
        public FinalBossStage FinalStage { get; private set; }
        public CreatureInstance AwakenedStarter { get; private set; }
        public bool HasReleasedFinalResonance { get; private set; }
        public bool CanUseFinalResonance => FinalStage == FinalBossStage.Awakened
            && AwakenedStarter != null && CurrentActor == AwakenedStarter;
        public IReadOnlyList<string> Log => log;
        public IReadOnlyList<BattleEffect> LastEffects => lastEffects;
        public int ActionSequence { get; private set; }
        public int BossGuard { get; private set; }
        public int BossGuardMax => Kind == BattleKind.Wild ? 0 : 100;
        public bool BossGuardBroken => BossGuardMax > 0 && BossGuard == 0;
        private bool CanReduceBossGuard => BossGuard > 0 && FinalStage != FinalBossStage.Charging && FinalStage != FinalBossStage.Silence;
        public bool CanFollowUp => BossGuardBroken && !followUpSpent && CurrentActor != null
            && Outcome == BattleOutcome.Ongoing && FinalStage != FinalBossStage.Charging && FinalStage != FinalBossStage.Silence;
        private bool IsTidalTrial => Kind == BattleKind.Guardian && Wild.speciesId == "tidal-warden";
        public bool IsCrystalTrial => Kind == BattleKind.Guardian && Wild.speciesId == "crystal-warden";
        public bool IsObserverTrial => Kind == BattleKind.Guardian && Wild.speciesId == "lighthouse-warden";
        public CreatureInstance ThreatenedCompanion => Outcome == BattleOutcome.Ongoing ? threatenedCompanion : null;
        public CreatureInstance CounterReadyCompanion => Outcome == BattleOutcome.Ongoing && counterReadyRound == round
            && counterReadyCompanion != null && counterReadyCompanion.currentHp > 0 ? counterReadyCompanion : null;
        public bool TideWaveIncoming => IsTidalTrial && round % 3 == 2;
        public bool TideIsOpen => IsTidalTrial && round % 3 == 0 && tideOpening;
        public ElementType? CrystalAttunedElement { get; private set; }
        public bool CrystalIsOpen { get; private set; }
        internal IReadOnlyList<BattleGrowthReward> GrowthRewards => growthRewards;
        public string WildStatus
        {
            get
            {
                string status = rooted ? "缠绕" : weakenedRounds > 0 ? "弱化"
                    : round <= rootRecoveryUntilRound ? "挣脱中 · 本轮不再缠绕" : null;
                if (status != null) return ShellCalmed ? status + " · 已安抚" : status;
                return ShellCalmed ? "已安抚" : foodTrust > 0 ? "平静" : "正常";
            }
        }
        public CreatureInstance CurrentActor => FinalStage == FinalBossStage.Silence || Outcome != BattleOutcome.Ongoing
            ? null : pending.Find(x => x.currentHp > 0);
        public bool CanTimeReaction => Kind != BattleKind.Wild && !rooted && CurrentActor is CreatureInstance actor
            && (TideWaveIncoming || actor == ThreatenedCompanion);
        public BattleReactionPlan ReactionPlan => CanTimeReaction ? roundReactionPlan : null;
        public int LastReactionSuccessfulHits { get; private set; }
        public int LastReactionHitCount { get; private set; }
        public string CurrentSkillName => CurrentActor is CreatureInstance actor ? SkillName(catalog[actor.speciesId].primaryElement) : "";
        public int CurrentSkillCooldown => CurrentActor is CreatureInstance actor && skillReadyRound.TryGetValue(actor.instanceId, out int ready)
            ? Mathf.Max(0, ready - round) : 0;
        public bool CanUseHarborWard => !IsCaptureLesson && CurrentActor != null && CurrentActor.knowsHarborWard
            && !usedHarborWard.Contains(CurrentActor.instanceId);
        public bool ShellCalmed { get; private set; }
        public bool CanUseShellCalm => Kind == BattleKind.Wild && !IsCaptureLesson && WildSpecies.capturable
            && !ShellCalmed && CurrentActor is CreatureInstance actor && actor.knowsShellCalm;
        public bool PrismRelayUsed { get; private set; }
        public bool CanTriggerPrismRelay
        {
            get
            {
                if (CurrentActor is not CreatureInstance actor || CurrentSkillCooldown > 0) return false;
                ElementType element = catalog[actor.speciesId].primaryElement;
                float matchup = ElementChart.Multiplier(element, WildSpecies.primaryElement);
                return CanBoostPrismSkill(actor, element, SkillGuardDamage + AdvantageBonus(matchup));
            }
        }

        public BattleSession(PartyRoster party, IReadOnlyDictionary<string, CreatureSpecies> catalog,
            Inventory inventory, CreatureInstance wild, Func<float> rng = null,
            BattleKind kind = BattleKind.Wild, int battleLevel = 0, bool captureLesson = false, CompanionStorage storage = null)
        {
            this.party = party ?? throw new ArgumentNullException(nameof(party));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            this.storage = storage;
            Wild = wild ?? throw new ArgumentNullException(nameof(wild));
            if (!catalog.TryGetValue(wild.speciesId, out var species))
                throw new ArgumentException("Wild creature species is not in the catalog.", nameof(wild));
            WildSpecies = species;
            Kind = kind;
            BossGuard = BossGuardMax;
            IsCaptureLesson = captureLesson && kind == BattleKind.Wild && species.capturable;
            this.rng = rng ?? (() => UnityEngine.Random.value);
            if (battleLevel > 0)
            { Wild.level = Mathf.Clamp(battleLevel, 1, GrowthRules.LevelCap); Wild.currentHp = CreatureInstance.MaxHp(species, Wild.level); }
            foreach (var member in party.Deployed)
                if (catalog.ContainsKey(member.speciesId)) participants.Add(member);
            contributors.AddRange(participants);
            EnsureLivingDeployment();
            BeginRound();
            if (pending.Count == 0) Outcome = BattleOutcome.Defeat;
            log.Add("遭遇 " + WildSpecies.displayName + "！每只出战伙伴依次行动后，对手回应。");
        }

        public BattleActionResult TryAct(BattleAction action, string itemId = null, bool timed = false,
            IReadOnlyList<bool> reactionHits = null, IReadOnlyList<BattleReactionResponse> reactionResponses = null,
            int followUpHits = 0)
        {
            lastEffects.Clear();
            if (Outcome != BattleOutcome.Ongoing) return Result(false, "这场遭遇已经结束。");
            if (followUpHits < 0 || followUpHits > 2 || action != BattleAction.FollowUp && followUpHits != 0)
                return Result(false, "破防追击只接受本次两段回应的 0–2 次成功结果。");
            if (reactionHits != null && reactionResponses != null)
                return Result(false, "请只提交一套逐段反应结果。");
            if ((reactionHits != null || reactionResponses != null) && action != BattleAction.Dodge && action != BattleAction.Parry)
                return Result(false, "逐段反应结果只能用于闪避或防反。");
            int firstMessage = log.Count;
            if (FinalStage == FinalBossStage.Silence)
            {
                if (action != BattleAction.Continue) return Result(false, "静默中，初始伙伴正在回应旅人的呼唤。");
                AwakenStarter();
                return NewMessages(firstMessage);
            }
            var actor = CurrentActor;
            if (actor == null) { Outcome = BattleOutcome.Defeat; return Result(false, "出战伙伴已经全部倒下。"); }
            var actorSpecies = catalog[actor.speciesId];
            switch (action)
            {
                case BattleAction.Attack:
                    DamageWild(actor, actorSpecies, 1f, "攻击");
                    break;
                case BattleAction.FollowUp:
                    if (!CanFollowUp) return Result(false, "当前没有尚未使用的破防追击机会。");
                    followUpSpent = true;
                    float followUpPower = followUpHits == 2 ? 1.5f : followUpHits == 1 ? 1.2f : 1f;
                    DamageWild(actor, actorSpecies, followUpPower, "破防追击（" + followUpHits + "/2）", guardDamage: 0);
                    break;
                case BattleAction.Skill:
                    if (CurrentSkillCooldown > 0)
                        return Result(false, "技能正在恢复，下轮可再次使用。");
                    UseSkill(actor, actorSpecies);
                    skillReadyRound[actor.instanceId] = round + 2;
                    break;
                case BattleAction.Defend:
                    guarding.Add(actor.instanceId);
                    RecordEffect(BattleEffectKind.Guard, actor, actor);
                    log.Add(actor.nickname + "专注防守，本轮受到的伤害降低。");
                    if (IsCrystalTrial && CrystalAttunedElement.HasValue)
                    {
                        CrystalAttunedElement = null;
                        CrystalIsOpen = true;
                        log.Add("镜甲失去回声，下一击将命中裸露的晶面。");
                    }
                    break;
                case BattleAction.Dodge:
                case BattleAction.Parry:
                    if (!CanTimeReaction) return Result(false, "等到对手预警这位伙伴将要受击，再尝试闪避或格挡。");
                    if (reactionHits != null || reactionResponses != null)
                    {
                        int hitCount = reactionResponses?.Count ?? reactionHits.Count;
                        if (ReactionPlan == null || hitCount != ReactionPlan.Hits.Count)
                            return Result(false, "反应段数与当前招式不符，请重新观察起势。");
                        if (reactionResponses != null)
                            for (int index = 0; index < reactionResponses.Count; index++)
                                if (reactionResponses[index] != BattleReactionResponse.Miss
                                    && reactionResponses[index] != BattleReactionResponse.Dodge
                                    && reactionResponses[index] != BattleReactionResponse.Parry)
                                    return Result(false, "逐段反应包含无效结果。");
                        var submission = reactionResponses != null ? new SubmittedReaction(ReactionPlan, reactionResponses)
                            : new SubmittedReaction(action, ReactionPlan, reactionHits);
                        submittedReactions[actor.instanceId] = submission;
                        LastReactionSuccessfulHits = submission.SuccessfulHits;
                        LastReactionHitCount = hitCount;
                        log.Add(actor.nickname + "逐段回应" + ReactionPlan.AttackName + "："
                            + submission.SuccessfulHits + "/" + hitCount + " 段避开或格开冲击。");
                    }
                    else
                    {
                        LastReactionSuccessfulHits = timed ? 1 : 0;
                        LastReactionHitCount = 1;
                        if (!timed) log.Add(actor.nickname + "错过了时机，本轮没有护住身形。");
                        else if (action == BattleAction.Dodge) dodging.Add(actor.instanceId);
                        else parrying.Add(actor.instanceId);
                    }
                    break;
                case BattleAction.HarborWard:
                    if (!CanUseHarborWard) return Result(false, "潮息护航需要在伙伴中心学习，每场只能施展一次。");
                    UseHarborWard(actor);
                    break;
                case BattleAction.ShellCalm:
                    if (!CanUseShellCalm) return Result(false, "贝声安抚需要在伙伴中心学习，仅能对普通野生伙伴使用，每场一次。");
                    ShellCalmed = true;
                    RecordEffect(BattleEffectKind.Calm, actor, Wild);
                    log.Add(actor.nickname + "使出贝声安抚，" + WildSpecies.displayName + "放松了警惕。投喂和捕获器获得 12 个百分点的捕获加成。");
                    break;
                case BattleAction.Resonance:
                    if (!CanUseFinalResonance)
                        return Result(false, "归航回响只能由终局觉醒后的初始伙伴使用。");
                    DamageWild(actor, actorSpecies, 2.8f, "归航回响", guardDamage: 30);
                    if (!HasReleasedFinalResonance)
                    {
                        HasReleasedFinalResonance = true;
                        foreach (var member in participants)
                            if (member.currentHp > 0)
                            {
                                guarding.Add(member.instanceId);
                                RecordEffect(BattleEffectKind.Guard, actor, member);
                            }
                        log.Add("回响护住了所有出战伙伴，本轮受到的反击伤害降低。");
                    }
                    break;
                case BattleAction.Capture:
                case BattleAction.Feed:
                    if (IsCaptureLesson && !CaptureLessonWeakened)
                        return Result(false, "拾光轻声提醒：它还在乱撞。先让伙伴轻轻牵制一下，再慢慢靠近。");
                    if (Kind != BattleKind.Wild || !WildSpecies.capturable)
                        return Result(false, "封印守卫和最终守卫不能被捕获或投喂收服。");
                    if (party.Count >= PartyRoster.Capacity && storage == null)
                        return Result(false, "随身队伍已满；请返回营地调整后再捕获。");
                    bool feeding = action == BattleAction.Feed;
                    string usedItem = itemId ?? (feeding ? "berry-treat" : "resonance-capsule");
                    bool sporeTreat = feeding && usedItem == GameCatalog.SporeTreatId;
                    if (sporeTreat && IsCaptureLesson)
                        return Result(false, "这次练习请使用准备好的莓果团或共鸣胶囊。");
                    if ((!feeding && usedItem != "resonance-capsule")
                        || (feeding && usedItem != "berry" && usedItem != "berry-treat" && !sporeTreat))
                        return Result(false, "这个物品不能用于当前行动。");
                    if (!inventory.TryConsume(usedItem)) return Result(false, "没有可用的" + GameCatalog.ItemName(usedItem) + "。");
                    float affinity = WildSpecies.preferredFoodIds.Contains(usedItem) ? 1f
                        : WildSpecies.dislikedFoodIds.Contains(usedItem) ? 0f : sporeTreat ? .55f : .35f;
                    var context = new CaptureContext(1f - (float)Wild.currentHp / CreatureInstance.MaxHp(WildSpecies, Wild.level),
                        affinity + foodTrust, rooted || weakenedRounds > 0 ? 0.6f : 0f, 0.65f,
                        WildSpecies.temperamentResistance, ShellCalmed ? ShellCalmCaptureBonus : 0f);
                    bool captured = (IsCaptureLesson && CaptureLessonWeakened)
                        || Mathf.Clamp01(rng()) < CaptureCalculator.Calculate(context, feeding);
                    if (captured)
                    {
                        Wild.currentHp = Mathf.Max(1, Wild.currentHp);
                        Wild.bond = feeding ? 8 : 2;
                        bool sentToCenter = party.Count >= PartyRoster.Capacity;
                        if (!(sentToCenter ? storage.TryAdopt(Wild) : party.TryAdd(Wild)))
                            throw new InvalidOperationException("Capture destination changed during action.");
                        Outcome = BattleOutcome.Captured;
                        if (sporeTreat) log.Add(WildSpecies.displayName + "尝过雾孢莓团，放下了警惕。");
                        log.Add(WildSpecies.displayName + (sentToCenter ? "回应了共鸣，已由伙伴中心照料！" : "回应了共鸣，加入随身队伍！"));
                        GrantRewards();
                        return NewMessages(firstMessage);
                    }
                    if (feeding) foodTrust = Mathf.Min(.4f, foodTrust + (sporeTreat ? .24f : .12f));
                    log.Add(sporeTreat ? WildSpecies.displayName + "吃下雾孢莓团，还没有加入，但对下一次投喂更有信任。"
                        : feeding ? WildSpecies.displayName + "吃下了食物，警惕稍有缓和，但还没有加入。"
                        : "共鸣未能稳定；削弱对手或施加状态会提高下一次机会。");
                    break;
                case BattleAction.Flee:
                    if (Kind != BattleKind.Wild) return Result(false, "封印之战无法逃跑；请谨慎行动。");
                    Outcome = BattleOutcome.Escaped;
                    log.Add("你带着伙伴安全退回了探索路线。");
                    return NewMessages(firstMessage);
                default:
                    return Result(false, "当前没有需要继续的剧情。");
            }
            if (Wild.currentHp <= 0)
            {
                Outcome = BattleOutcome.Victory;
                log.Add(WildSpecies.displayName + "停止了战斗。");
                GrantRewards();
                return NewMessages(firstMessage);
            }
            pending.Remove(actor);
            pending.RemoveAll(x => x.currentHp <= 0);
            if (pending.Count == 0) WildTurn();
            return NewMessages(firstMessage);
        }

        public BattleActionResult TrySwap(string outgoingId, string incomingId)
        {
            lastEffects.Clear();
            if (Outcome != BattleOutcome.Ongoing || FinalStage == FinalBossStage.Silence)
                return Result(false, "当前不能更换出战伙伴。");
            var actor = CurrentActor;
            var outgoing = participants.Find(x => x.instanceId == outgoingId);
            var incoming = new List<CreatureInstance>(party.Members).Find(x => x.instanceId == incomingId);
            if (actor == null || outgoing == null || incoming == null || incoming.currentHp <= 0
                || participants.Contains(incoming) || !catalog.ContainsKey(incoming.speciesId))
                return Result(false, "请选择一只存活的后备伙伴。");
            if (outgoing != actor && outgoing.currentHp > 0)
                return Result(false, "当前行动伙伴可以换下自己，或协助替换一位倒下的队友。");
            int firstMessage = log.Count;
            int slot = participants.IndexOf(outgoing);
            participants[slot] = incoming;
            if (!contributors.Contains(incoming)) contributors.Add(incoming);
            pending.Remove(actor);
            pending.Remove(outgoing);
            guarding.Remove(outgoing.instanceId);
            dodging.Remove(outgoing.instanceId);
            parrying.Remove(outgoing.instanceId);
            submittedReactions.Remove(outgoing.instanceId);
            if (counterReadyCompanion == outgoing) counterReadyCompanion = null;
            SyncDeployment();
            log.Add(actor.nickname + "消耗本次行动，让后备伙伴" + incoming.nickname + "替换" + outgoing.nickname + "出战。");
            if (threatenedCompanion == outgoing)
            {
                threatenedCompanion = incoming;
                threatIntercepted = true;
                log.Add(incoming.nickname + "接住了来袭方向，蓄力攻击的威力降低。");
            }
            if (pending.Count == 0) WildTurn();
            return NewMessages(firstMessage);
        }

        private void UseSkill(CreatureInstance actor, CreatureSpecies species)
        {
            string skillName = SkillName(species.primaryElement);
            float power;
            if (species.primaryElement == ElementType.Verdant)
            {
                int healing = Mathf.Max(5, actor.Attack(species) / 2);
                int healed = 0;
                foreach (var ally in participants)
                    if (ally.currentHp > 0) healed += HealCompanion(actor, ally, healing);
                if (round > rootRecoveryUntilRound)
                {
                    rooted = true;
                    RecordEffect(BattleEffectKind.Root, actor, Wild, 1);
                    log.Add(actor.nickname + "施展藤光，共回复出战伙伴 " + healed + " 点体力，并缠绕对手一轮。");
                }
                else
                    log.Add(actor.nickname + "施展藤光，共回复出战伙伴 " + healed + " 点体力。对手正在挣脱，暂时不会再次被缠绕。");
                power = .7f;
            }
            else if (species.primaryElement == ElementType.Tide)
            {
                int healing = HealCompanion(actor, actor, Mathf.Max(5, CreatureInstance.MaxHp(species, actor.level) / 4));
                weakenedRounds = 2;
                RecordEffect(BattleEffectKind.Weaken, actor, Wild, weakenedRounds);
                log.Add(actor.nickname + "施展潮汐，恢复 " + healing + " 点体力，对手攻击降低两轮。");
                power = .9f;
            }
            else
                power = species.primaryElement == ElementType.Crystal ? 1.75f : 1.4f;
            DamageWild(actor, species, power, skillName, SkillGuardDamage, skill: true);
        }

        private static string SkillName(ElementType element) => element switch
        {
            ElementType.Verdant => "藤光",
            ElementType.Tide => "潮汐",
            ElementType.Crystal => "晶能爆发",
            _ => "共鸣技能"
        };

        private int HealCompanion(CreatureInstance source, CreatureInstance target, int amount)
        {
            int maximum = CreatureInstance.MaxHp(catalog[target.speciesId], target.level);
            int healed = Mathf.Clamp(maximum - target.currentHp, 0, amount);
            target.currentHp += healed;
            if (healed > 0) RecordEffect(BattleEffectKind.Heal, source, target, healed);
            return healed;
        }

        private void UseHarborWard(CreatureInstance actor)
        {
            var ally = LowestHealthParticipant(actor, null);
            int maximum = CreatureInstance.MaxHp(catalog[ally.speciesId], ally.level);
            int healing = HealCompanion(actor, ally, Mathf.CeilToInt(maximum * .3f));
            guarding.Add(ally.instanceId);
            RecordEffect(BattleEffectKind.Guard, actor, ally);
            usedHarborWard.Add(actor.instanceId);
            string move = actor.knowsCoralWard ? CoralWardName : "潮息护航";
            log.Add(actor.nickname + "施展" + move + "，令" + ally.nickname + "恢复 " + healing + " 点体力，并在本轮受到保护。");
            if (!actor.knowsCoralWard) return;

            var second = LowestHealthParticipant(null, ally);
            if (second == null) return;
            guarding.Add(second.instanceId);
            RecordEffect(BattleEffectKind.Guard, actor, second);
            log.Add("珊枝的回响也护住了" + second.nickname + "。");
        }

        private CreatureInstance LowestHealthParticipant(CreatureInstance preferred, CreatureInstance excluded)
        {
            var ally = preferred;
            float lowest = preferred != null ? HealthFraction(preferred) : float.PositiveInfinity;
            foreach (var candidate in participants)
            {
                if (candidate == excluded || candidate.currentHp <= 0) continue;
                float fraction = HealthFraction(candidate);
                if (fraction >= lowest) continue;
                ally = candidate;
                lowest = fraction;
            }
            return ally;
        }

        private float HealthFraction(CreatureInstance creature)
            => (float)creature.currentHp / CreatureInstance.MaxHp(catalog[creature.speciesId], creature.level);

        private void DamageWild(CreatureInstance actor, CreatureSpecies species, float power, string label, int guardDamage = 12,
            bool skill = false)
        {
            float matchup = ElementChart.Multiplier(species.primaryElement, WildSpecies.primaryElement);
            float opening = TideIsOpen ? 1.36f : IsCrystalTrial ? RefractCrystalAttack(species.primaryElement) : 1f;
            if (BossGuardBroken) opening *= 1.28f;
            if (actor == CounterReadyCompanion)
            {
                opening *= 1.25f;
                counterReadyCompanion = null;
                log.Add(actor.nickname + "抓住对手收势的空当，发动反击。");
            }
            int damage = Mathf.Max(1, Mathf.RoundToInt(
                (actor.Attack(species) * power - Wild.Defense(WildSpecies) * 0.35f) * matchup * opening));
            int previousWildHp = Wild.currentHp;
            Wild.currentHp = Mathf.Max(0, Wild.currentHp - damage);
            if (IsCaptureLesson) Wild.currentHp = Mathf.Max(1, Wild.currentHp);
            if (Kind == BattleKind.FinalBoss && FinalStage != FinalBossStage.Awakened)
                Wild.currentHp = Mathf.Max(1, Wild.currentHp);
            int actualDamage = previousWildHp - Wild.currentHp;
            if (actualDamage > 0) RecordEffect(BattleEffectKind.Damage, actor, Wild, actualDamage);
            log.Add(IsCaptureLesson ? actor.nickname + "轻轻牵制它的动作，警戒降低了 " + actualDamage + "。" :
                actor.nickname + "使用" + label + "，造成 " + actualDamage + " 点伤害"
                + (matchup > 1f ? "（克制）" : matchup < 1f ? "（抵抗）" : "") + "。");
            if (actualDamage > 0 && Wild.currentHp > 0)
            {
                int posture = guardDamage + AdvantageBonus(matchup);
                if (skill && CanReduceBossGuard)
                    posture += ResolvePrismRelay(actor, species.primaryElement, posture);
                ChipBossGuard(actor, posture);
            }
            if (Kind == BattleKind.FinalBoss && FinalStage == FinalBossStage.None
                && Wild.currentHp <= CreatureInstance.MaxHp(WildSpecies, Wild.level) * 0.6f)
            {
                FinalStage = FinalBossStage.Charging;
                chargeRound = round;
                log.Add("灯塔守卫开始蓄能！下一次回应将释放全岛共鸣冲击。");
            }
        }

        private static int AdvantageBonus(float matchup) => matchup > 1f ? AdvantageGuardBonus : 0;

        private bool CanBoostPrismSkill(CreatureInstance actor, ElementType element, int standardDamage)
            => CanReduceBossGuard && BossGuard > standardDamage && !PrismRelayUsed && actor.knowsPrismRelay
                && lastRelaySkillActor != null && lastRelaySkillActor != actor
                && element != ElementType.Neutral && lastRelaySkillElement != ElementType.Neutral
                && lastRelaySkillElement != element;

        private int ResolvePrismRelay(CreatureInstance actor, ElementType element, int standardDamage)
        {
            var previous = lastRelaySkillActor;
            bool ready = CanBoostPrismSkill(actor, element, standardDamage);
            lastRelaySkillActor = actor;
            lastRelaySkillElement = element;
            if (!ready) return 0;

            int bonus = Mathf.Min(PrismRelayGuardBonus, BossGuard - standardDamage);
            PrismRelayUsed = true;
            RecordEffect(BattleEffectKind.PrismRelay, actor, Wild, bonus);
            log.Add(actor.nickname + "接续" + previous.nickname + "的技能，发动棱镜协练，额外削减架势 " + bonus + " 点。");
            return bonus;
        }

        private void ChipBossGuard(CreatureInstance actor, int amount, int hitIndex = -1, int hitCount = 1)
        {
            if (!CanReduceBossGuard) return;
            int chipped = Mathf.Min(BossGuard, amount);
            BossGuard -= chipped;
            if (BossGuard > 0) return;
            followUpSpent = false;
            guardRecoversOnRound = round + 2;
            RecordEffect(BattleEffectKind.GuardBreak, actor, Wild, chipped, hitIndex, hitCount);
            log.Add(WildSpecies.displayName + "防势崩解！到下轮结束前，攻击会造成更多伤害。");
        }

        private float RefractCrystalAttack(ElementType element)
        {
            bool repeats = CrystalAttunedElement == element;
            bool breaksFacet = CrystalIsOpen || (CrystalAttunedElement.HasValue && !repeats);
            CrystalIsOpen = false;
            CrystalAttunedElement = element;
            if (repeats)
            {
                log.Add("镜甲适应了重复属性，偏转了这次冲击。");
                return .72f;
            }
            if (breaksFacet)
            {
                log.Add("冲击穿过裸露的晶面，造成额外伤害。");
                return 1.30f;
            }
            return 1f;
        }

        private int WildResponseDamage(CreatureInstance target, float power = 1f, float? maximumHpFraction = null)
        {
            var species = catalog[target.speciesId];
            float multiplier = ElementChart.Multiplier(WildSpecies.primaryElement, species.primaryElement);
            float baseDamage = (Wild.Attack(WildSpecies) - target.Defense(species) * .35f) * multiplier * power;
            if (maximumHpFraction.HasValue)
                baseDamage = Mathf.Min(baseDamage, CreatureInstance.MaxHp(species, target.level) * maximumHpFraction.Value);
            float reduction = (guarding.Contains(target.instanceId) ? .4f : 1f)
                * (weakenedRounds > 0 ? .6f : 1f) * (foodTrust > 0 ? .9f : 1f);
            return Mathf.Max(1, Mathf.RoundToInt(baseDamage * reduction));
        }

        private void ReleaseTideWave(List<CreatureInstance> living)
        {
            tideOpening = living.Exists(target => guarding.Contains(target.instanceId) || parrying.Contains(target.instanceId)
                || HasPlannedParry(target, true));
            log.Add("断潮蟹王掀起浪涌，横扫所有出战伙伴！");
            foreach (var target in living)
            {
                int damage = ApplyReactableDamage(target, WildResponseDamage(target, .88f, maximumHpFraction: .42f));
                if (damage == 0) continue;
                log.Add(target.nickname + (guarding.Contains(target.instanceId) ? "稳住脚步" : "受到浪涌冲击")
                    + "，失去 " + damage + " 点体力。");
            }
        }

        private void ReleaseTargetedStrike(CreatureInstance target)
        {
            bool guarded = guarding.Contains(target.instanceId) || parrying.Contains(target.instanceId) || HasPlannedParry(target, false);
            float power = threatIntercepted ? .75f : IsObserverTrial ? 1.38f : 1.32f;
            string strike = IsObserverTrial ? "定向回响" : "蓄力重击";
            int damage = ApplyReactableDamage(target, WildResponseDamage(target, power, maximumHpFraction: .52f));
            if (damage > 0)
                log.Add(WildSpecies.displayName + "放出" + strike + "，" + target.nickname + "受到 " + damage + " 点伤害。");
            if (guarded && target.currentHp > 0)
            {
                counterReadyCompanion = target;
                counterReadyRound = round + 1;
                log.Add(target.nickname + "守住了这一击，下轮的第一次攻击更强。");
            }
        }

        private int ApplyReactableDamage(CreatureInstance target, int amount)
        {
            if (submittedReactions.TryGetValue(target.instanceId, out var submission))
                return ApplyPlannedReaction(target, amount, submission);
            if (dodging.Contains(target.instanceId))
            {
                RecordEffect(BattleEffectKind.Dodge, target, target);
                log.Add(target.nickname + "及时闪开，避过了这一击。");
                return 0;
            }
            if (parrying.Contains(target.instanceId))
            {
                int reduced = Mathf.Max(1, Mathf.RoundToInt(amount * .2f));
                int prevented = Mathf.Min(target.currentHp, amount) - Mathf.Min(target.currentHp, reduced);
                RecordEffect(BattleEffectKind.Parry, target, target, prevented);
                log.Add(target.nickname + "在命中前格开冲击。");
                ChipParryGuard(target, 38);
                amount = reduced;
            }
            return ApplyWildDamage(target, amount);
        }

        private bool HasPlannedParry(CreatureInstance target, bool requireEveryHit)
            => submittedReactions.TryGetValue(target.instanceId, out var reaction) && reaction.ParriedHits > 0
                && (!requireEveryHit || reaction.SuccessfulHits == reaction.Responses.Length);

        private void ChipParryGuard(CreatureInstance target, int requested, int hitIndex = -1, int hitCount = 1)
        {
            if (requested <= 0 || BossGuard <= 0 || responseParryGuardRemaining <= 0) return;
            int allowed = Mathf.Min(requested, responseParryGuardRemaining);
            responseParryGuardRemaining -= allowed;
            ChipBossGuard(target, allowed, hitIndex, hitCount);
        }

        private int ApplyPlannedReaction(CreatureInstance target, int amount, SubmittedReaction reaction)
        {
            int totalDamage = 0;
            int hitCount = reaction.Plan.Hits.Count;
            for (int index = 0; index < hitCount && target.currentHp > 0; index++)
            {
                int segmentDamage = ReactionShare(amount, reaction.Plan, index);
                if (reaction.Responses[index] == BattleReactionResponse.Dodge)
                {
                    RecordEffect(BattleEffectKind.Dodge, target, target, 0, index, hitCount);
                    log.Add(target.nickname + "闪开第 " + (index + 1) + "/" + hitCount + " 段冲击。");
                    continue;
                }
                if (reaction.Responses[index] == BattleReactionResponse.Parry)
                {
                    int reduced = segmentDamage == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(segmentDamage * .22f));
                    int prevented = Mathf.Min(target.currentHp, segmentDamage) - Mathf.Min(target.currentHp, reduced);
                    RecordEffect(BattleEffectKind.Parry, target, target, prevented, index, hitCount);
                    ChipParryGuard(target, ReactionShare(38, reaction.Plan, index), index, hitCount);
                    log.Add(target.nickname + "格开第 " + (index + 1) + "/" + hitCount + " 段，守住这一拍的反击机会。");
                    segmentDamage = reduced;
                }
                else log.Add(target.nickname + "未避过第 " + (index + 1) + "/" + hitCount + " 段冲击。");
                totalDamage += ApplyWildDamage(target, segmentDamage, index, hitCount);
            }
            return totalDamage;
        }

        private static int ReactionShare(int total, BattleReactionPlan plan, int index)
        {
            float previousWeight = 0f;
            for (int i = 0; i < index; i++) previousWeight += plan.Hits[i].DamageWeight;
            int before = Mathf.RoundToInt(total * previousWeight);
            int through = index == plan.Hits.Count - 1 ? total
                : Mathf.RoundToInt(total * (previousWeight + plan.Hits[index].DamageWeight));
            return Mathf.Max(0, through - before);
        }

        private sealed class SubmittedReaction
        {
            internal readonly BattleReactionPlan Plan;
            internal readonly BattleReactionResponse[] Responses;
            internal readonly int SuccessfulHits;
            internal readonly int ParriedHits;

            internal SubmittedReaction(BattleAction action, BattleReactionPlan plan, IReadOnlyList<bool> success)
            {
                Plan = plan; Responses = new BattleReactionResponse[success.Count];
                int accepted = 0, parried = 0;
                for (int index = 0; index < success.Count; index++)
                {
                    Responses[index] = !success[index] ? BattleReactionResponse.Miss : action == BattleAction.Parry
                        ? BattleReactionResponse.Parry : BattleReactionResponse.Dodge;
                    if (success[index]) accepted++;
                    if (Responses[index] == BattleReactionResponse.Parry) parried++;
                }
                SuccessfulHits = accepted; ParriedHits = parried;
            }

            internal SubmittedReaction(BattleReactionPlan plan, IReadOnlyList<BattleReactionResponse> responses)
            {
                Plan = plan; Responses = new BattleReactionResponse[responses.Count];
                int accepted = 0, parried = 0;
                for (int index = 0; index < responses.Count; index++)
                {
                    Responses[index] = responses[index];
                    if (responses[index] != BattleReactionResponse.Miss) accepted++;
                    if (responses[index] == BattleReactionResponse.Parry) parried++;
                }
                SuccessfulHits = accepted; ParriedHits = parried;
            }
        }

        private int ApplyWildDamage(CreatureInstance target, int amount, int hitIndex = -1, int hitCount = 1)
        {
            int actualDamage = Mathf.Min(target.currentHp, amount);
            target.currentHp -= actualDamage;
            if (actualDamage > 0) RecordEffect(BattleEffectKind.Damage, Wild, target, actualDamage, hitIndex, hitCount);
            return actualDamage;
        }

        private void WildTurn()
        {
            responseParryGuardRemaining = ResponseParryGuardBudget;
            if (Kind == BattleKind.FinalBoss && FinalStage == FinalBossStage.Charging && round > chargeRound)
            {
                foreach (var member in participants) ApplyWildDamage(member, member.currentHp);
                FinalStage = FinalBossStage.Silence;
                log.Add("共鸣冲击落下，出战伙伴全部倒下。海雾归于静默……");
                pending.Clear();
                return;
            }
            if (Kind == BattleKind.FinalBoss && FinalStage == FinalBossStage.Charging)
            {
                log.Add("共鸣仍在聚集，伙伴们准备迎接冲击。");
                guarding.Clear();
                round++;
                BeginRound();
                return;
            }
            var living = participants.FindAll(x => x.currentHp > 0);
            if (living.Count == 0)
            {
                if (EnsureLivingDeployment()) { round++; BeginRound(); }
                else Outcome = BattleOutcome.Defeat;
                return;
            }
            if (rooted)
            {
                log.Add(WildSpecies.displayName + "被藤蔓缠绕，没能行动。下一轮它会挣脱藤蔓。");
                rooted = false;
                // Shared by the opponent, so rotating several Verdant companions cannot prevent every response.
                rootRecoveryUntilRound = round + 1;
                if (TideWaveIncoming)
                {
                    tideOpening = true;
                    log.Add("藤蔓牵住了蟹王，蓄起的浪涌散了。");
                }
                else if (ThreatenedCompanion != null)
                    log.Add("藤光缠住了对手，打断了它的蓄力。");
            }
            else if (TideWaveIncoming)
                ReleaseTideWave(living);
            else if (TideIsOpen)
                log.Add("蟹王正稳住身形，这轮没能反击。");
            else
            {
                // Every responding single-target turn uses the existing random draw, even if the aim was announced.
                int targetIndex = Mathf.Min(living.Count - 1, Mathf.FloorToInt(Mathf.Clamp01(rng()) * living.Count));
                if (ThreatenedCompanion is CreatureInstance target && target.currentHp > 0)
                    ReleaseTargetedStrike(target);
                else
                {
                    var recipient = living[targetIndex];
                    int damage = ApplyWildDamage(recipient, WildResponseDamage(recipient));
                    log.Add(WildSpecies.displayName + "回应了攻击，" + recipient.nickname + "受到 " + damage + " 点伤害。");
                }
            }
            if (weakenedRounds > 0) weakenedRounds--;
            guarding.Clear();
            if (!EnsureLivingDeployment())
            { Outcome = BattleOutcome.Defeat; log.Add("所有随身伙伴均已倒下。返回营地休息后再来。"); return; }
            round++;
            BeginRound();
        }

        private void BeginRound()
        {
            threatenedCompanion = null;
            threatIntercepted = false;
            lastRelaySkillActor = null;
            dodging.Clear();
            parrying.Clear();
            submittedReactions.Clear();
            roundReactionPlan = Kind == BattleKind.Wild ? null : BattleReactionPlan.Create(Wild.speciesId, round, TideWaveIncoming);
            if (BossGuardBroken && round >= guardRecoversOnRound)
            {
                BossGuard = BossGuardMax;
                log.Add(WildSpecies.displayName + "重新稳住了防势。");
            }
            pending.Clear();
            foreach (var member in participants)
                if (member.currentHp > 0) pending.Add(member);
            if (TideWaveIncoming)
            {
                tideOpening = false;
                log.Add("蟹王压低双钳。浪涌将在本轮扫过所有出战伙伴！");
            }
            else if (TideIsOpen)
                log.Add("浪头退去，蟹王的甲壳露出破绽。趁这一轮反击！");
            else if (!IsCaptureLesson && (Kind != BattleKind.FinalBoss || FinalStage == FinalBossStage.Awakened)
                && round % 3 == 2 && pending.Count > 0)
                AnnounceTargetedStrike();
        }

        private void AnnounceTargetedStrike()
        {
            threatenedCompanion = pending[((round - 2) / 3) % pending.Count];
            if (IsObserverTrial)
            {
                foreach (var member in pending)
                    if (HealthFraction(member) < HealthFraction(threatenedCompanion)) threatenedCompanion = member;
            }
            string strike = IsObserverTrial ? "聚起定向回响" : "正在蓄力";
            string options = Kind == BattleKind.Wild ? "防御或换人接应。" : "看准时机闪避或防反，也可防御。";
            log.Add(WildSpecies.displayName + strike + "，瞄准了" + threatenedCompanion.nickname + "。" + options);
        }

        private bool EnsureLivingDeployment()
        {
            if (participants.Exists(x => x.currentHp > 0)) return true;
            var reserves = new List<CreatureInstance>();
            foreach (var member in party.Members)
                if (member.currentHp > 0 && catalog.ContainsKey(member.speciesId) && !participants.Contains(member))
                    reserves.Add(member);
            if (reserves.Count == 0) return false;
            participants.Clear();
            foreach (var member in reserves)
            {
                if (participants.Count == PartyRoster.DeploymentCapacity) break;
                participants.Add(member);
                if (!contributors.Contains(member)) contributors.Add(member);
                log.Add("后备伙伴" + member.nickname + "接替倒下的队友出战。");
            }
            SyncDeployment();
            return true;
        }

        private void SyncDeployment()
        {
            var ids = new List<string>();
            foreach (var member in participants) ids.Add(member.instanceId);
            party.TrySetDeployment(ids, out _);
        }

        private void AwakenStarter()
        {
            var starter = new List<CreatureInstance>(party.Members).Find(x => x.isStarter);
            if (starter == null)
            { Outcome = BattleOutcome.Defeat; log.Add("没有初始伙伴回应共鸣。"); return; }
            starter.awakened = true;
            AwakenedStarter = starter;
            starter.bond = Mathf.Max(starter.bond, 50);
            RecordEffect(BattleEffectKind.Awaken, starter, starter);
            if (!participants.Contains(starter))
            {
                if (participants.Count >= PartyRoster.DeploymentCapacity) participants.RemoveAt(participants.Count - 1);
                participants.Insert(0, starter);
                if (!contributors.Contains(starter)) contributors.Add(starter);
            }
            SyncDeployment();
            foreach (var member in participants)
            {
                int healthBefore = member.currentHp;
                member.currentHp = Mathf.Max(1, Mathf.CeilToInt(CreatureInstance.MaxHp(catalog[member.speciesId], member.level) * 0.65f));
                if (member.currentHp > healthBefore)
                    RecordEffect(BattleEffectKind.Heal, starter, member, member.currentHp - healthBefore);
            }
            FinalStage = FinalBossStage.Awakened;
            BossGuard = BossGuardMax;
            guardRecoversOnRound = 0;
            int wildHealthBefore = Wild.currentHp;
            Wild.currentHp = Mathf.Max(Wild.currentHp, Mathf.CeilToInt(CreatureInstance.MaxHp(WildSpecies, Wild.level) * 0.45f));
            if (Wild.currentHp > wildHealthBefore)
                RecordEffect(BattleEffectKind.Heal, Wild, Wild, Wild.currentHp - wildHealthBefore);
            guarding.Clear();
            weakenedRounds = 0;
            rooted = false;
            rootRecoveryUntilRound = 0;
            round++;
            BeginRound();
            // Give the awakened starter the first response without reordering the player's active slots.
            pending.Remove(starter);
            pending.Insert(0, starter);
            log.Add(starter.nickname + "因羁绊完成超进化，唤醒了倒下的伙伴！最终反击仍需你的指挥。");
        }

        private void GrantRewards()
        {
            if (rewardsGranted) return;
            rewardsGranted = true;
            int experience = IsCaptureLesson ? 8 : Kind == BattleKind.Wild ? 16 + Wild.level * 8 : 45 + Wild.level * 10;
            foreach (var member in contributors)
            {
                var species = catalog[member.speciesId];
                int previousLevel = member.level;
                int previousExperience = Mathf.Max(0, member.experience);
                int previousBond = member.bond;
                string previousName = member.nickname;
                int levels = GrowthRules.GrantExperience(member, species, experience);
                member.bond = Mathf.Clamp(member.bond + (IsCaptureLesson ? 2 : Kind == BattleKind.Wild ? 4 : 8), 0, 100);
                int gainedExperience = GrowthRules.ExperienceReceived(member, previousLevel, previousExperience);
                log.Add(gainedExperience > 0
                    ? previousName + "获得 " + gainedExperience + " 经验" + (levels > 0 ? "，升至 Lv." + member.level : "") + "。"
                    : previousName + "已达最高等级。");
                string evolvedName = null;
                if (GrowthRules.TryEvolve(member, catalog, out var evolved))
                {
                    evolvedName = evolved.displayName;
                    log.Add(previousName + "进化为 " + evolved.displayName + "！");
                }
                growthRewards.Add(new BattleGrowthReward(previousName, gainedExperience,
                    member.bond - previousBond, previousLevel, member.level, evolvedName));
            }
        }

        private void RecordEffect(BattleEffectKind kind, CreatureInstance source, CreatureInstance target, int amount = 0,
            int hitIndex = -1, int hitCount = 1)
            => lastEffects.Add(new BattleEffect(kind, source.instanceId, target.instanceId, amount,
                catalog[source.speciesId].primaryElement, hitIndex, hitCount));

        private BattleActionResult Result(bool success, string message) => new BattleActionResult(success, message, Outcome);
        private BattleActionResult NewMessages(int index)
        {
            ActionSequence++;
            return Result(true, string.Join("\n", log.GetRange(index, log.Count - index)));
        }
    }
}

using System;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        internal const string CenterArrivalFlag = "center-arrival";
        public const int NurserySeconds = 120;
        public const int TidewindGrassSeconds = 90;
        public const int TidewindGrassYield = 2;
        public const int WovenMatCost = 2;
        public const int ForestNurserySeconds = 180;
        public const int ForestNurseryCompostSeconds = 120;
        public const int ForestNurseryExperience = 24;
        public const int ForestNurseryBond = 6;
        public const int TideKelpExperience = 8;
        public const int TideKelpBond = 2;
        public const int ForestNurserySeedReturn = 1;
        internal const string ForestNurseryClue = "M02_RESTORED_CLEARING";
        internal const string WovenMatFlag = "center-tidewind-woven-mat";
        internal static readonly int[] CollectionTargets = { 3, 6, 12, 18 };
        private static readonly int[] CollectionCoins = { 12, 24, 42, 68 };
        private DesignPackCompanionCenter companionCenter;
        private int nurseryPlotIndex;
        private float centerRevealStarted;
        private float nextCenterRefresh;

        public bool CompanionCenterUnlocked => OpeningPhase == OpeningStage.Complete
            || OpeningPhase == OpeningStage.None && Party.Count > 0;
        public bool ForestNurseryUnlocked => Progress.seals.HasSeal(DesignPackForestGeometry.Guardian)
            && Progress.storyFlags.Contains(ForestNurseryClue);
        public bool ShellCalmTrainingUnlocked => Progress.storyFlags.Contains(DesignPackNarrative.CampShellSign);
        public bool PrismRelayTrainingUnlocked => Progress.storyFlags.Contains(DesignPackRuinsInterior.SpecimenLabel);
        public bool CoralWardTrainingUnlocked => Progress.seals.HasSeal("tidal-warden");
        public int NurseryPlotIndex => nurseryPlotIndex;
        public bool WovenMatPlaced => Progress.storyFlags.Contains(WovenMatFlag);
        internal bool IsCenterStorage => CanUseCenterPanel(GamePanel.Storage);
        public int CollectedSpeciesCount => Progress.adoptedSpeciesIds.Count;
        internal float CenterRevealTime => Time.unscaledTime - centerRevealStarted;

        private bool EnterOrUseCompanionCenter(string kind, string id)
        {
            if (kind == "center-door")
            {
                var door = DesignPackCompanionCenter.DoorFrom(Progress.roomId);
                if (door == null || door.SourceExitId != id) return true;
                if (door.TargetRoom == DesignPackCompanionCenter.RoomId && !CompanionCenterUnlocked)
                {
                    // The original shed's storage service is available before its new courtyard opens.
                    OpenStorage();
                    Notify("向 Watcher 交接首次捕获后，伙伴中心会开放苗圃和训练场。");
                    return true;
                }
                if (ChangeRoom(door.TargetRoom, true, Progress.roomId)) TryBeginCenterReveal();
                return true;
            }
            if (kind != "center-station") return false;
            if (Progress.roomId != DesignPackCompanionCenter.RoomId || !CompanionCenterUnlocked) return true;
            if (id == DesignPackCompanionCenter.Care)
            {
                foreach (var creature in Storage.Members)
                    creature.currentHp = CreatureInstance.MaxHp(Catalog[creature.speciesId], creature.level);
                Notify("随行和寄存的伙伴都恢复了体力。");
                Recover(false);
                return true;
            }
            if (id == DesignPackCompanionCenter.Storage) { OpenStorage(); return true; }
            if (id == DesignPackCompanionCenter.Mentor) { SetPanel(GamePanel.CenterTraining); return true; }
            if (id == DesignPackCompanionCenter.Register) { TrackAdoptedSpecies(); SetPanel(GamePanel.CenterCollection); return true; }
            int plot = Array.IndexOf(DesignPackCompanionCenter.PlotIds, id);
            if (plot >= 0)
            {
                nurseryPlotIndex = plot;
                SetPanel(GamePanel.CenterNursery);
            }
            return true;
        }

        private bool CanUseCenterPanel(GamePanel panel)
            => Panel == panel && Progress.roomId == DesignPackCompanionCenter.RoomId && CompanionCenterUnlocked;

        public CompanionNurseryPlot GetNurseryPlot(int plot)
            => Progress.nurseryPlots.Find(candidate => candidate.index == plot);

        public long NurseryRemaining(CompanionNurseryPlot plot)
            => plot == null ? 0 : Math.Max(0L, plot.readyAtUtc - DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        public void PlantNurseryPlot() => PlantNurseryPlot(CompanionNurseryCrop.Berries);

        public void PlantTidewindGrass() => PlantNurseryPlot(CompanionNurseryCrop.TidewindGrass);

        public void PlantForestNurseryPlot()
        {
            if (ForestNurseryUnlocked) PlantNurseryPlot(CompanionNurseryCrop.ForestHerbs);
        }

        public void PlantForestNurseryWithCompost()
        {
            if (ForestNurseryUnlocked) PlantNurseryPlot(CompanionNurseryCrop.ForestHerbs, withCompost: true);
        }

        private void PlantNurseryPlot(CompanionNurseryCrop crop, bool withCompost = false)
        {
            if (!CanUseCenterPanel(GamePanel.CenterNursery) || GetNurseryPlot(nurseryPlotIndex) != null) return;
            bool forestHerbs = crop == CompanionNurseryCrop.ForestHerbs;
            string seed = crop switch
            {
                CompanionNurseryCrop.ForestHerbs => "pollen",
                CompanionNurseryCrop.TidewindGrass => GameCatalog.TidewindGrassSeedId,
                _ => "berry"
            };
            int seeds = forestHerbs && !withCompost ? 2 : 1;
            if (Inventory.GetCount(seed) < seeds || Inventory.GetCount("dew") < 1
                || withCompost && Inventory.GetCount(CampfireExperiments.SproutCompost) < 1)
            {
                Notify(withCompost ? "需要花粉 ×1、露水 ×1、森芽培土 ×1。"
                    : "需要" + GameCatalog.ItemName(seed) + " ×" + seeds + " 作种，露水 ×1 浇灌。");
                return;
            }
            Inventory.TryConsume(seed, seeds);
            Inventory.TryConsume("dew");
            if (withCompost) Inventory.TryConsume(CampfireExperiments.SproutCompost);
            int duration = crop switch
            {
                CompanionNurseryCrop.ForestHerbs => withCompost ? ForestNurseryCompostSeconds : ForestNurserySeconds,
                CompanionNurseryCrop.TidewindGrass => TidewindGrassSeconds,
                _ => NurserySeconds
            };
            Progress.nurseryPlots.Add(new CompanionNurseryPlot {
                index = nurseryPlotIndex, readyAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + duration,
                crop = crop, forestHerbs = forestHerbs
            });
            FinishCenterAction(withCompost ? "已拌入森芽培土，森息药草约 " + duration + " 秒后成熟。"
                : forestHerbs ? "已种下森息药草。成熟后可选一位伙伴一起照料。"
                : crop == CompanionNurseryCrop.TidewindGrass ? "潮风草已播种。约 90 秒后可回来割草穗。"
                : "已播种。你可以继续探索，成熟后回苗圃采收。");
        }

        public void HarvestNurseryPlot()
        {
            if (!CanUseCenterPanel(GamePanel.CenterNursery)) return;
            var plot = GetNurseryPlot(nurseryPlotIndex);
            if (plot == null || plot.Crop == CompanionNurseryCrop.ForestHerbs || NurseryRemaining(plot) > 0) return;
            bool tidewindGrass = plot.Crop == CompanionNurseryCrop.TidewindGrass;
            if (tidewindGrass)
            {
                if (Inventory.GetCount(GameCatalog.TidewindGrassSheafId) > int.MaxValue - TidewindGrassYield)
                { Notify("潮风草穗已满，请先腾出位置。"); return; }
                Inventory.Add(GameCatalog.TidewindGrassSheafId, TidewindGrassYield);
            }
            else if (!GrantCenterYield("berry", 3, "pollen", 2)) return;
            Progress.nurseryPlots.Remove(plot);
            FinishCenterAction(tidewindGrass ? "收获潮风草穗 ×2。可去栖息庭编窝垫，或卖给营地补给铺。"
                : "采收野莓 ×3、花粉 ×2。");
        }

        public void PlaceCompanionWovenMat()
        {
            if (!IsCenterStorage || WovenMatPlaced) return;
            if (!Inventory.TryConsume(GameCatalog.TidewindGrassSheafId, WovenMatCost))
            { Notify("编窝垫需要两份潮风草穗。"); return; }
            Progress.storyFlags.Add(WovenMatFlag);
            SetPanel(GamePanel.Explore);
            FinishCenterAction("草编窝垫已铺在栖息庭的围栏后。寄存的伙伴可以在这里休息。");
        }

        public string ForestNurseryCareRequirement(CreatureInstance creature)
        {
            if (creature == null) return "请选择一位伙伴";
            if (creature.level >= GrowthRules.LevelCap && creature.bond >= 100) return "成长已满";
            if (Inventory.GetCount("pollen") > int.MaxValue - ForestNurserySeedReturn) return "花粉已满，先腾出位置";
            return null;
        }

        public void TendCompanionWithForestHerbs(string instanceId)
        {
            if (!CanUseCenterPanel(GamePanel.CenterNursery)) return;
            var plot = GetNurseryPlot(nurseryPlotIndex);
            if (plot == null || plot.Crop != CompanionNurseryCrop.ForestHerbs || NurseryRemaining(plot) > 0) return;
            var creature = Party.Members.Concat(Storage.Members).FirstOrDefault(member => member.instanceId == instanceId);
            string requirement = ForestNurseryCareRequirement(creature);
            if (requirement != null) { Notify(requirement); return; }

            string growth = GrantCareGrowth(creature, ForestNurseryExperience, ForestNurseryBond, "照料了森息药草");
            Inventory.Add("pollen", ForestNurserySeedReturn);
            Progress.nurseryPlots.Remove(plot);
            FinishCenterAction(growth + "留种：花粉 ×" + ForestNurserySeedReturn + "。");
        }

        public string TideKelpCareRequirement(CreatureInstance creature)
        {
            if (creature == null || !Party.Members.Contains(creature)) return "请选择随身伙伴";
            if (creature.level >= GrowthRules.LevelCap && creature.bond >= 100) return "成长已满";
            return Inventory.GetCount(GameCatalog.TideKelpId) > 0 ? null : "缺少浅湾潮藻";
        }

        public void FeedTideKelp(string instanceId)
        {
            if (Panel != GamePanel.Party || Battle != null) return;
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            string requirement = TideKelpCareRequirement(creature);
            if (requirement != null) { Notify(requirement); return; }
            if (!Inventory.TryConsume(GameCatalog.TideKelpId)) return;
            string growth = GrantCareGrowth(creature, TideKelpExperience, TideKelpBond, "吃下了浅湾潮藻");
            PlaySound("pickup");
            Notify(growth);
            Save(false);
        }

        private string GrantCareGrowth(CreatureInstance creature, int experience, int bond, string activity)
        {
            int fromLevel = creature.level;
            int fromExperience = creature.experience;
            int fromBond = creature.bond;
            string name = creature.nickname;
            GrowthRules.GrantExperience(creature, Catalog[creature.speciesId], experience);
            creature.bond = Mathf.Min(100, creature.bond + bond);
            int gained = GrowthRules.ExperienceReceived(creature, fromLevel, fromExperience);
            string growth = name + activity + "。经验 +" + gained + "，亲密 +" + (creature.bond - fromBond);
            if (creature.level > fromLevel) growth += "，升至 Lv." + creature.level;
            if (GrowthRules.TryEvolve(creature, Catalog, out var evolved))
            {
                Discover(evolved.speciesId);
                opening.RefreshCompanion();
                growth += "，进化为" + evolved.displayName;
            }
            return growth + "。";
        }

        public string HarborWardRequirement(CreatureInstance creature)
        {
            if (creature.knowsHarborWard) return "已学会";
            if (creature.level < 4 || creature.bond < 6) return "需要四级和六点亲密度";
            if (Inventory.GetCount("pollen") < 2 || Inventory.GetCount("dew") < 1) return "需要花粉 ×2、露水 ×1";
            return null;
        }

        public void TeachHarborWard(string instanceId)
        {
            if (!CanUseCenterPanel(GamePanel.CenterTraining)) return;
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            if (creature == null) return;
            string reason = HarborWardRequirement(creature);
            if (reason != null) { Notify(reason); return; }
            Inventory.TryConsume("pollen", 2);
            Inventory.TryConsume("dew");
            creature.knowsHarborWard = true;
            FinishCenterAction(creature.nickname + "学会了潮息护航。");
        }

        public string CoralWardRequirement(CreatureInstance creature)
        {
            if (creature == null) return "请选择随身伙伴";
            if (creature.knowsCoralWard) return "已学会";
            if (!CoralWardTrainingUnlocked) return "潮印稳住回水湾后开放";
            if (creature.level < 4 || creature.bond < 6) return "需要四级和六点亲密度";
            if (Inventory.GetCount(GameCatalog.BackwaterCoralId) < 1 || Inventory.GetCount("shell") < 1)
                return "需要回水珊枝 ×1、贝壳 ×1";
            return null;
        }

        public void TeachCoralWard(string instanceId)
        {
            if (!CanUseCenterPanel(GamePanel.CenterTraining)) return;
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            if (creature == null) return;
            string reason = CoralWardRequirement(creature);
            if (reason != null) { Notify(reason); return; }
            Inventory.TryConsume(GameCatalog.BackwaterCoralId);
            Inventory.TryConsume("shell");
            creature.knowsHarborWard = true;
            creature.knowsCoralWard = true;
            FinishCenterAction(creature.nickname + "学会了" + BattleSession.CoralWardName + "。护航时还能保护另一位出战伙伴。");
        }

        public string ShellCalmRequirement(CreatureInstance creature)
        {
            if (creature.knowsShellCalm) return "已学会";
            if (!ShellCalmTrainingUnlocked) return "先读营地东南的贝滩路牌";
            if (creature.level < 4 || creature.bond < 6) return "需要四级和六点亲密度";
            if (Inventory.GetCount("shell") < 1 || Inventory.GetCount("pollen") < 1) return "需要贝壳 ×1、花粉 ×1";
            return null;
        }

        public void TeachShellCalm(string instanceId)
        {
            if (!CanUseCenterPanel(GamePanel.CenterTraining)) return;
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            if (creature == null) return;
            string reason = ShellCalmRequirement(creature);
            if (reason != null) { Notify(reason); return; }
            Inventory.TryConsume("shell");
            Inventory.TryConsume("pollen");
            creature.knowsShellCalm = true;
            FinishCenterAction(creature.nickname + "学会了贝声安抚。");
        }

        public string PrismRelayRequirement(CreatureInstance creature)
        {
            if (creature.knowsPrismRelay) return "已学会";
            if (!PrismRelayTrainingUnlocked) return "先读晶簇档案馆东廊的晶样标签";
            if (creature.level < 5 || creature.bond < 6) return "需要五级和六点亲密度";
            if (Inventory.GetCount("crystal") < 2) return $"需要{GameCatalog.ItemName("crystal")} ×2";
            return null;
        }

        public void TeachPrismRelay(string instanceId)
        {
            if (!CanUseCenterPanel(GamePanel.CenterTraining)) return;
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            if (creature == null) return;
            string reason = PrismRelayRequirement(creature);
            if (reason != null) { Notify(reason); return; }
            if (!Inventory.TryConsume("crystal", 2)) return;
            creature.knowsPrismRelay = true;
            FinishCenterAction(creature.nickname + "学会了棱镜协练。");
        }

        private void TrackAdoptedSpecies()
        {
            foreach (var creature in Party.Members.Concat(Storage.Members))
            {
                Remember(creature.speciesId);
                if (creature.evolutionStage == 0) continue;
                // A pre-center save may already contain the evolved form. Its earlier form was owned as well.
                var earlier = Catalog.Values.FirstOrDefault(species => species.evolutionTarget != null
                    && species.evolutionTarget.speciesId == creature.speciesId);
                if (earlier != null) Remember(earlier.speciesId);
            }

            void Remember(string id)
            {
                if (!Progress.adoptedSpeciesIds.Contains(id)) Progress.adoptedSpeciesIds.Add(id);
            }
        }

        internal int CollectionCoinReward(int milestone) => CollectionCoins[Array.IndexOf(CollectionTargets, milestone)];

        public void ClaimCenterCollection(int milestone)
        {
            if (!CanUseCenterPanel(GamePanel.CenterCollection) || Array.IndexOf(CollectionTargets, milestone) < 0) return;
            if (CollectedSpeciesCount < milestone || Progress.claimedCollectionRewards.Contains(milestone)) return;
            int coins = CollectionCoinReward(milestone);
            if (!GrantCenterYield(ShopCatalog.CurrencyItemId, coins, "resonance-capsule", milestone / 6 + 1)) return;
            Progress.claimedCollectionRewards.Add(milestone);
            FinishCenterAction("已领取 " + milestone + " 种伙伴的收藏奖励。");
        }

        private bool GrantCenterYield(string first, int firstAmount, string second, int secondAmount)
        {
            if (Inventory.GetCount(first) > int.MaxValue - firstAmount || Inventory.GetCount(second) > int.MaxValue - secondAmount)
            { Notify("物品数量已达上限。"); return false; }
            Inventory.Add(first, firstAmount);
            Inventory.Add(second, secondAmount);
            return true;
        }

        private void FinishCenterAction(string message)
        {
            nextCenterRefresh = 0f;
            PlaySound("pickup");
            Notify(message);
            Save(false);
        }

        private void UpdateCompanionCenter()
        {
            if (Progress.roomId != DesignPackCompanionCenter.RoomId || Time.unscaledTime < nextCenterRefresh) return;
            nextCenterRefresh = Time.unscaledTime + .5f;
            companionCenter.Refresh(Progress.nurseryPlots, Storage.Members, Catalog, WovenMatPlaced);
        }

        private void TryBeginCenterReveal()
        {
            if (Progress.roomId != DesignPackCompanionCenter.RoomId || Progress.storyFlags.Contains(CenterArrivalFlag)) return;
            centerRevealStarted = Time.unscaledTime;
            SetPanel(GamePanel.CenterReveal);
            PlaySound("interact");
        }

        private void UpdateCenterReveal()
        {
            float elapsed = CenterRevealTime;
            float pan = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 2.4f, elapsed));
            Vector2 focus = new Vector2(DesignPackCompanionCenter.Bounds.center.x, DesignPackCompanionCenter.Bounds.yMax - 8.8f);
            follow.FocusPoint = Vector2.Lerp(motor.transform.position, focus, pan);
            follow.FocusSize = Mathf.Lerp(5.6f, 8.8f, pan);
            if (elapsed >= 5.6f || elapsed >= .45f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))) FinishCenterReveal();
        }

        public void FinishCenterReveal()
        {
            if (Panel != GamePanel.CenterReveal) return;
            follow.ClearFocus();
            if (!Progress.storyFlags.Contains(CenterArrivalFlag)) Progress.storyFlags.Add(CenterArrivalFlag);
            sensor.SuppressInteraction();
            SetPanel(GamePanel.Explore);
            Save(false);
        }
    }
}

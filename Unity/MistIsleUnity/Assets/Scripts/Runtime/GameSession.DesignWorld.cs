using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private float nextNodeRefresh;
        private DesignPackTideFerry tideFerry;
        private Action finishDesignReveal;
        internal bool ShowTwinSealCausewayCaption { get; private set; }

        private void FinishDesignReveal()
        {
            if (finishDesignReveal == null) return;
            var finish = finishDesignReveal;
            finishDesignReveal = null;
            follow?.ClearFocus();
            finish();
        }
        public bool IsFerryRiding => tideFerry != null && tideFerry.IsRiding;
        internal (bool Moving, bool DockedAtWest, Vector2 Position)? LiveTideFerry => Progress.roomId == "tidal-0" && tideFerry != null
            ? (tideFerry.IsMoving, tideFerry.IsDockedAtWest, (Vector2)tideFerry.transform.position) : null;
        public bool HasThreeSeals => Progress.seals.HasSeal("glowglade-warden") && Progress.seals.HasSeal("tidal-warden") && Progress.seals.HasSeal("crystal-warden");
        private bool HomecomingReplySent => Progress.storyFlags.Contains(DesignPackNarrative.HomecomingReply);

        public bool NodeAvailable(string id)
        {
            if (id == "tutorial-coast-crab") return !Progress.captureTutorialCompleted;
            if (id == DesignPackTidewindGeometry.EncounterGrass
                && OpeningPhase > OpeningStage.None && OpeningPhase < OpeningStage.Complete) return false;
            if (DesignPackCatalog.TryGetInteraction(id, out var node))
            {
                if (!string.IsNullOrEmpty(node.RequiredGuardianId) && !Progress.seals.HasSeal(node.RequiredGuardianId)) return false;
                if (!string.IsNullOrEmpty(node.RequiredFieldId) && !Progress.completedFieldIds.Contains(node.RequiredFieldId)) return false;
            }
            if (Progress.openedChestIds.Contains(id)) return false;
            var state = Progress.nodeRefreshStates.FirstOrDefault(value => value.id == id);
            return state != null ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= state.availableAtUtc : !Progress.collectedNodeIds.Contains(id);
        }

        internal void RefreshOpeningGrassInteraction()
        {
            var grass = World?.Interactions.FirstOrDefault(target => target.Id == DesignPackTidewindGeometry.EncounterGrass);
            if (grass != null) grass.SetAvailable(NodeAvailable(grass.Id));
        }

        private void DepleteNode(string id, int seconds)
        {
            var state = Progress.nodeRefreshStates.FirstOrDefault(value => value.id == id);
            if (state == null) { state = new NodeRefreshState { id = id }; Progress.nodeRefreshStates.Add(state); }
            state.availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Mathf.Max(10, seconds);
            if (!Progress.collectedNodeIds.Contains(id)) Progress.collectedNodeIds.Add(id);
            World.SetCollected(id);
        }

        private void RefreshDesignNodes()
        {
            if (World == null || Time.unscaledTime < nextNodeRefresh) return;
            nextNodeRefresh = Time.unscaledTime + 1f;
            SyncDesignExitGates();
            foreach (var target in World.Interactions)
            {
                if (target.Kind != "resource" && target.Kind != "encounter") continue;
                bool ready = NodeAvailable(target.Id);
                if (target.CanInteract != ready) target.SetAvailable(ready);
                if (ready) Progress.collectedNodeIds.Remove(target.Id);
            }
        }

        private void RestoreDesignObjects()
        {
            tideFerry?.ResetAtWestBank();
            foreach (var target in World.Interactions.Where(value => value.Kind == "chest"))
                target.SetAvailable(!Progress.openedChestIds.Contains(target.Id));
            World.ResetFields(id => Progress.completedFieldIds.Contains(id));
            lighthouse?.SetGateOpen(World.IsFieldOpen(DesignPackLighthouseGeometry.Gate));
            foreach (var target in World.Interactions.Where(value => value.Kind == "encounter"))
                target.SetAvailable(NodeAvailable(target.Id));
            RefreshWaypointMarkers();
            RefreshDesignWorldConsequences();
        }

        /// <summary>Called after a recorded guardian victory as well as restoration of an existing save.</summary>
        public void RefreshDesignWorldConsequences()
        {
            bool forest = Progress.seals.HasSeal("glowglade-warden");
            bool tide = Progress.seals.HasSeal("tidal-warden");
            bool crystal = Progress.seals.HasSeal("crystal-warden");
            foreach (var consequence in GetComponentsInChildren<DesignPackWorldConsequences>(true))
                consequence.ApplyForestRecovery(forest);
            foreach (var ruins in GetComponentsInChildren<DesignPackRuinsComposition>(true))
                ruins.ApplyGuardianRecovery(tide, crystal);
            if (World == null) return;
            SyncDesignExitGates();
            World.SetFieldOpen(DesignPackRuinsGeometry.TwinSealCrossingGate, tide && crystal);
            World.SetTwinSealCausewayLights(tide, crystal);
            RefreshForestPassages();
            RefreshLighthouseProgress();
            foreach (var target in World.Interactions.Where(value => value.Kind == "resource"))
                if (DesignPackCatalog.TryGetInteraction(target.Id, out var node)
                    && (!string.IsNullOrEmpty(node.RequiredGuardianId) || !string.IsNullOrEmpty(node.RequiredFieldId)))
                    target.SetAvailable(NodeAvailable(target.Id));
        }

        private void RefreshForestPassages()
        {
            bool restored = Progress.seals.HasSeal(DesignPackForestGeometry.Guardian);
            bool bridgeOpen = Progress.completedFieldIds.Contains(DesignPackForestGeometry.RootBridge);
            bool inTrial = Battle != null && encounterId == DesignPackForestGeometry.Guardian;
            World.SetFieldOpen(DesignPackForestGeometry.LookoutShortcutGate, bridgeOpen);
            World.SetFieldOpen(DesignPackForestGeometry.SealGate, !inTrial && (restored || bridgeOpen));
            World.SetFieldOpen(DesignPackForestGeometry.ReturnGate, !inTrial && restored);
        }

        private void SyncDesignExitGates()
        {
            foreach (var exit in DesignPackCatalog.Maps.SelectMany(map => map.Exits))
            {
                bool allowedByStory = OpeningPhase == OpeningStage.None || OpeningPhase == OpeningStage.Complete || exit.TargetRoom == "camp-0"
                    || exit.TargetRoom == "coast-0" && (OpeningPhase == OpeningStage.FollowGuide || OpeningPhase == OpeningStage.FirstEncounter || OpeningPhase == OpeningStage.ReportWatcher);
                World.SetFieldOpen(exit.Id, allowedByStory && (exit.Requires.Length == 0 || HasThreeSeals));
            }
        }

        private bool HandleDesignAction(string kind, string id)
        {
            if (kind == DesignPackLighthouseGeometry.WestRelayKind)
            {
                if (id == DesignPackLighthouseGeometry.WestRelay) UseLighthouseWestRelay();
                return true;
            }
            if (kind == DesignPackTidewindSupplies.Kind)
            {
                if (id == DesignPackTidewindSupplies.Station) ReadTidewindSupplyPost();
                return true;
            }
            if (kind == DesignPackWaypoints.Kind)
            {
                UseWaypoint(id);
                return true;
            }
            if (kind == DesignPackRuinsInterior.ArchiveLabelKind)
            {
                if (Progress.roomId == DesignPackRuinsInterior.IndexId
                    && (id == DesignPackRuinsInterior.ReadingLedger || id == DesignPackRuinsInterior.SpecimenLabel))
                    ObserveDesignStory(id);
                return true;
            }
            if (kind == "ruins-door")
            {
                if (DesignPackCatalog.TryGetExitById(id, out var door) && door.SourceRoom == Progress.roomId)
                    ChangeRoom(door.TargetRoom, true, Progress.roomId);
                return true;
            }
            if (EnterOrUseCompanionCenter(kind, id)) return true;
            if (kind == "hut-door")
            {
                var door = DesignPackTravelerHut.DoorFrom(Progress.roomId);
                if (door != null && door.SourceExitId == id) ChangeRoom(door.TargetRoom, true, Progress.roomId);
                return true;
            }
            if (Progress.roomId == DesignPackTravelerHut.RoomId)
            {
                if (kind == "hut-chart" && id == DesignPackTravelerHut.Chart) SetPanel(GamePanel.WorldMap);
                else if (kind == "hut-journal" && id == DesignPackTravelerHut.Journal) { ObserveDesignStory(id); Save(false); }
                else return false;
                return true;
            }
            if (kind == "ferry" && Progress.roomId == "tidal-0" && tideFerry != null)
            {
                string message = tideFerry.Use(id, motor, arrived =>
                {
                    if (!isActiveAndEnabled || Panel != GamePanel.Explore) return;
                    SetPanel(GamePanel.Explore);
                    sensor.SuppressInteraction();
                    if (!arrived) return;
                    Notify("浮台已靠岸。可以继续探索，也可以从这里返回。 ");
                    Save(false);
                });
                if (IsFerryRiding) sensor.InputEnabled = false;
                Notify(message);
                return true;
            }
            if (kind == "npc" && (id == "watcher" || id == "shiguang")
                && (OpeningPhase == OpeningStage.None || OpeningPhase == OpeningStage.Complete))
            {
                string returnKey = "camp-return:" + id + ":"
                    + (Progress.seals.HasSeal("glowglade-warden") ? "f" : "")
                    + (Progress.seals.HasSeal("tidal-warden") ? "t" : "")
                    + (Progress.seals.HasSeal("crystal-warden") ? "c" : "")
                    + (Progress.seals.HasSeal("lighthouse-warden") ? "l" : "")
                    + (Progress.chapterCompleted ? HomecomingReplySent ? ":reply-received" : ":reply-pending" : ":journey");
                if (id == "watcher" && Progress.storyFlags.Contains(returnKey))
                { SetPanel(GamePanel.Watcher); return true; }
                SayPages(DesignPackNarrative.ReturnToCamp(id, Progress.seals, Progress.chapterCompleted, HomecomingReplySent),
                    () => {
                        if (!Progress.storyFlags.Contains(returnKey)) Progress.storyFlags.Add(returnKey);
                        Save(false);
                        if (id == "watcher") SetPanel(GamePanel.Watcher);
                    });
                return true;
            }
            if (kind == "exit")
            {
                if (DesignPackCatalog.GetExit(Progress.roomId, id) == null) return true;
                ChangeRoom(id, true, Progress.roomId);
                return true;
            }
            if (kind == "guardian" || kind == "boss")
            {
                if (kind == "guardian" && Progress.seals.HasSeal(id))
                { SayPages(DesignPackNarrative.AfterGuardian(id, World.IsFieldOpen(DesignPackRuinsGeometry.TwinSealCrossingGate))); return true; }
                string prerequisite = id == "glowglade-warden" ? "M02_ROOT_BRIDGE" : id == "tidal-warden" ? "M03_WATER_CHANNEL"
                    : id == "crystal-warden" ? "M03_CONDUIT" : "M04_THREE_SEAL_GATE";
                if (!Progress.completedFieldIds.Contains(prerequisite))
                { Say("守护之路", "先照看这里尚未恢复的机关，再向守卫请求认可。\n\n" + Objective); return true; }
                if (kind == "boss" && !Progress.seals.CanEnterLighthouse)
                { Say("灯塔前庭", "观测者仍在等待第四场守护试炼的回应。先到前庭与它见面。 "); return true; }
                if (Progress.chapterCompleted && kind == "boss") { Say("雾散之后", "航路已经重新开放。你与伙伴仍可以回到各处继续旅行。 "); return true; }
                var guardian = World.GetActor(id)?.GetComponentInChildren<SpriteRenderer>();
                BeginDialoguePages(DesignPackNarrative.BeforeGuardian(id),
                    () => StartEncounter(id, kind == "boss" ? BattleKind.FinalBoss : BattleKind.Guardian), null, guardian);
                return true;
            }
            if (!DesignPackCatalog.TryGetInteraction(id, out var node)) return false;
            switch (kind)
            {
                case "shop": SetPanel(GamePanel.Shop); return true;
                case "resource":
                    if (!NodeAvailable(id)) { Notify("这里的资源还在恢复。 "); return true; }
                    if (string.IsNullOrEmpty(node.ItemId)) { Notify("这处资源尚未配置。 "); return true; }
                    bool hasMistSpores = id == DesignPackForestSporeCluster.ResourceId;
                    if (Inventory.GetCount(node.ItemId) > int.MaxValue - node.Amount
                        || hasMistSpores && Inventory.GetCount(GameCatalog.MistSporesId) == int.MaxValue)
                    { Notify(hasMistSpores ? "背包里的花粉或瀑雾孢粉已满。" : "背包里的" + GameCatalog.ItemName(node.ItemId) + "已满。"); return true; }
                    Inventory.Add(node.ItemId, node.Amount);
                    if (hasMistSpores) Inventory.Add(GameCatalog.MistSporesId);
                    DepleteNode(id, node.RespawnSeconds);
                    int recovered = 0;
                    if (id == "M02_RECOVERY_HERBS")
                        foreach (var companion in Party.Members.Where(creature => creature.currentHp > 0))
                        {
                            int before = companion.currentHp;
                            companion.currentHp = Mathf.Min(CreatureInstance.MaxHp(Catalog[companion.speciesId], companion.level), before + 4);
                            recovered += companion.currentHp - before;
                        }
                    string harvest = "采集 " + GameCatalog.ItemName(node.ItemId) + " ×" + node.Amount;
                    if (hasMistSpores) harvest += "、瀑雾孢粉 ×1";
                    if (MarkTidewindSample(id)) harvest += "。一份可交到营地补给商店。";
                    Notify(harvest + (id == "M02_RECOVERY_HERBS" ? recovered > 0 ? "，草香让伙伴共恢复体力 " + recovered + "。" : "。轻取花穗，留下的根还会再开。" : ""));
                    opening.CheckIngredients(); Save(false); return true;
                case "encounter":
                    if (!NodeAvailable(id)) { Notify("草丛暂时安静了，稍后再回来看看。 "); return true; }
                    StartEncounter(id, BattleKind.Wild); return true;
                case "chest":
                    if (Progress.openedChestIds.Contains(id)) { Notify("已经取走了这里的物资。 "); return true; }
                    var rewards = new List<string>();
                    void Award(string item, int count)
                    {
                        if (string.IsNullOrEmpty(item) || count <= 0) return;
                        Inventory.Add(item, count);
                        rewards.Add(GameCatalog.ItemName(item) + " ×" + count);
                    }
                    Award(ShopCatalog.CurrencyItemId, node.RewardCoins);
                    Award("resonance-capsule", node.RewardCapsules);
                    Award(node.ItemId, node.Amount);
                    Progress.openedChestIds.Add(id); World.SetCollected(id);
                    ObserveDesignStory(node.SourceId);
                    if (rewards.Count > 0) Notify("找到补给：" + string.Join("、", rewards));
                    Save(false); return true;
                case "field": return OpenDesignField(node);
                case "sign": case "story":
                    if (node.Id == CampNoticeId) { OpenCampNotice(); return true; }
                    if (node.SourceId is DesignPackNarrative.WestSluiceTrialValve or DesignPackNarrative.EastSluiceTrialValve)
                    {
                        if (Progress.roomId != node.RoomId) return true;
                        bool west = node.SourceId == DesignPackNarrative.WestSluiceTrialValve;
                        bool sluiceOpen = World.IsFieldOpen(DesignPackRuinsGeometry.WaterGate);
                        if (!sluiceOpen) GetComponentInChildren<DesignPackRuinsComposition>(true)?.PreviewSluiceRoute(west);
                        SayPages(DesignPackNarrative.SluiceTrialValveNotes(west, sluiceOpen));
                        return true;
                    }
                    if (node.SourceId is DesignPackRuinsGeometry.ConduitArchiveTrial or DesignPackRuinsGeometry.ConduitTideTrial)
                    {
                        if (Progress.roomId != node.RoomId) return true;
                        bool archiveBranch = node.SourceId == DesignPackRuinsGeometry.ConduitArchiveTrial;
                        bool powered = World.IsFieldOpen(DesignPackRuinsGeometry.Conduit);
                        if (!powered) GetComponentInChildren<DesignPackRuinsComposition>(true)?.PreviewConduitRoute(archiveBranch);
                        SayPages(DesignPackNarrative.ConduitTrialNotes(archiveBranch, powered));
                        return true;
                    }
                    if (node.SourceId == DesignPackForestGeometry.SealGate && !World.IsFieldOpen(node.SourceId))
                    {
                        Say("森林封印门", "门下的细根干枯了。顺着它们回到古树环庭，让一位苔藓系伙伴把谷上的根重新接起来。");
                        return true;
                    }
                    if (node.SourceId == "M02_HIDDEN_CLEARING" && Progress.seals.HasSeal(DesignPackForestGeometry.Guardian))
                    { ObserveDesignStory(ForestNurseryClue); Save(false); return true; }
                    if (node.SourceId == "M02_ANCIENT_GROVE")
                    {
                        DesignPackCatalog.TryGetInteraction("M02_ROOT_BRIDGE", out var rootBridge);
                        if (Progress.storyFlags.Contains(node.SourceId)) return OpenDesignField(rootBridge);
                        ObserveDesignStory(node.SourceId, () => OpenDesignField(rootBridge));
                        Save(false);
                        return true;
                    }
                    if (node.SourceId == DesignPackLighthouseGeometry.Plaza) { InsertLighthouseSeal(); return true; }
                    if (node.SourceId == DesignPackLighthouseGeometry.Gate) { OpenLighthouseGate(); return true; }
                    if (node.SourceId is ShiguangWorkbenchId or YardPrepBenchId)
                    { OpenShiguangWorkbench(node.Id); return true; }
                    ObserveDesignStory(node.SourceId); Save(false); return true;
                default: return false;
            }
        }

        private string CurrentRouteObjective()
        {
            if (Progress.chapterCompleted && (!HomecomingReplySent || Progress.roomId == DesignPackTravelerHut.RoomId))
                return HomecomingObjective();
            var chamber = DesignPackRuinsInterior.ForRoom(Progress.roomId);
            if (chamber != null) return chamber.Description;
            if (Progress.roomId == DesignPackTravelerHut.RoomId) return "翻看桌上的求援航单，或打开窗边的航图。";
            if (Progress.roomId == DesignPackCompanionCenter.RoomId) return "西侧照看寄存伙伴，东侧种植。走上石台可训练、歇息或领取收藏奖励。";
            if (!Progress.chapterCompleted && Progress.roomId == "glowglade-0" && !Progress.seals.HasSeal("glowglade-warden"))
                return Progress.completedFieldIds.Contains(DesignPackForestGeometry.RootBridge)
                    ? "经北崖的森林封印门进入圆台，向花冠鹿灵展示修好的归路。"
                    : ForestRootBridgeGuidance();
            if (!Progress.chapterCompleted && Progress.roomId == "glowglade-0" && !ForestNurseryUnlocked)
                return "南阶已通。回西侧隐藏花圃看看花开了没有，旧记录仍在花圃旁。";
            if (!Progress.chapterCompleted && Progress.roomId == "tidal-0" && !HasThreeSeals)
            {
                bool tide = Progress.seals.HasSeal("tidal-warden");
                bool crystal = Progress.seals.HasSeal("crystal-warden");
                if (!crystal && World.IsFieldOpen(DesignPackRuinsGeometry.Conduit))
                    return "晶桥已升起。绕档案馆东侧的晶光走到桥头，北岸是棱晶蛇王的圆庭。";
                if (!tide && !crystal) return "神殿水路和档案馆导能可任选先后，先看看两翼的巡路记录。";
                if (!tide) return "前往潮汐神殿，顺着控水渠和浮台找到断潮蟹王。";
                if (!crystal) return "前往晶簇档案馆，沿导能石路找到棱晶蛇王。";
            }
            if (!Progress.chapterCompleted && Progress.roomId == "tidal-0" && HasThreeSeals)
                return RuinsNorthRouteGuidance();
            return Progress.chapterCompleted ? HomecomingObjective() : DesignPackNarrative.ChapterObjective(Progress.seals, false);
        }

        internal bool CanReturnToRuinsCourtAnchor => CanUseWaypoints && Progress.visitedMapIds.Contains("tidal-0")
            && IsWaypointUnlocked("ruins-court");

        internal string RuinsNorthRouteGuidance()
        {
            const string northApproach = "从潮汐神殿东侧上北岸阶，去遗迹北门。";
            if (Progress.roomId != "tidal-0") return "三印齐全。" + northApproach;
            Vector2 origin = DesignPackCatalog.GetMap("M03").Origin;
            Vector2 foot = (Vector2)PlayerTransform.position - origin;
            if (IsFerryRiding)
                return tideFerry.SafeSavePosition.x - origin.x > 55f
                    ? "浮台正驶向西岸。上岸后从神殿东侧上北岸阶。"
                    : "浮台正驶向东岸。到东码头后，可乘浮台向西返回神殿。";
            if (foot.y >= 65f && DesignPackRuinsGeometry.Along(foot, DesignPackRuinsGeometry.NorthPass, 4f))
                return "三印齐全。沿北岸大石阶到遗迹北门，登上灯塔岛。";

            bool sluiceOpen = World.IsFieldOpen(DesignPackRuinsGeometry.WaterGate);
            bool conduitOpen = World.IsFieldOpen(DesignPackRuinsGeometry.Conduit);
            bool acrossSealBridge = foot.x >= 73.5f && foot.y >= (foot.x < 89f ? 46.5f : 51.6f);
            if (acrossSealBridge)
            {
                if (sluiceOpen) return "走两印石桥回潮印圆庭，再从东码头乘浮台向西。";
                if (conduitOpen) return "浮台停运。沿晶桥回档案馆，再走南石桥返西岸。";
                return RuinsUnpoweredReturnGuidance();
            }
            if (foot.x >= 59.8f && foot.y >= 39.5f && foot.y <= 53f && foot.x < 73.5f)
            {
                if (!sluiceOpen) return conduitOpen
                    ? "浮台停运。走两印石桥去晶印圆庭，再经晶桥和南石桥返西岸。"
                    : RuinsUnpoweredReturnGuidance();
                if (tideFerry != null && tideFerry.IsMoving) return "到潮印圆庭西侧的东码头，等浮台靠岸后乘往西岸。";
                if (tideFerry != null && tideFerry.IsDockedAtWest) return "到东码头按 E 召回浮台，靠岸后再按 E 乘往西岸。";
                return "从潮印圆庭西侧的东码头乘浮台，向西返回潮汐神殿。";
            }
            if (foot.x >= 59.8f)
                return "从档案馆侧走南石桥回西岸，再往潮汐神殿东侧上北岸阶。";
            if (foot.x >= 40f && foot.y >= 41.5f && foot.y <= 52.5f)
                return "已到西岸。沿码头西北石路走，从神殿东侧上北岸阶。";
            return "三印齐全。" + northApproach;
        }

        private string RuinsUnpoweredReturnGuidance()
        {
            if (CanReturnToRuinsCourtAnchor) return "浮台与晶桥尚未接通。按 M 返回已登记的遗迹前庭锚点。";
            if (CanUseWaypoints && new[] { "campfire", "east-bridge", "ancient-grove", "midway" }.Any(id =>
                    DesignPackWaypoints.Find(id) is WorldWaypoint waypoint && IsWaypointUnlocked(waypoint) && CanAccessWaypoint(waypoint)))
                return "浮台与晶桥尚未接通。可用航图返回已登记的巡路锚点。";
            return "浮台与晶桥尚未接通。遗迹北门位于潮汐神殿东侧的北岸。";
        }

        private string HomecomingObjective()
        {
            if (HomecomingReplySent) return "外海驿站已收到回执。继续探索，照料同行的伙伴。";
            if (Progress.roomId == DesignPackTravelerHut.RoomId) return "到桌边写下求援回执，传给外海驿站。";
            if (Progress.roomId == "lighthouse-0") return "沿东回廊下山，回海岸营地的旅人小屋寄出求援回执。";
            return "回海岸营地北侧的旅人小屋，在桌边写完并寄出求援回执。";
        }

        internal string ForestRootBridgeGuidance()
        {
            const string ability = "verdant";
            if (HasAvailableFieldPartner(ability))
                return "苔藓系伙伴可以帮忙。沿北路到古树环庭接好树根桥。";
            if (Party.Members.Any(creature => IsFieldPartner(creature, ability)))
                return "苔藓系伙伴倒下了。回营请 Watcher 照护，再来接树根桥。";
            if (Storage.Members.Any(creature => IsFieldPartner(creature, ability)))
                return "苔藓系伙伴在伙伴中心。接它归队后，再来接树根桥。";
            return Progress.storyFlags.Contains(DesignPackNarrative.ForestSouthEntry)
                ? "走南门西岔去萤火草甸。藤角鹿喜欢莓果团，结伴后能接树根桥。"
                : "树根桥需要苔藓系伙伴。先读南门巡路牌，再从西岔去萤火草甸。";
        }

        private bool IsFieldPartner(CreatureInstance creature, string required) =>
            Catalog.TryGetValue(creature.speciesId ?? "", out var species) && SupportsDesignFieldAbility(species, required);

        private bool HasAvailableFieldPartner(string required) =>
            Party.Members.Any(creature => creature.currentHp > 0 && IsFieldPartner(creature, required));

        internal static bool SupportsDesignFieldAbility(CreatureSpecies species, string required)
        {
            if (string.IsNullOrEmpty(required)) return false;
            return (species.fieldAbilityId ?? "").Contains(required) || (required switch
            {
                "verdant" => species.primaryElement == ElementType.Verdant,
                "tide" => species.primaryElement == ElementType.Tide,
                "crystal" => species.primaryElement == ElementType.Crystal,
                _ => false
            });
        }

        private bool OpenDesignField(DesignPackNode node)
        {
            if (node == null) return true;
            if (Progress.completedFieldIds.Contains(node.Id)) { SayPages(DesignPackNarrative.Observe(node.SourceId)); return true; }
            string required = node.FieldAbility;
            if (!HasAvailableFieldPartner(required))
            {
                string hint;
                switch (node.Id)
                {
                    case DesignPackTidewindGeometry.VineShortcut:
                        hint = "还能行动的苔藓系伙伴可以引开这些藤条。北路指引东北的高草里能遇到露栗团鼠。沿栅坡向西找缺口，也能走到草甸。";
                        break;
                    case DesignPackTidewindGeometry.RockShortcut:
                        hint = "还能行动的晶能系伙伴可以震松这些碎石。从石坡东西两头都能绕去补给箱。";
                        break;
                    default:
                        hint = required switch
                        {
                            "verdant" => "根桥需要随身队伍里一位还能行动的苔藓系伙伴。潮风小径北路指引东北的高草能遇到露栗团鼠，林地南入口往西的萤火草甸也有藤角鹿。",
                            "tide" => "控水台需要随身队伍里一位还能行动的潮汐系伙伴。拾光带你结识的潮壳蟹就能帮忙。若它受伤或留在伙伴中心，可以先回营照料并接它同行。",
                            "crystal" => "导能机关需要随身队伍里一位还能行动的晶能系伙伴。回到遗迹西入口的罗盘前庭，往东北找‘晶角蜗牛踪迹’路牌。晶角蜗牛喜欢莓果团。",
                            _ => "这里需要随身队伍里一位还能行动的伙伴配合。"
                        };
                        break;
                }
                Say("与伙伴合作", hint);
                return true;
            }
            Progress.completedFieldIds.Add(node.Id); World.OpenField(node.Id);
            bool openedRootBridge = node.Id == DesignPackForestGeometry.RootBridge;
            if (openedRootBridge) RefreshForestPassages();
            bool openedSluice = node.Id == DesignPackRuinsGeometry.WaterGate;
            bool openedConduit = node.Id == DesignPackRuinsGeometry.Conduit;
            if (openedRootBridge || openedSluice || openedConduit || node.Id == DesignPackTidewindGeometry.RockShortcut)
            {
                nextNodeRefresh = 0f;
                RefreshDesignNodes();
            }
            if (openedSluice) GetComponentInChildren<DesignPackRuinsComposition>(true)?.PlaySluiceDrain();
            if (openedConduit) GetComponentInChildren<DesignPackRuinsComposition>(true)?.PlayConduitWake();
            foreach (var creature in Party.Members) creature.bond = Mathf.Min(100, creature.bond + 3);
            Inventory.Add(ShopCatalog.CurrencyItemId, 12);
            bool frameRootBridge = openedRootBridge && Progress.roomId == "glowglade-0";
            ObserveDesignStory(node.SourceId, frameRootBridge: frameRootBridge);
            if (openedSluice) FocusStory(node.Position + Vector2.down * 2.34f);
            if (!frameRootBridge)
                Notify("机关已恢复，伙伴亲密度提升，获得共鸣贝 ×12。"
                    + (openedRootBridge ? "古树西侧的瀑布近路已通。" : ""));
            Save(false); return true;
        }

        private void ObserveDesignStory(string id, Action after = null, bool frameTwinBridge = false,
            bool frameRootBridge = false, bool frameForestReturn = false)
        {
            if (id == DesignPackTravelerHut.Journal && Progress.roomId == DesignPackTravelerHut.RoomId
                && Progress.chapterCompleted && !HomecomingReplySent)
                id = DesignPackNarrative.HomecomingReply;
            if (id == DesignPackNarrative.HomecomingReply && (!Progress.chapterCompleted || Progress.roomId != DesignPackTravelerHut.RoomId))
            {
                Progress.pendingStoryId = null;
                return;
            }
            var pages = id switch
            {
                DesignPackForestGeometry.RootBridge when frameRootBridge => DesignPackNarrative.RootBridgeWake(),
                "after:glowglade-warden" when frameForestReturn => DesignPackNarrative.ForestReturnWake(),
                DesignPackNarrative.ForestWaterfallLookout => DesignPackNarrative.ForestWaterfallNotes(
                    World.IsFieldOpen(DesignPackForestGeometry.LookoutShortcutGate)),
                string story when story.StartsWith("after:", StringComparison.Ordinal) => DesignPackNarrative.AfterGuardian(story.Substring(6),
                    World.IsFieldOpen(DesignPackRuinsGeometry.TwinSealCrossingGate)),
                _ => DesignPackNarrative.Observe(id, Progress.seals, Progress.chapterCompleted, HomecomingReplySent,
                    LighthouseWestRelayRestored, LighthouseUpperCacheTaken)
            };
            // Mark after the final page: quitting during a clue must not permanently swallow that clue.
            Progress.pendingStoryId = id;
            bool survey = id == DesignPackTidewindGeometry.Lookout && Progress.roomId == "coast-0";
            bool bridgeFork = id == DesignPackNarrative.TidewindForkSign && Progress.roomId == "coast-0";
            bool headwater = id == DesignPackNarrative.TidewindHeadwaterMark && Progress.roomId == "coast-0";
            bool ruinsSurvey = id == DesignPackRuinsGeometry.ArrivalSurvey && Progress.roomId == "tidal-0";
            Action<int> framePage = survey ? FrameTidewindSurvey : null;
            if (headwater)
            {
                Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
                framePage = page => FocusStory(origin + (page == 0 ? new Vector2(33f, 44.45f) : new Vector2(31.75f, 48.45f)));
            }
            if (ruinsSurvey || id == DesignPackRuinsGeometry.ArrivalSnailSign && Progress.roomId == "tidal-0")
            {
                Vector2 origin = DesignPackCatalog.GetMap("M03").Origin;
                framePage = ruinsSurvey
                    ? page => FocusStory(origin + (page == 0 ? new Vector2(19.4f, 41.27f) : new Vector2(24.2f, 36.95f)))
                    : _ => FocusStory(origin + new Vector2(22.4f, 43.05f));
            }
            if (id == DesignPackRuinsGeometry.Conduit && Progress.roomId == "tidal-0")
            {
                Vector2 origin = DesignPackCatalog.GetMap("M03").Origin;
                framePage = page => FocusStory(origin + (page switch
                {
                    0 => new Vector2(91f, 34.15f),
                    1 => new Vector2(100.15f, 40.25f),
                    _ => new Vector2(91f, 48.15f)
                }));
            }
            if (id == DesignPackLighthouseGeometry.Plaza && Progress.roomId == "lighthouse-0")
            {
                Vector2 origin = DesignPackCatalog.GetMap("M04").Origin;
                framePage = page => FocusStory(origin + (page == 0 ? new Vector2(40f, 37.55f) : new Vector2(40f, 44.7f)));
            }
            if (frameTwinBridge)
            {
                World.BeginTwinSealCausewayReveal(id == "after:crystal-warden");
                finishDesignReveal = () =>
                {
                    ShowTwinSealCausewayCaption = false;
                    World.FinishTwinSealCausewayReveal();
                    follow.Snap();
                };
                framePage = page =>
                {
                    if (page != 2) return;
                    ShowTwinSealCausewayCaption = true;
                    FocusStory(DesignPackCatalog.GetMap("M03").Origin + new Vector2(78.55f, 48.9f));
                    follow.FocusSize = 8.2f;
                    follow.Snap();
                    World.StartTwinSealCausewayReveal();
                };
            }
            if (frameRootBridge)
            {
                var reveal = GetComponentInChildren<DesignPackRootBridgeReveal>(true);
                if (reveal != null)
                {
                    finishDesignReveal = reveal.Finish;
                    Vector2 bridge = reveal.Center;
                    framePage = page =>
                    {
                        FocusStory(bridge + (page == 0 ? new Vector2(0f, -1.12f) : new Vector2(3.55f, -1.31f)));
                        if (page == 0) reveal.Play();
                    };
                }
            }
            if (frameForestReturn)
            {
                var reveal = GetComponentInChildren<DesignPackForestReturnReveal>(true);
                if (reveal != null)
                {
                    finishDesignReveal = reveal.Finish;
                    Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
                    framePage = page =>
                    {
                        FocusStory(origin + (page switch
                        {
                            0 => DesignPackForestReturnReveal.StairsFocus,
                            1 => DesignPackForestReturnReveal.TrailFocus,
                            _ => DesignPackForestReturnReveal.SpringFocus
                        }));
                        if (page == 0) reveal.Play();
                    };
                }
            }
            SayPages(pages, () => {
                bool newSurvey = survey && !TidewindLookoutSurveyed;
                bool newBridgeFork = bridgeFork && !Progress.storyFlags.Contains(id);
                bool newHeadwater = headwater && !Progress.storyFlags.Contains(id);
                bool newRuinsSurvey = ruinsSurvey && !Progress.storyFlags.Contains(id);
                bool newShellLesson = id == DesignPackNarrative.CampShellSign && !ShellCalmTrainingUnlocked;
                if (!Progress.storyFlags.Contains(id)) Progress.storyFlags.Add(id);
                Progress.pendingStoryId = null;
                if (id == "after:final-boss") ShowLighthouseEnding();
                if (id == DesignPackNarrative.HomecomingReply)
                {
                    if (!Progress.storyFlags.Contains(DesignPackTravelerHut.Journal))
                        Progress.storyFlags.Add(DesignPackTravelerHut.Journal);
                    Notify("外海驿站已收到求援回执。");
                }
                if (newSurvey) Notify("航图已记录高台东回环、两处出口与背风坡支路。按 M 查看。");
                if (newBridgeFork) Notify("航图已记下溪桥岔口的两个出口。按 M 查看。");
                if (newHeadwater) Notify("航图已记下双瀑东岸的小路。按 M 查看。");
                if (newRuinsSurvey) Notify("航图已记录神殿、档案馆与西桥头支路。按 M 查看。");
                if (newShellLesson) Notify("已记录贝声安抚的方法。伙伴中心训练台可查看。");
                if (frameRootBridge) Notify("根桥已恢复，伙伴亲密度提升，获得共鸣贝 ×12。");
                Save(false);
                after?.Invoke();
            }, framePage);
        }

        public void BuySupply(string id)
        {
            if (Panel != GamePanel.Shop) return;
            bool changed = ShopService.TryBuy(Inventory, id, 1, Progress.seals.Count, out var reason);
            Notify(reason);
            if (changed) Save(false); // A persistent save error must remain visible after the transaction message.
        }
        public void SellSupply(string id)
        {
            if (Panel != GamePanel.Shop) return;
            bool changed = ShopService.TrySell(Inventory, id, 1, Progress.seals.Count, out var reason);
            Notify(reason);
            if (changed) Save(false);
        }

        internal bool CanUsePollenExchange => Panel == GamePanel.Shop && Progress.roomId == "camp-0" && CompanionCenterUnlocked;

        public void ExchangePollenSupplies()
        {
            if (!CanUsePollenExchange) return;
            bool changed = ShopService.TryExchangePollen(Inventory, out var reason);
            Notify(reason);
            if (changed) Save(false);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Player;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        internal const string UnlitWickItemId = "unlit-wick";
        private const string UnlitWickRecovered = "lighthouse:unlit-wick-recovered";
        private const string LighthouseCampPreparedFlag = "lighthouse-camp:rested";
        private const string LighthouseMealServedFlag = "lighthouse-camp:supper";
        private const string LighthouseWestRelayRestoredFlag = "lighthouse:west-relay-restored";
        internal const int LighthouseMealExperience = 24;
        internal const int LighthouseMealBond = 6;
        private static readonly string[] LighthouseSeals = { "glowglade-warden", "tidal-warden", "crystal-warden" };
        internal static IReadOnlyList<string> LighthouseSealNames { get; } = new[] { "森印", "潮印", "晶印" };
        private static readonly string[] PlacedSealFlags = { "lighthouse-socket:forest", "lighthouse-socket:tide", "lighthouse-socket:crystal" };
        private DesignPackLighthouseScene lighthouse;
        private Vector2 endingCameraStart;
        private float lighthouseEndingStarted;

        internal bool CanLeaveLighthouseEnding => Time.unscaledTime - lighthouseEndingStarted >= 1.6f;
        internal bool HasUnlitWick => Inventory.GetCount(UnlitWickItemId) > 0;

        public bool IsWorldInputPaused => IsFerryRiding || (lighthouse != null && lighthouse.IsGateOpening);
        public bool LighthouseCampPrepared => Progress.storyFlags.Contains(LighthouseCampPreparedFlag);
        public bool LighthouseMealServed => Progress.storyFlags.Contains(LighthouseMealServedFlag);
        internal string LighthouseRestSuggestion => !Progress.chapterCompleted && !LighthouseCampPrepared
            && LighthouseInsertedSeals == 0
            && Party.Deployed.Any(creature => creature.currentHp < CreatureInstance.MaxHp(Catalog[creature.speciesId], creature.level))
                ? "伙伴带伤。可去西侧半山篝火休息、登记回返点，也可继续上共鸣广场。" : null;
        internal bool LighthouseWestRelayRestored => Progress.storyFlags.Contains(LighthouseWestRelayRestoredFlag);
        internal bool LighthouseWestRelayInscriptionRead => Progress.storyFlags.Contains("M04_FORECOURT");
        internal bool LighthouseUpperCacheTaken => Progress.openedChestIds.Contains(DesignPackNarrative.LighthouseUpperCache);
        public bool LighthouseUpperCacheKnown => LighthouseUpperCacheTaken || Progress.storyFlags.Contains(DesignPackNarrative.LighthouseForecourt);
        internal int LighthouseInsertedSeals => InsertedSealCount();
        internal bool AtLighthouseCampfire => Panel == GamePanel.Campfire && Progress.roomId == "lighthouse-0"
            && Vector2.Distance(motor.transform.position, World.GetLandmarkPosition(DesignPackLighthouseGeometry.HalfwayCamp)) <= 2.1f;

        internal string LighthouseMealRequirement()
        {
            if (LighthouseMealServed) return "本次旅程已分享";
            if (Inventory.GetCount("berry") < 1 || Inventory.GetCount("dew") < 1) return "缺少野莓或露水";
            return null;
        }

        public void ShareLighthouseMeal(string instanceId)
        {
            if (!AtLighthouseCampfire) return;
            string requirement = LighthouseMealRequirement();
            if (requirement != null) { Notify(requirement); return; }
            var creature = Party.Members.FirstOrDefault(member => member.instanceId == instanceId);
            if (creature == null) return;
            if (creature.level >= GrowthRules.LevelCap && creature.bond >= 100)
            { Notify("这位伙伴的成长已满，选另一位分享吧。"); return; }

            Inventory.TryConsume("berry");
            Inventory.TryConsume("dew");
            string growth = GrantCareGrowth(creature, LighthouseMealExperience, LighthouseMealBond, "分到了守灯热汤");
            Progress.storyFlags.Add(LighthouseMealServedFlag);
            PlaySound("pickup");
            Notify(growth);
            Save(false);
        }

        private bool TryReturnToLighthouseCamp()
        {
            if (Progress.roomId != "lighthouse-0" || !LighthouseCampPrepared || !HasThreeSeals
                || encounterId is not ("lighthouse-warden" or "final-boss")) return false;
            Vector2 camp = DesignPackCatalog.GetMap("M04").Origin + DesignPackLighthouseGeometry.HalfwayCampReturn;
            if (!TrySafeMapPosition(Progress.roomId, camp, out var foot) || foot != camp) return false;

            PlaceTravelerFoot(foot);
            motor.SetFacing(Vector2.up);
            motor.GetComponent<SpriteFrameAnimator>()?.Face(Vector2.up);
            sensor.SuppressInteraction();
            opening.OnRoomEntered();
            follow.Snap();
            Recover(false);
            Say("半山营地 · 留在山上的火", "循着先前留下的火光，旅队退回了半山。伙伴们已经恢复。此前开启的通路和带回的物资都还在。");
            return true;
        }

        private void UseLighthouseWestRelay()
        {
            if (lighthouse == null || Progress.roomId != "lighthouse-0" || !HasThreeSeals) return;
            Vector2 relay = World.GetLandmarkPosition(DesignPackLighthouseGeometry.WestRelay);
            if (Vector2.Distance(PlayerTransform.position, relay) > 2.1f) return;
            if (LighthouseWestRelayRestored)
            {
                ObserveDesignStory(DesignPackLighthouseGeometry.WestRelay);
                return;
            }
            if (!LighthouseWestRelayInscriptionRead)
            {
                Say("西廊回讯标", "铜槽旁的刻度已经磨平。先读几步外的前庭回廊铭文，就能辨出原来的刻度。");
                return;
            }
            if (!Inventory.TryConsume("crystal"))
            {
                Say("西廊回讯标", "回讯标缺一份晶尘。靠海那一跨拱廊的箱子里原本留有晶尘，也可以带自己的来。");
                return;
            }

            Progress.storyFlags.Add(LighthouseWestRelayRestoredFlag);
            lighthouse.SetWestRelayRestored(true);
            PlaySound("pickup");
            ObserveDesignStory(DesignPackLighthouseGeometry.WestRelay);
            FocusStory(relay + Vector2.up * .85f);
            Save(false);
        }

        private string LighthouseObjective()
        {
            if (Progress.chapterCompleted)
                return HomecomingReplySent ? HomecomingObjective() : LighthouseReturnGuidance();
            if (!World.IsFieldOpen(DesignPackLighthouseGeometry.Gate))
            {
                int inserted = InsertedSealCount();
                if (inserted < PlacedSealFlags.Length) return LighthouseRestSuggestion
                    ?? "在共鸣广场依次放入森印、潮印、晶印 · " + inserted + "/3";
                if (!Progress.storyFlags.Contains(UnlitWickRecovered)) return "三印已归位。可先查看石槽的暗格，再沿北侧的亮槽走到三印之门。";
                return "三印已归位。绕过潮印柱，沿北侧的亮槽走到三印之门。";
            }
            return Progress.seals.HasSeal("lighthouse-warden") ? "随观测者走向塔顶，让灯芯听见求援的回应。" :
                "前往灯塔前庭，接受回响观测者的第四试炼。";
        }

        internal string LighthouseReturnGuidance()
        {
            if (Progress.roomId != "lighthouse-0")
                return "从塔顶南阶下到前庭，在前庭向右转，走东崖回梯回到南入口。";

            Vector2 foot = (Vector2)PlayerTransform.position - DesignPackCatalog.GetMap("M04").Origin;
            if (foot.y >= 57f) return "先走塔顶南侧的石阶下到前庭，再向东绕行。";
            if (foot.y >= 50f && foot.x < 55.5f)
                return LighthouseUpperCacheKnown && !LighthouseUpperCacheTaken
                    ? "在前庭向右转，走东崖回梯下山。途中可去东侧石台取守灯人遗物。"
                    : "在前庭向右转，沿暖灯绕过圆庭，到东崖回梯下山。";
            if (foot.x >= 55.5f && foot.y >= 46.5f) return "东崖回梯已通。沿暖灯往南下阶，接上东回廊。";
            if (foot.x >= 54f && foot.y >= 37f)
                return Progress.storyFlags.Contains(DesignPackLighthouseGeometry.EastLookout)
                    ? "沿东回廊继续往南，顺着暖灯回南入口。"
                    : "沿东回廊往南。也可在转角顺路去东瞭望台看看归航灯号。";
            if (foot.y >= 15.5f) return "沿石路下到南入口。离岛后回海岸营地的旅人小屋寄出回执。";
            return "从南入口回潮汐遗迹，再回海岸营地的旅人小屋寄出回执。";
        }

        private int InsertedSealCount()
        {
            if (World.IsFieldOpen(DesignPackLighthouseGeometry.Gate)) return PlacedSealFlags.Length;
            int count = 0;
            while (count < PlacedSealFlags.Length && Progress.storyFlags.Contains(PlacedSealFlags[count])) count++;
            return count;
        }

        private void RefreshLighthouseProgress()
        {
            if (lighthouse == null) return;
            bool finalTrial = Progress.seals.HasSeal("lighthouse-warden");
            bool completed = Progress.chapterCompleted;
            lighthouse.SetInsertedSeals(InsertedSealCount());
            RefreshLighthouseRitualPrompts();
            lighthouse.SetRecovered(completed);
            lighthouse.SetWestRelayRestored(LighthouseWestRelayRestored);
            World.SetFieldOpen(DesignPackLighthouseGeometry.Threshold, finalTrial || completed);
            World.SetFieldOpen(DesignPackLighthouseGeometry.Shortcut, completed);
            World.SetActorVisible("lighthouse-warden", World.IsFieldOpen(DesignPackLighthouseGeometry.Gate) && !finalTrial && !completed);
            World.SetActorVisible("final-boss", finalTrial && !completed);
        }

        private void RefreshLighthouseRitualPrompts()
        {
            int count = InsertedSealCount();
            var plaza = World.Interactions.FirstOrDefault(target => target.Id == DesignPackLighthouseGeometry.Plaza);
            var gate = World.Interactions.FirstOrDefault(target => target.Id == DesignPackLighthouseGeometry.Gate);
            string plazaPrompt = !HasThreeSeals ? "查看共鸣石槽" : count < PlacedSealFlags.Length
                ? "放入" + LighthouseSealNames[count] + " · " + count + "/3"
                : Progress.storyFlags.Contains(UnlitWickRecovered) ? "查看已归位的三印" : "查看石槽暗格";
            plaza?.SetPrompt(plazaPrompt);
            gate?.SetPrompt(count == PlacedSealFlags.Length ? "回应三印之门" : "查看三印之门 · " + count + "/3");
        }

        private void InsertLighthouseSeal()
        {
            if (!HasThreeSeals)
            {
                Say("共鸣广场", "印槽还在等待" + MissingLighthouseSeals() + "。");
                return;
            }
            int inserted = InsertedSealCount();
            if (inserted == PlacedSealFlags.Length)
            {
                if (RecoverUnlitWick())
                {
                    RefreshLighthouseRitualPrompts();
                    ObserveDesignStory(DesignPackLighthouseGeometry.Plaza);
                    Save(false);
                }
                else Say("共鸣广场", "三枚印记已接好。绕过潮印柱，沿北侧亮槽到门前回应它们。");
                return;
            }

            Progress.storyFlags.Add(PlacedSealFlags[inserted]);
            lighthouse.PlaySealPlacement(inserted);
            if (inserted == PlacedSealFlags.Length - 1)
            {
                RecoverUnlitWick();
                ObserveDesignStory(DesignPackLighthouseGeometry.Plaza);
            }
            else
            {
                string response = inserted == 0 ? "森印亮起，石槽像根系一样把微光送到中央。"
                    : "潮印亮起，微光沿水纹与森印汇合。";
                Say("共鸣广场", response + "再放上" + LighthouseSealNames[inserted + 1] + "。");
                FocusStory(DesignPackCatalog.GetMap("M04").Origin
                    + DesignPackLighthouseGeometry.ResonancePillars[inserted] + Vector2.up * .75f);
            }
            RefreshLighthouseRitualPrompts();
            Save(false);
        }

        private bool RecoverUnlitWick()
        {
            if (Progress.storyFlags.Contains(UnlitWickRecovered)) return false;
            if (!HasUnlitWick) Inventory.Add(UnlitWickItemId);
            Progress.storyFlags.Add(UnlitWickRecovered);
            Notify("从印槽的暗格取出" + GameCatalog.ItemName(UnlitWickItemId) + "。");
            return true;
        }

        private void OpenLighthouseGate()
        {
            if (!HasThreeSeals)
            {
                Say("三印之门", "还缺" + MissingLighthouseSeals() + "。三处守护的见证都要送到共鸣广场。");
                return;
            }
            if (InsertedSealCount() != PlacedSealFlags.Length)
            {
                Say("三印之门", "门上还没有接到完整回应。回下方的共鸣广场，将森印、潮印、晶印依次放入石槽。");
                return;
            }
            if (World.IsFieldOpen(DesignPackLighthouseGeometry.Gate)) return;
            lighthouse.OpenGate(() =>
            {
                if (!Progress.completedFieldIds.Contains(DesignPackLighthouseGeometry.Gate))
                    Progress.completedFieldIds.Add(DesignPackLighthouseGeometry.Gate);
                World.OpenField(DesignPackLighthouseGeometry.Gate);
                RefreshLighthouseProgress();
                ObserveDesignStory(DesignPackLighthouseGeometry.Gate);
                Save(false);
            });
            FocusStory(DesignPackCatalog.GetMap("M04").Origin + new Vector2(40f, 51.65f));
            motor.InputEnabled = false;
            sensor.InputEnabled = false;
        }

        private void ShowLighthouseEnding()
        {
            endingCameraStart = follow.transform.position;
            lighthouseEndingStarted = Time.unscaledTime;
            SetPanel(GamePanel.Ending);
        }

        private void UpdateLighthouseEnding()
        {
            float elapsed = Time.unscaledTime - lighthouseEndingStarted;
            float glide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 2.1f));
            Vector2 lookout = DesignPackCatalog.GetMap("M04").Origin + new Vector2(40f, 65.9f);
            follow.FocusPoint = Vector2.Lerp(endingCameraStart, lookout, glide);
            follow.FocusSize = Mathf.Lerp(8f, 10.65f, glide);
            if (CanLeaveLighthouseEnding && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                ClosePanel();
        }

        private string MissingLighthouseSeals() => string.Join("、",
            LighthouseSealNames.Where((name, index) => !Progress.seals.HasSeal(LighthouseSeals[index])));
    }
}

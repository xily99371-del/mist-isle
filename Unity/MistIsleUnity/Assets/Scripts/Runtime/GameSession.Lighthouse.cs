using System.Linq;
using MistIsle.Creatures;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        internal const string UnlitWickItemId = "unlit-wick";
        private const string UnlitWickRecovered = "lighthouse:unlit-wick-recovered";
        private static readonly string[] LighthouseSeals = { "glowglade-warden", "tidal-warden", "crystal-warden" };
        private static readonly string[] LighthouseSealNames = { "森印", "潮印", "晶印" };
        private static readonly string[] PlacedSealFlags = { "lighthouse-socket:forest", "lighthouse-socket:tide", "lighthouse-socket:crystal" };
        private DesignPackLighthouseScene lighthouse;
        private Vector2 endingCameraStart;
        private float lighthouseEndingStarted;

        internal bool CanLeaveLighthouseEnding => Time.unscaledTime - lighthouseEndingStarted >= 1.6f;
        internal bool HasUnlitWick => Inventory.GetCount(UnlitWickItemId) > 0;

        public bool IsWorldInputPaused => IsFerryRiding || (lighthouse != null && lighthouse.IsGateOpening);

        private string LighthouseObjective()
        {
            if (Progress.chapterCompleted) return HomecomingObjective();
            if (!World.IsFieldOpen(DesignPackLighthouseGeometry.Gate))
            {
                int inserted = InsertedSealCount();
                if (inserted < PlacedSealFlags.Length) return "在共鸣广场依次放入森印、潮印、晶印 · " + inserted + "/3";
                if (!Progress.storyFlags.Contains(UnlitWickRecovered)) return "三印已归位。可以查看广场石槽的暗格，再上中央石阶。";
                return "三印已归位。沿中央石阶到三印之门。";
            }
            return Progress.seals.HasSeal("lighthouse-warden") ? "随观测者走向塔顶，让灯芯听见求援的回应。" :
                "前往灯塔前庭，接受回响观测者的第四试炼。";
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
            lighthouse.SetRecovered(completed);
            World.SetFieldOpen(DesignPackLighthouseGeometry.Threshold, finalTrial || completed);
            World.SetFieldOpen(DesignPackLighthouseGeometry.Shortcut, completed);
            World.SetActorVisible("lighthouse-warden", World.IsFieldOpen(DesignPackLighthouseGeometry.Gate) && !finalTrial && !completed);
            World.SetActorVisible("final-boss", finalTrial && !completed);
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
                    ObserveDesignStory("M04_RESONANCE_PLAZA");
                    Save(false);
                }
                else Say("共鸣广场", "三枚印记已接好。沿中间的石阶向北，到门前回应它们。");
                return;
            }

            Progress.storyFlags.Add(PlacedSealFlags[inserted]);
            lighthouse.SetInsertedSeals(inserted + 1);
            if (inserted == PlacedSealFlags.Length - 1)
            {
                RecoverUnlitWick();
                ObserveDesignStory("M04_RESONANCE_PLAZA");
            }
            else
                Say("共鸣广场", LighthouseSealNames[inserted] + "放入石槽，微光沿广场的纹路流向上方。再放上" + LighthouseSealNames[inserted + 1] + "。");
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

using System.Linq;
using MistIsle.World;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        internal const string CampNoticeId = "M00_NOTICE";

        public string CampNoticeRoute
        {
            get
            {
                if (Progress.chapterCompleted)
                    return HomecomingReplySent ? "外海驿站已收到回执。下一班补给船将循浅湾信标靠岸。"
                        : "灯塔已点亮。到北侧旅人小屋桌前寄出求援回执。";
                if (HasThreeSeals)
                    return "三印已齐。由潮汐遗迹北口上行，前往灯塔庭院。";

                bool forest = Progress.seals.HasSeal(DesignPackForestGeometry.Guardian);
                bool tide = Progress.seals.HasSeal("tidal-warden");
                bool crystal = Progress.seals.HasSeal("crystal-warden");
                string ruins = tide ? "晶簇档案馆的导能机关" : crystal ? "潮汐神殿的控水渠"
                    : "潮汐神殿和晶簇档案馆";
                if (tide && crystal) return "由潮风小径北边进辉光林地，在古树环庭修复根桥。";
                if (forest) return "从潮风小径东边进潮汐遗迹，去查看" + ruins + "。";
                return "从潮风小径北边进辉光林地，或向东进潮汐遗迹，先前往想调查的地方。";
            }
        }

        public string CampNoticeSupply
        {
            get
            {
                if (CanTurnInTidewindSupply)
                    return "可交一份露水。到营地西侧补给商店领取" + TidewindSupplyReward + "。";
                if (TidewindSupplyKnown)
                    return "沿潮风小径东岸往南，到背风坡采露草。采好后回西侧补给商店。";
                if (TidewindLookoutSurveyed)
                    return "去潮风小径背风坡读巡路补给牌。望台的记录已经标在航图上。";
                return "";
            }
        }

        public string CampNoticeNursery
        {
            get
            {
                int ready = Progress.nurseryPlots.Count(plot => NurseryRemaining(plot) == 0);
                if (ready > 0)
                    return ready + " 处苗槽已经成熟。可从东北侧储物棚进入伙伴中心，在苗圃查收。";
                if (ForestNurseryUnlocked)
                    return "已记录森息药草的育苗方法。到东北侧储物棚后的伙伴中心，用花粉 ×2、露水 ×1 播种。";
                return "";
            }
        }

        private void OpenCampNotice()
        {
            if (CompanionCenterUnlocked) SetPanel(GamePanel.NoticeBoard);
            else
            {
                ObserveDesignStory(CampNoticeId);
                Save(false);
            }
        }

        public void ReadCampNoticeNotes()
        {
            if (Panel != GamePanel.NoticeBoard || Progress.roomId != "camp-0") return;
            ObserveDesignStory(CampNoticeId, () => SetPanel(GamePanel.NoticeBoard));
            Save(false);
        }
    }
}

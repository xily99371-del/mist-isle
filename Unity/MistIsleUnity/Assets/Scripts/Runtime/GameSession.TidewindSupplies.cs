using System.Linq;
using MistIsle.Items;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private const string FoundSupplyPost = DesignPackTidewindSupplies.Station;
        private const string HasSupplySample = "m01:tagged-dew";
        private const string PaidFirstSupply = "m01:first-supply-delivered";
        private const int FirstSupplyPay = 12;
        private const int RepeatSupplyPay = 4;

        public bool TidewindLookoutSurveyed => Progress.storyFlags.Contains(DesignPackTidewindGeometry.Lookout);

        private void FrameTidewindSurvey(int page)
        {
            var (target, size) = page switch
            {
                0 => (new Vector2(42f, 47f), 9.2f),
                1 => (new Vector2(71f, 36.15f), 8.45f),
                _ => (new Vector2(59.5f, 19.75f), 9.3f)
            };
            follow.FocusPoint = DesignPackCatalog.GetMap("M01").Origin + target;
            follow.FocusSize = size;
        }

        internal bool TidewindSupplyKnown => CompanionCenterUnlocked && Progress.storyFlags.Contains(FoundSupplyPost);
        private bool SampleDocumented => Progress.storyFlags.Contains(HasSupplySample);
        private bool FirstSupply => !Progress.storyFlags.Contains(PaidFirstSupply);
        internal bool CanTurnInTidewindSupply => TidewindSupplyKnown && SampleDocumented && Inventory.GetCount("dew") >= 1;
        internal string TidewindSupplyReward => FirstSupply ? "共鸣贝 ×12、花粉 ×2" : "共鸣贝 ×4";
        internal string TidewindSupplyStatus => !SampleDocumented ? "采集背风坡的露草"
            : Inventory.GetCount("dew") == 0 ? "背包需要保留露水 ×1" : "可交付露水 ×1";

        private void ReadTidewindSupplyPost()
        {
            Vector2 post = DesignPackCatalog.GetMap("M01").Origin + DesignPackTidewindSupplies.Approach;
            float reach = WorldInteractionRadius + DesignPackTidewindSupplies.TriggerRadius;
            if (Progress.roomId != "coast-0" || (post - (Vector2)PlayerTransform.position).sqrMagnitude > reach * reach)
                return;
            if (!CompanionCenterUnlocked)
            {
                Notify("带潮壳蟹回营地向 Watcher 回报后，再接巡路补给。");
                return;
            }

            if (!TidewindSupplyKnown)
            {
                Progress.storyFlags.Add(FoundSupplyPost);
                // A pre-update journal can already contain a real harvest from this exact slope.
                if (FirstSupply && !SampleDocumented && Inventory.GetCount("dew") > 0
                    && Progress.nodeRefreshStates.Any(state => state.id == DesignPackTidewindSupplies.DewSite))
                    Progress.storyFlags.Add(HasSupplySample);
                Save(false);
            }

            Say("背风坡巡路补给", "旧木牌写着：向南到石坡下采一株露草。背风处的样本能帮伙伴中心配营养液，留下根和嫩叶，下次还会长。"
                + "\n\n把背风坡采来的露水带到营地补给商店，每趟交一份。"
                + (FirstSupply ? "第一次还会给你花粉，可拿去伙伴中心练习「潮息护航」。"
                    : "采过的坡地缓一会儿就能回来，再送一份。"));
        }

        private bool MarkTidewindSample(string nodeId)
        {
            if (nodeId != DesignPackTidewindSupplies.DewSite || Progress.roomId != "coast-0"
                || !CompanionCenterUnlocked || SampleDocumented) return false;
            Progress.storyFlags.Add(HasSupplySample);
            return TidewindSupplyKnown;
        }

        public void DeliverTidewindSupply()
        {
            if (Panel != GamePanel.Shop || Progress.roomId != "camp-0" || !CanTurnInTidewindSupply) return;
            bool first = FirstSupply;
            int pay = first ? FirstSupplyPay : RepeatSupplyPay;
            if (Inventory.GetCount(ShopCatalog.CurrencyItemId) > int.MaxValue - pay
                || (first && Inventory.GetCount("pollen") > int.MaxValue - 2))
            {
                Notify("背包数量已达上限，补给样本已保留。");
                return;
            }
            if (!Inventory.TryConsume("dew")) return;
            string reward = TidewindSupplyReward;
            Inventory.Add(ShopCatalog.CurrencyItemId, pay);
            if (first)
            {
                Inventory.Add("pollen", 2);
                Progress.storyFlags.Add(PaidFirstSupply);
            }
            Progress.storyFlags.Remove(HasSupplySample);
            Notify("已交付背风坡露水。获得" + reward + "。");
            Save(false);
        }
    }
}

using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private void DrawShop()
        {
            BeginWindow("营地补给商店");
            GUI.Label(new Rect(160, 190, 930, 42), "共鸣贝 " + Session.Inventory.GetCount(ShopCatalog.CurrencyItemId)
                + "  ·  采集贝壳、花粉和晶尘，可在这里换取补给。", body);
            scroll = GUI.BeginScrollView(new Rect(157, 240, 984, 315), scroll,
                new Rect(0, 0, 964, ShopCatalog.Offers.Count * 45));
            int row = 0;
            foreach (var offer in ShopCatalog.Offers)
            {
                float y = row++ * 45;
                GUI.Box(new Rect(0, y, 964, 42), GUIContent.none, card);
                GUI.Label(new Rect(16, y + 5, 360, 34), offer.DisplayName + "  ×" + Session.Inventory.GetCount(offer.ItemId), body);
                if (offer.BuyPrice > 0 && GUI.Button(new Rect(421, y + 4, 235, 33), "购买  " + offer.BuyPrice + " 共鸣贝", button)) Session.BuySupply(offer.Id);
                if (offer.SellPrice > 0 && GUI.Button(new Rect(674, y + 4, 268, 33), "出售  " + offer.SellPrice + " 共鸣贝", button)) Session.SellSupply(offer.Id);
            }
            GUI.EndScrollView();
            if (Session.TidewindSupplyKnown)
            {
                GUI.Box(new Rect(157, 560, 964, 34), GUIContent.none, card);
                GUI.Label(new Rect(173, 561, 690, 31),
                    "背风坡补给  ·  " + Session.TidewindSupplyStatus + "  ·  " + Session.TidewindSupplyReward, small);
                if (Session.CanTurnInTidewindSupply
                    && GUI.Button(new Rect(862, 561, 237, 30), "交付巡路补给", button))
                    Session.DeliverTidewindSupply();
            }
            GUI.Label(new Rect(162, 603, 728, 32), "每次交易一份。Watcher 的照护免费，采集点按时间恢复。", small);
            CloseButton();
        }
    }
}

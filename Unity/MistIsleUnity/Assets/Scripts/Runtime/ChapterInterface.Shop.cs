using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private bool showPollenExchange;

        private void DrawShop()
        {
            BeginWindow("营地补给商店");
            bool exchangeAvailable = Session.CanUsePollenExchange;
            if (exchangeAvailable)
            {
                if (GUI.Button(new Rect(766, 142, 168, 37), "常备补给", button)) showPollenExchange = false;
                if (GUI.Button(new Rect(944, 142, 168, 37), "苗圃换物", button)) showPollenExchange = true;
                DrawRule(new Rect(showPollenExchange ? 944 : 766, 181, 168, 2), new Color(.30f, .56f, .46f));
            }

            string balance = "共鸣贝 " + Session.Inventory.GetCount(ShopCatalog.CurrencyItemId);
            bool exchangeOpen = exchangeAvailable && showPollenExchange;
            if (exchangeOpen)
            {
                GUI.Label(new Rect(160, 190, 930, 42), balance, body);
                DrawPollenExchange();
            }
            else
            {
                GUI.Label(new Rect(160, 190, 930, 42), balance + "  ·  采集贝壳、花粉和晶尘，可在这里换取补给。", body);
                DrawSupplyStock();
            }

            if (Session.TidewindSupplyKnown)
            {
                GUI.Box(new Rect(157, 560, 964, 34), GUIContent.none, card);
                GUI.Label(new Rect(173, 561, 690, 31),
                    "背风坡补给  ·  " + Session.TidewindSupplyStatus + "  ·  " + Session.TidewindSupplyReward, small);
                if (Session.CanTurnInTidewindSupply
                    && GUI.Button(new Rect(862, 561, 237, 30), "交付巡路补给", button))
                    Session.DeliverTidewindSupply();
            }
            GUI.Label(new Rect(162, 603, 728, 32), exchangeOpen
                ? "花粉可用于种苗、伙伴训练或制作共鸣捕获器。"
                : "每次交易一份。Watcher 的照护免费，采集点按时间恢复。", small);
            CloseButton();
        }

        private void DrawSupplyStock()
        {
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
        }

        private void DrawPollenExchange()
        {
            SetUpInventoryStyles();
            GUI.Box(new Rect(157, 240, 964, 258), GUIContent.none, card);
            GUI.Label(new Rect(177, 250, 780, 46), "贝壳换花粉", heading);
            GUI.Label(new Rect(179, 300, 870, 42), "在海岸或遗迹收集空贝壳，换回伙伴中心用得上的花粉。", body);
            DrawRule(new Rect(179, 347, 920, 1), InventoryLineColor);
            GUI.Label(new Rect(180, 354, 363, 28), "付出　持有 / 所需", small);
            GUI.Label(new Rect(625, 354, 210, 28), "换得", small);
            DrawRecipeMaterial(new Rect(181, 387, 155, 44), "shell", ShopCatalog.PollenExchangeShells);
            DrawRecipeMaterial(new Rect(362, 387, 154, 44), ShopCatalog.CurrencyItemId, ShopCatalog.PollenExchangeCoins);
            GUI.Label(new Rect(547, 397, 46, 34), "→", heading);
            DrawRule(new Rect(627, 389, 40, 40), InventorySlate);
            DrawItemIcon("pollen", new Rect(630, 392, 34, 34));
            GUI.Label(new Rect(680, 382, 171, 33), "花粉 ×" + ShopCatalog.PollenExchangeYield, body);
            GUI.Label(new Rect(680, 413, 171, 27), "持有 ×" + Session.Inventory.GetCount("pollen"), small);

            bool canExchange = ShopService.CanExchangePollen(Session.Inventory, out string reason);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && canExchange;
            if (GUI.Button(new Rect(878, 423, 210, 44), canExchange ? "确认换物" : reason.TrimEnd('。'),
                canExchange ? craftRecipeAction : button))
                Session.ExchangePollenSupplies();
            GUI.enabled = wasEnabled;
        }
    }
}

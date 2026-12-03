using System;
using System.Collections.Generic;
using MistIsle.Creatures;

namespace MistIsle.Items
{
    public sealed class ShopOffer
    {
        public string Id { get; }
        public string ItemId { get; }
        public string DisplayName { get; }
        public int BuyPrice { get; }
        public int SellPrice { get; }
        public int UnlockSealCount { get; }

        internal ShopOffer(string itemId, string displayName, int buyPrice, int sellPrice, int unlockSealCount = 0)
        {
            Id = ItemId = itemId;
            DisplayName = displayName;
            BuyPrice = buyPrice;
            SellPrice = sellPrice;
            UnlockSealCount = unlockSealCount;
        }
    }

    public static class ShopCatalog
    {
        public const string CurrencyItemId = "camp-token";
        public const string CurrencyDisplayName = "共鸣贝";
        internal const int PollenExchangeShells = 2;
        internal const int PollenExchangeCoins = 1;
        internal const int PollenExchangeYield = 2;

        // A zero buy price means the camp only purchases this material from the traveler.
        // Stable existing item ids also keep shop transactions compatible with inventory saves.
        public static IReadOnlyList<ShopOffer> Offers { get; } = Array.AsReadOnly(new[]
        {
            new ShopOffer("berry", "野莓", 3, 1),
            new ShopOffer("dew", "露水", 2, 1),
            new ShopOffer("berry-treat", "莓果团", 8, 3),
            new ShopOffer("resonance-capsule", "共鸣捕获器", 12, 5),
            new ShopOffer("shell", "贝壳", 0, 2),
            new ShopOffer("pollen", "花粉", 0, 2),
            new ShopOffer("crystal", "晶尘", 0, 3),
            new ShopOffer(GameCatalog.MistSporesId, "瀑雾孢粉", 0, 3),
            new ShopOffer(GameCatalog.SporeTreatId, "雾孢莓团", 0, 4),
            new ShopOffer(CampfireExperiments.BerryGlaze, "莓露蜜", 0, 2),
            new ShopOffer(CampfireExperiments.TideSalt, "潮纹盐", 0, 2),
            new ShopOffer(CampfireExperiments.SproutCompost, "森芽培土", 0, 2),
            new ShopOffer(CampfireExperiments.ResonanceSand, "共鸣砂", 0, 4),
            new ShopOffer(GameCatalog.TideKelpId, GameCatalog.ItemName(GameCatalog.TideKelpId), 0, 3),
            new ShopOffer(GameCatalog.TidewindGrassSheafId, GameCatalog.ItemName(GameCatalog.TidewindGrassSheafId), 0, 3),
            new ShopOffer(GameCatalog.BackwaterCoralId, GameCatalog.ItemName(GameCatalog.BackwaterCoralId), 0, 4)
        });

        public static bool TryGetOffer(string id, out ShopOffer offer)
        {
            foreach (var candidate in Offers)
                if (string.Equals(candidate.Id, id, StringComparison.Ordinal))
                { offer = candidate; return true; }
            offer = null;
            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Items
{
    [Serializable]
    public sealed class CampfireDiscovery
    {
        public int materialMask;
        public string outputItemId;
    }

    internal static class CampfireExperiments
    {
        public const string BerryGlaze = "berry-glaze";
        public const string TideSalt = "tide-salt";
        public const string SproutCompost = "sprout-compost";
        public const string ResonanceSand = "resonance-sand";
        public const int MinMaterials = 2;
        public const int MaxMaterials = 3;
        public const int RawMaterialCount = 5;
        private const string ExperimentPrefix = "campfire-experiment-";
        private const int PackedQuantities = 1 << 30;
        private const int QuantityBits = 2;
        private const int QuantityMask = (1 << QuantityBits) - 1;

        // Bit positions are part of the notebook save. Keep existing inputs in this order.
        public static IReadOnlyList<string> Materials { get; } =
            Array.AsReadOnly(new[] { "berry", "dew", "shell", "pollen", "crystal", BerryGlaze, TideSalt, SproutCompost });
        private static readonly string[] Outputs = { BerryGlaze, TideSalt, SproutCompost, ResonanceSand };

        public static bool IsNotebookRecipe(CampfireRecipe recipe)
            => recipe?.recipeId?.StartsWith(ExperimentPrefix, StringComparison.Ordinal) == true;

        public static int MaterialQuantity(int selection, int index)
        {
            if (index < 0 || index >= Materials.Count) throw new ArgumentOutOfRangeException(nameof(index));
            if ((selection & PackedQuantities) == 0) return (selection >> index) & 1;
            return (selection >> (index * QuantityBits)) & QuantityMask;
        }

        public static int WithMaterialQuantity(int selection, int index, int quantity)
        {
            if (index < 0 || index >= Materials.Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (quantity < 0 || quantity > MaxMaterials) throw new ArgumentOutOfRangeException(nameof(quantity));

            int mask = 0;
            int packed = PackedQuantities;
            bool repeated = false;
            for (int i = 0; i < Materials.Count; i++)
            {
                int amount = i == index ? quantity : MaterialQuantity(selection, i);
                if (amount > 0) mask |= 1 << i;
                repeated |= amount > 1;
                packed |= amount << (i * QuantityBits);
            }
            // Keep the original saved key and recipe ID for every single-portion combination.
            return repeated ? packed : mask;
        }

        public static int MaterialCount(int selection)
        {
            int count = 0;
            for (int index = 0; index < Materials.Count; index++)
                count += MaterialQuantity(selection, index);
            return count;
        }

        public static bool IsValidCombination(int selection)
        {
            bool packed = (selection & PackedQuantities) != 0;
            int storedBits = Materials.Count * (packed ? QuantityBits : 1);
            int allowedBits = (1 << storedBits) - 1;
            if (packed) allowedBits |= PackedQuantities;
            if ((selection & ~allowedBits) != 0) return false;

            int count = 0;
            bool repeated = false;
            for (int index = 0; index < Materials.Count; index++)
            {
                int amount = MaterialQuantity(selection, index);
                count += amount;
                repeated |= amount > 1;
            }
            return count is >= MinMaterials and <= MaxMaterials && (!packed || repeated);
        }

        public static bool HasRoomForOutput(int selection, Inventory inventory)
            => AvailableOutputs(selection, inventory).Any();

        public static List<CampfireDiscovery> Normalize(List<CampfireDiscovery> discoveries)
        {
            discoveries ??= new List<CampfireDiscovery>();
            var combinations = new HashSet<int>();
            discoveries.RemoveAll(entry => entry == null || !IsValidCombination(entry.materialMask)
                || !Outputs.Contains(entry.outputItemId) || !CanProduce(entry.materialMask, entry.outputItemId)
                || !combinations.Add(entry.materialMask));
            return discoveries;
        }

        public static string PickOutput(int mask, Inventory inventory, IReadOnlyList<CampfireDiscovery> discoveries,
            Func<int, int> draw)
        {
            var available = AvailableOutputs(mask, inventory).ToArray();
            var unseen = available.Where(id => !discoveries.Any(entry => entry.outputItemId == id)).ToArray();
            var pool = unseen.Length > 0 ? unseen : available;
            if (pool.Length == 0) return null;

            int ticket = draw(pool.Sum(id => Weight(id, mask)));
            foreach (string id in pool)
            {
                ticket -= Weight(id, mask);
                if (ticket < 0) return id;
            }
            throw new ArgumentOutOfRangeException(nameof(draw));
        }

        private static IEnumerable<string> AvailableOutputs(int selection, Inventory inventory)
            => Outputs.Where(id => CanProduce(selection, id) && inventory.GetCount(id) < int.MaxValue);

        private static bool CanProduce(int selection, string output)
        {
            for (int i = RawMaterialCount; i < Materials.Count; i++)
            {
                if (MaterialQuantity(selection, i) == 0) continue;
                if (output == ResonanceSand) return true;
                if (Materials[i] == output) return false;
            }
            return output != ResonanceSand;
        }

        private static int Weight(string id, int selection)
        {
            int affinity = id switch
            {
                BerryGlaze => (1 << 0) | (1 << 1) | (1 << 7),
                TideSalt => (1 << 2) | (1 << 4) | (1 << 5),
                SproutCompost => (1 << 3) | (1 << 6),
                _ => (1 << 5) | (1 << 6) | (1 << 7)
            };
            int matchingPortions = 0;
            for (int index = 0; index < Materials.Count; index++)
                if ((affinity & (1 << index)) != 0) matchingPortions += MaterialQuantity(selection, index);
            return 1 + matchingPortions * 2;
        }

        public static CampfireRecipe CreateDiscoveredRecipe(CampfireDiscovery discovery)
        {
            var ingredients = new List<RecipeIngredient>();
            for (int i = 0; i < Materials.Count; i++)
            {
                int amount = MaterialQuantity(discovery.materialMask, i);
                if (amount > 0) ingredients.Add(new RecipeIngredient { itemId = Materials[i], amount = amount });
            }
            return MakeRecipe(discovery.materialMask.ToString(), discovery.outputItemId, 1, ingredients);
        }

        public static CampfireRecipe CreateRefinement(string material)
        {
            var (output, reagent, amount) = material switch
            {
                BerryGlaze => ("berry-treat", "berry", 2),
                ResonanceSand => ("resonance-capsule", "crystal", 2),
                _ => ("resonance-capsule", "crystal", 1)
            };
            return MakeRecipe(material, output, amount,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient { itemId = material, amount = 1 },
                    new RecipeIngredient { itemId = reagent, amount = 1 }
                });
        }

        public static string Use(string itemId) => itemId switch
        {
            BerryGlaze => "与一份野莓合成两个莓果团，也可卖给补给铺。",
            TideSalt => "与一份晶尘合成一个共鸣捕获器，也可卖给补给铺。",
            SproutCompost => "在已解锁的森息药草苗圃替代一份花粉，并加快成熟。也可卖给补给铺。",
            ResonanceSand => "与一份晶尘合成两个共鸣捕获器，也可卖给补给铺。",
            _ => null
        };

        private static CampfireRecipe MakeRecipe(string id, string output, int quantity, List<RecipeIngredient> ingredients)
        {
            var recipe = ScriptableObject.CreateInstance<CampfireRecipe>();
            recipe.recipeId = ExperimentPrefix + id;
            recipe.name = recipe.recipeId;
            recipe.displayName = GameCatalog.ItemName(output);
            recipe.outputItemId = output;
            recipe.outputAmount = quantity;
            recipe.ingredients = ingredients;
            return recipe;
        }
    }
}

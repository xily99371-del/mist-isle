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
        public const int MinMaterials = 2;
        public const int MaxMaterials = 3;
        private const string ExperimentPrefix = "campfire-experiment-";

        // Bit positions are part of the notebook save. Keep existing inputs in this order.
        public static IReadOnlyList<string> Materials { get; } =
            Array.AsReadOnly(new[] { "berry", "dew", "shell", "pollen", "crystal" });
        private static readonly string[] Outputs = { BerryGlaze, TideSalt, SproutCompost };

        public static bool IsNotebookRecipe(CampfireRecipe recipe)
            => recipe?.recipeId?.StartsWith(ExperimentPrefix, StringComparison.Ordinal) == true;

        public static int MaterialCount(int mask)
        {
            int count = 0;
            for (int index = 0; index < Materials.Count; index++)
                if ((mask & (1 << index)) != 0) count++;
            return count;
        }

        public static bool IsValidCombination(int mask)
            => mask >= 0 && mask < (1 << Materials.Count) && MaterialCount(mask) is >= MinMaterials and <= MaxMaterials;

        public static bool HasRoomForOutput(Inventory inventory)
            => Outputs.Any(id => inventory.GetCount(id) < int.MaxValue);

        public static List<CampfireDiscovery> Normalize(List<CampfireDiscovery> discoveries)
        {
            discoveries ??= new List<CampfireDiscovery>();
            var combinations = new HashSet<int>();
            discoveries.RemoveAll(entry => entry == null || !IsValidCombination(entry.materialMask)
                || Array.IndexOf(Outputs, entry.outputItemId) < 0 || !combinations.Add(entry.materialMask));
            return discoveries;
        }

        public static string PickOutput(int mask, Inventory inventory, IReadOnlyList<CampfireDiscovery> discoveries,
            Func<int, int> draw)
        {
            var available = Outputs.Where(id => inventory.GetCount(id) < int.MaxValue).ToArray();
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

        private static int Weight(string id, int mask)
        {
            int affinity = id switch
            {
                BerryGlaze => (1 << 0) | (1 << 1),
                TideSalt => (1 << 2) | (1 << 4),
                _ => 1 << 3
            };
            return 1 + MaterialCount(mask & affinity) * 2;
        }

        public static CampfireRecipe CreateDiscoveredRecipe(CampfireDiscovery discovery)
        {
            var ingredients = new List<RecipeIngredient>();
            for (int i = 0; i < Materials.Count; i++)
                if ((discovery.materialMask & (1 << i)) != 0)
                    ingredients.Add(new RecipeIngredient { itemId = Materials[i], amount = 1 });
            return MakeRecipe(discovery.materialMask.ToString(), discovery.outputItemId, 1, ingredients);
        }

        public static CampfireRecipe CreateRefinement(string material)
        {
            bool glaze = material == BerryGlaze;
            return MakeRecipe(material, glaze ? "berry-treat" : "resonance-capsule", glaze ? 2 : 1,
                new List<RecipeIngredient>
                {
                    new RecipeIngredient { itemId = material, amount = 1 },
                    new RecipeIngredient { itemId = glaze ? "berry" : "crystal", amount = 1 }
                });
        }

        public static string Use(string itemId) => itemId switch
        {
            BerryGlaze => "与一份野莓合成两个莓果团，也可卖给补给铺。",
            TideSalt => "与一份晶尘合成一个共鸣捕获器，也可卖给补给铺。",
            SproutCompost => "在已解锁的森息药草苗圃替代一份花粉，并加快成熟。也可卖给补给铺。",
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

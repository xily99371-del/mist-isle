using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private const int BackpackColumns = 5;
        private const int BackpackPageSize = BackpackColumns * 3;
        private const int RecipeMaterialColumns = 3;
        private const float RecipeMaterialHeight = 48f;
        private static readonly string[] BackpackOrder = {
            "berry", "dew", "pollen", "shell", "crystal", GameCatalog.MistSporesId, GameCatalog.TideKelpId, GameCatalog.BackwaterCoralId,
            GameCatalog.TidewindGrassSeedId, GameCatalog.TidewindGrassSheafId, "berry-treat", GameCatalog.SporeTreatId, "resonance-capsule", "camp-token",
            "unlit-wick", "observer-core", "resonance-crystal", "lighthouse-relic"
        };
        private static readonly Color InventoryLineColor = new Color(.55f, .54f, .43f, .52f);
        private static readonly Color InventoryHighlight = new Color(.55f, .42f, .21f);
        private static readonly Color InventoryDetailPaper = new Color(.94f, .89f, .75f);
        private static readonly Color InventorySlate = new Color(.16f, .27f, .26f);
        private static readonly Color InventorySlateSelected = new Color(.22f, .36f, .34f);
        private readonly Dictionary<string, Sprite> inventorySprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private string selectedInventoryItem;
        private GUIStyle inventoryCentered, inventorySlotName, inventoryLongSlotName, inventoryStack;
        private GUIStyle inventoryMaterial, inventoryEnough, inventoryMissing, craftRecipeAction;

        private void SetUpInventoryStyles()
        {
            if (inventoryCentered != null) return;
            inventoryCentered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            inventorySlotName = new GUIStyle(accent) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
            inventoryLongSlotName = new GUIStyle(inventorySlotName) { fontSize = 12 };
            inventoryStack = new GUIStyle(inventoryCentered) { fontSize = 14, fontStyle = FontStyle.Bold };
            inventoryMaterial = new GUIStyle(growthLabel);
            inventoryEnough = new GUIStyle(inventoryMaterial) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(.13f, .37f, .23f) } };
            inventoryMissing = new GUIStyle(inventoryMaterial) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(.59f, .23f, .2f) } };
            craftRecipeAction = new GUIStyle(button);
            ApplyButtonAppearance(craftRecipeAction, dark, Solid(InventorySlateSelected));
            foreach (var state in new[] { craftRecipeAction.normal, craftRecipeAction.active, craftRecipeAction.hover, craftRecipeAction.focused })
                state.textColor = InventoryDetailPaper;
        }

        private void DrawBackpack()
        {
            SetUpInventoryStyles();
            var entries = Session.Inventory.Entries.OrderBy(item => BackpackRank(item.itemId))
                .ThenBy(item => item.itemId, StringComparer.Ordinal).ToArray();
            int choice = Mathf.Max(0, Array.FindIndex(entries, item => item.itemId == selectedInventoryItem));
            choice = ReadBackpackNavigation(choice, entries.Length);
            BeginWindow("旅人的背包");
            DrawRule(new Rect(156, 192, 966, 1), InventoryLineColor);

            int page = choice / BackpackPageSize;
            int first = page * BackpackPageSize;
            for (int slot = 0; slot < BackpackPageSize; slot++)
            {
                int index = first + slot;
                ItemStack stack = index < entries.Length ? entries[index] : null;
                var cell = new Rect(159 + slot % BackpackColumns * 110, 219 + slot / BackpackColumns * 112, 98, 101);
                if (DrawBackpackSlot(cell, stack, index == choice)) choice = index;
            }

            int pages = Mathf.Max(1, (entries.Length + BackpackPageSize - 1) / BackpackPageSize);
            if (pages > 1)
            {
                if (page > 0 && GUI.Button(new Rect(159, 560, 88, 29), "上一页", button)) choice = first - BackpackPageSize;
                GUI.Label(new Rect(253, 560, 80, 29), (page + 1) + " / " + pages, inventoryCentered);
                if (page + 1 < pages && GUI.Button(new Rect(338, 560, 88, 29), "下一页", button)) choice = first + BackpackPageSize;
            }

            ItemStack chosen = entries.Length > 0 ? entries[choice] : null;
            selectedInventoryItem = chosen?.itemId;
            DrawBackpackDetails(chosen);
            GUI.Label(new Rect(159, 608, 625, 28), "方向键选择　B / Esc 返回", small);
            CloseButton();
        }

        private bool DrawBackpackSlot(Rect cell, ItemStack stack, bool chosen)
        {
            Color border = chosen && stack != null ? new Color(.77f, .63f, .36f) : InventoryLineColor;
            DrawRule(cell, border);
            DrawRule(new Rect(cell.x + 2, cell.y + 2, cell.width - 4, cell.height - 4), stack == null
                ? new Color(.86f, .85f, .76f) : chosen ? InventorySlateSelected : InventorySlate);
            if (stack == null) return false;

            DrawItemIcon(stack.itemId, new Rect(cell.center.x - 24, cell.y + 24, 48, 45));
            string name = GameCatalog.ItemName(stack.itemId);
            var nameArea = new Rect(cell.x + 4, cell.y + 69, cell.width - 8, 28);
            var label = new GUIContent(name);
            GUI.Label(nameArea, label, inventorySlotName.CalcSize(label).x <= nameArea.width ? inventorySlotName : inventoryLongSlotName);
            string quantity = "×" + stack.count;
            float badgeWidth = Mathf.Min(cell.width - 12, Mathf.Max(30, inventoryStack.CalcSize(new GUIContent(quantity)).x + 8));
            var badge = new Rect(cell.xMax - badgeWidth - 6, cell.y + 5, badgeWidth, 19);
            DrawRule(badge, InventoryDetailPaper);
            GUI.Label(badge, quantity, inventoryStack);
            return GUI.Button(cell, GUIContent.none, GUIStyle.none);
        }

        private void DrawBackpackDetails(ItemStack item)
        {
            DrawRule(new Rect(729, 219, 389, 325), InventoryLineColor);
            DrawRule(new Rect(731, 221, 385, 321), InventoryDetailPaper);
            if (item == null)
            {
                GUI.Label(new Rect(747, 260, 350, 40), "背包空着", inventoryCentered);
                return;
            }

            DrawRule(new Rect(750, 239, 346, 115), InventorySlate);
            DrawItemIcon(item.itemId, new Rect(877, 251, 92, 91));
            GUI.Label(new Rect(750, 368, 350, 36), GameCatalog.ItemName(item.itemId), heading);
            GUI.Label(new Rect(750, 405, 345, 27), "持有 ×" + item.count, inventoryEnough);
            DrawRule(new Rect(751, 441, 344, 1), InventoryLineColor);
            GUI.Label(new Rect(750, 456, 346, 73), BackpackItemUse(item.itemId), body);
        }

        private static int ReadBackpackNavigation(int selection, int count)
        {
            var input = Event.current;
            if (input.type != EventType.KeyDown || count == 0) return selection;
            int movement = input.keyCode switch
            {
                KeyCode.LeftArrow or KeyCode.A => -1,
                KeyCode.RightArrow or KeyCode.D => 1,
                KeyCode.UpArrow or KeyCode.W => -BackpackColumns,
                KeyCode.DownArrow or KeyCode.S => BackpackColumns,
                _ => 0
            };
            if (movement == 0) return selection;
            input.Use();
            return Mathf.Clamp(selection + movement, 0, count - 1);
        }

        private static int BackpackRank(string itemId)
        {
            int index = Array.IndexOf(BackpackOrder, itemId);
            return index < 0 ? BackpackOrder.Length : index;
        }

        private static string BackpackItemUse(string itemId) => itemId switch
        {
            "berry" => "可投喂野生伙伴，也可在篝火煮成莓果团，或带到伙伴中心播种。",
            "dew" => "和野莓一起做点心，也可在伙伴中心浇灌苗圃和用于训练。",
            "pollen" => "用于种森息药草、伙伴训练，也能与晶尘一起制作共鸣捕获器。",
            "shell" => "可在补给铺出售。读过贝滩路牌后，也可用来训练贝声安抚。",
            "crystal" => "可以在篝火制作共鸣捕获器，或在伙伴中心用于棱镜协练。",
            "berry-treat" => "在野生遭遇中投喂。遇到偏爱莓果团的伙伴时，更容易得到回应。",
            GameCatalog.MistSporesId => "瀑布观景台采来的发光孢粉。带上野莓和露水，到拾光工作台可以制作雾孢莓团。",
            GameCatalog.SporeTreatId => "可投喂普通野生伙伴。吃下后更容易放松，下一次投喂或捕获也会受益。",
            GameCatalog.TideKelpId => "遗迹浅湾采来的鲜藻。按 Tab 选一位随身伙伴照料，可提升经验和亲密度。补给铺也收购。",
            GameCatalog.BackwaterCoralId => "潮水冲落的珊瑚枝。与空贝壳带到伙伴中心可学珊枝护航，也可卖给补给铺。",
            GameCatalog.TidewindGrassSeedId => "潮风小径的草籽。去伙伴中心，用一份露水播种，成熟后可采草穗。",
            GameCatalog.TidewindGrassSheafId => "苗圃收获的干草穗。两份可在栖息庭编一张窝垫，也可出售给营地补给铺。",
            "resonance-capsule" => "在野生遭遇中建立共鸣。先削弱对方或施加状态，可提高捕获机会。",
            "camp-token" => "营地补给铺收取的货币。可购买食材、点心和共鸣捕获器。",
            "unlit-wick" => "灯塔三枚印记归位后取出的灯芯，记录在古守灯簿里。",
            "observer-core" => "回响观测者留下的核心，见证灯塔的重新点亮。",
            "resonance-crystal" => "灯塔终局留下的共鸣结晶。",
            "lighthouse-relic" => "守灯人留下的旧灯具，边缘还刻着交接班时用的记号。",
            _ => CampfireExperiments.Use(itemId) ?? "这件物品已收进随身背包。"
        };

        private void DrawCampfire()
        {
            SetUpInventoryStyles();
            bool halfway = Session.AtLighthouseCampfire;
            bool workbench = Session.AtShiguangWorkbench;
            string titleText = halfway ? "半山营地 · 灯塔整备" : workbench ? Session.ActiveWorkbenchName + " · 捕获补给" : "篝火 · 烹饪与共鸣合成";
            BeginWindow(titleText);
            DrawRule(new Rect(156, 192, 966, 1), InventoryLineColor);
            if (Session.CampfireExperimentsUnlocked) DrawCampfireTabs();
            if (campfireView == CampfireView.Experiment) DrawCampfireExperiment();
            else
            {
                bool notebook = campfireView == CampfireView.Notebook;
                DrawRule(new Rect(156, 227, 966, 28), InventoryDetailPaper);
                GUI.Label(new Rect(172, 228, 238, 26), notebook ? "试制手记 · 已记录配方" : "产出", small);
                GUI.Label(new Rect(416, 228, 420, 26), "材料　持有 / 所需", small);
                IEnumerable<CampfireRecipe> recipes = notebook ? Session.CampfireNotebook
                    : workbench ? Session.WorkbenchRecipes() : Session.Recipes;
                DrawCampfireRecipes(halfway && !notebook, recipes);
                if (halfway && !notebook) DrawLighthouseMeal();
            }
            DrawRule(new Rect(156, 588, 966, 1), InventoryLineColor);
            if (GUI.Button(new Rect(160, 594, 250, 40), "休息并恢复伙伴", button)) Session.Recover();
            if (halfway) GUI.Label(new Rect(430, 597, 460, 34), Session.LighthouseCampPrepared
                ? "回返点已登记 · 灯塔败退时回到这里" : "休息时登记半山回返点", small);
            CloseButton();
        }

        private void DrawCampfireRecipes(bool halfway, IEnumerable<CampfireRecipe> recipes)
        {
            var rows = recipes.Select(recipe => (Recipe: recipe, Materials: RecipeMaterials(recipe))).ToArray();
            float areaHeight = halfway ? 178f : 310f;
            float contentHeight = rows.Sum(row => RecipeRowHeight(row.Materials.Length) + 14f);
            bool scrolling = contentHeight - 14f > areaHeight;
            float left = scrolling ? 0f : 156f;
            float y = scrolling ? 0f : 265f;
            float width = scrolling ? 944f : 966f;
            if (scrolling)
                scroll = GUI.BeginScrollView(new Rect(156, 265, 966, areaHeight), scroll, new Rect(0, 0, width, contentHeight - 14f));
            foreach (var row in rows)
            {
                float height = RecipeRowHeight(row.Materials.Length);
                DrawCampfireRecipe(new Rect(left, y, width, height), row.Recipe, row.Materials);
                y += height + 14f;
            }
            if (scrolling) GUI.EndScrollView();
            if (rows.Length == 0) GUI.Label(new Rect(171, 271, 600, 35), "手记还空着，试出一份新材料就能记下配方。", body);
        }

        private static float RecipeRowHeight(int count) => Mathf.Max(82f, Mathf.Ceil(count / (float)RecipeMaterialColumns) * RecipeMaterialHeight + 22f);

        private static (string Id, long Amount)[] RecipeMaterials(CampfireRecipe recipe)
            => recipe?.ingredients == null ? Array.Empty<(string, long)>() : recipe.ingredients
                .Where(material => !string.IsNullOrWhiteSpace(material.itemId)).GroupBy(material => material.itemId)
                .Select(group => (group.Key, group.Sum(material => (long)material.amount))).ToArray();

        private void DrawCampfireRecipe(Rect row, CampfireRecipe recipe, (string Id, long Amount)[] materials)
        {
            GUI.Box(row, GUIContent.none, card);
            DrawRule(new Rect(row.x + 16, row.y + 12, 56, 56), InventorySlate);
            DrawItemIcon(recipe?.outputItemId, new Rect(row.x + 23, row.y + 19, 42, 42));
            string outputName = string.IsNullOrEmpty(recipe?.displayName) ? GameCatalog.ItemName(recipe?.outputItemId) : recipe.displayName;
            GUI.Label(new Rect(row.x + 82, row.y + 10, 159, 31), outputName, body);
            string stock = "持有 ×" + Session.Inventory.GetCount(recipe?.outputItemId);
            if (recipe != null && recipe.outputAmount > 1) stock += $" · 产出 ×{recipe.outputAmount}";
            GUI.Label(new Rect(row.x + 82, row.y + 43, 159, 25), stock, small);
            DrawRule(new Rect(row.x + 245, row.y + 12, 1, row.height - 24), InventoryLineColor);
            for (int i = 0; i < materials.Length; i++)
            {
                float x = row.x + 260 + i % RecipeMaterialColumns * 151f;
                float y = row.y + 15 + i / RecipeMaterialColumns * RecipeMaterialHeight;
                DrawRecipeMaterial(new Rect(x, y, 143, 44), materials[i].Id, materials[i].Amount);
            }

            string reason = Session.RecipeStationRequirement(recipe);
            bool canCraft = reason == null && CraftingService.CanCraft(Session.Inventory, recipe, out reason);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && canCraft;
            string action = canCraft ? "制作 ×" + recipe.outputAmount : reason.TrimEnd('。');
            if (GUI.Button(new Rect(row.xMax - 220, row.y + 17, 200, 46), action, canCraft ? craftRecipeAction : button))
                Session.Craft(recipe);
            GUI.enabled = enabled;
        }

        private void DrawRecipeMaterial(Rect area, string itemId, long amount)
        {
            int held = Session.Inventory.GetCount(itemId);
            DrawRule(new Rect(area.x, area.y + 2, 40, 40), InventorySlate);
            DrawItemIcon(itemId, new Rect(area.x + 3, area.y + 5, 34, 34));
            GUI.Label(new Rect(area.x + 46, area.y - 1, area.width - 46, 23), GameCatalog.ItemName(itemId), inventoryMaterial);
            GUI.Label(new Rect(area.x + 46, area.y + 21, area.width - 46, 23), held + " / " + amount,
                held >= amount && amount > 0 ? inventoryEnough : inventoryMissing);
        }

        private void DrawLighthouseMeal()
        {
            string requirement = Session.LighthouseMealRequirement();
            DrawRule(new Rect(156, 448, 966, 58), InventoryDetailPaper);
            DrawRule(new Rect(172, 454, 45, 45), InventorySlate);
            DrawItemIcon("lighthouse-stew", new Rect(176, 458, 37, 37));
            GUI.Label(new Rect(230, 449, 438, 28), "守灯热汤 · 任选一位同行伙伴", body);
            string yieldText = "经验 +" + GameSession.LighthouseMealExperience + "　亲密 +" + GameSession.LighthouseMealBond;
            GUI.Label(new Rect(230, 476, 455, 26), yieldText + "　" + (requirement ?? "每次旅程一份"), small);
            DrawRecipeMaterial(new Rect(712, 454, 145, 44), "berry", 1);
            DrawRecipeMaterial(new Rect(884, 454, 145, 44), "dew", 1);
            bool enabled = GUI.enabled;
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                CreatureInstance member = Session.Party.Members[i];
                bool canGrow = member.level < GrowthRules.LevelCap || member.bond < 100;
                GUI.enabled = enabled && requirement == null && canGrow;
                var slot = new Rect(172 + (i % 3) * 312, 510 + (i / 3) * 40, 292, 35);
                if (GUI.Button(slot, GUIContent.none, button)) Session.ShareLighthouseMeal(member.instanceId);
                DrawCreature(member.speciesId, new Rect(slot.x + 7, slot.y + 3, 25, 29));
                string status = canGrow ? " · 亲密 " + member.bond : " · 成长已满";
                GUI.Label(new Rect(slot.x + 39, slot.y + 4, 250, 27), member.nickname + "  Lv." + member.level + status, small);
            }
            GUI.enabled = enabled;
        }

        private void DrawItemIcon(string itemId, Rect bounds)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            if (!inventorySprites.TryGetValue(itemId, out var sprite))
            {
                sprite = Resources.Load<Sprite>("Art/UI/Items/" + itemId);
                if (sprite == null)
                {
                    string artwork = itemId switch
                    {
                        "berry" => "Environment/BushPink",
                        "dew" => "Environment/FlowerBlue",
                        "pollen" => "MapDesignAdditions/ForestGlowFlowers",
                        GameCatalog.MistSporesId => "MapDesignAdditions/ForestSporeClusterV1",
                        GameCatalog.SporeTreatId => "MapDesignAdditions/ShiguangSporeTreatV1",
                        GameCatalog.TideKelpId => "MapDesignAdditions/TideKelpBundleV1",
                        "shell" => "MapDesignAdditions/ShellBankV1",
                        "crystal" or "resonance-crystal" => "MapDesignAdditions/CrystalClusterV1",
                        _ => null
                    };
                    if (artwork != null) sprite = Resources.Load<Sprite>("Art/" + artwork);
                }
                inventorySprites[itemId] = sprite;
            }
            if (sprite == null) return;

            Rect source = sprite.textureRect;
            float scale = Mathf.Min(bounds.width / source.width, bounds.height / source.height);
            var draw = new Rect(bounds.center.x - source.width * scale * .5f, bounds.center.y - source.height * scale * .5f,
                source.width * scale, source.height * scale);
            GUI.DrawTextureWithTexCoords(draw, sprite.texture,
                new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height,
                    source.width / sprite.texture.width, source.height / sprite.texture.height), true);
        }
    }
}

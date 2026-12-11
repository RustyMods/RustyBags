using HarmonyLib;
using JetBrains.Annotations;

namespace RustyBags;

public static class ItemData_Patches
{
    [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetWeight))]
    private static class ItemDrop_ItemData_GetWeight_Patch
    {
        [UsedImplicitly]
        private static void Prefix(ItemDrop.ItemData __instance) => (__instance as Bag)?.Load();
    }
    
    [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.IsEquipable))]
    private static class ItemDrop_IsEquipable_Patch
    {
        [UsedImplicitly]
        private static void Postfix(ItemDrop.ItemData __instance, ref bool __result) => __result |= __instance is Bag;
    }
    
    [HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetStatusEffectTooltip))]
    private static class ItemDrop_GetStatusEffectTooltip_Patch
    {
        [UsedImplicitly]
        private static void Prefix(ItemDrop.ItemData __instance, ref float skillLevel)
        {
            if (!Configs.CharmsAffectBag || __instance is not Bag bag) return;
            (bag.m_shared.m_equipStatusEffect as SE_Bag)?.SetBag(bag);
        }

        [UsedImplicitly]
        private static void Postfix(ItemDrop.ItemData __instance, ref string __result)
        {
            if (!Configs.CharmsAffectBag || __instance.GetCharmData() is not { } data) return;
            __result += data.GetTooltip();
        }
    }
}
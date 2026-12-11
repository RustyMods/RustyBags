using HarmonyLib;
using JetBrains.Annotations;

namespace RustyBags;

public static class Inventory_Patches
{
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(ItemDrop.ItemData))]
    public static class Inventory_AddItem_Patch
    {
        [HarmonyPriority(Priority.First)]
        [UsedImplicitly]
        private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (!Configs.MultipleBags && item is Bag && __instance.IsPlayerInventory() && __instance.HasBag())
            {
                __result = false;
                return false;
            }
        
            if (__instance is BagInventory bagInventory && !bagInventory.CanAddItem(item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.CanAddItem), typeof(ItemDrop.ItemData),typeof(int))]
    public static class Inventory_CanAddItem_Patch
    {
        [UsedImplicitly]
        private static void Postfix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (Configs.MultipleBags || !__result || item is not Bag || !__instance.IsPlayerInventory() || !__instance.HasBag()) return;
            __result = false;
        }

    }
}
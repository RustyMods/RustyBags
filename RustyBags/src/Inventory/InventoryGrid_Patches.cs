using HarmonyLib;
using JetBrains.Annotations;
using TMPro;

namespace RustyBags;

public static class InventoryGrid_Patches
{
    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
    public static class InventoryGrid_DropItem_Patch
    {
        [UsedImplicitly]
        private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos, ref bool __result)
        {
            if (fromInventory == __instance.m_inventory) return true;
        
            if (!Configs.MultipleBags && item is Bag && __instance.m_inventory.IsPlayerInventory() && __instance.m_inventory.HasBag())
            {
                __result = false;
                return false;
            }
    
            if (__instance.m_inventory is BagInventory bagInventory && !bagInventory.CanAddItem(item))
            {
                __result = false;
                return false;
            }
    
            return true;
        }
    
    }
    
    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.UpdateGui))]
    private static class InventoryGrid_UpdateGui_Patch
    {
        // Remove numbers in the grid gui
        [UsedImplicitly]
        private static void Postfix(InventoryGrid __instance)
        {
            if (__instance.m_inventory is not BagInventory) return;
            foreach (InventoryElement? element in __instance.m_elements)
            {
                
                element.transform.Find("binding").GetComponent<TMP_Text>().enabled = false;
            }
        }
    }
}
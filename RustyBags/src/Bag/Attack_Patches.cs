using HarmonyLib;
using JetBrains.Annotations;

namespace RustyBags;

public static class Attack_Patches
{
    [HarmonyPatch(typeof(Attack), nameof(Attack.EquipAmmoItem))]
    private static class Attack_EquipAmmoItem_Patch
    {
        [UsedImplicitly]
        private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
        {
            if (character.GetEquippedQuiver() is not {} quiver || quiver.ammoItem == null || weapon.m_shared.m_ammoType != quiver.ammoItem.m_shared.m_ammoType) return true;
            __result = true;
            return false;
        }
    }
    
    [HarmonyPatch(typeof(Attack), nameof(Attack.FindAmmo))]
    private static class Attack_FindAmmo_Patch
    {
        [UsedImplicitly]
        private static void Postfix(Humanoid character, ItemDrop.ItemData weapon, ref ItemDrop.ItemData? __result)
        {
            if (__result != null || character.GetEquippedQuiver() is not {} quiver || quiver.ammoItem == null || quiver.ammoItem.m_shared.m_ammoType != weapon.m_shared.m_ammoType) return;
            __result = quiver.ammoItem;
        }
    }

    [HarmonyPatch(typeof(Attack), nameof(Attack.HaveAmmo))]
    private static class Attack_HaveAmmo_Patch
    {
        [UsedImplicitly]
        private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
        {
            if (__result || character.GetEquippedQuiver() is not {} quiver || quiver.ammoItem == null || quiver.ammoItem.m_shared.m_ammoType != weapon.m_shared.m_ammoType) return true;
            __result = quiver.ammoItem.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Consumable || character.CanConsumeItem(quiver.ammoItem);
            return false;
        }
    }
    
    [HarmonyPatch(typeof(Attack), nameof(Attack.UseAmmo))]
    private static class Attack_UseAmmo_Patch
    {
        [UsedImplicitly]
        private static bool Prefix(Attack __instance, out ItemDrop.ItemData? ammoItem, ref bool __result)
        {
            ammoItem = __instance.m_character.GetAmmoItem();
            if (ammoItem?.m_shared.m_ammoType != __instance.m_weapon.m_shared.m_ammoType)
            {
                ammoItem = null;
            }
            if (ammoItem != null) return true;
            
            if (__instance.m_character.GetEquippedQuiver() is not {} quiver)
            {
                return true;
            }

            if (quiver.ammoItem == null)
            {
                return true;
            }

            if (quiver.ammoItem.m_shared.m_ammoType != __instance.m_weapon.m_shared.m_ammoType)
            {
                return true;
            }
            
            ammoItem = quiver.ammoItem!;
            __instance.m_ammoItem = ammoItem;

            if (ammoItem.m_shared.m_itemType is ItemDrop.ItemData.ItemType.Consumable)
            {
                __result = __instance.m_character.ConsumeItem(quiver.inventory, ammoItem);
            }
            else
            {
                quiver.inventory.RemoveItem(ammoItem, 1);
                __result = true;
            }
            return false;
        }
    }
}
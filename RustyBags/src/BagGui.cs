using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using RustyBags.Managers;
using TMPro;
using UnityEngine;

namespace RustyBags;

public static class BagGui
{
    private static readonly int visible = Animator.StringToHash("visible");

    public static Bag? m_currentBag;

    private static readonly bool ShouldCheckAutoOpen;

    static BagGui()
    {
        ShouldCheckAutoOpen = Harmony.GetPatchInfo(AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.UpdateContainer))).Owners.Count > 1;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.SetLocalPlayer))]
    private static class Player_SetLocalPlayer_Patch
    {
        [UsedImplicitly]
        // make sure new local player reset current bag state
        private static void Postfix()
        {
            m_currentBag = null;
        }
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnSelectedItem))]
    private static class InventoryGui_OnSelectedItem_Patch
    {
        [UsedImplicitly]
        private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData? item, InventoryGrid.Modifier mod)
        {
            if (item == null || item.m_shared.m_questItem || mod is not InventoryGrid.Modifier.Move || __instance.m_dragGo) return true;

            Player? localPlayer = Player.m_localPlayer;
            if (localPlayer.IsTeleporting()) return false;
            
            if (__instance.m_currentContainer != null)
            {
                if (grid.GetInventory() == localPlayer.GetInventory()) return true;
                return Configs.MultipleBags || item is not Bag || !localPlayer.GetInventory().HasBag();
            }
            
            if (m_currentBag is { isOpen: true })
            {
                localPlayer.RemoveEquipAction(item);
                localPlayer.UnequipItem(item);
                if (grid.GetInventory() == m_currentBag.inventory)
                {
                    localPlayer.GetInventory().MoveItemToThis(grid.GetInventory(), item);
                }
                else
                {
                    m_currentBag.inventory.MoveItemToThis(localPlayer.GetInventory(), item);
                }
                __instance.m_moveItemEffects.Create(__instance.transform.position, Quaternion.identity); 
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
    
    // [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
    // private static class InventoryGui_DoCraft_Transpile
    // {
    //     [UsedImplicitly]
    //     private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    //     {
    //         MethodInfo? targetMethod = AccessTools.Method(typeof(Inventory), nameof(Inventory.AddItem),
    //         [
    //             typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string),
    //                 typeof(Vector2i), typeof(bool), typeof(bool), typeof(bool)
    //         ]);
    //         MethodInfo? method = AccessTools.Method(typeof(InventoryGui_DoCraft_Transpile), nameof(AddCustomData));
    //         CodeInstruction[] newInstructions =
    //         [
    //             new (OpCodes.Dup),
    //             new (OpCodes.Ldarg_0),
    //             new (OpCodes.Call, method)
    //         ];
    //         return new CodeMatcher(instructions)
    //             .Start()
    //             .MatchStartForward(new CodeMatch(OpCodes.Callvirt, targetMethod))
    //             .Advance(1)
    //             .Insert(newInstructions)
    //             .InstructionEnumeration();
    //     }
    //
    //     public static void AddCustomData(ItemDrop.ItemData? item, InventoryGui instance)
    //     {
    //         if (item is not Bag bag || instance.m_craftUpgradeItem is not Bag oldBag) return;
    //         bag.m_customData = new Dictionary<string, string>(oldBag.m_customData);
    //         bag.isLoaded = false;
    //         bag.Load();
    //     }
    // }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting))]
    private static class InventoryGui_DoCrafting_Postfix
    {
        private static void Postfix(InventoryGui __instance, Player player)
        {
            if (__instance.m_craftUpgradeItem is not Bag oldBag) return;
            var item = player.GetInventory().GetItemAt(oldBag.m_gridPos.x, oldBag.m_gridPos.y);
            if (item is not Bag newBag) return;
            if (item.m_shared.m_name != oldBag.m_shared.m_name) return;
            item.m_customData = new Dictionary<string, string>(oldBag.m_customData);
            newBag.isLoaded = false;
            newBag.Load();
        }
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainerWeight))]
    private static class InventoryGui_UpdateContainerWeight_Patch
    {
        [UsedImplicitly]
        private static void Postfix(InventoryGui __instance)
        {
            if (__instance.m_currentContainer != null || m_currentBag is not { isOpen: true }) return;
            __instance.m_containerWeight.text = Mathf.CeilToInt(m_currentBag.GetInventoryWeight()).ToString();
        }
    }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Hide))]
    private static class InventoryGui_Hide_Patch
    {
        [UsedImplicitly]
        private static void Prefix() => m_currentBag?.Close();
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateContainer))]
    private static class InventoryGui_UpdateContainer_Patch
    {
        [UsedImplicitly]
        [HarmonyPriority(Priority.Last)]
        private static bool Prefix(InventoryGui __instance, Player player)
        {
            if (!__instance.m_animator.GetBool(visible) || __instance.m_currentContainer != null || m_currentBag == null)
            {
                BagButtons.instance?.Hide();
                return true;
            }

            if (m_currentBag.autoOpen)
            {
                m_currentBag.Open();
            }

            ItemDrop.ItemData? item;
            if (ZInput.IsGamepadActive() && !ZInput.IsMouseActive())
            {
                item = __instance.m_playerGrid.GetGamepadSelectedItem();
            }
            else
            {
                var mousePosition = ZInput.instance.Internal_GetPointerPosition();
                Vector2i pos = new Vector2i(Mathf.RoundToInt(mousePosition.x), Mathf.RoundToInt(mousePosition.y));
                item = __instance.m_playerGrid.GetItem(pos);
            }
            
            if (ShouldCheckAutoOpen && item != null && item is not Bag && (ZInput.GetButton("Use") || ZInput.GetButton("JoyUse")) && __instance.m_dragItem == null)
            {
                m_currentBag.Close();
                m_currentBag.SetAuto(false, false);
                BagButtons.instance?.Hide();
            }
            else if (item is Bag bag && m_currentBag != bag)
            {
                m_currentBag.Close();
                m_currentBag = bag;
                m_currentBag.Open();
            }
            else if (item == m_currentBag)
            {
                m_currentBag.Open();
            }
                
            if (!m_currentBag.isOpen) return true;
            BagButtons.instance?.Show(m_currentBag);

            if (ZInput.IsGamepadActive() && !ZInput.IsMouseActive())
            {
                float scrollValue = __instance.m_containerGrid.m_scrollbar.value;
                if (ZInput.GetButtonDown("JoyRStickUp"))
                {
                    __instance.m_containerGrid.m_scrollbar.value = Mathf.Clamp01(scrollValue + 0.1f);
                }

                if (ZInput.GetButtonDown("JoyRStickDown"))
                {
                    __instance.m_containerGrid.m_scrollbar.value = Mathf.Clamp01(scrollValue - 0.1f);
                }
            }

            __instance.m_container.gameObject.SetActive(true);
            __instance.m_stackAllButton.gameObject.SetActive(true);
            __instance.m_containerGrid.UpdateInventory(m_currentBag.inventory, player, __instance.m_dragItem);
            __instance.m_containerName.text = Localization.instance.Localize(m_currentBag.m_shared.m_name);
            
            if (__instance.m_firstContainerUpdate)
            {
                __instance.m_containerGrid.ResetView();
                __instance.m_firstContainerUpdate = false;
                __instance.m_containerHoldTime = 0.0f;
                __instance.m_containerHoldState = 0;
            }
            return false;
        }
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnStackAll))]
    private static class InventoryGui_OnStackAll_Patch
    {
        [UsedImplicitly]
        private static void Postfix(InventoryGui __instance)
        {
            if (Player.m_localPlayer.IsTeleporting()) return;

            if (__instance.m_currentContainer != null && m_currentBag != null)
            {
                __instance.m_currentContainer.GetInventory().StackAll(m_currentBag.inventory);
            }
            else if (m_currentBag is { isOpen: true })
            {
                m_currentBag.inventory.StackAll(Player.m_localPlayer.GetInventory());
            }
        }
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnTakeAll))]
    private static class InventoryGui_OnTakeAll_Patch
    {
        [UsedImplicitly]
        private static void Postfix(InventoryGui __instance)
        {
            if (Player.m_localPlayer.IsTeleporting() || __instance.m_currentContainer != null || m_currentBag is not { isOpen: true }) return;
            __instance.SetupDragItem(null, null, 1);
            Inventory inventory = m_currentBag.inventory;
            Player.m_localPlayer.GetInventory().MoveAll(inventory);
        }
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.HaveRepairableItems))]
    private static class InventoryGui_HaveRepairableItems_Transpiler
    {
        [UsedImplicitly]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) => AddBagWornItems(instructions);
    }
    
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.RepairOneItem))]
    private static class InventoryGui_RepairOneItem_Transpiler
    {
        [UsedImplicitly]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) => AddBagWornItems(instructions);
        
        [UsedImplicitly]
        private static void Postfix() => Player.m_localPlayer?.GetEquippedBag()?.inventory.Changed();
    }

    private static IEnumerable<CodeInstruction> AddBagWornItems(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo? target = AccessTools.Method(typeof(Inventory), nameof(Inventory.GetWornItems));
        MethodInfo? method = AccessTools.Method(typeof(BagGui), nameof(GetBagWornItems));
        CodeInstruction[] newInstructions = {
            new (OpCodes.Ldarg_0),
            new (OpCodes.Call, method)
        };

        return new CodeMatcher(instructions)
            .Start()
            .MatchStartForward(new CodeMatch(OpCodes.Callvirt, target))
            .Advance(1)
            .Insert(newInstructions)
            .InstructionEnumeration();
    }
    
    public static void GetBagWornItems(InventoryGui instance)
    {
        if (Player.m_localPlayer.GetEquippedBag() is not { } bag) return;
        bag.inventory.GetWornItems(instance.m_tempWornItems);
    }


    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.IsContainerOpen))]
    private static class InventoryGui_IsContainerOpen_Patch
    {
        private static void Postfix(InventoryGui __instance, ref bool __result) =>
            __result |= __instance.m_containerGrid.m_inventory is BagInventory;
    }
}
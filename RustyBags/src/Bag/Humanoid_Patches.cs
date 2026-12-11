using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;

namespace RustyBags;

public static class Humanoid_Patches
{
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.Pickup))]
    private static class Humanoid_Pickup_Transpiler
    {
        [UsedImplicitly]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo? targetMethod = AccessTools.Method(typeof(Inventory), nameof(Inventory.AddItem), [typeof(ItemDrop.ItemData)]);
            MethodInfo? newMethod = AccessTools.Method(typeof(Humanoid_Pickup_Transpiler), nameof(AddIntoBag));

            return new CodeMatcher(instructions)
                .Start()
                .MatchStartForward(new CodeMatch(OpCodes.Callvirt, targetMethod))
                .Insert(new CodeInstruction(OpCodes.Ldarg_0))
                .Advance(1)
                .Set(OpCodes.Call, newMethod)
                .InstructionEnumeration();
        }

        public static bool AddIntoBag(Inventory inventory, ItemDrop.ItemData item, Humanoid instance)
        {
            if (Configs.AutoStack && instance.GetEquippedBag() is { } bag && 
                bag.inventory.ContainsItemByName(item.m_shared.m_name))
            {
                return bag.inventory.AddItem(item) || inventory.AddItem(item);
            }
            return inventory.AddItem(item);
        }
    }
}
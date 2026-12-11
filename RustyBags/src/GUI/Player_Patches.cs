using HarmonyLib;
using JetBrains.Annotations;

namespace RustyBags;

public static class Player_Patches
{
    [HarmonyPatch(typeof(Player), nameof(Player.SetLocalPlayer))]
    private static class Player_SetLocalPlayer_Patch
    {
        [UsedImplicitly]
        // make sure new local player reset current bag state
        private static void Postfix()
        {
            BagGui.m_currentBag = null;
        }
    }
}
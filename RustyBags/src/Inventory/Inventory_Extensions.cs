using System.Linq;

namespace RustyBags;

public static class InventoryExtensions
{
    public static bool HasBag(this Inventory inventory) => inventory.m_inventory.FirstOrDefault(x => x is Bag) != null;
    public static bool IsPlayerInventory(this Inventory inventory) => Player.m_localPlayer && inventory == Player.m_localPlayer.GetInventory();
}
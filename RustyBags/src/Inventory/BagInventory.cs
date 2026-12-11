
using RustyBags.Utilities;
using UnityEngine;

namespace RustyBags;

public class BagInventory(string name, Bag? bag, Sprite? bkg, int w, int h) : Inventory(name, bkg, w, h)
{
    public virtual bool CanAddItem(ItemDrop.ItemData item)
    {
        if (item is not Bag)
        {
            if (bag is null) return true;
            BagSetup.Restriction restrictions = bag.GetSetup().restrictConfig?.Value ?? BagSetup.Restriction.None;
            if (restrictions is BagSetup.Restriction.None) return true;
            switch (item.m_shared.m_itemType)
            {
                case ItemDrop.ItemData.ItemType.Consumable:
                    return !restrictions.HasFlag(BagSetup.Restriction.NoConsumables);
                case ItemDrop.ItemData.ItemType.Material:
                    return !restrictions.HasFlag(BagSetup.Restriction.NoMaterials);
                case ItemDrop.ItemData.ItemType.Fish:
                    return !restrictions.HasFlag(BagSetup.Restriction.NoFishes);
                case ItemDrop.ItemData.ItemType.Trophy:
                    return !restrictions.HasFlag(BagSetup.Restriction.NoTrophies);
                default:
                    return true;
            }
        }
        Player.m_localPlayer.Message(MessageHud.MessageType.Center, Keys.CannotStackBags);
        return false;
    }
}


using RustyBags.Utilities;
using UnityEngine;

namespace RustyBags;

public class QuiverInventory(string name, Bag bag, Sprite? bkg, int w, int h) : BagInventory(name, bag, bkg, w, h)
{
    private readonly string ammoType = bag.m_shared.m_ammoType;

    public override bool CanAddItem(ItemDrop.ItemData item)
    {
        if (item.m_shared.m_ammoType == ammoType) return true;
        Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{Keys.Only} {ammoType} {Keys.Allowed}");
        return false;
    }
}
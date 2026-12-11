using System.Collections.Generic;

namespace RustyBags;

public class Quiver(ItemDrop.ItemData item) : Bag(item)
{
    public ItemDrop.ItemData? ammoItem;

    protected override void SetupInventory()
    {
        BagSetup setup = BagSetup.bags[m_shared.m_name];
        BagSetup.Size? size = setup.sizes.TryGetValue(m_quality, out var s) ? s : new BagSetup.Size(1, 1); 
        inventory = new QuiverInventory("Quiver", this, Player.m_localPlayer?.GetInventory().m_bkg, size.width, size.height);
    }

    protected override void UpdateAttachments()
    {
        ammoItem = null;
        List<ItemDrop.ItemData>? list = inventory.GetAllItemsInGridOrder();
        for (var index = 0; index < list.Count; ++index)
        {
            ItemDrop.ItemData? item = list[index];
            if (ammoItem == null)
            {
                ammoItem = item;
                item.m_equipped = true;
            }
            else
            {
                item.m_equipped = false;
            }
        }

        if (ammoItem?.m_shared.m_ammoType == "$ammo_bolts")
        {
            if (!ammoItem.IsValidBolt())
            {
                string randomBolt = BoltExclusion.GetRandomBoltName();
                m_bagEquipment?.SetArrowItem(ammoItem != null ? randomBolt : "", ammoItem?.m_stack ?? 0, true);
            }
            else
            {
                m_bagEquipment?.SetArrowItem(ammoItem?.m_dropPrefab.name ?? "", ammoItem?.m_stack ?? 0, true);
            }
        }
        else
        {
            m_bagEquipment?.SetArrowItem(ammoItem?.m_dropPrefab.name ?? "", ammoItem?.m_stack ?? 0);
        }
    }
}
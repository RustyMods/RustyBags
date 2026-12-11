namespace RustyBags;

public static class BagExtensions
{
    public static bool IsBag(this ItemDrop.ItemData item, out BagSetup setup) => BagSetup.bags.TryGetValue(item.m_shared.m_name, out setup);
    public static bool IsQuiver(this ItemDrop.ItemData item) => BagSetup.bags.TryGetValue(item.m_shared.m_name, out var setup) && setup.isQuiver;
    public static bool IsBound(this ItemDrop.ItemData item) => item.m_gridPos.y == 0;
    public static Bag? GetEquippedBag(this Humanoid humanoid)
    {
        return !humanoid.TryGetComponent(out BagEquipment component)
            ? null
            : component.GetBag() ?? component.GetQuiver();
    }

    public static Bag? GetBag(this Humanoid humanoid)
    {
        return !humanoid.TryGetComponent(out BagEquipment component) ? null : component.GetBag();
    }

    public static Quiver? GetEquippedQuiver(this Humanoid humanoid)
    {
        return !humanoid.TryGetComponent(out BagEquipment component) ? null : component.GetQuiver();
    }

    public static Bag? GetAnyBag(this Humanoid humanoid)
    {
        foreach (ItemDrop.ItemData? item in humanoid.GetInventory().GetAllItems())
        {
            if (item is Bag bag) return bag;
        }
        return null;
    }

    public static bool HasBag(this Humanoid humanoid)
    {
        return humanoid.GetAnyBag() != null;
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace RustyBags;

public static class API
{
    public static bool IsBag(string sharedName) => BagSetup.bags.ContainsKey(sharedName);
    public static bool IsQuiver(string sharedName) => BagSetup.bags.TryGetValue(sharedName, out BagSetup bagSetup) && bagSetup.isQuiver;
    
    public static List<Inventory> GetAllBagInventories(this Player player)
    {
        return player.GetInventory().GetAllItems().Where(i => i is Bag).Select(i => (Inventory)((Bag)i).inventory).ToList();
    }

    public static Inventory? GetCurrentBagInventory(this Player player) =>
        player.GetEquippedBag()?.inventory as Inventory;

    public static bool HasBagEquipped(this Player player) => player.GetEquippedBag() != null;
}

public static class RustyBags_API
{
    private const string Namespace = "RustyBags";
    private const string ClassName = "API";
    private const string Assembly = " RustyBags";
    
    private static readonly bool isLoaded = false;
    public static bool IsLoaded() => isLoaded;

    private static readonly MethodInfo? API_IsBag;
    private static readonly MethodInfo? API_IsQuiver;
    private static readonly MethodInfo? API_GetAllBagInventories;
    private static readonly MethodInfo? API_GetEquippedBagInventory;
    private static readonly MethodInfo? API_HasBagEquipped;
    
    static RustyBags_API()
    {
        if (Type.GetType($"{Namespace}.{ClassName}, {Assembly}") is not { } api) return;
        isLoaded = true;

        API_IsBag = api.GetMethod("IsBag", BindingFlags.Public | BindingFlags.Static);
        API_IsQuiver = api.GetMethod("IsQuiver", BindingFlags.Public | BindingFlags.Static);
        API_GetAllBagInventories = api.GetMethod("GetAllBagInventories", BindingFlags.Public | BindingFlags.Static);
        API_GetEquippedBagInventory = api.GetMethod("GetEquippedBagInventory", BindingFlags.Public | BindingFlags.Static);
        API_HasBagEquipped = api.GetMethod("HasBagEquipped", BindingFlags.Public | BindingFlags.Static);
    }

    public static bool IsBag(this ItemDrop.ItemData item) => IsBag(item.m_shared.m_name);
    public static bool IsQuiver(this ItemDrop.ItemData item) => IsQuiver(item.m_shared.m_name);

    public static bool IsBag(string sharedName) =>
        (bool)(API_IsBag?.Invoke(null, [sharedName]) ?? false);

    public static bool IsQuiver(string sharedName) =>
        (bool)(API_IsQuiver?.Invoke(null, [sharedName]) ?? false);
    
    public static bool HasBagEquipped(this Player player) => (bool)(API_GetEquippedBagInventory?.Invoke(null, [player]) ?? false);

    public static List<Inventory> GetAllBagInventories(this Player player)
    {
        var result = API_GetAllBagInventories?.Invoke(null, [player]);
        if (result is not List<Inventory> inventories) return [];
        return inventories;
    }

    public static Inventory? GetEquippedBagInventory(this Player player)
    {
        var result = API_GetEquippedBagInventory?.Invoke(null, [player]);
        if (result is not Inventory inventory) return null;
        return inventory;
    }
}
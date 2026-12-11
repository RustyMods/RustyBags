using System.Collections.Generic;

namespace RustyBags;

public class Bag : ItemDrop.ItemData
{
    private const string BAG_DATA_KEY = "RustyBag.CustomData.Inventory.Data";
    private const string BAG_AUTO_KEY = "RustyBag.CustomData.AutoOpen";
    private const string BAG_HIDE_KEY = "RustyBag.CustomData.Hidden";
    private static readonly HashSet<string> lanternNames = ["$item_lantern", "$item_lanternDN"];
    public static void RegisterLantern(string name) => lanternNames.Add(name);
    
    public BagInventory inventory = new("Bag", null, null, 8, 4);
    public bool isLoaded;
    private readonly float baseWeight;
    public bool isOpen;

    public bool hidden;
    public bool autoOpen;

    protected BagEquipment? m_bagEquipment;
    
    public ItemDrop.ItemData? lantern;
    public ItemDrop.ItemData? pickaxe;
    public ItemDrop.ItemData? fishingRod;
    public ItemDrop.ItemData? cultivator;
    public ItemDrop.ItemData? melee;
    public ItemDrop.ItemData? hammer;
    public ItemDrop.ItemData? hoe;
    public ItemDrop.ItemData? atgeir;
    public ItemDrop.ItemData? ore;
    public ItemDrop.ItemData? scythe;
    public ItemDrop.ItemData? harpoon;
    
    //todo: figure out why inventory might not save and duplicate items
    public Bag(ItemDrop.ItemData item)
    {
        m_shared = item.m_shared;
        m_shared.m_itemType = RustyBagsPlugin.isEpicLootLoaded ? ItemType.Trinket : ItemType.Misc;
        m_customData = item.m_customData;
        baseWeight = m_shared.m_weight;

        inventory.m_onChanged = OnChanged;
    }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;
        BagGui.m_currentBag = this;
    }
    public void Close()
    {
        if (!isOpen) return;
        SaveInventory();
        isOpen = false;
    }

    public void SetAuto(bool auto, bool save = true)
    {
        autoOpen = auto;
        if (save) m_customData[BAG_AUTO_KEY] = autoOpen.ToString();
    }

    public void SetVisible(bool visible)
    {
        hidden = !visible;
        m_customData[BAG_HIDE_KEY] = hidden.ToString();
        if (this is Quiver)
        {
            m_bagEquipment?.SetQuiverItem(m_dropPrefab.name, hidden);
        }
        else
        {
            m_bagEquipment?.SetBagItem(m_dropPrefab.name, hidden);
        }
    }
    
    public void OnEquip(BagEquipment equipment)
    {
        BagGui.m_currentBag = this;
        m_bagEquipment = equipment;
        m_equipped = true;
        Load();
        inventory.m_onChanged = OnChanged; // need to re-bind delegate to hold reference to new m_bagEquipment
    }

    public void OnUnequip()
    {
        m_equipped = false;
        UpdateWeight();
        SaveInventory();
        if (BagGui.m_currentBag != this) return;
        BagGui.m_currentBag = null;
    }

    private void OnChanged()
    {
        SaveInventory();
        UpdateTeleportable();
        UpdateWeight();
        UpdateAttachments();
    }

    private void SaveInventory()
    {
        ZPackage pkg = new ZPackage();
        inventory.Save(pkg);
        m_customData[BAG_DATA_KEY] = pkg.GetBase64();
    }

    private void UpdateTeleportable() => m_shared.m_teleportable = ZoneSystem.instance && inventory.IsTeleportable(false);

    protected virtual void UpdateAttachments()
    {
        lantern = null;
        pickaxe = null;
        fishingRod = null;
        cultivator = null;
        melee = null;
        hammer = null;
        hoe = null;
        atgeir = null;
        ore = null;
        scythe = null;
        harpoon = null;

        List<ItemDrop.ItemData>? list = inventory.GetAllItemsInGridOrder();
        for (int index = 0; index < list.Count; ++index)
        {
            if (lantern != null && fishingRod != null && cultivator != null && hoe != null && hammer != null &&
                pickaxe != null && melee != null && atgeir != null && ore != null && scythe != null && harpoon != null) break;
            
            ItemDrop.ItemData? item = list[index];
            if (SE_OreBag.ores.Contains(item.m_shared.m_name))
            {
                ore ??= item;
                continue;
            }

            if (!item.IsEquipable()) continue;
            
            if (lanternNames.Contains(item.m_shared.m_name))
            {
                lantern ??= item;
            }
            else if (item.m_shared.m_name == "$item_fishingrod")
            {
                fishingRod ??= item;
            }
            else if (item.m_shared.m_name == "$item_cultivator")
            {
                cultivator ??= item;
            }
            else if (item.m_shared.m_name == "$item_spear_chitin")
            {
                harpoon ??= item;
            }
            else if (item.m_shared.m_name == "$item_hoe")
            {
                hoe ??= item;
            }
            else if (item.m_shared.m_name == "$item_hammer")
            {
                hammer ??= item;
            }
            else if (item.m_shared.m_name == "$item_scythe")
            {
                scythe ??= item;
            }
            else if (item.m_shared.m_skillType is Skills.SkillType.Pickaxes)
            {
                pickaxe ??= item;
            }
            else if (item.m_shared.m_itemType is ItemType.OneHandedWeapon)
            {
                melee ??= item;
            }
            else if (item.m_shared.m_skillType is Skills.SkillType.Polearms)
            {
                atgeir ??= item;
            }
        }

        if (m_bagEquipment == null) return;
        m_bagEquipment.SetLanternItem(lantern?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetPickaxeItem(pickaxe?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetFishingRodItem(fishingRod?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetCultivatorItem(cultivator?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetHammerItem(hammer?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetHoeItem(hoe?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetMeleeItem(melee?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetAtgeirItem(atgeir?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetOreItem(ore?.m_dropPrefab.name ?? "", ore?.m_stack ?? 0);
        m_bagEquipment.SetScytheItem(scythe?.m_dropPrefab.name ?? "");
        m_bagEquipment.SetHarpoonItem(harpoon?.m_dropPrefab.name ?? "");
        m_bagEquipment.UpdateEquipStatusEffect();
    }

    public void Load()
    {
        if (isLoaded) return;
        SetupInventory();
        if (m_customData.TryGetValue(BAG_DATA_KEY, out string data))
        {
            ZPackage pkg = new ZPackage(data);
            inventory.Load(pkg);
            UpdateTeleportable();
            UpdateWeight();
            UpdateAttachments();
        }
        inventory.m_onChanged = OnChanged;
        autoOpen = m_customData.TryGetValue(BAG_AUTO_KEY, out string auto) && bool.TryParse(auto, out bool autoResult) && autoResult;
        hidden = m_customData.TryGetValue(BAG_HIDE_KEY, out string hide) && bool.TryParse(hide, out bool hideResult) && hideResult;
        isLoaded = true;
    }

    protected virtual void SetupInventory()
    {
        BagSetup setup = GetSetup();
        BagSetup.Size size = setup.sizes.TryGetValue(m_quality, out var s) ? s : setup.sizes[4];
        inventory = new BagInventory("Bag", this, Player.m_localPlayer?.GetInventory().m_bkg, size.width, size.height);
    }
    
    public BagSetup GetSetup() => BagSetup.bags[m_shared.m_name];

    public void UpdateWeight()
    {
        m_shared.m_weight = baseWeight + GetInventoryWeight();
        m_bagEquipment?.m_player.GetInventory().UpdateTotalWeight();
    }

    public float GetInventoryWeight()
    {
        float total = inventory.GetTotalWeight();
        if (m_shared.m_equipStatusEffect is SE_Bag se && m_equipped)
        {
            SE_Bag effect = (SE_Bag)se.Clone();
            effect.SetLevel(m_quality, 0f);
            effect.ModifyInventoryWeight(inventory, ref total);
        }
        return total;
    }
}

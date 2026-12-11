using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using HarmonyLib;
using ItemManager;
using JetBrains.Annotations;
using Managers;
using UnityEngine;

namespace RustyBags;

public class BagSetup
{
    [Flags]
    public enum Restriction
    {
        None = 0, 
        NoMaterials = 1, 
        NoConsumables = 2, 
        NoTrophies = 4, 
        NoFishes = 8,
    }
    
    public static readonly Dictionary<string, BagSetup> bags = new();

    public readonly bool isQuiver;
    public readonly bool isOreBag;
    public readonly Dictionary<int, Size> sizes = new();
    public readonly SE_Bag statusEffect;
    public readonly string englishName;
    public readonly ConfigEntry<Restriction>? restrictConfig;

    public BagSetup(Item item, int width, int height, bool isQuiver = false, bool isOreBag = false, bool replaceShader = true)
    {
        string sharedName = $"${item.Name.Key}";
        englishName = item.Name.Localizations["English"];
        sizes[1] = new Size(width, height);
        this.isQuiver = isQuiver;
        this.isOreBag = isOreBag;
        statusEffect = isOreBag ? ScriptableObject.CreateInstance<SE_OreBag>() : ScriptableObject.CreateInstance<SE_Bag>();
        statusEffect.name = $"SE_Bag_{item.Prefab.name}";
        statusEffect.m_name = sharedName;
        ItemDrop? drop = item.Prefab.GetComponent<ItemDrop>();
        ItemDrop.ItemData? data = drop.m_itemData;
        statusEffect.m_icon = data.GetIcon();
        statusEffect.data = this;
        statusEffect.m_speedModifier = -0.05f;
        drop.m_itemData = new Bag(data);
        drop.m_itemData.m_dropPrefab = item.Prefab;
        drop.m_itemData.m_shared.m_equipStatusEffect = statusEffect;
        if (!isQuiver) restrictConfig = Configs.config(englishName, "Restrictions", Restriction.None, "Set restrictions");
        if(replaceShader) MaterialReplacer.RegisterGameObjectForShaderSwap(item.Prefab, MaterialReplacer.ShaderType.CustomCreature);
        bags[sharedName] = this;
    }

    public BagSetup(ItemDrop item, bool isQuiver = false, bool isOreBag = false)
    {
        string sharedName = item.m_itemData.m_shared.m_name;
        englishName = new Regex(@"[=\n\t\\""\'\[\]]*").Replace(Item.english.Localize(sharedName), "").Trim();
        englishName = new Regex(@"[=\n\t\\""\'\[\]]*").Replace(Item.english.Localize(sharedName), "").Trim();
        this.isQuiver = isQuiver;
        this.isOreBag = isOreBag;
        statusEffect = isOreBag ? ScriptableObject.CreateInstance<SE_OreBag>() : ScriptableObject.CreateInstance<SE_Bag>();
        statusEffect.name = $"SE_Bag_{item.name}";
        statusEffect.m_name = sharedName;
        ItemDrop.ItemData data = item.m_itemData;
        statusEffect.m_icon = data.GetIcon();
        statusEffect.data = this;
        statusEffect.m_speedModifier = -0.05f;
        item.m_itemData = new Bag(data);
        item.m_itemData.m_dropPrefab = item.gameObject;
        item.m_itemData.m_shared.m_equipStatusEffect = statusEffect;
        if (!isQuiver) restrictConfig = Configs.config(englishName, "Restrictions", Restriction.None, "Set restrictions");
        bags[sharedName] = this;
    }

    public void AddSizePerQuality(int width, int height, int quality)
    {
        sizes[quality] = new Size(width, height);
    }

    public void SetupConfigs()
    {
        foreach (KeyValuePair<int, Size> size in sizes)
        {
            ConfigEntry<string> config = Configs.config(englishName, $"Inventory Size Qlty.{size.Key}",
                string.Join("x", size.Value.width, size.Value.height), new ConfigDescription(
                    $"Setup inventory size for quality {size.Key}, width x height", null, new Configs.ConfigurationManagerAttributes()
                    {
                        CustomDrawer = Size.Draw
                    }));
            config.SettingChanged += (_, _) => OnConfigChange();
            OnConfigChange();
            
            void OnConfigChange()
            {
                string[] values = config.Value.Split('x');
                if (values.Length != 2) return;
                if (!int.TryParse(values[0], out int width) || !int.TryParse(values[1], out int height)) return;
                sizes[size.Key].width = width;
                sizes[size.Key].height = height;
            }
        }
        statusEffect.SetupConfigs();
    }

    public class Size(int width, int height)
    {
        public int width = width;
        public int height = height;

        public static void Draw(ConfigEntryBase cfg)
        {
            bool locked = cfg.Description.Tags
                .Select(a =>
                    a.GetType().Name == "ConfigurationManagerAttributes"
                        ? (bool?)a.GetType().GetField("ReadOnly")?.GetValue(a)
                        : null).FirstOrDefault(v => v != null) ?? false;
            
            var values = ((string)cfg.BoxedValue).Split('x');
            if (values.Length != 2) return;
            
            string widthCfg = values[0].Trim();
            string heightCfg = values[1].Trim();
            
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            string width = GUILayout.TextField(widthCfg, new GUIStyle(GUI.skin.textField));
            string height = GUILayout.TextField(heightCfg, new GUIStyle(GUI.skin.textField));
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            
            if (!locked && (width != widthCfg || height != heightCfg))
            {
                cfg.BoxedValue = string.Join("x", width, height);
            }
        }
    }
    
    [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Awake))]
    private static class ItemDrop_Awake_Patch 
    {
        [UsedImplicitly]
        private static void Prefix(ItemDrop __instance)
        {
            if (!__instance.m_itemData.IsBag(out BagSetup setup)) return;
            __instance.m_itemData = setup.isQuiver ? new Quiver(__instance.m_itemData) : new Bag(__instance.m_itemData);
        }
    }
}
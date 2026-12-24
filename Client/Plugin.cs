using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.HandBook;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace ModsTab;

[BepInPlugin("com.ramen.modstab", "Mods Tab", "1.0.0")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    public static ManualLogSource LogSource;

    public override void Load()
    {
        LogSource = Log;
        try
        {
            new WeaponTreePatch().Enable();
            Log.LogInfo("Mods Tab loaded");
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to enable: {ex}");
        }
    }
}

/// <summary>
/// The weapon list for presets only takes guns from the game's own weapon categories. Put modded guns back there while
/// the game builds that list.
/// </summary>
public class WeaponTreePatch : ModulePatch
{
    private static readonly List<(HandbookData Item, string Category)> Moved = [];

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(Handbook), nameof(Handbook.CreateWeaponTree));
    }

    [PatchPrefix]
    public static void Prefix(Handbook __instance)
    {
        try
        {
            Restore();
            if (__instance.Items == null || __instance.Categories == null)
            {
                return;
            }

            Dictionary<string, string> originals = [];
            foreach (HandbookData category in __instance.Categories)
            {
                string id = category?.Id;
                if (id != null && !id.StartsWith(CategoryIds.Prefix))
                {
                    originals[CategoryIds.Hash(id)] = id;
                }
            }

            foreach (HandbookData item in __instance.Items)
            {
                string category = item?.ParentId;
                if (CategoryIds.IsCategory(category) &&
                    originals.TryGetValue(CategoryIds.OriginalHash(category), out string original))
                {
                    Moved.Add((item, category));
                    item.ParentId = original;
                }
            }

            Plugin.LogSource.LogInfo($"Built the weapon list with {Moved.Count} modded items in their normal categories");
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError($"Modded guns may be missing from the weapon preset list: {ex}");
        }
    }

    [PatchFinalizer]
    public static void Finalizer()
    {
        Restore();
    }

    private static void Restore()
    {
        foreach ((HandbookData item, string category) in Moved)
        {
            item.ParentId = category;
        }

        Moved.Clear();
    }
}

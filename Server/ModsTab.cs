using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Ragfair;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace ModsTab;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.ramen.modstab";
    public string Name { get; init; } = "Mods Tab";
    public string Author { get; init; } = "ramen";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("1.0.1");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "GPL-3.0";
}

public class ModsTabConfig
{
    public string TabName { get; set; } = "Mods";
    public Dictionary<string, string> ModNames { get; set; } = [];
}

// Item mods load long before this, and the handbook, traders and flea market after it
[Injectable(TypePriority = OnLoadOrder.HandbookCallbacks - 1)]
public class ModsTab(ISptLogger<ModsTab> logger, TemplateTable templates, LocaleTable locales,
    IReadOnlyList<SptMod> loadedMods, ModItemCacheService itemCache, ModHelper modHelper) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Create();
        }
        catch (Exception ex)
        {
            logger.Error($"[Mods Tab] Couldn't create the tab: {ex}");
        }

        return Task.CompletedTask;
    }

    private void Create()
    {
        string folder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        ModsTabConfig config = ReadConfig(Path.Combine(folder, "config.json"));

        // <server>/user/mods/<this mod>
        string server = Path.GetFullPath(Path.Combine(folder, "..", "..", ".."));
        HashSet<string> gameItems = TabBuilder.ReadItemIds(
            Path.Combine(server, "SPT_Data", "database", "templates", "handbook.json"));
        HashSet<string> addedItems = templates.Handbook.Items.Select(i => i.Id.ToString()).Where(id => !gameItems.Contains(id)).ToHashSet();

        List<(ItemMod, HashSet<string>)> mods = [];
        foreach (SptMod mod in loadedMods)
        {
            string guid = mod.ModMetadata.ModGuid;
            HashSet<string> items = TabBuilder.FindItems(Path.GetFullPath(mod.Directory, server), addedItems);
            // Mods that add items from code instead of json files
            items.UnionWith(itemCache.GetCachedItemIdsFromMod(guid).Select(id => id.ToString()).Where(addedItems.Contains));
            if (items.Count > 0)
            {
                mods.Add((new ItemMod(guid, config.ModNames.GetValueOrDefault(guid, mod.ModMetadata.Name), mod.Directory), items));
            }
        }

        Dictionary<string, string> english = locales.Global.TryGetValue("en", out var en) && en.Value is { } text ? text : [];
        TabResult result = TabBuilder.Build(templates.Handbook, mods, config.TabName, english, GetGun);
        if (result.Counts.Count == 0)
        {
            logger.Info("[Mods Tab] No installed mod adds items");
            return;
        }

        foreach (var locale in locales.Global.Values)
        {
            locale.AddTransformer(data =>
            {
                if (data == null)
                {
                    return data!;
                }

                foreach ((string id, string name) in result.Names)
                {
                    data[id] = name;
                }

                foreach ((string id, string original) in result.CopiedNames)
                {
                    data[id] = data.GetValueOrDefault(original) ?? english.GetValueOrDefault(original, original);
                }

                return data;
            });
        }

        CategorySearchPatch.Items = result.Items;
        new CategorySearchPatch().Enable();

        int unknown = addedItems.Count - result.Counts.Values.Sum();
        logger.Info($"[Mods Tab] {string.Join(", ", result.Counts.Select(c => $"{c.Key}: {c.Value} items"))}" +
            (unknown > 0 ? $". {unknown} modded items stay in their normal category, their mod is unknown" : ""));
    }

    /// <returns>Null if the item isn't a gun.</returns>
    private GunInfo? GetGun(string id)
    {
        var gun = templates.Items.GetValueOrDefault(new MongoId(id))?.Properties;
        return gun?.WeapFireType is { Count: > 0 } ? new GunInfo(gun.AmmoCaliber, gun.BoltAction ?? false) : null;
    }

    private ModsTabConfig ReadConfig(string file)
    {
        try
        {
            return JsonSerializer.Deserialize<ModsTabConfig>(File.ReadAllText(file),
                new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) ?? new();
        }
        catch (Exception ex)
        {
            logger.Warning($"[Mods Tab] Using default names, config.json couldn't be read: {ex.Message}");
            return new();
        }
    }
}

/// <summary>
/// The server only looks one level below a category, which leaves the tab itself empty. Moved items also keep counting
/// for the category they came from: a linked search only returns weapon parts, and would leave modded parts out.
/// </summary>
public class CategorySearchPatch : AbstractPatch
{
    public static Dictionary<MongoId, HashSet<MongoId>> Items = [];

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(RagfairHelper), "GetCategoryList");
    }

    [PatchPostfix]
    public static void Postfix(MongoId handbookId, ref List<MongoId> __result)
    {
        if (Items.TryGetValue(handbookId, out HashSet<MongoId>? moved))
        {
            // A new list, because the original can belong to the server's cache
            __result = __result.Concat(moved).Distinct().ToList();
        }
    }
}

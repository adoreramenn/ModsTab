using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using Path = System.IO.Path;

namespace ModsTab;

public record ItemMod(string Guid, string Name, string Folder);

public record GunInfo(string? Caliber, bool BoltAction);

public record TabResult(
    Dictionary<string, string> Names,          // new category -> fixed name
    Dictionary<string, string> CopiedNames,    // new category -> game category to take the translated name from
    Dictionary<MongoId, HashSet<MongoId>> Items, // category (new or original) -> moved items in it, at any depth
    Dictionary<string, int> Counts);

public static class TabBuilder
{
    private const string Weapons = "5b5f78dc86f77409407a7f8e";
    private const string WeaponParts = "5b5f71a686f77447ed5636ab";
    private const string Shotguns = "5b5f794b86f77409407a7f92";
    private const string MarksmanRifles = "5b5f791486f774093f2ed3be";
    private const string BoltActionRifles = "5b5f798886f77447ed5636b5";
    private const string WeaponsIcon = "/files/handbook/icon_weapons.png";

    private static readonly JsonDocumentOptions Lenient = new()
        { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static HashSet<string> ReadItemIds(string handbookFile)
    {
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(handbookFile), Lenient);
        return json.RootElement.GetProperty("Items").EnumerateArray().Select(i => i.GetProperty("Id").GetString()!).ToHashSet();
    }

    /// <summary>Items a mod defines in its own json files, limited to the ones that aren't part of the game.</summary>
    public static HashSet<string> FindItems(string modFolder, HashSet<string> addedIds)
    {
        HashSet<string> found = [];
        foreach (string file in Directory.EnumerateFiles(modFolder, "*.json*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension is not (".json" or ".jsonc") || Path.GetFileName(file) == "bundles.json")
            {
                continue;
            }

            try
            {
                using JsonDocument json = JsonDocument.Parse(File.ReadAllText(file), Lenient);
                if (json.RootElement.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (JsonProperty entry in json.RootElement.EnumerateObject())
                {
                    if (addedIds.Contains(entry.Name) && entry.Value.ValueKind == JsonValueKind.Object &&
                        entry.Value.EnumerateObject().Any(p =>
                            p.Name.Equals("itemTplToClone", StringComparison.OrdinalIgnoreCase) ||
                            p.Name.Equals("handbookParentId", StringComparison.OrdinalIgnoreCase)))
                    {
                        found.Add(entry.Name);
                    }
                }
            }
            catch (JsonException)
            {
                // Not every file in a mod folder has to be valid json, and the mod itself reports the ones it needs
            }
        }

        return found;
    }

    /// <summary>
    /// Anything that fires shotgun shells is a shotgun, and nothing else is. Mods don't always sort their guns like that.
    /// </summary>
    private static string SortGun(string id, string category, Func<string, GunInfo?> getGun)
    {
        if (getGun(id) is not { } gun)
        {
            return category;
        }

        bool shell = gun.Caliber is "Caliber12g" or "Caliber20g" or "Caliber23x75" or "Caliber410";
        if (shell)
        {
            return Shotguns;
        }

        return category != Shotguns ? category : gun.BoltAction ? BoltActionRifles : MarksmanRifles;
    }

    public static TabResult Build(HandbookBase handbook, List<(ItemMod Mod, HashSet<string> Items)> mods, string tabName,
        IReadOnlyDictionary<string, string> english, Func<string, GunInfo?> getGun)
    {
        var result = new TabResult([], [], [], []);
        Dictionary<string, HandbookCategory> categories = [];
        foreach (HandbookCategory category in handbook.Categories)
        {
            categories.TryAdd(category.Id.ToString(), category);
        }

        List<HandbookCategory> added = [];
        HashSet<string> taken = [];
        int modOrder = 0;
        foreach ((ItemMod mod, HashSet<string> ids) in mods.OrderBy(m => m.Mod.Name, StringComparer.OrdinalIgnoreCase))
        {
            List<HandbookItem> items = handbook.Items
                .Where(i => ids.Contains(i.Id.ToString()) && categories.ContainsKey(i.ParentId.ToString()) &&
                    taken.Add(i.Id.ToString()))
                .ToList();
            if (items.Count == 0)
            {
                continue;
            }

            string modId = CategoryIds.Mod(mod.Guid);
            added.Add(NewCategory(modId, CategoryIds.Root, WeaponsIcon, (++modOrder * 10).ToString(), 0));
            result.Names[modId] = mod.Name;
            result.Counts[mod.Name] = items.Count;

            int order = 0;
            var groups = items.GroupBy(i => SortGun(i.Id.ToString(), i.ParentId.ToString(), getGun))
                .Select(g => (Original: categories[g.Key], Items: g.ToList(), Chain: Chain(categories[g.Key], categories)))
                .OrderBy(g => g.Chain[^1].Id.ToString() switch { Weapons => 0, WeaponParts => 1, _ => 2 })
                .ThenBy(g => int.TryParse(g.Original.Order, out int o) ? o : int.MaxValue)
                .ThenBy(g => english.GetValueOrDefault(g.Original.Id.ToString(), ""), StringComparer.OrdinalIgnoreCase);
            foreach (var group in groups)
            {
                string original = group.Original.Id.ToString();
                string id = CategoryIds.Category(mod.Guid, original);
                string icon = group.Chain.Select(c => c.Icon).FirstOrDefault(i => i != null && i.EndsWith(".png")) ?? WeaponsIcon;
                // Keep the flea level that the items had
                int level = group.Chain.Max(c => c.RagfairLevelToTrade ?? 0);
                added.Add(NewCategory(id, modId, icon, (++order * 10).ToString(), level));
                result.CopiedNames[id] = original;

                foreach (HandbookItem item in group.Items)
                {
                    item.ParentId = new MongoId(id);
                    foreach (string category in group.Chain.Select(c => c.Id.ToString()).Concat([id, modId, CategoryIds.Root]))
                    {
                        var key = new MongoId(category);
                        if (!result.Items.TryGetValue(key, out HashSet<MongoId>? list))
                        {
                            result.Items[key] = list = [];
                        }

                        list.Add(item.Id);
                    }
                }
            }
        }

        if (added.Count > 0)
        {
            handbook.Categories.Add(NewCategory(CategoryIds.Root, null, categories.GetValueOrDefault(WeaponParts)?.Icon ?? WeaponsIcon, "190", 0));
            handbook.Categories.AddRange(added);
            result.Names[CategoryIds.Root] = tabName;
        }

        return result;
    }

    private static HandbookCategory NewCategory(string id, string? parent, string icon, string order, int level) => new()
    {
        Id = new MongoId(id),
        ParentId = parent == null ? (MongoId?)null : new MongoId(parent),
        Icon = icon,
        Color = "",
        Order = order,
        RagfairLevelToTrade = level
    };

    /// <summary>The category and everything above it.</summary>
    private static List<HandbookCategory> Chain(HandbookCategory category, Dictionary<string, HandbookCategory> categories)
    {
        List<HandbookCategory> chain = [];
        for (HandbookCategory? c = category; c != null && !chain.Contains(c);
             c = c.ParentId is { } p ? categories.GetValueOrDefault(p.ToString()) : null)
        {
            chain.Add(c);
        }

        return chain;
    }
}

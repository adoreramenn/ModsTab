namespace ModsTab;

/// <summary>
/// Category ids: 8 hex digits marking them as ours, 8 for the mod, 8 for the game category they were copied from.
/// That lets the client find the original category again without asking the server.
/// </summary>
public static class CategoryIds
{
    public const string Prefix = "30d5ca7e";
    private const string None = "00000000";

    public static readonly string Root = Prefix + None + None;

    public static string Mod(string guid) => Prefix + Hash(guid) + None;
    public static string Category(string guid, string original) => Prefix + Hash(guid) + Hash(original);

    public static bool IsCategory(string id) => id != null && id.Length == 24 && id.StartsWith(Prefix) && !id.EndsWith(None);
    public static string OriginalHash(string id) => id.Substring(16);

    public static string Hash(string text)
    {
        uint hash = 2166136261;
        foreach (char c in text)
        {
            hash = unchecked((hash ^ c) * 16777619);
        }

        return hash.ToString("x8");
    }
}

namespace NuggetDl.Core.Sources;

public sealed class AssetCatalog
{
    private readonly Dictionary<string, string> _bundleByAsset = new(StringComparer.Ordinal);

    public AssetCatalog(IEnumerable<KeyValuePair<string, string>> entries)
    {
        foreach (var (asset, bundle) in entries)
        {
            _bundleByAsset.TryAdd(Normalize(asset), bundle);
        }
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "nugget-dl", "asset-index.tsv");

    public int Count => _bundleByAsset.Count;

    public string? BundleFor(string assetPath) => _bundleByAsset.GetValueOrDefault(Normalize(assetPath));

    public static string Normalize(string assetPath) => assetPath.Trim().Replace('\\', '/').ToLowerInvariant();

    public static AssetCatalog Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AssetCatalog([]);
        }

        return new AssetCatalog(File.ReadLines(path)
            .Select(line => line.Split('\t'))
            .Where(parts => parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0)
            .Select(parts => KeyValuePair.Create(parts[0], parts[1])));
    }

    public static void Save(string path, IEnumerable<KeyValuePair<string, string>> entries)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllLines(path, entries
            .Select(entry => KeyValuePair.Create(Normalize(entry.Key), entry.Value))
            .DistinctBy(entry => entry.Key, StringComparer.Ordinal)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => $"{entry.Key}\t{entry.Value}"));
    }
}

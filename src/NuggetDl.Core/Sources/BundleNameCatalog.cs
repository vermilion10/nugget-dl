namespace NuggetDl.Core.Sources;

public sealed class BundleNameCatalog
{
    private readonly Dictionary<string, string> _nameByBlob = new(StringComparer.Ordinal);

    public BundleNameCatalog(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            _nameByBlob.TryAdd(BlobNames.ForBundle(name), name);
        }
    }

    public static BundleNameCatalog Shared { get; private set; } = new([]);

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "nugget-dl", "bundle-names.txt");

    public int Count => _nameByBlob.Count;

    public IEnumerable<string> Names => _nameByBlob.Values;

    public string? NameForBlob(string blob) => _nameByBlob.GetValueOrDefault(blob);

    public static BundleNameCatalog Load(string path)
    {
        if (!File.Exists(path))
        {
            return new BundleNameCatalog([]);
        }

        return new BundleNameCatalog(File.ReadLines(path)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0));
    }

    public static void UseShared(BundleNameCatalog catalog) => Shared = catalog;

    public static void Save(string path, IEnumerable<string> names)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllLines(path, names.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal));
    }
}

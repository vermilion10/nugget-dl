using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace NuggetDl.Core.Sources;

public static partial class BlobNames
{
    [GeneratedRegex("^[0-9a-f]{16}\\.[A-Za-z0-9]+$")]
    private static partial Regex BlobPattern();

    public static string ForBundle(string bundle)
    {
        var extension = Path.GetExtension(bundle);
        var blobExtension = string.Equals(extension, ".ab", StringComparison.OrdinalIgnoreCase) ? ".uab" : extension;
        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(bundle))).ToLowerInvariant();
        return hash[..16] + blobExtension;
    }

    public static bool IsBlobName(string name) => BlobPattern().IsMatch(name);
}

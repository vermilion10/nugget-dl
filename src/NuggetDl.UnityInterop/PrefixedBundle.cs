namespace NuggetDl.UnityInterop;

public static class PrefixedBundle
{
    private static readonly byte[] UnityFsSignature = "UnityFS\0"u8.ToArray();
    private const int MaxHeaderLength = 256;

    public static byte[] Unwrap(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(UnityFsSignature))
        {
            return bytes;
        }

        var searchLength = Math.Min(bytes.Length, MaxHeaderLength);
        var offset = bytes.AsSpan(0, searchLength).IndexOf(UnityFsSignature);
        return offset > 0 ? bytes[offset..] : bytes;
    }
}

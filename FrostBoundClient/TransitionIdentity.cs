using System;
using System.Security.Cryptography;
using System.Text;

namespace FrostBoundClient;

internal static class TransitionIdentity
{
    internal static string NetworkScene(string local, string target, string entrance)
    {
        if (string.IsNullOrEmpty(target) || string.IsNullOrEmpty(entrance) ||
            !local.StartsWith(target + "_", StringComparison.OrdinalIgnoreCase) ||
            local.Length <= target.Length + 1)
            return local;
        return local.Substring(0, target.Length) + "_" + entrance;
    }

    // Use the shared world and the physical entrance, never the local save filename.
    internal static string Create(int worldSeed, string scene, float x, float y, float z)
    {
        static int Decimeters(float value) => (int)MathF.Round(value * 10f);
        string key = FormattableString.Invariant(
            $"{worldSeed}|{Decimeters(x)}|{Decimeters(y)}|{Decimeters(z)}|{scene}");
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return new Guid(hash.AsSpan(0, 16)).ToString("D");
    }
}

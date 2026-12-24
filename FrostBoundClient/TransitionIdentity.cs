using System;
using System.Security.Cryptography;
using System.Text;

namespace FrostBoundClient;

internal sealed class SceneTransition
{
    // PlayerMoved ignores positions until the server processes ClientRevived.
    internal static void ConfirmSpawn<T>(T position, Action<int> revive, Action<T> move)
    {
        revive(-2);
        move(position);
    }

    string target = "", entrance = "";
    bool direct;

    internal void Door(string scene, string guid)
    {
        target = scene;
        entrance = guid;
        direct = false;
    }

    internal string PrepareMap(string scene)
    {
        target = TransitionIdentity.LoadTarget(scene, out entrance);
        direct = true;
        return target;
    }

    internal string Arrive(string local)
    {
        string result = direct ? TransitionIdentity.MapArrival(local, target, entrance)
            : TransitionIdentity.NetworkScene(local, target, entrance);
        target = entrance = "";
        direct = false;
        return result;
    }
}

internal static class TransitionIdentity
{
    internal static string LoadTarget(string scene, out string entrance)
    {
        int split = scene.LastIndexOf('_');
        if (split > 0 && Guid.TryParseExact(scene.Substring(split + 1), "D", out _))
        {
            entrance = scene.Substring(split + 1);
            return scene.Substring(0, split);
        }
        entrance = "";
        return scene;
    }

    internal static string MapArrival(string local, string target, string entrance) =>
        local.Equals(target, StringComparison.OrdinalIgnoreCase) && entrance.Length > 0
            ? target + "_" + entrance : NetworkScene(local, target, entrance);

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

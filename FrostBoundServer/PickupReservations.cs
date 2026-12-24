namespace FrostBoundServer;

// Only the server update thread touches these. Until a successful reply,
// the save file and the in-memory scene keep the original item.
internal sealed class PickupReservations
{
    private readonly Dictionary<string, (int Peer, string Scene, string Gear)> pending = new();

    internal string? Reserve(int peer, string scene, string gear)
    {
        if (string.IsNullOrEmpty(gear) || pending.Values.Any(p => p.Scene == scene && p.Gear == gear))
            return null;
        var token = Guid.NewGuid().ToString("N");
        pending.Add(token, (peer, scene, gear));
        return token;
    }

    internal bool Complete(int peer, string scene, string token, out string gear)
    {
        gear = "";
        if (!pending.TryGetValue(token, out var p) || p.Peer != peer || p.Scene != scene)
            return false;
        pending.Remove(token);
        gear = p.Gear;
        return true;
    }

    internal void Cancel(int peer)
    {
        foreach (var key in pending.Where(x => x.Value.Peer == peer).Select(x => x.Key).ToArray())
            pending.Remove(key);
    }
}

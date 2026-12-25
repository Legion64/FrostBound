using FrostBound;
using Lobby = FrostBound.RoomTransport.Lobby;
using System.Collections.Concurrent;

// Only substitutes Steam calls. The actual bridge, room authentication, voice
// multiplexing, LiteNetLib and host logic run in this process.
internal sealed class SimulatedSteam : IRoomNetwork
{
    sealed class Pair
    {
        public volatile string Error = "";
        public readonly ConcurrentQueue<byte[]> ToHost = new(), ToGuest = new();
        public readonly Dictionary<bool,ulong> Ids = new();
    }
    static readonly ConcurrentDictionary<ulong,SimulatedSteam> Rooms = new();
    static int sequence;
    readonly ulong id = 0x0186000000000000UL | (uint)Interlocked.Increment(ref sequence);
    readonly ConcurrentQueue<(uint,Pair)> pending = new();
    readonly Dictionary<uint,Pair> links = new();
    volatile Lobby? row;
    SimulatedSteam? joined;
    public ulong LobbyId => (joined ?? this).id;
    public int Players => (joined ?? this).row?.Players ?? 0;
    public volatile bool Direct;

    public Lobby[] List(string? code) => Rooms.Values.Select(x => x.row!)
        .Where(x => code == null || x.Code == code).ToArray();
    public void Host(string code, string name, bool locked)
    {
        row = new Lobby(code,1,locked,name,id,id);
        Rooms[id] = this;
    }
    public void Occupancy(int players) => row = row! with { Players = players };
    public void Maintain() {}
    public void Cancel() {}
    public uint Join(Lobby lobby)
    {
        if (!Rooms.TryGetValue(lobby.Id,out var host) || host.row!.Code != lobby.Code || lobby.Owner != host.id)
            throw new IOException("Room not found");
        uint h = (uint)Interlocked.Increment(ref sequence);
        joined = host;
        var pair = new Pair();
        pair.Ids[true] = id;
        pair.Ids[false] = host.id;
        links[h] = pair;
        host.pending.Enqueue((h,pair));
        return h;
    }
    public uint Accept(HashSet<ulong> peers, out ulong remote)
    {
        remote = 0;
        if (!pending.TryDequeue(out var request)) return 0;
        (uint h, Pair pair) = request;
        links[h] = pair;
        remote = pair.Ids[true];
        return h;
    }
    public bool Ready(uint h, ulong remote)
    {
        var pair = links[h];
        if (Direct || remote != pair.Ids[row != null]) throw new IOException("Unverified route");
        if (pair.Error.Length != 0) throw new IOException(pair.Error);
        return true;
    }
    public void Send(uint h, ReadOnlySpan<byte> data, bool control)
    {
        var pair = links[h];
        (row != null ? pair.ToGuest : pair.ToHost).Enqueue(data.ToArray());
    }
    public int Read(uint h, Span<byte> buffer)
    {
        var pair = links[h];
        if (!(row != null ? pair.ToHost : pair.ToGuest).TryDequeue(out var data)) return 0;
        data.CopyTo(buffer);
        return data.Length;
    }
    public void Close(uint h, RoomClose reason)
    {
        var pair = links[h];
        if (pair.Error.Length == 0) pair.Error = reason.ToString();
        links.Remove(h);
    }
    public void CloseRoom() => Rooms.TryRemove(id,out _);
    public void Dispose() {}
}

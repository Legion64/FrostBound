using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using static FrostBound.SteamNative;
using Lobby = FrostBound.RoomTransport.Lobby;

namespace FrostBound;

// The game owns SteamAPI_Init, RunCallbacks and Shutdown. We only consume our
// own async call handles and install a callback on our own listen socket.
internal sealed unsafe class SteamRoom : IRoomNetwork
{
    const string Protocol = "frostbound-sdr-2";
    const int Port = 28765;
    const int Connected = 3;
    const int Relayed = 16, Unauthenticated = 1, Unencrypted = 2;
    static readonly ConcurrentQueue<uint> Pending = new();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void StatusCallback(uint* evt);
    static readonly StatusCallback Callback = evt => Pending.Enqueue(*evt);
    static bool bound;
    readonly nint mm, sockets, user, utils, network, client;
    int pipe, pipeUser;
    volatile bool cancelled;
    readonly ulong me;
    ulong lobby, owner;
    volatile int players;
    public ulong LobbyId => lobby;
    public int Players => players;
    uint listener;
    long refresh;
    long nextPingPublish;
    string publishedLocation = "";
    static bool pingUnavailable;
    static long nextDispatch;

    // Steamworks.NET uses manual dispatch. Pump only networking socket events
    // on the game thread, leaving the game's Steam API callback queue alone.
    internal static void DispatchHostEvents()
    {
        long now = Environment.TickCount64;
        if (now < nextDispatch) return;
        nextDispatch = now + 50;
        nint api = SteamNetworkingSockets();
        if (api != 0) RunSocketCallbacks(api);
    }

    static nint Resolve(string name, System.Reflection.Assembly assembly, DllImportSearchPath? path) =>
        name == "steam_api64" ? GetModuleHandle("steam_api64.dll") : 0;

    readonly ulong invitedLobby;

    internal SteamRoom(ulong invitedLobby = 0, bool listenOnly = false)
    {
        this.invitedLobby = invitedLobby;
        if (!bound)
        {
            nint dll = GetModuleHandle("steam_api64.dll");
            if (dll == 0 || !Environment.Is64BitProcess) throw new ArgumentException("Launch The Long Dark through Steam.");
            foreach (var method in typeof(SteamNative).GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                if (Attribute.GetCustomAttribute(method, typeof(DllImportAttribute)) is DllImportAttribute a &&
                    a.Value == "steam_api64" && !NativeLibrary.TryGetExport(dll, a.EntryPoint!, out _))
                    throw new ArgumentException("Steam API unavailable: " + method.Name);
            NativeLibrary.SetDllImportResolver(typeof(SteamNative).Assembly, Resolve);
            bound = true;
        }
        user = SteamUser_v021();
        var gameUtils = SteamUtils_v010();
        sockets = SteamNetworkingSockets();
        network = SteamNetworkingUtils();
        if (user == 0 || gameUtils == 0 || sockets == 0 || network == 0 ||
            GetAppID(gameUtils) != 305620 || BLoggedOn(user) == 0 || (me = GetSteamID(user)) == 0)
            throw new ArgumentException("Sign in to Steam and launch The Long Dark.");
        if (!listenOnly) InitRelayNetworkAccess(network);

        // Steamworks.NET consumes every completed call on the game's pipe,
        // including calls it did not issue. Keep lobby calls and results together
        // on a separate pipe. Networking sockets still use the game's session.
        client = SteamClient();
        try
        {
            if (client == 0 || (pipe = CreateSteamPipe(client)) == 0 ||
                (pipeUser = ConnectToGlobalUser(client,pipe)) == 0)
                throw new ArgumentException("Could not open the Steam lobby channel.");
            mm = GetMatchmaking(client,pipeUser,pipe,"SteamMatchMaking009");
            utils = GetUtils(client,pipe,"SteamUtils010");
            if (mm == 0 || utils == 0 || GetAppID(utils) != 305620)
                throw new ArgumentException("Steam lobby service unavailable.");
        }
        catch { Dispose(); throw; }
    }

    public void Cancel() => cancelled = true;

    // Steam URL joins can carry the same command outside the process arguments.
    internal static ulong LaunchInvite()
    {
        try
        {
            nint apps = Launch.Apps();
            if (apps == 0) return 0;
            const int size = 4096;
            byte* buffer = stackalloc byte[size];
            int count = Launch.GetCommandLine(apps, buffer, size);
            if (count <= 0 || count >= size) return 0;
            string command = Marshal.PtrToStringUTF8((nint)buffer, count)!.TrimEnd('\0');
            return SteamInvite.Parse(command.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        catch (EntryPointNotFoundException) { return 0; }
    }

    void WaitForRelay()
    {
        long until = Environment.TickCount64 + 15000;
        while (GetRelayNetworkStatus(network, 0) != 100)
        {
            if (cancelled || Environment.TickCount64 >= until)
                throw new IOException("Steam Relay unavailable. Check Steam and retry.");
            Thread.Sleep(50);
        }
    }

    // Steamworks Windows x64 call results (pack 8).
    void Wait(ulong call, int callback, int size, byte* data)
    {
        if (call == 0) throw new IOException("Steam did not start the lobby request.");
        long until = Environment.TickCount64 + 22000;
        byte failed;
        while (IsAPICallCompleted(utils, call, out failed) == 0)
        {
            if (cancelled || failed != 0 || Environment.TickCount64 >= until) throw new IOException("Steam lobby request timed out.");
            Thread.Sleep(12);
        }
        if (failed != 0 || GetAPICallResult(utils, call, data, size, callback, out failed) == 0 || failed != 0)
            throw new IOException($"Steam lobby request {callback} failed (reason {CallFailure(utils,call)}).");
    }

    string Data(ulong id, string key) => Marshal.PtrToStringUTF8(GetLobbyData(mm, id, key)) ?? "";
    void Publish(string key, string value)
    {
        if (SetLobbyData(mm, lobby, key, value) == 0) throw new IOException("Steam could not publish the lobby.");
    }

    void PublishPingLocation()
    {
        if (pingUnavailable || Environment.TickCount64 < nextPingPublish) return;
        nextPingPublish = Environment.TickCount64 + 5000;
        try
        {
            Ping.Location location;
            if (Ping.GetLocal(network, &location) < 0) return;
            byte* text = stackalloc byte[Ping.MaxLength];
            Ping.Format(network, &location, text, Ping.MaxLength);
            string value = Marshal.PtrToStringUTF8((nint)text) ?? "";
            if (value.Length == 0) return;
            if (value != publishedLocation && SetLobbyData(mm, lobby, "fb_ping", value) == 0) return;
            publishedLocation = value;
            nextPingPublish = Environment.TickCount64 + 60000;
        }
        catch (EntryPointNotFoundException) { pingUnavailable = true; }
    }

    internal static void EstimatePings(ReadOnlySpan<Lobby> servers)
    {
        if (pingUnavailable || servers.Length == 0) return;
        var api = SteamNetworkingUtils();
        if (api == 0) return;
        try
        {
            Ping.Location location;
            if (Ping.GetLocal(api, &location) < 0) return;
            foreach (var row in servers)
            {
                if (row.PingLocation.Length is 0 or >= Ping.MaxLength ||
                    Ping.Parse(api, row.PingLocation, &location) == 0) continue;
                row.EstimatedPingMs = Ping.Estimate(api, &location);
            }
        }
        catch (EntryPointNotFoundException) { pingUnavailable = true; }
    }

    Lobby? ReadLobby(ulong id, string? code)
    {
        string room = Data(id, "fb_code");
        if (id == 0 || Data(id, "fb_protocol") != Protocol || !RoomTransport.Valid(room) ||
            (code != null && room != code) || !ulong.TryParse(Data(id, "fb_owner"), out var host) ||
            host == 0 || host == me || !int.TryParse(Data(id, "fb_players"), out int players) ||
            players < 1 || players > RoomTransport.Capacity) return null;
        return new Lobby(room, players, Data(id,"fb_locked") != "0",
            RoomTransport.Title(Data(id,"fb_name")), id, host, Data(id,"fb_ping"));
    }

    Lobby[] ResolveInvite()
    {
        if (RequestLobbyData(mm, invitedLobby) == 0) return Array.Empty<Lobby>();
        long until = Environment.TickCount64 + 15000;
        byte* message = stackalloc byte[24];
        while (!cancelled && Environment.TickCount64 < until)
        {
            RunFrame(pipe);
            for (int i = 0; i < 256 && NextCallback(pipe, message) != 0; ++i)
            {
                try
                {
                    bool? updated = SteamInvite.LobbyUpdate(invitedLobby, *(int*)(message + 4),
                        *(nint*)(message + 8), *(int*)(message + 16));
                    if (updated == null) continue;
                    if (updated == false || ReadLobby(invitedLobby, null) is not Lobby row)
                        return Array.Empty<Lobby>();
                    return new[] { row };
                }
                finally { FreeCallback(pipe); }
            }
            Thread.Sleep(25);
        }
        throw new IOException("Steam lobby search timed out.");
    }

    public Lobby[] List(string? code)
    {
        if (invitedLobby != 0) return ResolveInvite();
        AddRequestLobbyListDistanceFilter(mm, 3); // worldwide
        AddRequestLobbyListStringFilter(mm, "fb_protocol", Protocol, 0);
        if (code != null) AddRequestLobbyListStringFilter(mm, "fb_code", code, 0);
        AddRequestLobbyListResultCountFilter(mm, 32);
        uint count = 0;
        Wait(RequestLobbyList(mm), 510, 4, (byte*)&count);
        var rows = new List<Lobby>();
        for (int i = 0; i < Math.Min(count, 32u); ++i)
        {
            var id = GetLobbyByIndex(mm, i);
            if (ReadLobby(id, code) is Lobby row) rows.Add(row);
        }
        return rows.ToArray();
    }

    // ICE disabled at creation, before any address negotiation on either end.
    static Option RelayOnly => new Option { Key = 104, Type = 1, Value = 0 };
    // TimeoutInitial (ms). Leave time for room authentication within the 40s handshake.
    static Option InitialTimeout => new Option { Key = 24, Type = 1, Value = 30000 };

    public void Host(string code, string name, bool locked)
    {
        WaitForRelay();
        Option* options = stackalloc Option[3];
        options[0] = RelayOnly;
        options[1] = new Option { Key = 201, Type = 5, Value = Marshal.GetFunctionPointerForDelegate(Callback).ToInt64() };
        options[2] = InitialTimeout;
        listener = CreateListenSocketP2P(sockets, Port, 3, options);
        if (listener == 0) throw new IOException("Steam Relay listener unavailable.");
        byte* result = stackalloc byte[16];
        Wait(CreateLobby(mm, 2, RoomTransport.Capacity), 513, 16, result);
        if (*(int*)result != 1 || (lobby = *(ulong*)(result + 8)) == 0)
            throw new IOException($"Steam could not create a lobby (result {*(int*)result}).");
        owner = me;
        Publish("fb_owner", me.ToString());
        Publish("fb_code", code);
        Publish("fb_locked", locked ? "1" : "0");
        Publish("fb_name", name.Length == 0 ? code : name);
        Publish("fb_players", "1");
        PublishPingLocation();
        Publish("fb_protocol", Protocol);
    }

    public uint Join(Lobby row)
    {
        WaitForRelay();
        byte* result = stackalloc byte[24];
        Wait(JoinLobby(mm, row.Id), 504, 24, result);
        if (*(uint*)(result + 16) != 1 || *(ulong*)result != row.Id)
            throw new IOException("Steam lobby closed or full.");
        lobby = row.Id;
        players = Math.Clamp(row.Players + 1, 2, RoomTransport.Capacity);
        owner = GetLobbyOwner(mm, lobby);
        if (owner == 0 || owner == me || owner != row.Owner || Data(lobby, "fb_protocol") != Protocol ||
            Data(lobby, "fb_code") != row.Code || Data(lobby, "fb_locked") != (row.Locked ? "1" : "0"))
            throw new IOException("Lobby changed. Refresh the list.");
        byte* identity = stackalloc byte[136];
        new Span<byte>(identity,136).Clear();
        SteamNetworkingIdentity_SetSteamID64(identity, owner);
        Option* options = stackalloc Option[2] { RelayOnly, InitialTimeout };
        uint link = ConnectP2P(sockets, identity, Port, 2, options);
        if (link == 0) throw new IOException("Steam Relay connection unavailable.");
        return link;
    }

    bool Member(ulong id)
    {
        for (int i = GetNumLobbyMembers(mm, lobby) - 1; i >= 0; i--)
            if (GetLobbyMemberByIndex(mm, lobby, i) == id) return true;
        return false;
    }

    // Only pump our own pipe. Game callbacks can bypass the managed Harmony
    // hook on IL2CPP, and must still be delivered to the game on its pipe.
    internal void PollInvites()
    {
        byte* message = stackalloc byte[24];
        RunFrame(pipe);
        for (int i = 0; i < 256 && NextCallback(pipe,message) != 0; ++i)
        {
            try { SteamInvite.Accepted.Observe((nint)message); }
            finally { FreeCallback(pipe); }
        }
        ReleaseCurrentThreadMemory();
    }

    public void Maintain()
    {
        long now = Environment.TickCount64;
        if (now < refresh) return;
        refresh = now + 1000;
        // Drain only unsolicited events on our pipe, after Wait has finished.
        PollInvites();
        if (BLoggedOn(user) == 0 || GetLobbyOwner(mm, lobby) != owner)
            throw new IOException("Steam lobby disconnected. Reopen the room.");
        if (listener != 0) PublishPingLocation();
        if (listener == 0 && int.TryParse(Data(lobby, "fb_players"), out int count) &&
            count >= 2 && count <= RoomTransport.Capacity)
            players = count;
    }

    public void Occupancy(int players) => Publish("fb_players", players.ToString());

    public uint Accept(HashSet<ulong> peers, out ulong remote)
    {
        remote = 0;
        Info info = default;
        while (Pending.TryDequeue(out uint h))
        {
            if (GetConnectionInfo(sockets,h,&info) == 0 || info.Listener != listener || info.State != 1) continue;
            remote = SteamNetworkingIdentity_GetSteamID64(info.Identity);
            if (remote != 0 && remote != me && peers.Count < RoomTransport.Capacity-1 &&
                !peers.Contains(remote) && Member(remote) && AcceptConnection(sockets,h) == 1) return h;
            Close(h,RoomClose.Normal);
        }
        return 0;
    }

    public bool Ready(uint h, ulong remote)
    {
        Info info = default;
        if (GetConnectionInfo(sockets,h,&info) == 0 || info.State is < 1 or > Connected)
            throw new IOException((RoomClose)info.Reason switch
            {
                RoomClose.Password => "Password incorrect.",
                RoomClose.Kick => "Kicked by the room owner.",
                RoomClose.Ban => "Banned from this room.",
                _ => $"Steam Relay disconnected ({info.Reason})."
            });
        if (info.State != Connected) return false;
        if (SteamNetworkingIdentity_GetSteamID64(info.Identity) != remote ||
            (info.Flags & (Relayed | Unauthenticated | Unencrypted)) != Relayed || info.RelayPop == 0)
            throw new IOException("Steam could not verify the relay route.");
        return true;
    }

    public void Send(uint h, ReadOnlySpan<byte> bytes, bool control)
    {
        fixed (byte* p = bytes)
        {
            // LiteNetLib already handles game delivery, ordering and retransmission.
            int result = SendMessageToConnection(sockets,h,p,(uint)bytes.Length,control ? 8 : 1,0);
            if (result != 1 && (control || result != 25)) throw new IOException($"Steam send failed ({result}).");
        }
    }

    public int Read(uint h, Span<byte> buffer)
    {
        nint msg = 0;
        int count = ReceiveMessagesOnConnection(sockets,h,&msg,1);
        if (count < 0) throw new IOException("Steam receive failed.");
        if (count == 0) return 0;
        try
        {
            int n = Marshal.ReadInt32(msg,8);
            if (n <= 0 || n > buffer.Length) throw new IOException("Invalid Steam packet.");
            new ReadOnlySpan<byte>((void*)Marshal.ReadIntPtr(msg),n).CopyTo(buffer);
            return n;
        }
        finally { SteamNetworkingMessage_t_Release(msg); }
    }

    public void Close(uint h, RoomClose reason) => CloseConnection(sockets,h,(int)reason,0,0);

    public void CloseRoom()
    {
        if (listener != 0) CloseListenSocket(sockets,listener);
        if (lobby != 0)
        {
            if (listener != 0) SetLobbyData(mm,lobby,"fb_protocol","closed");
            LeaveLobby(mm,lobby);
        }
        ReleaseCurrentThreadMemory();
    }

    // Pipe creation and destruction belong on the main thread, outside worker lifetime.
    public void Dispose()
    {
        if (pipeUser != 0) ReleaseUser(client,pipe,pipeUser);
        if (pipe != 0) ReleaseSteamPipe(client,pipe);
        pipeUser = pipe = 0;
    }
}

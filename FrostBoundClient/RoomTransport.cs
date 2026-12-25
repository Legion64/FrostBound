using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Lobby = FrostBound.RoomTransport.Lobby;

namespace FrostBound;

internal enum RoomClose { Normal = 1000, Password = 4001, Kick = 4002, Ban = 4003 }

internal interface IRoomNetwork : IDisposable
{
    ulong LobbyId { get; }
    int Players { get; }
    void Cancel();
    void CloseRoom();
    Lobby[] List(string? code);
    void Host(string code, string name, bool locked);
    uint Join(Lobby row);
    void Maintain();
    void Occupancy(int players);
    uint Accept(HashSet<ulong> peers, out ulong remote);
    bool Ready(uint h, ulong remote);
    int Read(uint h, Span<byte> buffer);
    void Send(uint h, ReadOnlySpan<byte> data, bool control);
    void Close(uint h, RoomClose reason);
}

// LiteNetLib stays on loopback. One socket per authenticated Steam peer keeps
// the host's player IDs separate. No public UDP socket or fallback exists.
internal sealed class RoomTransport : IDisposable
{
    internal const int Mtu = 1120, Capacity = 8;
    const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    const byte Challenge = 1, Proof = 2, Accepted = 3, Game = 4, Voice = 5;
    internal sealed record Lobby(string Code, int Players, bool Locked, string Name, ulong Id, ulong Owner,
        string PingLocation = "")
    {
        internal int EstimatedPingMs { get; set; } = -1;
    }
    internal volatile Lobby[]? Results;
    internal string? SessionKey { get; private set; }
    internal volatile int LocalPort, RelayCount, VoicePort;
    internal volatile bool Online;
    internal string Group { get; private set; } = "";
    internal ulong LobbyId { get; private set; }
    internal int Players => IsHost ? 1 + RelayCount : network.Players;
    internal volatile string Error = "";
    internal readonly string Code;
    internal bool IsHost { get; }
    readonly IRoomNetwork network;
    readonly Thread worker;
    readonly int gamePort;
    readonly Lobby? target;
    readonly string name;
    readonly byte[] key;
    readonly Dictionary<uint, Link> links = new();
    readonly HashSet<ulong> peers = new();
    readonly Dictionary<int, Link> guests = new();
    readonly HashSet<ulong> banned = new();

    // The game thread marks the authenticated tunnel. Only the relay worker closes it.
    internal bool RemoveGuest(int port, bool ban)
    {
        lock (guests)
        {
            if (!IsHost || !guests.TryGetValue(port, out var link) || link.CloseReason != RoomClose.Normal)
                return false;
            if (ban) banned.Add(link.Remote);
            link.CloseReason = ban ? RoomClose.Ban : RoomClose.Kick;
            return true;
        }
    }
    readonly byte[] buffer = new byte[1224];
    volatile int voiceTarget;
    volatile bool stop;

    internal static bool Valid(string code) => code.Length == 10 && code.All(c => Alphabet.Contains(c));
    internal static string Normalize(string code)
    {
        string result = code.Replace("-", "").Replace(" ", "").ToUpperInvariant();
        if (!Valid(result)) throw new ArgumentException("Check the 10-character room code.");
        return result;
    }

    internal static string Title(string? value) => new string((value ?? "").Where(c =>
        !char.IsControl(c) && !char.IsSurrogate(c) && c != '<' && c != '>' && c != '[' && c != ']')
        .Take(32).ToArray()).Trim();

    internal RoomTransport(IRoomNetwork network, int gamePort, Lobby? target = null, string password = "",
        string lobbyName = "", string? filter = null, int voicePort = 0, string? sessionKey = null)
    {
        this.network = network;
        this.gamePort = gamePort;
        this.target = target;
        voiceTarget = voicePort;
        name = Title(lobbyName);
        IsHost = gamePort != 0 && target == null;
        if (IsHost) SessionKey = sessionKey ?? throw new ArgumentNullException(nameof(sessionKey));
        Code = IsHost ? new string(RandomNumberGenerator.GetBytes(10).Select(b => Alphabet[b & 31]).ToArray())
            : target?.Code ?? filter ?? "";
        key = password.Length == 0 ? Array.Empty<byte>() : Rfc2898DeriveBytes.Pbkdf2(
            password, Encoding.UTF8.GetBytes("FrostBound-SDR/" + Code), 120000, HashAlgorithmName.SHA256, 32);
        worker = new Thread(Run) { IsBackground = true, Name = "FrostBound Steam Relay" };
        worker.Start();
    }

    internal int AttachVoice(int localPort)
    {
        if (IsHost || VoicePort == 0 || localPort <= 0) throw new InvalidOperationException("No relay voice link.");
        voiceTarget = localPort;
        return VoicePort;
    }

    static Socket Bind(int target)
    {
        var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            s.ReceiveBufferSize = 512 * 1024;
            s.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            if (target > 0) s.Connect(IPAddress.Loopback,target);
            s.Blocking = false;
            return s;
        }
        catch { s.Dispose(); throw; }
    }

    sealed class Link
    {
        internal readonly uint Handle;
        internal readonly ulong Remote;
        internal readonly long Deadline = Environment.TickCount64 + 40000;
        internal byte[]? Nonce;
        internal bool ProofSent;
        internal volatile RoomClose CloseReason = RoomClose.Normal;
        internal Socket? GameSocket, VoiceSocket;
        internal Link(uint h, ulong id) { Handle = h; Remote = id; }
    }

    void Run()
    {
        try
        {
            if (gamePort == 0)
            {
                Results = network.List(Code.Length == 0 ? null : Code);
                return;
            }
            if (IsHost)
            {
                network.Host(Code, name, key.Length != 0);
            }
            else
            {
                uint h = network.Join(target!);
                links.Add(h, new Link(h, target!.Owner));
            }
            // Opaque, shared grouping key. Never put the join code in Steam presence.
            LobbyId = network.LobbyId;
            Group = Convert.ToHexString(SHA256.HashData(BitConverter.GetBytes(LobbyId)))[..24];
            if (IsHost) Online = true;
            int published = 0;
            while (!stop)
            {
                network.Maintain();
                if (IsHost)
                {
                    uint h;
                    while ((h = network.Accept(peers,out var remote)) != 0)
                    {
                        bool blocked;
                        lock (guests) blocked = banned.Contains(remote);
                        if (blocked) { network.Close(h, RoomClose.Ban); continue; }
                        peers.Add(remote);
                        links.Add(h,new Link(h,remote));
                    }
                }
                foreach (var link in links.Values.ToArray())
                {
                    if (link.CloseReason != RoomClose.Normal) { Drop(link); continue; }
                    try { Tick(link); }
                    catch (Exception ex) when (ex is IOException or SocketException)
                    {
                        Drop(link);
                        if (!IsHost) throw;
                    }
                }
                if (IsHost && published != RelayCount)
                {
                    network.Occupancy(1 + RelayCount);
                    published = RelayCount;
                }
                Thread.Sleep(4);
            }
        }
        catch (Exception ex)
        {
            Error = ex is IOException ? ex.Message : "Steam Relay failed (" + ex.GetType().Name + ").";
        }
        finally
        {
            Online = false;
            foreach (var link in links.Values.ToArray()) Drop(link);
            network.CloseRoom();
            CryptographicOperations.ZeroMemory(key);
        }
    }

    void Drop(Link link)
    {
        if (IsHost && link.GameSocket != null)
            lock (guests) guests.Remove(((IPEndPoint)link.GameSocket.LocalEndPoint!).Port);
        network.Close(link.Handle, link.CloseReason);
        if (link.GameSocket != null) RelayCount--;
        link.GameSocket?.Dispose();
        link.VoiceSocket?.Dispose();
        peers.Remove(link.Remote);
        links.Remove(link.Handle);
        if (!IsHost) LocalPort = VoicePort = 0;
    }

    void Activate(Link link, bool voice)
    {
        if (voice) link.VoiceSocket = Bind(voiceTarget);
        link.GameSocket = Bind(gamePort);
        if (IsHost)
            lock (guests) guests.Add(((IPEndPoint)link.GameSocket.LocalEndPoint!).Port, link);
        RelayCount++;
        if (!IsHost)
        {
            if (voice) VoicePort = ((IPEndPoint)link.VoiceSocket!.LocalEndPoint!).Port;
            Online = true;
            LocalPort = ((IPEndPoint)link.GameSocket.LocalEndPoint!).Port;
        }
    }

    void Tick(Link link)
    {
        if (link.GameSocket == null && Environment.TickCount64 >= link.Deadline)
            throw new IOException("Steam Relay handshake timed out.");
        if (!network.Ready(link.Handle,link.Remote)) return;
        if (IsHost && link.Nonce == null)
        {
            link.Nonce = RandomNumberGenerator.GetBytes(33);
            link.Nonce[0] = Challenge;
            network.Send(link.Handle,link.Nonce,true);
        }
        if (link.VoiceSocket is { Connected: false } voice && voiceTarget > 0)
            voice.Connect(IPAddress.Loopback, voiceTarget);
        for (int i = 0; i < 128; i++)
        {
            int n = network.Read(link.Handle,buffer);
            if (n == 0) break;
            var packet = buffer.AsSpan(0,n);
            if (link.GameSocket == null)
            {
                // Unreliable game messages can overtake the reliable accept.
                if (packet[0] is not (Game or Voice)) Handshake(link,packet);
                continue;
            }
            Socket? dest = packet[0] switch { Game => link.GameSocket, Voice => link.VoiceSocket, _ => null };
            if (n > 1 && dest?.Connected == true)
            {
                try { dest.Send(packet[1..]); }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock) { }
            }
        }
        Pump(link,link.GameSocket,Game);
        Pump(link,link.VoiceSocket,Voice);
    }

    void Handshake(Link link, Span<byte> packet)
    {
        if (IsHost && packet.Length == 33 && packet[0] == Proof)
        {
            if (!CryptographicOperations.FixedTimeEquals(packet[1..], HMACSHA256.HashData(key,link.Nonce!)))
            {
                link.CloseReason = RoomClose.Password;
                throw new IOException("Password incorrect.");
            }
            Activate(link,voiceTarget != 0);
            // Deliver the per-room LiteNetLib key only after Steam admission and the password check.
            byte[] accepted = new byte[34];
            accepted[0] = Accepted;
            accepted[1] = (byte)(voiceTarget != 0 ? 1 : 0);
            Convert.FromHexString(SessionKey!).CopyTo(accepted, 2);
            network.Send(link.Handle,accepted,true);
        }
        else if (!IsHost && !link.ProofSent && packet.Length == 33 && packet[0] == Challenge)
        {
            byte[] proof = new byte[33];
            proof[0] = Proof;
            HMACSHA256.HashData(key,packet,proof.AsSpan(1));
            network.Send(link.Handle,proof,true);
            link.ProofSent = true;
        }
        else if (!IsHost && link.ProofSent && packet.Length == 34 && packet[0] == Accepted)
        {
            SessionKey = Convert.ToHexString(packet[2..]);
            Activate(link,packet[1] == 1);
        }
        else throw new IOException("Invalid Steam room handshake.");
    }

    void Pump(Link link, Socket? socket, byte channel)
    {
        if (socket?.Connected != true) return;
        buffer[0] = channel;
        for (int i = 0; i < 96 && socket.Available > 0; i++)
        {
            int n = socket.Receive(buffer.AsSpan(1));
            if (n > 0) network.Send(link.Handle, buffer.AsSpan(0,n+1), false);
        }
    }

    public void Dispose()
    {
        stop = true;
        network.Cancel();
        worker.Join();
        network.Dispose();
    }
}

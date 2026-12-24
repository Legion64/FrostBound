using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using MelonLoader;
using NativeLibrary = System.Runtime.InteropServices.NativeLibrary;
using UnityEngine;
using static RelayProbe.Steam;

[assembly: MelonInfo(typeof(RelayProbe.Probe), "FrostBound Relay Probe", "0.1.1", "FrostBound")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace RelayProbe;

public sealed unsafe class Probe : MelonMod
{
    const int Port = 28764;
    const int Connected = 3;
    const int Reliable = 8;
    static readonly ConcurrentQueue<uint> Changes = new();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void StatusCallback(uint* evt);
    static readonly StatusCallback Callback = Changed;
    static void Changed(uint* evt) => Changes.Enqueue(*evt); // first field only

    bool visible, bound;
    nint sockets, utils;
    ulong me, peer;
    uint listener, link;
    long deadline, next, sent;
    int count;
    string result = "Idle";
    bool Active => listener != 0 || link != 0;

    void Report(string text)
    {
        result = text;
        LoggerInstance.Msg(text);
    }

    static nint Resolve(string name, System.Reflection.Assembly assembly, DllImportSearchPath? path) =>
        name == "steam_api64" ? GetModuleHandle("steam_api64.dll") : 0;
    void Open()
    {
        nint dll = GetModuleHandle("steam_api64.dll");
        if (dll == 0 || !Environment.Is64BitProcess) { Report("Steam x64 not loaded"); return; }
        if (!bound)
        {
            foreach (var method in typeof(Steam).GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                if (Attribute.GetCustomAttribute(method, typeof(DllImportAttribute)) is DllImportAttribute a &&
                    a.Value == "steam_api64" && !NativeLibrary.TryGetExport(dll, a.EntryPoint!, out _))
                { Report("Missing Steam API: " + method.Name); return; }
            NativeLibrary.SetDllImportResolver(typeof(Probe).Assembly, Resolve);
            bound = true;
        }
        nint app = SteamUtils_v010(), user = SteamUser_v021();
        if (app == 0 || user == 0 || GetAppID(app) != 305620 || BLoggedOn(user) == 0)
        { Report("Open The Long Dark from Steam and sign in"); return; }
        sockets = SteamNetworkingSockets();
        utils = SteamNetworkingUtils();
        if (sockets == 0 || utils == 0) { Report("Networking unavailable"); return; }
        InitRelayNetworkAccess(utils);
        me = GetSteamID(user);
        Report("Waiting for partner ID on clipboard");
    }

    void StartTest(bool host, bool localCheck = false)
    {
        if (!localCheck && (!ulong.TryParse(GUIUtility.systemCopyBuffer.Trim(), out peer) || peer == me ||
            (peer >> 32) != 0x01100001 || (uint)peer == 0))
        { Report("Copy the other player's SteamID64 first"); return; }

        // Set ICE=disabled before signalling on BOTH ends. Never change Steam globals.
        Option* options = stackalloc Option[2];
        options[0] = new Option { Key = 104, Type = 1, Value = 0 };
        options[1] = new Option { Key = 201, Type = 5, Value = Marshal.GetFunctionPointerForDelegate(Callback).ToInt64() };
        count = 0;
        sent = next = 0;
        deadline = Environment.TickCount64 + (host ? 120000 : 45000);
        if (host)
            listener = CreateListenSocketP2P(sockets, Port, 2, options);
        else
        {
            byte* id = stackalloc byte[136];
            new Span<byte>(id, 136).Clear();
            SteamNetworkingIdentity_SetSteamID64(id, peer);
            link = ConnectP2P(sockets, id, Port, 2, options);
        }
        if (localCheck && listener != 0)
        {
            Stop("Local listener OK. No peer or route tested.");
            return;
        }
        Report(!Active ? "Steam rejected socket creation" : host ? "Listening for partner (120s)" : "Connecting (45s)");
    }

    void Stop(string reason)
    {
        if (link != 0) CloseConnection(sockets, link, 1000, 0, 0);
        if (listener != 0) CloseListenSocket(sockets, listener);
        link = listener = 0;
        if (reason.Length > 0) Report(reason);
    }

    void Tick()
    {
        long now = Environment.TickCount64;
        Info info = default;
        while (Changes.TryDequeue(out var incoming))
        {
            if (listener == 0 || incoming == link || GetConnectionInfo(sockets, incoming, &info) == 0 ||
                info.Listener != listener) continue;
            if (link != 0 || info.State != 1 || SteamNetworkingIdentity_GetSteamID64(info.Identity) != peer ||
                AcceptConnection(sockets, incoming) != 1)
            { CloseConnection(sockets, incoming, 1000, 0, 0); continue; }
            link = incoming;
            deadline = now + 45000;
            Report("Partner accepted, checking route");
        }
        if (!Active) return;
        if (now >= deadline) { Stop(count > 0 ? "" : "Timeout without a verified reply"); return; }
        if (link == 0) return;
        if (GetConnectionInfo(sockets, link, &info) == 0 || info.State is < 1 or > Connected)
        { Stop(count > 0 ? "" : $"Connection ended (Steam {info.Reason})"); return; }
        if (info.State != Connected) return;
        if (SteamNetworkingIdentity_GetSteamID64(info.Identity) != peer ||
            (info.Flags & 19) != 16 || info.RelayPop == 0)
        { Stop("Unverified SDR route or identity, stopped"); return; }

        // Both peers initiate probes, so each measures its own round trip.
        if (now >= next && count < 5 && sent == 0)
        {
            sent = now;
            if (!Send(1, sent)) return;
        }
        for (int i = 0; i < 8; ++i)
        {
            nint msg = 0;
            int read = ReceiveMessagesOnConnection(sockets, link, &msg, 1);
            if (read < 0) { Stop("Receive failed"); return; }
            if (read == 0) break;
            try
            {
                if (Marshal.ReadInt32(msg, 8) != 13) continue;
                nint data = Marshal.ReadIntPtr(msg);
                if (Marshal.ReadInt32(data) != 0x31524246) continue;
                byte kind = Marshal.ReadByte(data, 4);
                long stamp = Marshal.ReadInt64(data, 5);
                if (kind == 1 && !Send(2, stamp)) return;
                if (kind != 2 || sent == 0 || stamp != sent) continue;
                count++;
                Report($"PASS  SDR   {count}/5 replies   RTT {now-sent} ms   POP {info.RelayPop:X}");
                sent = 0;
                next = now + 700;
                if (count == 5) deadline = now + 5000;
            }
            finally { SteamNetworkingMessage_t_Release(msg); }
        }
    }

    bool Send(byte kind, long stamp)
    {
        byte* data = stackalloc byte[13];
        Marshal.WriteInt32((nint)data, 0x31524246);
        data[4] = kind;
        Marshal.WriteInt64((nint)data, 5, stamp);
        int code = SendMessageToConnection(sockets, link, data, 13, Reliable, 0);
        if (code == 1) return true;
        Stop($"Send failed ({code})");
        return false;
    }

    string network = "";
    long refresh;
    public override void OnUpdate()
    {
        try
        {
            if (Input.GetKeyDown(KeyCode.Home))
            {
                visible = !visible;
                if (!visible) { Stop(""); me = 0; network = ""; return; }
                Open();
            }
            if (!visible || me == 0) return;
            if (Environment.TickCount64 >= refresh)
            {
                refresh = Environment.TickCount64 + 1000;
                int status = GetRelayNetworkStatus(utils, 0);
                network = status == 100 ? "SDR ready" : $"SDR status {status}";
            }
            if (!Active && Input.GetKeyDown(KeyCode.F6)) StartTest(true, true);
            if (Input.GetKeyDown(KeyCode.F7)) { GUIUtility.systemCopyBuffer = me.ToString(); if (!Active) Report("Your ID copied"); }
            if (!Active && Input.GetKeyDown(KeyCode.F9)) StartTest(true);
            if (!Active && Input.GetKeyDown(KeyCode.F10)) StartTest(false);
            Tick();
        }
        catch (Exception ex) { me = 0; Stop("Probe error: " + ex.GetType().Name); }
    }

    public override void OnDeinitializeMelon() => Stop("");

    public override void OnGUI()
    {
        if (!visible) return;
        GUI.Box(new Rect(15, 15, 540, 110),
            $"FrostBound   /   Steam Relay Probe     {network}\nMy SteamID64   {me}    [F7] Copy\n" +
            "Copy partner ID, then [F9] Host or [F10] Join\n" + result + "\n[F6] Local check     [Home] Stop and close");
    }
}

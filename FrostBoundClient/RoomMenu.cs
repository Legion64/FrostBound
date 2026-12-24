using UnityEngine;
using FrostBoundServer;

namespace FrostBound;

internal static class RoomMenu
{
    const KeyCode PanelKey = KeyCode.Insert;
    static RoomTransport? room;
    internal static string SessionKey => room?.SessionKey ?? throw new InvalidOperationException("No active room.");
    internal static RoomTransport? ActiveRoom => room is { Online: true } ? room : null;
    static bool waiting, visible, errorShown;
    static long hide, begin;
    static RoomTransport? search;
    internal static RoomTransport.Lobby[] Lobbies = Array.Empty<RoomTransport.Lobby>();

    static string? requestedCode;
    internal static void Browse(string? code = null)
    {
        if (waiting || room != null || search != null) return;
        requestedCode = code;
        try { search = new RoomTransport(new SteamRoom(), 0, filter: code); }
        catch (Exception ex) { MenuHook.DoOKMessage("FrostBound", Explain(ex)); return; }
        begin = Environment.TickCount64;
        MenuHook.DoPleaseWait("FrostBound", "Finding lobbies...");
    }

    internal static void Close()
    {
        search?.Dispose();
        search = null;
        room?.Dispose();
        room = null;
        waiting = visible = errorShown = false;
    }

    internal static int VoiceEndpoint(int localPort) =>
        room?.IsHost == true ? ModMain.Server.m_VoiceServer.m_Instance.LocalPort :
        room?.AttachVoice(localPort) ?? throw new InvalidOperationException("No active room.");

    internal static void StopGuest()
    {
        if (room?.IsHost == false) Close();
    }

    static void Fail(string text)
    {
        StopGuest();
        ModMain.Client.m_Instance.Stop();
        ModMain.Client = new Client();
        MenuHook.RemovePleaseWait();
        MenuHook.DoOKMessage("FrostBound", text);
    }

    static string Explain(Exception ex)
    {
        if (ex is ArgumentException) return ex.Message;
        return "Could not open room (" + ex.GetType().Name + ").";
    }

    internal static bool Host(DataStr.ServerConfig config, string password)
    {
        try
        {
            Close();
            config.m_MaxPlayers = RoomTransport.Capacity;
            ModMain.Server = new Server(config);
            ModMain.Server.StartServer(0, maxPlayers: RoomTransport.Capacity, loopbackMtu: RoomTransport.Mtu);
            room = new RoomTransport(new SteamRoom(), ModMain.Server.m_Instance.LocalPort,
                password: password, lobbyName: config.m_ServerName, voicePort: config.m_VoicePort, sessionKey: ModMain.Server.SessionKey);
            ModMain.Server.RemoveRoomGuest = room.RemoveGuest;
            begin = Environment.TickCount64;
            hide = begin + 90000;
            waiting = true;
            MenuHook.DoPleaseWait("FrostBound", "Creating Steam lobby...");
            return true;
        }
        catch (Exception ex)
        {
            Close();
            ModMain.Server?.Dispose();
            ModMain.Server = null!;
            Fail(Explain(ex));
            return false;
        }
    }

    internal static void RejoinHost()
    {
        try
        {
            ModMain.Server.ExpectRoomOwner(ModMain.Client.BindRoomClient());
            ModMain.Client.ConnectRoom(ModMain.Server.m_Instance.LocalPort);
        }
        catch (Exception ex) { Fail(Explain(ex)); }
    }

    internal static void Join(RoomTransport.Lobby lobby, string password = "")
    {
        if (waiting || ModMain.Server?.m_IsReady == true) return;
        try
        {
            Close();
            int port = ModMain.Client.BindRoomClient();
            room = new RoomTransport(new SteamRoom(), port, lobby, password);
            begin = Environment.TickCount64;
            MenuHook.DoPleaseWait("FrostBound", "Connecting through Steam Relay...");
            waiting = true;
        }
        catch (Exception ex) { Fail(Explain(ex)); }
    }

    internal static void Update()
    {
        MenuHook.RestorePasswordInput();
        long now = Environment.TickCount64;
        if (search != null)
        {
            var results = search.Results;
            if (results == null && search.Error.Length == 0 && now - begin < 24000) return;
            var error = search.Error;
            search.Dispose();
            search = null;
            MenuHook.RemovePleaseWait();
            if (results == null) MenuHook.DoOKMessage("FrostBound", error.Length > 0 ? error : "Steam lobby search timed out.");
            else
            {
                Lobbies = results;
                if (requestedCode == null) MenuHook.ShowLobbyList();
                else
                {
                    var match = results.FirstOrDefault(row => row.Code == requestedCode);
                    if (match == null) MenuHook.DoOKMessage("FrostBound", "Room not found. Check the code.");
                    else MenuHook.JoinLobby(match);
                    return;
                }
            }
        }
        if (room == null) return;
        if (room.IsHost && room.Online) SteamRoom.DispatchHostEvents();
        if (waiting)
        {
            bool host = room.IsHost;
            if (room.Error.Length != 0 || now - begin > 80000)
            {
                string message = room.Error.Length != 0 ? room.Error : "Steam Relay timed out.";
                Close();
                if (host) { ModMain.Server?.Dispose(); ModMain.Server = null!; }
                Fail(message);
                return;
            }
            if (!room.Online || (!host && room.LocalPort == 0)) return;
            waiting = false;
            visible = true;
            hide = now + (host ? 90000 : 16000);
            if (host) RejoinHost();
            else
            {
                try { ModMain.Client.ConnectRoom(room.LocalPort); }
                catch (Exception ex) { Fail(Explain(ex)); }
            }
            return;
        }
        if (!errorShown && room.Error.Length != 0)
        {
            visible = errorShown = true;
            hide = now + 60000;
        }
        if (now >= hide) visible = false;
        if (Input.GetKeyDown(PanelKey))
        {
            visible = !visible;
            hide = now + 60000;
        }
    }

    internal static void Draw()
    {
        if (!visible || room == null) return;
        string title = room.IsHost ? (room.Online ? "Room code   " + room.Code.Insert(5,"-") : "FrostBound") : "FrostBound";
        string status = room.Error.Length > 0 ? room.Error :
            !room.Online ? "Connecting to Steam..." :
            room.RelayCount == 0 ? "Steam Relay ready   •   Waiting for guests" :
            $"Steam Relay   •   {room.RelayCount}";
        GUI.Box(new Rect((Screen.width - 400) * 0.5f, 16, 400, 64), title + "\n" + status + "\n" + PanelKey + "   Show / hide");
    }
}

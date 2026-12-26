using UnityEngine;
using Il2Cpp;
using FrostBoundClient;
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

    static string? requestedCode;
    static ulong requestedLobby;
    static SteamRoom? inviteListener;
    static long nextInvitePoll;
    static bool checkedLaunch, listenerWarning;
    static ulong notifiedLobby;

    // Unity can run the game's quit handler before MelonLoader's. Join the
    // relay worker and release our pipes while Steam's client is still valid.
    [HarmonyLib.HarmonyPatch(typeof(Il2CppTLD.Platform.SteamPlatformProvider), "Shutdown")]
    static class BeforeSteamShutdown
    {
        static void Prefix() => Close();
    }

    // Observe Steamworks.NET's manual dispatch without consuming the game's events.
    [HarmonyLib.HarmonyPatch(typeof(Il2CppSteamworks.NativeMethods), "SteamAPI_ManualDispatch_GetNextCallback")]
    public static class AcceptedInvite
    {
        public static void Postfix(bool __result, IntPtr __1)
        {
            if (__result) SteamInvite.Accepted.Observe(__1);
        }
    }

    static void PollSteam(long now)
    {
        nextInvitePoll = now + 250;
        try
        {
            // During play the active room already polls its own pipe.
            if (room == null)
            {
                inviteListener ??= new SteamRoom(listenOnly: true);
                inviteListener.PollInvites();
            }
            var inbox = SteamInvite.Accepted;
            bool changed = inbox.LaunchChanged();
            if (!checkedLaunch && inbox.Pending == 0)
                inbox.Accept(SteamInvite.Parse(Environment.GetCommandLineArgs()));
            if (changed || (!checkedLaunch && inbox.Pending == 0))
                inbox.Accept(SteamRoom.LaunchInvite());
            checkedLaunch = true;
            listenerWarning = false;
        }
        catch (Exception ex)
        {
            inviteListener?.Dispose();
            inviteListener = null;
            nextInvitePoll = now + 10000;
            if (!listenerWarning) Logger.Log(ConsoleColor.Yellow, $"Steam invite listener unavailable ({ex.GetType().Name}). Retrying.");
            listenerWarning = true;
        }
    }

    static void ProcessInvite()
    {
        // ConfigureMenu also runs while the disclaimer, profile or intro is
        // still loading. Leave those panels and their input entirely alone.
        var inbox = SteamInvite.Accepted;
        long now = Environment.TickCount64;
        if (!ModMain.s_MenuEverLoaded || Minimalizer.s_LoadingFlag || (now < nextInvitePoll && inbox.Pending == 0) ||
            !Il2CppTLD.Platform.SteamPlatformProvider.IsInitialized || InterfaceManager.IsPanelEnabled<Panel_Boot>()) return;
        if (now >= nextInvitePoll) PollSteam(now);
        bool modal = InterfaceManager.IsPanelEnabled<Panel_Confirmation>();
        if (search == null && !waiting && !modal) requestedLobby = 0;
        ulong pending = inbox.Pending;
        if (pending == 0) return;
        if (room?.LobbyId == pending || (requestedLobby == pending && (search != null || modal || waiting)))
        {
            inbox.Discard(pending);
            return;
        }
        bool multiplayer = ServerBrowser.Visible || (InterfaceManager.IsPanelEnabled<Panel_Sandbox>() &&
            MenuHook.s_CurrenetMenuOverride is MenuHook.SandboxMenuOverride.Multiplayer or MenuHook.SandboxMenuOverride.Join);
        bool main = !multiplayer && InterfaceManager.IsPanelEnabled<Panel_MainMenu>() &&
            InterfaceManager.TryGetPanel<Panel_MainMenu>(out var panel) && panel.HasFadedIn() &&
            !panel.ProfileIsLoading() && !panel.IsSubMenuEnabled();
        bool busy = waiting || search != null || modal || room != null || ModMain.Client.m_IsReady ||
            ModMain.Server?.m_IsReady == true || MenuHook.s_SavingFlag != MenuHook.SavingFlag.None;
        ulong id = inbox.Take(main || multiplayer, busy);
        if (id == 0)
        {
            if (pending != notifiedLobby && ModMain.IsGameplayScene() && InterfaceManager.IsPanelEnabled<Panel_HUD>())
            {
                notifiedLobby = pending;
                HUDMessage.AddMessage(ModText.Get("Steam invite accepted. Return to the main menu to join."), true, true);
            }
            return;
        }
        notifiedLobby = 0;
        Logger.Log("[Steam] Resolving accepted lobby invite.");
        if (ServerBrowser.Visible) ServerBrowser.Close();
        if (main) MenuHook.OnMultiplayerPressed();
        Browse(invite: id);
    }

    internal static void Browse(string? code = null, ulong invite = 0)
    {
        if (waiting || room != null || search != null) return;
        requestedCode = code;
        requestedLobby = invite;
        try { search = new RoomTransport(new SteamRoom(invite), 0, filter: code); }
        catch (Exception ex) { MenuHook.DoOKMessage("FrostBound", Explain(ex)); return; }
        begin = Environment.TickCount64;
        MenuHook.DoPleaseWait("FrostBound", ModText.Get("Finding lobbies..."));
    }

    internal static void Close()
    {
        inviteListener?.Dispose();
        inviteListener = null;
        search?.Dispose();
        search = null;
        requestedLobby = 0;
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
        return ModText.Format("Could not open room ({0}).", ex.GetType().Name);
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
            waiting = true;
            MenuHook.DoPleaseWait("FrostBound", ModText.Get("Creating Steam lobby..."));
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
            MenuHook.DoPleaseWait("FrostBound", ModText.Get("Connecting through Steam Relay..."));
            waiting = true;
        }
        catch (Exception ex) { Fail(Explain(ex)); }
    }

    internal static void Update()
    {
        ServerBrowser.Update();
        MenuHook.RestorePasswordInput();
        MenuHook.ContinueHosting();
        ProcessInvite();
        long now = Environment.TickCount64;
        if (search != null)
        {
            var results = search.Results;
            if (results == null && search.Error.Length == 0 && now - begin < 24000) return;
            var error = search.Error;
            search.Dispose();
            search = null;
            MenuHook.RemovePleaseWait();
            if (results == null) MenuHook.DoOKMessage("FrostBound", error.Length > 0 ? error : ModText.Get("Steam lobby search timed out."));
            else
            {
                if (requestedLobby != 0)
                {
                    var match = SteamInvite.SelectLobby(requestedLobby, results);
                    if (match == null)
                        MenuHook.DoOKMessage("FrostBound", ModText.Get("Steam lobby closed or full."));
                    else MenuHook.JoinLobby(match);
                    return;
                }
                if (requestedCode == null) ServerBrowser.Open(results);
                else
                {
                    var match = results.FirstOrDefault(row => row.Code == requestedCode);
                    if (match == null) MenuHook.DoOKMessage("FrostBound", ModText.Get("Room not found. Check the code."));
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
                string message = room.Error.Length != 0 ? room.Error : ModText.Get("Steam Relay timed out.");
                Close();
                if (host) { ModMain.Server?.Dispose(); ModMain.Server = null!; }
                Fail(message);
                return;
            }
            if (!room.Online || (!host && room.LocalPort == 0)) return;
            waiting = false;
            if (host) RejoinHost();
            else
            {
                try { ModMain.Client.ConnectRoom(room.LocalPort); }
                catch (Exception ex) { Fail(Explain(ex)); }
            }
            return;
        }
        if (now >= hide) visible = false;
        if (Input.GetKeyDown(PanelKey))
        {
            visible = !visible;
            hide = now + 60000;
        }
        if (!errorShown && room.Error.Length != 0 && (visible || InterfaceManager.IsPanelEnabled<Panel_HUD>()))
        {
            errorShown = true;
            if (!visible) HUDMessage.AddMessage(ModText.Get(room.Error), true, true);
        }
    }

    internal static void Draw()
    {
        ServerBrowser.Draw();
        if (!visible || room == null) return;
        string title = room.IsHost ? (room.Online ? ModText.Get("Room code") + "   " + room.Code.Insert(5,"-") : "FrostBound") : "FrostBound";
        string status = room.Error.Length > 0 ? ModText.Get(room.Error) :
            !room.Online ? ModText.Get("Connecting to Steam...") :
            room.RelayCount == 0 ? ModText.Get("Steam Relay ready   •   Waiting for guests") :
            $"Steam Relay   •   {room.RelayCount}";
        GUI.Box(new Rect((Screen.width - 400) * 0.5f, 16, 400, 64), title + "\n" + status + "\n" + PanelKey + "   " + ModText.Get("Show / hide"));
    }
}

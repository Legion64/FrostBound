using System.Runtime.InteropServices;

namespace FrostBound;

internal static unsafe class SteamNative
{
    // Windows x64, SteamNetworkingSockets v012. Only use the game's loaded library.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    internal static extern nint GetModuleHandle(string name);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Option { public int Key, Type; public long Value; }

    [StructLayout(LayoutKind.Explicit, Size = 696)]
    internal struct Info
    {
        [FieldOffset(0)] public fixed byte Identity[136];
        [FieldOffset(144)] public uint Listener;
        [FieldOffset(172)] public uint RelayPop;
        [FieldOffset(176)] public int State;
        [FieldOffset(180)] public int Reason;
        [FieldOffset(440)] public int Flags;
    }

    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamUser_v021", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint SteamUser_v021();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamUtils_v010", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint SteamUtils_v010();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingSockets_SteamAPI_v012", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint SteamNetworkingSockets();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_RunCallbacks", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void RunSocketCallbacks(nint sockets);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingUtils_SteamAPI_v004", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint SteamNetworkingUtils();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUtils_GetAppID", CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint GetAppID(nint p);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUser_BLoggedOn", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte BLoggedOn(nint p);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUser_GetSteamID", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong GetSteamID(nint p);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void InitRelayNetworkAccess(nint p);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_GetRelayNetworkStatus", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int GetRelayNetworkStatus(nint p, nint status);

    // Optional exports stay outside the required SteamNative export check.
    internal static class Launch
    {
        [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamApps_v008", CallingConvention = CallingConvention.Cdecl)]
        internal static extern nint Apps();
        [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamApps_GetLaunchCommandLine", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int GetCommandLine(nint apps, byte* buffer, int size);
    }

    internal static class Ping
    {
        [StructLayout(LayoutKind.Sequential, Size = 512)]
        internal struct Location { }
        internal const int MaxLength = 1024;

        [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_GetLocalPingLocation", CallingConvention = CallingConvention.Cdecl)]
        internal static extern float GetLocal(nint p, Location* result);
        [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_ConvertPingLocationToString", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void Format(nint p, Location* location, byte* text, int size);
        [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_ParsePingLocationString", CallingConvention = CallingConvention.Cdecl)]
        internal static extern byte Parse(nint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, Location* result);
        [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingUtils_EstimatePingTimeFromLocalHost", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int Estimate(nint p, Location* remote);
    }
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingIdentity_SetSteamID64", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void SteamNetworkingIdentity_SetSteamID64(byte* id, ulong value);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingIdentity_GetSteamID64", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong SteamNetworkingIdentity_GetSteamID64(byte* id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P", CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint CreateListenSocketP2P(nint p, int port, int count, Option* options);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_ConnectP2P", CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint ConnectP2P(nint p, byte* id, int port, int count, Option* options);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_AcceptConnection", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int AcceptConnection(nint p, uint handle);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_CloseConnection", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte CloseConnection(nint p, uint handle, int reason, nint debug, byte linger);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_CloseListenSocket", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte CloseListenSocket(nint p, uint handle);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_GetConnectionInfo", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte GetConnectionInfo(nint p, uint handle, Info* info);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_SendMessageToConnection", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int SendMessageToConnection(nint p, uint handle, byte* data, uint size, int flags, nint number);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int ReceiveMessagesOnConnection(nint p, uint handle, nint* message, int max);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingMessage_t_Release", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void SteamNetworkingMessage_t_Release(nint message);
    [DllImport("steam_api64", EntryPoint = "SteamClient", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint SteamClient();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_CreateSteamPipe", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int CreateSteamPipe(nint client);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_ConnectToGlobalUser", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int ConnectToGlobalUser(nint client, int pipe);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_GetISteamMatchmaking", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint GetMatchmaking(nint client, int user, int pipe, string version);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_GetISteamUtils", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint GetUtils(nint client, int pipe, string version);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_ReleaseUser", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void ReleaseUser(nint client, int pipe, int user);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamClient_BReleaseSteamPipe", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte ReleaseSteamPipe(nint client, int pipe);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUtils_GetAPICallFailureReason", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int CallFailure(nint utils, ulong call);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ManualDispatch_RunFrame", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void RunFrame(int pipe);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ManualDispatch_GetNextCallback", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte NextCallback(int pipe, byte* message);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ManualDispatch_FreeLastCallback", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void FreeCallback(int pipe);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ReleaseCurrentThreadMemory", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void ReleaseCurrentThreadMemory();
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_CreateLobby", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong CreateLobby(nint p, int type, int limit);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_JoinLobby", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong JoinLobby(nint p, ulong id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_RequestLobbyData", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte RequestLobbyData(nint p, ulong id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_LeaveLobby", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void LeaveLobby(nint p, ulong id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_GetLobbyOwner", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong GetLobbyOwner(nint p, ulong id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_GetNumLobbyMembers", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int GetNumLobbyMembers(nint p, ulong id);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_GetLobbyMemberByIndex", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong GetLobbyMemberByIndex(nint p, ulong id, int index);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_SetLobbyData", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte SetLobbyData(nint p, ulong id, [MarshalAs(UnmanagedType.LPUTF8Str)] string key, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_GetLobbyData", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint GetLobbyData(nint p, ulong id, [MarshalAs(UnmanagedType.LPUTF8Str)] string key);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_AddRequestLobbyListStringFilter", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void AddRequestLobbyListStringFilter(nint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string key, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, int comparison);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_AddRequestLobbyListDistanceFilter", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void AddRequestLobbyListDistanceFilter(nint p, int distance);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_AddRequestLobbyListResultCountFilter", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void AddRequestLobbyListResultCountFilter(nint p, int limit);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_RequestLobbyList", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong RequestLobbyList(nint p);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamMatchmaking_GetLobbyByIndex", CallingConvention = CallingConvention.Cdecl)]
    internal static extern ulong GetLobbyByIndex(nint p, int index);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUtils_IsAPICallCompleted", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte IsAPICallCompleted(nint p, ulong call, out byte failed);
    [DllImport("steam_api64", EntryPoint = "SteamAPI_ISteamUtils_GetAPICallResult", CallingConvention = CallingConvention.Cdecl)]
    internal static extern byte GetAPICallResult(nint p, ulong call, byte* data, int size, int callback, out byte failed);
}

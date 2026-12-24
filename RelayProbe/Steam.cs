using System.Runtime.InteropServices;

namespace RelayProbe;

internal static unsafe class Steam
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
}

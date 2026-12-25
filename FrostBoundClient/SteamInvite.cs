using System.Globalization;
using System.Runtime.InteropServices;

namespace FrostBound;

internal static class SteamInvite
{
    const string Command = "+connect_lobby";

    internal static RoomTransport.Lobby? SelectLobby(ulong id, RoomTransport.Lobby[] results) =>
        Valid(id) ? results.FirstOrDefault(row => row.Id == id && row.Players is > 0 and < RoomTransport.Capacity) : null;

    // LobbyDataUpdate_t. Ignore unrelated lobbies and individual member updates.
    internal static bool? LobbyUpdate(ulong id, int callback, IntPtr data, int size)
    {
        if (callback != 505 || size < 17 || data == IntPtr.Zero ||
            (ulong)Marshal.ReadInt64(data) != id || (ulong)Marshal.ReadInt64(data, 8) != id) return null;
        return Marshal.ReadByte(data, 16) != 0;
    }

    internal static string Connect(ulong id, int players) =>
        id != 0 && players < RoomTransport.Capacity ? $"{Command} {id}" : "";

    internal static ulong Parse(string[] args)
    {
        int i = Array.IndexOf(args, Command);
        if (i < 0 || i + 1 >= args.Length ||
            !ulong.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out ulong id)) return 0;
        return Valid(id) ? id : 0;
    }

    // Public universe, chat account, lobby instance flag and nonzero account ID.
    static bool Valid(ulong id) => (id >> 52) == 0x018 && (id & (1UL << 50)) != 0 && (uint)id != 0;

    // Copy only the accepted invitation before Steam frees its callback payload.
    internal static ulong Read(int callback, IntPtr data, int size)
    {
        if (data == IntPtr.Zero) return 0;
        if (callback == 333 && size == 16) // GameLobbyJoinRequested_t
        {
            ulong id = (ulong)Marshal.ReadInt64(data);
            return Valid(id) ? id : 0;
        }
        if (callback == 337 && size == 264) // GameRichPresenceJoinRequested_t
        {
            string value = Marshal.PtrToStringUTF8(data + 8, 256)!;
            return Parse(value.Split('\0')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        return 0;
    }
}

using System.Globalization;
using System.Runtime.InteropServices;

namespace FrostBound;

internal static class SteamInvite
{
    const string Command = "+connect_lobby";
    internal static readonly Inbox Accepted = new();

    // Steam can deliver the same request on multiple pipes. Only the game
    // thread consumes it, after startup or a normal return from gameplay.
    internal sealed class Inbox
    {
        ulong pending;
        int launchChanged;
        internal ulong Pending => Volatile.Read(ref pending);

        internal void Observe(IntPtr message)
        {
            if (message == IntPtr.Zero) return;
            int callback = Marshal.ReadInt32(message, 4);
            if (callback == 1014) Interlocked.Exchange(ref launchChanged, 1); // NewUrlLaunchParameters_t
            if (callback == 333 || callback == 337)
                Accept(Read(callback, Marshal.ReadIntPtr(message, 8), Marshal.ReadInt32(message, 16)));
        }

        internal bool LaunchChanged() => Interlocked.Exchange(ref launchChanged, 0) != 0;

        internal void Accept(ulong id)
        {
            if (Valid(id)) Interlocked.Exchange(ref pending, id);
        }

        internal void Discard(ulong id) => Interlocked.CompareExchange(ref pending, 0, id);

        internal ulong Take(bool menuReady, bool busy) =>
            menuReady && !busy ? Interlocked.Exchange(ref pending, 0) : 0;
    }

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
        if (i < 0)
        {
            // A launcher can pass the entire Steam connect string as a single argument.
            foreach (string arg in args)
                if (arg.StartsWith(Command + " ", StringComparison.Ordinal))
                    return Parse(arg.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return 0;
        }
        if (i + 1 >= args.Length ||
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

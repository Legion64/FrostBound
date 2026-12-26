using LiteNetLib;
using LiteNetLib.Utils;
using System.Numerics;
using static FrostBoundServer.DataStr;

namespace FrostBoundServer;

internal static class PlayerCommands
{
    internal sealed record Trip(PlayerData Target, string Scene, long Until);

    static IEnumerable<(PlayerData Player, NetPeer Peer)> Connections(Server server)
    {
        var peers = new List<NetPeer>();
        server.m_Instance.GetConnectedPeers(peers);
        foreach (var peer in peers)
            if (server.GetPlayerDataByNetPeer(peer) is { } player)
                yield return (player, peer);
    }

    static IEnumerable<PlayerData> Online(Server server) => Connections(server).Select(c => c.Player);

    public static void Roster(NetPeer peer, NetDataReader reader, Server server)
    {
        var players = Connections(server).ToList();
        var w = new NetDataWriter();
        w.Put((int)Packet.Type.Roster);
        w.Put(players.Count);
        foreach (var (p, _) in players)
        {
            w.Put(p.m_PlayerID);
            w.Put(p.m_PlayerName);
            w.Put(p.m_Scene);
            w.Put((int)p.m_GamePlayState);
        }
        // Keep legacy rows intact. Append round-trip milliseconds in the same order.
        foreach (var connection in players)
            w.Put(connection.Peer.RoundTripTime);
        peer.Send(w, DeliveryMethod.ReliableOrdered);
    }

    static bool Ready(PlayerData p) => p.m_GamePlayState == PlayerData.GamePlayState.Alive
        && !string.IsNullOrWhiteSpace(p.m_Scene) && p.m_Scene != "Empty"
        && p.m_VisualData.m_LastAction != 6;

    static bool Located(PlayerData p) => Ready(p) && p.m_Position != Vector3.Zero
        && float.IsFinite(p.m_Position.LengthSquared());

    public static bool Handle(NetPeer peer, string message, Server server)
    {
        var parts = message.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        bool Error(string text) { ServerSend.SendChatMessage(peer, text); return true; }
        if (parts.Length > 0 && parts[0].ToLowerInvariant() is "/kick" or "/ban")
        {
            if (peer != server.RoomOwner) return Error("Only the room owner can remove players.");
            if (parts.Length < 2) return Error("Usage: /kick player name or /ban player name");
            var guests = Connections(server).Where(c => string.Equals(c.Player.m_PlayerName,
                parts[1].Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (guests.Count == 0) return Error("Player not found. Check the Tab list.");
            if (guests.Count != 1) return Error("Multiple players match this name. Nobody was removed.");
            server.ModerateGuest(guests[0].Peer, parts[0].Equals("/ban", StringComparison.OrdinalIgnoreCase));
            return true;
        }
        if (parts.Length == 0 || !(parts[0].Equals("tp", StringComparison.OrdinalIgnoreCase)
            || parts[0].Equals("/tp", StringComparison.OrdinalIgnoreCase))) return false;

        if (parts.Length < 2) return Error("Usage: TP player name  •  Tab player list");
        var me = server.GetPlayerDataByNetPeer(peer);
        if (me == null || !Ready(me)) return Error("You cannot teleport right now.");
        var name = parts[1].Trim();
        var matches = Online(server).Where(p => p.m_PlayerName.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        var target = matches.FirstOrDefault(p => p.m_PlayerName == name);
        if (matches.Count == 0) return Error("Player not found. Press F7 to check the name.");
        if (target == null && matches.Count > 1) return Error("Use the exact capitalization shown in the F7 list.");
        target ??= matches[0];
        if (target == me) return Error("You cannot teleport to yourself.");
        if (!Located(target)) return Error("The player's location is not available yet.");
        bool change = target.m_Scene != me.m_Scene;
        if (change && (!server.m_Rules.m_CanUseTransitions || !server.m_ScenesData.m_LoadedScenes.ContainsKey(target.m_Scene)))
            return Error("Cannot travel to this region.");

        me.PendingTrip = change ? new Trip(target, target.m_Scene, Environment.TickCount64 + 120000) : null;
        var w = new NetDataWriter();
        w.Put((int)Packet.Type.Teleport);
        w.Put(me.m_Scene);
        w.Put(target.m_Scene);
        w.Put(target.m_Position);
        if (change && target.OutdoorReturn is { } exit)
        {
            w.Put(exit.Scene);
            w.Put(exit.Position);
        }
        peer.Send(w, DeliveryMethod.ReliableOrdered);
        return true;
    }

    public static V3Quat Arrival(NetPeer peer, PlayerData me, Server server, V3Quat fallback)
    {
        var trip = me.PendingTrip;
        me.PendingTrip = null;
        if (trip == null) return fallback;
        var target = trip.Target;
        if (trip.Until >= Environment.TickCount64 && trip.Scene == me.m_Scene &&
            target.m_Scene == trip.Scene && Online(server).Contains(target) && Located(target))
            return new V3Quat { m_Position = target.m_Position, m_Rotation = target.m_Rotation };
        ServerSend.SendChatMessage(peer, "The target is no longer available. Using the normal spawn point.");
        return fallback;
    }
}

using FrostBoundServer;
using System.Numerics;
using static FrostBoundServer.DataStr;
using static Assertions;

static class NetworkCheck
{
    public static void ConcurrentPickup()
    {
        using var world = new TestWorld();
        var first = world.Connect("First");
        var second = world.Connect("Second");
        var guid = world.Spawn("GEAR_Cloth", Vector3.Zero);
        var untouched = world.Spawn("GEAR_Cloth", Vector3.One);
        first.RequestPickup(guid);
        second.RequestPickup(guid);
        world.Wait(() => first.PickupReplies == 1 && second.PickupReplies == 1, "competing offers");
        Check((first.Token == null) != (second.Token == null), "exactly one pickup offer");
        var winner = first.Token != null ? first : second;
        var loser = winner == first ? second : first;
        Check(winner.Guid == guid && winner.Gear == "GEAR_Cloth" && world.Map.m_Gears.ContainsKey(guid),
            "packet layout and retained item");
        loser.Confirm(winner.Token);
        // A response on the same ordered channel proves the invalid confirmation was processed.
        loser.Send(Packet.Type.Roster);
        world.Wait(() => loser.Roster == 2, "confirmation barrier");
        Check(world.Map.m_Gears.ContainsKey(guid), "another player cannot confirm");
        winner.Confirm(winner.Token);
        world.Wait(() => !world.Map.m_Gears.ContainsKey(guid), "pickup confirmation");
        Check(world.Server.SaveToFile(), "save after pickup");
        var loaded = new SceneData(FilesManager.LoadSceneFromFile(TestWorld.Lake, world.Server), world.Server);
        Check(loaded.m_Gears.ContainsKey(untouched) && !loaded.m_Gears.ContainsKey(guid),
            "only the confirmed item stays removed after reload");
    }

    public static void DisconnectAndRejoin()
    {
        using var world = new TestWorld();
        var first = world.Connect("First");
        var second = world.Connect("Second");
        var guid = world.Spawn("GEAR_Cloth", Vector3.Zero);
        first.RequestPickup(guid);
        world.Wait(() => first.Token != null, "first offer");
        first.Disconnect();
        second.RequestPickup(guid);
        world.Wait(() => second.Token != null, "disconnect releases gear");
        var back = world.Connect("First");
        back.Confirm(first.Token);
        back.RequestPickup(guid);
        world.Wait(() => back.PickupReplies == 1, "rejoin pickup");
        Check(back.Token == null && world.Map.m_Gears.ContainsKey(guid), "stale confirmation rejected");
        second.Confirm(second.Token);
        world.Wait(() => !world.Map.m_Gears.ContainsKey(guid), "remaining player confirms");
    }

    public static void RosterAndTeleport()
    {
        using var world = new TestWorld();
        var host = world.Connect("HostPlayer");
        var target = world.Connect("Test User");
        var position = new Vector3(5, 4, 3);
        target.Send(Packet.Type.ClientPosition, w => w.Put(position));
        host.Send(Packet.Type.Roster);
        world.Wait(() => host.Roster == 2 && target.State.m_Position == position, "roster and position");
        host.Chat("tp test user");
        world.Wait(() => host.Destination != null, "teleport reply");
        Check(host.Location == position && host.Destination == TestWorld.Lake, "TP case insensitive multi-word name");
        foreach (string cmd in new[] { "TP", "TP HostPlayer", "/tp Missing" })
        {
            host.Chat(cmd);
            world.Wait(() => host.Error != null, cmd);
            Check(host.Error.Length > 0, "private error " + cmd);
        }
        host.EnterScene("CoastalRegion");
        host.Chat("/TP Test User");
        world.Wait(() => host.Destination != null, "cross-scene teleport");
        Check(host.Destination == TestWorld.Lake, "TP cross-scene request");
    }

    public static void ReliableDelivery()
    {
        using var world = new TestWorld();
        var player = world.Connect("Guest");
        player.Network.LatencyMs = 35;
        player.Network.JitterMs = 10;
        player.Network.DropNextOutbound = 2;
        player.Send(Packet.Type.Roster);
        world.Wait(() => player.Roster == 1, "delivery under loss");
        Check(player.Network.Dropped == 2, "dropped outbound datagrams");
    }

    public static void SharedSleep()
    {
        Check(c_SpeedUpRealSecondsDuration * c_SpeedUpTimeScale == Timeline.c_SecondsInHour * c_SpeedUpHours, "sleep ratio");
        using var world = new TestWorld();
        var first = world.Connect("First");
        var second = world.Connect("Second");
        first.Sleep(true);
        world.Wait(() => first.State.m_VisualData.m_LastAction == 7, "one sleeping");
        float normal = 1f / Timeline.c_SecondsInHour;
        Check(Math.Abs(world.AdvanceSeconds(1) - normal) < .00001f, "one awake keeps normal time");
        second.Sleep(true);
        world.Wait(() => second.State.m_VisualData.m_LastAction == 7, "both sleeping");
        Check(Math.Abs(world.AdvanceSeconds(c_SpeedUpRealSecondsDuration) - c_SpeedUpHours) < .001f,
            "both sleeping accelerates time");
        second.Sleep(false);
        world.Wait(() => second.State.m_VisualData.m_LastAction == 0, "wake up");
        Check(Math.Abs(world.AdvanceSeconds(1) - normal) < .00001f, "waking restores normal time");
    }
}

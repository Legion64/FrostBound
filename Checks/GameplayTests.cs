using System.Numerics;
using FrostBound;
using FrostBoundClient;
using FrostBoundServer;
using static Assertions;
using Pose = FrostBound.Comps.NetworkPlayer.GearHandPose;

static class GameplayTests
{
    public static void SandboxPve()
    {
        Check(!new DataStr.GameRules().m_PVP && !new DataStr.GameRulesJson().Load("Sandbox").m_PVP,
            "missing rules and omitted PvP both default to PvE");
        Check(new DataStr.GameRulesJson { PVP = true }.Load("Sandbox").m_PVP, "explicit PvP opt-in");
        Check((int)Packet.Type.ClientDamageOtherClient == 9 && (int)Packet.Type.ClientChatMessage == 76 &&
            (int)Packet.Type.Roster == 103 && (int)Packet.Type.Teleport == 104, "legacy wire IDs");

        using var world = new TestWorld();
        var first = world.Connect("First");
        var second = world.Connect("Second", owner: true);
        Check(!world.Server.m_Rules.m_PVP && !first.Pvp && !second.Pvp, "Sandbox peers start in PvE");
        var players = world.Server.m_PlayersData;
        first.State.m_Position = second.State.m_Position;
        Check(players.PlayerCanHearOtherPlayer(first.State.m_PlayerID, second.State.m_PlayerID) ==
            DataStr.PlayerHearing.Proximity, "nearby voice works without squads");
        first.State.m_Position += Vector3.UnitX * (ServerVoice.c_MaxProximityChatDistance + 1);
        Check(players.PlayerCanHearOtherPlayer(first.State.m_PlayerID, second.State.m_PlayerID) ==
            DataStr.PlayerHearing.None, "no squad radio beyond voice range");
        first.State.m_LastRespawn = second.State.m_LastRespawn = DateTime.UtcNow.AddMinutes(-1);
        void Hit(int source)
        {
            first.Send(Packet.Type.ClientDamageOtherClient, w =>
            {
                w.Put(10f);
                w.Put(second.State.m_PlayerID);
                w.Put(0);
                w.Put("GEAR_Knife");
                w.Put((int)DataStr.DamageType.Knife);
                w.Put(source);
            });
        }
        // Old clients may still send these retired poker, fish, squad and present messages.
        foreach (int id in new[] { 51, 55, 58, 63, 66 }) first.Send((Packet.Type)id);
        first.Send(Packet.Type.ClientSV_CMD, w => w.Put("pvp"));
        Hit(-1);
        Hit(second.State.m_PlayerID);
        int before = first.RosterReplies;
        first.Send(Packet.Type.Roster);
        world.Wait(() => first.RosterReplies > before, "roster after retired messages and PvE hits");
        Check(first.Roster == 2 && second.State.m_Damagers.Count == 0, "no friendly damage or disconnection");
        Check(!world.Server.m_Rules.m_PVP, "guest cannot enable friendly fire");
        second.Send(Packet.Type.ClientSV_CMD, w => w.Put("pvp"));
        world.Wait(() => first.Pvp && second.Pvp, "owner opt-in reaches both peers");
        Hit(-1);
        world.Wait(() => second.State.m_Damagers.Count == 1, "same hit with PvP explicitly enabled");
        second.Send(Packet.Type.ClientSV_CMD, w => w.Put("pvp"));
        world.Wait(() => !first.Pvp && !second.Pvp, "owner restores PvE for both peers");
    }

    static void Travel(TestWorld world, VirtualPlayer player, VirtualPlayer target,
        SceneTransition transition, string asset, string local)
    {
        int trips = player.Teleports, arrivals = player.Arrivals, replies = player.RosterReplies;
        var position = new Vector3(10 + trips, 4, 12);
        target.Send(Packet.Type.ClientPosition, w => w.Put(position));
        world.Wait(() => target.State.m_Position == position, "target position");
        player.Chat("/tp Guide");
        world.Wait(() => player.Destination != null || player.Error != null, "TP command");
        Check(player.Origin == player.State.m_Scene && player.Destination == target.State.m_Scene &&
            player.Location == position, $"TP route {player.Origin} to {player.Destination}: {player.Error}");
        Check(transition.PrepareMap(player.Destination) == asset, "load the Unity scene without a door suffix");
        player.Send(Packet.Type.ClientLoadedScene, w => w.Put("Empty"));
        world.Wait(() => player.State.m_Scene == "Empty", "loading screen");
        player.EnterScene(transition.Arrive(local));
        player.Send(Packet.Type.Roster);
        world.Wait(() => player.RosterReplies > replies, "ordered barrier after arrival");
        Check(player.State.m_Scene == target.State.m_Scene && player.SpawnPosition == position &&
            player.State.m_Position == position, "land at the target in the correct instance");
        Check(player.Arrivals == arrivals + 1 && player.Teleports == trips + 1 &&
            transition.Arrive(local) == local, "one TP and one spawn, no stale entrance on next load");
    }

    public static void CabinTeleport()
    {
        using var world = new TestWorld();
        var player = world.Connect("Traveller");
        var target = world.Connect("Guide");
        var transition = new SceneTransition();
        const string cabin = "FishingCabinC";
        foreach (int x in new[] { 10, 20 })
        {
            string door = TransitionIdentity.Create(23, TestWorld.Lake, x, 0, 1);
            target.EnterScene(cabin + "_" + door);
            Travel(world, player, target, transition, cabin, x == 10 ? cabin : cabin + "_guest");
        }
        target.EnterScene(TestWorld.Lake);
        Travel(world, player, target, transition, TestWorld.Lake, TestWorld.Lake);
    }

    public static void RegionTeleport()
    {
        using var world = new TestWorld();
        var player = world.Connect("Traveller");
        var target = world.Connect("Guide");
        var transition = new SceneTransition();
        foreach (string scene in new[] { "CoastalRegion", TestWorld.Lake })
        {
            target.EnterScene(scene);
            Travel(world, player, target, transition, scene, scene);
        }
    }

    public static void FlareLight()
    {
        using var world = new TestWorld();
        var owner = world.Connect("Owner");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        foreach (string name in new[] { "GEAR_FlareA", "GEAR_BlueFlare" })
        {
            foreach (bool lit in new[] { false, true, false })
            {
                Check(owner.Hold(name, lit) && !owner.Hold(name, lit), "send only changed flare states");
                world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) &&
                    gear.Name == name && gear.Lit == lit, $"{name} light={lit}");
                if (lit)
                {
                    var late = world.Connect("Joining" + name);
                    world.Wait(() => late.ObservedGear.TryGetValue(id, out var gear) &&
                        gear.Name == name && gear.Lit, "joining player sees a burning flare");
                }
            }
        }
        owner.Hold("GEAR_BlueFlare", true);
        owner.Hold("");
        world.Wait(() => observer.ObservedGear[id] == HeldGear.Empty, "stow burning flare");
        Check(!observer.ObservedGear[id].Lit, "no light after stowing");
    }

    public static void HeldPoses()
    {
        using var world = new TestWorld();
        var owner = world.Connect("Owner");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        foreach (var (name, expected) in new[] {
            ("GEAR_Bow", Pose.Bow), ("GEAR_WoodMatches", Pose.Matches), ("GEAR_PackMatches", Pose.Matches),
            ("GEAR_Hatchet", Pose.GenericHold), ("GEAR_FlareA", Pose.GenericHold), ("", Pose.None) })
        {
            owner.Hold(name);
            world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) && gear.Name == name, "equip " + name);
            Check(HeldGear.Pose(observer.ObservedGear[id].Name, Pose.None) == expected, "remote pose " + expected);
        }
        Check(HeldGear.Pose("GEAR_Rifle", Pose.Rifle) == Pose.Rifle, "preserve configured rifle pose");
    }

    public static void BreakdownDisplay()
    {
        using var world = new TestWorld();
        var worker = world.Connect("Worker");
        var observer = world.Connect("Observer");
        string guid = Guid.NewGuid().ToString();
        WorkTiming Frame(float elapsed, bool active = true, bool shared = false) =>
            WorkTiming.Breakdown(active, 1, 65, elapsed, shared);
        Check(Frame(0).Countdown == "01:05" && Frame(0).Progress == 0, "start with full duration");
        Check(Frame(5.1f).Countdown == "01:00" && Frame(6).Countdown == "00:59", "minute boundary");
        Check(Frame(10, false) == default && !world.Map.m_BreakDowns.ContainsKey(guid), "cancel hides countdown");
        var accelerated = Frame(32.5f, shared: true);
        Check(accelerated.Progress == .5f && accelerated.Countdown == "00:02" &&
            Frame(accelerated.NativeElapsed(accelerated.Elapsed)).Countdown == "00:33", "switch clock at halfway");
        Check(Frame(65.1f).Progress == 1 && Frame(65.1f).Countdown == "00:00", "clamp last frame");
        worker.Send(Packet.Type.ClientBreakDown, w => w.Put(guid));
        world.Wait(() => observer.Broken.Contains(guid), "breakdown reaches other player");
        Check(world.Map.m_BreakDowns.ContainsKey(guid) && Frame(65, false) == default, "completed and hidden");
    }

    public static void TabPointer()
    {
        var panel = new RosterState();
        Check(!panel.Update(true, true, true) && !panel.Open, "chat completion does not toggle Tab");
        Check(panel.Update(true, false, true) && panel.Open, "open roster");
        for (int i = 0; i < 120; i++)
        {
            bool native = i % 2 == 0;
            panel.Update(true, false, false);
            if (!panel.ShowPointer(true, native) || panel.ShowPointer(false, native) != native)
                throw new InvalidOperationException($"unexpected pointer state on frame {i}");
        }
        Check(panel.Update(true, false, true) && !panel.ShowPointer(true, false) &&
            panel.ShowPointer(true, true), "close returns control to native menus");
        panel.Update(true, false, true);
        panel.Update(false, false, false);
        Check(!panel.Open && !panel.ShowPointer(true, false), "loading releases the cursor");
    }
}

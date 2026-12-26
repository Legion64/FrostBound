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
        Check(transition.PrepareMap(player.Destination, player.OutdoorReturn?.Scene ?? "") == asset,
            "load the Unity scene without a door suffix");
        player.Send(Packet.Type.ClientLoadedScene, w => w.Put("Empty"));
        world.Wait(() => player.State.m_Scene == "Empty", "loading screen");
        player.EnterScene(transition.Arrive(local), player.OutdoorReturn);
        player.Send(Packet.Type.Roster);
        world.Wait(() => player.RosterReplies > replies, "ordered barrier after arrival");
        Check(player.State.m_Scene == target.State.m_Scene && player.SpawnPosition == position &&
            player.State.m_Position == position, "land at the target in the correct instance");
        Check(player.Arrivals == arrivals + 1 && player.Teleports == trips + 1, "one TP and one spawn");
    }

    public static void CabinTeleport()
    {
        using var world = new TestWorld();
        var player = world.Connect("Traveller");
        var target = world.Connect("Guide");
        var transition = new SceneTransition();
        const string cabin = "LakeCabinC";
        foreach (int x in new[] { 10, 20 })
        {
            string door = TransitionIdentity.Create(23, TestWorld.Lake, x, 0, 1);
            var exit = (TestWorld.Lake, new Vector3(x, 0, 1));
            target.EnterScene(cabin + "_" + door, exit);
            Travel(world, player, target, transition, cabin, x == 10 ? cabin : cabin + "_guest");
            Check(player.OutdoorReturn == exit, "TP carries the correct cabin return point");
            string current = player.State.m_Scene;
            Check(transition.ExitTarget(current, "Basement", false) == "Basement" &&
                transition.ExitTarget("AnotherCabin", "CoastalRegion", true) == "CoastalRegion",
                "only redirect outdoor exits in the teleported cabin");
            // The prefab defaults to CoastalRegion even when entered from LakeRegion.
            string destination = transition.ExitTarget(current, "CoastalRegion", true);
            transition.Door(destination, "interior-door");
            player.EnterScene(transition.Arrive(destination));
            Check(player.State.m_Scene == TestWorld.Lake, "leaving after TP returns outdoors");
            Check(transition.ExitTarget(current, "CoastalRegion", true) == "CoastalRegion" &&
                transition.Arrive(cabin) == cabin, "no stale exit or entrance on the next load");
        }
        target.EnterScene("FarmHouseA", ("RuralRegion", new Vector3(21, 0, 10)));
        Travel(world, player, target, transition, "FarmHouseA", "FarmHouseA");
        Check(player.OutdoorReturn?.Scene == "RuralRegion", "uninstanced house in another region");
        Check(transition.ExitTarget("FarmHouseA", TestWorld.Lake, true) == TestWorld.Lake,
            "keep native doors in uninstanced interiors");
        target.EnterScene(TestWorld.Lake);
        Travel(world, player, target, transition, TestWorld.Lake, TestWorld.Lake);
        Check(player.OutdoorReturn == null, "outdoor TP does not inherit the previous cabin door");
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

    public static void FlareLight() => CheckHeldLights("GEAR_FlareA", "GEAR_BlueFlare");
    public static void MatchLight() => CheckHeldLights("GEAR_WoodMatches", "GEAR_PackMatches");
    public static void TorchAndLantern() => CheckHeldLights("GEAR_Torch", "GEAR_KeroseneLampB", "GEAR_KeroseneLamp_Spelunkers");

    public static void Flashlight()
    {
        using var world = new TestWorld();
        var owner = world.Connect("Owner");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        foreach (var name in new[] { "GEAR_Flashlight", "GEAR_Flashlight_LongLasting" })
        {
            owner.Hold(name + "(Clone)", true);
            world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) &&
                gear.Name == name && gear.Lit && !gear.HighBeam, "low beam from cloned flashlight");
            owner.Hold(name, true, true);
            world.Wait(() => observer.ObservedGear[id].HighBeam, "boost without re-equipping");
            Check(observer.ObservedGear[id].BaseModel == "GEAR_Flashlight", "fallback for missing DLC");
            owner.Hold(name);
            world.Wait(() => !observer.ObservedGear[id].Lit, "extinguished beam");
        }
        owner.EnterScene("CoastalRegion");
        owner.Hold("GEAR_Flashlight", true, true);
        owner.Send(Packet.Type.ClientTilt, w => w.Put(335f));
        world.Wait(() => owner.State.m_Tilt == 335f, "look up before entering");
        owner.EnterScene(TestWorld.Lake);
        world.Wait(() => observer.ObservedGear[id].HighBeam && observer.ObservedTilt.GetValueOrDefault(id) == 335f,
            "resend unchanged beam and tilt to those already in the room");
        var late = world.Connect("Late");
        world.Wait(() => late.ObservedGear.TryGetValue(id, out var gear) && gear.HighBeam, "late join sees high beam");
        Check(late.ObservedTilt.GetValueOrDefault(id) == 335f, "late join receives initial aim before high beam");
        owner.Hold("GEAR_Hatchet");
        world.Wait(() => late.ObservedGear[id].Name == "GEAR_Hatchet", "switch directly to a tool");
        Check(!late.ObservedGear[id].Lit, "tool emits no light");
    }

    public static void StoveDoor()
    {
        using var world = new TestWorld();
        var owner = world.Connect("Cook");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        string stove = Guid.NewGuid().ToString();
        void Open() => owner.Send(Packet.Type.ClientAction, w => { w.Put(0); w.Put(stove); });
        Open();
        world.Wait(() => observer.OpenStoves.GetValueOrDefault(id) == stove, "open the selected stove");
        var late = world.Connect("Joining");
        world.Wait(() => late.OpenStoves.GetValueOrDefault(id) == stove, "show stove to new arrivals");
        owner.Send(Packet.Type.ClientAction, w => w.Put(0));
        world.Wait(() => !observer.OpenStoves.ContainsKey(id) && !late.OpenStoves.ContainsKey(id), "close stove");
        Open();
        world.Wait(() => observer.OpenStoves.ContainsKey(id), "reopen stove");
        owner.EnterScene("CoastalRegion");
        world.Wait(() => !observer.OpenStoves.ContainsKey(id), "leaving the scene closes the stove");
        Check(owner.State.m_VisualData.m_StoveGuid == "" && world.Map.m_Openables.Count == 0,
            "stove visuals must not follow the player or persist in the world");
    }

    static void CheckHeldLights(params string[] items)
    {
        using var world = new TestWorld();
        var owner = world.Connect("Owner");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        foreach (string name in items)
        {
            foreach (bool lit in new[] { false, true, false })
            {
                Check(owner.Hold(name, lit) && !owner.Hold(name, lit), "send only changed light states");
                world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) &&
                    gear.Name == name && gear.Lit == lit, $"{name} light={lit}");
                if (lit)
                {
                    var late = world.Connect("Joining" + name);
                    world.Wait(() => late.ObservedGear.TryGetValue(id, out var gear) &&
                        gear.Name == name && gear.Lit, "joining player sees a burning " + name);
                }
            }
        }
        owner.Hold(items[^1], true);
        owner.Hold("");
        world.Wait(() => observer.ObservedGear[id] == HeldGear.Empty, "stow burning item");
        Check(!observer.ObservedGear[id].Lit, "no light after stowing");
    }

    public static void Bow()
    {
        using var world = new TestWorld();
        var shooter = world.Connect("Archer");
        var observer = world.Connect("Observer");
        int id = shooter.State.m_PlayerID;
        var motion = new BowMotion();
        motion.Advance(BowPose.Empty, 1);
        Check(motion.Ready == 0 && motion.Raise == 0, "carry the empty bow low");
        motion.Advance(BowPose.Nocked, .12f);
        Check(motion.Ready is > 0 and < 1 && motion.Raise == 0 && motion.Nock == 0,
            "move the free hand to the string before showing an arrow");
        foreach (var phase in new[] { BowPose.Nocked, BowPose.Drawing, BowPose.Aiming })
        {
            Check(shooter.Hold("GEAR_Bow(Clone)", bow: phase, hardened: true), "bow changes " + phase);
            Check(!shooter.Hold("GEAR_Bow", bow: phase, hardened: true), "stable bow state");
            world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) && gear.Bow == phase &&
                gear.Hardened && !gear.Lit, "remote bow " + phase);
            for (int i = 0; i < 30; i++) motion.Advance(phase, 1f / 60);
            if (phase == BowPose.Drawing) Check(motion.Draw is > 0 and < 1, "gradual string draw");
        }
        Check(motion.Draw == 1 && motion.Nock == 1 && motion.Ready == 1, "ready to shoot");
        var late = world.Connect("Late");
        world.Wait(() => late.ObservedGear.GetValueOrDefault(id).Bow == BowPose.Aiming, "late join sees aim");
        motion.Advance(BowPose.Nocked, .12f);
        Check(motion.Draw is > 0 and < 1 && motion.FollowThrough == 0 && motion.Nock == 1, "cancel retains arrow");
        motion.Advance(BowPose.Aiming, .3f);
        motion.Release();
        motion.Advance(BowPose.Aiming, .07f);
        Check(motion.Draw == 0 && motion.Nock == 0 && motion.FollowThrough > 0, "release beats stale aim");
        Check(motion.Ready is > 0 and < 1, "release the string before lowering the hands");
        motion.Advance(BowPose.Empty, .6f);
        Check(motion.Raise == 0 && motion.FollowThrough == 0 && motion.Ready == 0, "lower after shot");
        shooter.Hold("GEAR_Bow", bow: BowPose.Nocked);
        world.Wait(() => observer.ObservedGear[id].Bow == BowPose.Nocked && !observer.ObservedGear[id].Hardened, "swap to normal arrow");
        shooter.Hold("");
        world.Wait(() => observer.ObservedGear[id] == HeldGear.Empty, "put bow away");
        Check(new HeldGear("GEAR_Bow", int.MaxValue).Bow == BowPose.Empty, "unknown variant");
    }

    public static void HeldPoses()
    {
        using var world = new TestWorld();
        var owner = world.Connect("Owner");
        var observer = world.Connect("Observer");
        int id = owner.State.m_PlayerID;
        foreach (var (name, expected) in new[] {
            ("GEAR_Bow", Pose.Bow), ("GEAR_WoodMatches", Pose.Matches), ("GEAR_PackMatches", Pose.Matches),
            ("GEAR_Hatchet", Pose.GenericHold), ("GEAR_FlareA", Pose.GenericHold), ("GEAR_BlueFlare", Pose.GenericHold),
            ("GEAR_Torch", Pose.GenericHold), ("GEAR_KeroseneLampB", Pose.Lantern),
            ("GEAR_KeroseneLamp_Spelunkers", Pose.Lantern), ("GEAR_Flashlight", Pose.GenericHold),
            ("GEAR_Flashlight_LongLasting", Pose.GenericHold), ("", Pose.None) })
        {
            owner.Hold(name);
            world.Wait(() => observer.ObservedGear.TryGetValue(id, out var gear) && gear.Name == name, "equip " + name);
            Check(HeldGear.Pose(observer.ObservedGear[id].Name, Pose.None) == expected, "remote pose " + expected);
            var arm = observer.ObservedGear[id].Arm(expected, 0);
            Check(arm.HasValue == (expected == Pose.GenericHold),
                "supplement finger-only animation for " + name);
        }
        var beam = new HeldGear("GEAR_Flashlight", 1);
        Check(beam.Arm(Pose.GenericHold, -30)?.Lower > beam.Arm(Pose.GenericHold, 30)?.Lower,
            "beam arm follows pitch");
        Check(HeldGear.Pose("GEAR_Rifle", Pose.Rifle) == Pose.Rifle, "preserve configured rifle pose");
        foreach (string name in new[] { "GEAR_FlareA", "GEAR_BlueFlare", "GEAR_Torch" })
        {
            var item = new HeldGear(name, 1);
            Check(item.SpineAngle(270) == -22 && item.SpineAngle(90) == 26 &&
                item.SpineAngle(350) == item.SpineAngle(-10), "limit torso lean on steep camera angles");
            Check(item.Arm(Pose.GenericHold, -70)?.Upper > item.Arm(Pose.GenericHold, 0)?.Upper,
                "raise the light when looking up");
        }
    }

    public static void MatchAnimation()
    {
        foreach (string name in new[] { "GEAR_WoodMatches", "GEAR_PackMatches" })
        {
            var motion = new MatchMotion();
            var lit = new HeldGear(name, 1);
            motion.Advance(new HeldGear(name, 0), true, .35f);
            Check(motion.Weight == 1 && motion.Box && !motion.Flame, "hold the box for striking");
            motion.Advance(lit, true, .08f);
            Check(motion.Strike > .99f && !motion.Flame && motion.Box, "strike before flame");
            motion.Advance(lit, true, .18f);
            Check(motion.Flame && !motion.Box && motion.Shield is > 0 and < 1, "cup the flame gradually");
            motion.Advance(lit, true, .4f);
            Check(motion.Shield == 1 && motion.Strike == 0 && motion.Flame, "keep both hands raised");
            motion.Advance(HeldGear.Empty, true, .15f);
            Check(!motion.Flame && motion.Weight is > 0 and < 1, "extinguish before lowering");
            motion.Advance(HeldGear.Empty, true, .2f);
            Check(motion.Weight == 0, "release both hands");
            motion.Advance(lit, true, .02f);
            Check(motion.Flame && motion.Strike == 0 && motion.Shield == 1, "late arrival skips strike");
            motion.Advance(lit, false, .02f);
            Check(!motion.Flame && motion.Weight == 0, "yield to interaction animation");
            motion.Advance(lit, true, .4f);
            motion.Advance(new HeldGear("GEAR_Rifle", 0), true, .02f);
            Check(!motion.Flame && motion.Weight == 0, "yield immediately to two-handed gear");
        }
        // Actual upper arm and forearm lengths of the multiplayer avatar.
        foreach (float distance in new[] { .2f, .32f, .41f, .54f, .62f })
        {
            var (x, y) = MatchMotion.Elbow(.3881f, .2387f, distance);
            Check(Math.Abs(MathF.Sqrt(x*x + y*y) - .3881f) < .0001f &&
                Math.Abs(MathF.Sqrt((distance-x)*(distance-x) + y*y) - .2387f) < .0001f,
                "reach without stretching either arm segment");
        }
    }

    public static void BreakdownDisplay()
    {
        using var world = new TestWorld();
        var worker = world.Connect("Worker");
        var observer = world.Connect("Observer");
        string guid = BreakdownIdentity.At("Table", 1.24f, 0, -2);
        Check(guid == BreakdownIdentity.At("Table", 1.240001f, 0, -2) &&
            guid != BreakdownIdentity.At("Table", 1.25f, 0, -2), "stable position key for a table without a PDID");
        Check(!worker.TryInteract("") && worker.State.m_InteractionGUID == "", "reject an unidentifiable target");
        Check(worker.TryInteract(guid) && !observer.TryInteract(guid), "only one player may use this table");
        observer.EnterScene("CoastalRegion");
        Check(observer.TryInteract(guid), "an identical table in another scene is independent");
        observer.EnterScene(TestWorld.Lake);
        Check(observer.State.m_InteractionGUID == "", "changing scenes releases the interaction");
        worker.Send(Packet.Type.ClientFinishInteract);
        world.Wait(() => worker.State.m_InteractionGUID == "", "cancel releases the table");
        Check(observer.TryInteract(guid), "another player can use the table after cancellation");
        observer.Send(Packet.Type.ClientFinishInteract);
        world.Wait(() => observer.State.m_InteractionGUID == "", "second player releases the table");
        Check(worker.TryInteract(guid), "first player can resume");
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
        var joining = world.Connect("Joining");
        world.Wait(() => joining.Broken.Contains(guid), "joining player receives the same fallback table ID");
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

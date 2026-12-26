using FrostBoundServer;
using FrostBoundClient;
using static FrostBoundServer.DataStr;
using LiteNetLib.Utils;
using static Assertions;

static class RegressionTests
{
    public static void WorkTimingRules()
    {
        foreach (int fps in new[] { 30, 60, 144 })
        {
            const float hours = 10f / 60, duration = 4, activityRate = 6;
            float fatigue = 0;
            for (int frame = 0; frame < fps * duration; ++frame)
            {
                var towel = WorkTiming.Breakdown(true, hours, duration, (float)frame / fps, false);
                fatigue += towel.ExtraHours((frame + 1f) / fps) * activityRate;
            }
            float naturalDrain = duration / Timeline.c_SecondsInHour * activityRate;
            Check(Math.Abs(fatigue + naturalDrain - hours * activityRate) < .0001f,
                $"ten-minute towel costs ten minutes of fatigue at {fps} fps");
        }

        // Synthetic, distinct display times exercise the adapter without assuming game defaults.
        foreach (float seconds in new[] { 2f, 4f, 8f, 12f })
        {
            var local = WorkTiming.Calculate(.75f, seconds, 0f, false);
            Check(local.Duration == seconds && !local.NeedsRestore(seconds), $"keep native timer {seconds}s");
            Check(Math.Abs(local.ExtraHours(99) + seconds / Timeline.c_SecondsInHour - .75f) < .00001f,
                "cap at completion and exclude normal clock from costs");
            Check(Math.Abs(local.ExtraHours(seconds / 2) + seconds / 2 / Timeline.c_SecondsInHour - .375f) < .00001f,
                "cancel halfway pays half");
            var together = WorkTiming.Calculate(.75f, seconds, seconds / 2, true);
            Check(local.SecondsLeft == seconds && together.SecondsLeft == 2 &&
                WorkTiming.Calculate(.75f, seconds, seconds + .1f, false).SecondsLeft == 0,
                "breakdown countdown rounds up and stops at zero");
            Check(together.Duration == 2.25f && together.Elapsed == 1.125f && together.ExtraHours(2) == 0,
                "joining shared acceleration preserves progress and stops extra drain");
            Check(together.NeedsRestore(2.25f) && !together.NeedsRestore(8f) && together.NativeDuration == seconds,
                "restore only the current shared timer");
            var resumed = WorkTiming.Calculate(.75f, seconds, together.NativeElapsed(1.6875f), false);
            Check(resumed.Elapsed == seconds * .75f && resumed.ExtraHours(resumed.Elapsed) == 0 && resumed.ExtraHours(0) == 0,
                "leaving shared acceleration preserves progress and ignores pauses and resets");
        }
        Check(WorkTiming.Calculate(1, 3, 0, false).ExtraHours(3) > .98f,
            "native timer matching the server rate still charges solo costs");
        Check(WorkTiming.Calculate(0, 0, 0, false) == default, "ignore inactive work timers");
        Check(WorkTiming.Calculate(0, 2, 0, false) == default &&
              WorkTiming.Calculate(1, 0, 0, false) == default, "require both work cost and duration");
    }

    public static void ClothingPackets()
    {
        foreach (bool female in new[] { false, true })
        foreach (bool mask in new[] { false, true })
        {
            var outfit = new ClothingData { m_Female = female, m_Respirator = mask, m_Body2 = "coat" };
            var copy = outfit.GetCopy();
            Check(copy.Equals(outfit), "appearance copy");
            copy.m_Female = !female;
            Check(!copy.Equals(outfit), "survivor change triggers resend");
            var writer = new NetDataWriter();
            writer.Put(outfit);
            writer.Put(42);
            var reader = new NetDataReader(writer.CopyData());
            var received = reader.GetClothingData();
            Check(received.Equals(outfit) && reader.GetInt() == 42 && reader.AvailableBytes == 0,
                $"survivor packet female={female} mask={mask}");
        }
    }

    public static void ExitSaving()
    {
        var exitSave = new ExitSave();
        Check(exitSave.Begin(0) && !exitSave.Begin(1), "ignore repeated quit");
        Check(exitSave.Tick(2, true) == ExitSave.Step.Wait, "wait for existing autosave");
        exitSave.Complete(true);
        Check(exitSave.Tick(3, false) == ExitSave.Step.Request &&
              exitSave.Tick(4, false) == ExitSave.Step.Wait, "request one fresh exit save");
        exitSave.Complete(true);
        Check(exitSave.Tick(5, true) == ExitSave.Step.Wait &&
              exitSave.Tick(6, false) == ExitSave.Step.Leave &&
              exitSave.Tick(7, false) == ExitSave.Step.Wait, "leave once after save finishes");
        exitSave.Begin(10);
        exitSave.Tick(11, false);
        exitSave.Complete(false);
        Check(exitSave.Tick(12, false) == ExitSave.Step.Failed, "stay connected on failure");
        exitSave.Begin(20);
        exitSave.Tick(21, false);
        Check(exitSave.Tick(30020, true) == ExitSave.Step.TimedOut, "bound exit wait");
        exitSave.Complete(true);
        Check(exitSave.Tick(30021, false) == ExitSave.Step.Wait && exitSave.Begin(30022), "ignore late callback and allow retry");
        exitSave.Tick(30023, false);
        exitSave.Cancel();
        exitSave.Complete(true);
        Check(exitSave.Tick(30024, false) == ExitSave.Step.Wait, "cancel on remote disconnect");
    }

    public static void Running()
    {
        foreach (int fps in new[] {30, 60, 120})
        {
            var gait = new RunCycle();
            float dt = 1f / fps;
            for (int i=0; i<fps; i++) gait.Advance(2.6f, 1, true, dt);
            Check(gait.Weight == 0, $"walk at {fps} fps");
            for (int i=0; i<fps; i++)
            {
                float before = gait.Weight;
                gait.Advance(5.8f, 1, true, dt);
                if (gait.Weight < before || gait.Weight-before > 10*dt) throw new Exception("abrupt run blend");
            }
            Check(gait.Weight > .99f, $"run at {fps} fps");
            for (int i=0; i<fps; i++) gait.Advance(2.6f, 1, true, dt);
            Check(gait.Weight < .01f, $"return to walk at {fps} fps");
            for (int i=0; i<fps; i++) gait.Advance(i%(fps/10)==0 ? 2.6f*fps/10 : 0, 1, true, dt);
            Check(gait.Weight < .1f, $"10 Hz walk packets at {fps} fps");
            for (int i=0; i<fps; i++) gait.Advance(6, -1, true, dt);
            Check(gait.Weight < .01f, "no backwards sprint");
            gait.Advance(6, 1, true, dt);
            gait.Advance(6, 1, false, dt);
            Check(gait.Weight == 0, "special poses override running");
        }
        var stride = Enumerable.Range(0, 1001).Select(i => RunCycle.Sample(i/1000f)).ToArray();
        Check(Enumerable.Range(0,1000).Select(i => RunCycle.Contact(i/1000f)).Distinct().SequenceEqual(new[]{-1,0,1}),
            "two alternating foot contacts per cycle");
        Check(stride[0] == stride[^1] && stride.All(p => p.Thigh > p.Shin && p.Forearm > p.Arm),
            "continuous stride with forward knees and bent elbows");
    }

    public static void CabinIdentity()
    {
        string Cabin(int seed, string scene, float x, float z) =>
            FrostBoundClient.TransitionIdentity.Create(seed, scene, x, 2f, z);
        var cabin = Cabin(23, "CoastalRegion", 10, -4);
        var asset = TransitionIdentity.LoadTarget("FishingCabinC_" + cabin, out var entrance);
        Check(asset == "FishingCabinC" && entrance == cabin &&
            TransitionIdentity.MapArrival(asset, asset, entrance) == "FishingCabinC_" + cabin &&
            TransitionIdentity.MapArrival("FishingCabinC_local", asset, entrance) == "FishingCabinC_" + cabin &&
            TransitionIdentity.MapArrival("LakeRegion", asset, entrance) == "LakeRegion", "direct cabin teleport identity");
        Check(TransitionIdentity.LoadTarget("LakeRegion", out var regionDoor) == "LakeRegion" && regionDoor == "" &&
            TransitionIdentity.LoadTarget("Region_Subscene", out _) == "Region_Subscene", "ordinary map teleport");
        const string hostCabin = "FishingCabinC_pePm3xZz-ppx8A-kVAqP-J4CDn-5fv5DWeMEoqo";
        const string guestCabin = "FishingCabinC_AU4Slmug-uV338-PInU7-fRVVs-qkHElrEjEKP4";
        string Arrive(string local, string door) =>
            FrostBoundClient.TransitionIdentity.NetworkScene(local, "FishingCabinC", door);
        Check(Arrive(hostCabin, cabin) == "FishingCabinC_" + cabin &&
            Arrive(hostCabin, cabin) == Arrive(guestCabin, cabin), "same physical door across local cabin saves");
        Check(Arrive(hostCabin, cabin) != Arrive(guestCabin, Cabin(23, "CoastalRegion", 15, -4)),
            "separate cabins sharing one template");
        Check(Arrive("CoastalRegion", cabin) == "CoastalRegion" && Arrive(hostCabin, "") == hostCabin &&
            Arrive("FishingCabinA_other", cabin) == "FishingCabinA_other", "unrelated loads retain their own identity");
        Check(Guid.TryParseExact(cabin, "D", out _) && cabin == Cabin(23, "CoastalRegion", 9.9999f, -4.001f), "same cabin despite position noise");
        Check(cabin != Cabin(23, "CoastalRegion", 11, -5), "equal coordinate sums keep cabins separate");
        Check(cabin != Cabin(23, "LakeRegion", 10, -4) && cabin != Cabin(24, "CoastalRegion", 10, -4), "distinct regions and worlds");
    }

    public static void Wildlife()
    {
        using var server = TestWorld.CreateServer();
        var rules=server.m_Rules;
        var regions=rules.m_SpawnRegionBySceneByGUID.Values.SelectMany(x=>x.Values).ToList();
        Check(regions.Count==1093,"1093 regions from official Sandbox");
        Check(regions.Count(r=>r.GetDifficulty("Interloper").MaxDay>0)>0 && regions.All(r=>r.GetDifficulty("Misery").MaxNight==r.GetDifficulty("Stalker").MaxNight),"population fallback");
        int n=0;
        foreach(string mode in new[]{"Stalker","Voyageur","Pilgrim","Interloper","Misery"}) {
            var scene=new SceneData{m_SceneName=mode};
            foreach(var r in regions){
                var sp=new SpawnRegionInstance{m_Data=r};
                sp.OnAnimalDied(12f,mode);
                scene.m_AnimalSpawners.Add(n.ToString(),sp);
                n++;
            }
            Check(scene.SaveToFile(server),mode+" write");
            var saved=FilesManager.LoadSceneFromFile(mode,server);
            Check(saved.SpawnRegions.Count==regions.Count && saved.SpawnRegions.Select((s,i)=>s.NextRespawnAllowed==12f+regions[i].GetRespawnTime(mode)).All(x=>x),mode+" exact timers");
        }
        Console.WriteLine("Round trips: "+n);
    }

    public static void Persistence()
    {
        using var server = TestWorld.CreateServer();
        var map=new SceneData{m_SceneName="LakeRegion"};
        map.SetupAnimalSpawns(server);
        var moose=map.m_AnimalSpawners.Values.First(s=>s.m_Data.GUID=="3852e72a-c8b7-48ac-8ef5-4812ca58f58a");
        moose.OnAnimalDied(12f,"Stalker");
        map.m_Containers["box"]="first";
        map.m_Harvestables.Add("fresh",new HarvestableData{m_GUID="fresh",m_RespawnIn=26});
        map.m_Harvestables.Add("expired",new HarvestableData{m_GUID="expired",m_RespawnIn=1});
        server.m_Timeline.m_ElapsedInGameHours=2;
        server.m_Timeline.m_Time=600;
        server.m_ScenesData.m_LoadedScenes.Add(map.m_SceneName,map);
        Check(server.SaveToFile(),"world save");
        map.m_Containers["box"]="second";
        Check(server.SaveToFile(),"world overwrite");
        var loaded=new SceneData(FilesManager.LoadSceneFromFile("LakeRegion",server),server);
        Check(loaded.m_Containers["box"]=="second" && float.IsPositiveInfinity(loaded.m_AnimalSpawners[moose.m_Data.GUID].m_NextRespawnAllowed),"moose and container");
        Check(loaded.m_Harvestables.ContainsKey("fresh") && !loaded.m_Harvestables.ContainsKey("expired"),"harvest units");
        string root=FilesManager.s_SaveDirectory;
        File.WriteAllText(root+"/23/Scenes/LakeRegion","{");
        Check(FilesManager.LoadSceneFromFile("LakeRegion",server).Containers["box"]=="first","corrupt primary recovery");
        Directory.CreateDirectory(root+"/backup");
        Directory.CreateDirectory(root+"/24");
        File.WriteAllText(root+"/24/ServerData","{");
        Check(FilesManager.GetServerSavesList().Single().Seed==23,"skip junk and corrupt files");
        FilesManager.s_SaveDirectory=root+"/24/ServerData";
        server.m_ScenesData.UnloadScene(server,"LakeRegion");
        Check(server.m_ScenesData.m_LoadedScenes.ContainsKey("LakeRegion"),"failed writes retain scene");
    }

    public static void Reservations()
    {
        var p=new PickupReservations();
        Check(p.Reserve(1,"a","")==null,"reject empty gear IDs");
        var id=p.Reserve(1,"a","coat");
        Check(p.Reserve(2,"b","coat")!=null && p.Reserve(2,"a","boots")!=null,
            "allow independent pickups across scenes and items");
        Check(id!=null && p.Reserve(2,"a","coat")==null,"exclusive pickup");
        Check(!p.Complete(2,"a",id,out _) && !p.Complete(1,"b",id,out _) && p.Complete(1,"a",id,out var guid) && guid=="coat" && !p.Complete(1,"a",id,out _),"single valid confirmation");
        id=p.Reserve(1,"a","coat");
        p.Cancel(1);
        Check(!p.Complete(1,"a",id,out _) && p.Reserve(2,"a","coat")!=null,"disconnect releases gear");
    }

    public static void CharacterIdentity()
    {
        Check(!FilesManager.MatchesCharacter("ALFA_123","BETA_23") && !FilesManager.MatchesCharacter("ALFA_-1234567890","ALFA_1234567890") && !FilesManager.MatchesCharacter("ALFA_23","BETA_23") && FilesManager.MatchesCharacter("BETA_23","Beta_23"),"exact world and seed");

        using (var first = new Server(new ServerConfig
            { m_Seed = 23, m_WorldName = "Kış Kampı", m_ServerName = "Alpha" }))
        {
            Check(first.SaveToFile(), "save world under its own name");
        }
        using (var reopened = new Server(new ServerConfig { m_Seed = 23, m_ServerName = "Bravo" }))
        {
            var config = reopened.m_Config;
            Check(config.m_ServerName == "Bravo" && config.CharacterLabel(23) == "Kış Kampı_23",
                "rehosting changes only the server name");
            var packet = new NetDataWriter();
            packet.PutSession(config, new GameRules { m_PVP = true });
            var guest = new NetDataReader(packet).GetSession();
            Check(guest.Config.m_ServerName == "Bravo" && guest.Config.CharacterLabel(23) == "Kış Kampı_23" &&
                guest.Rules.m_PVP, "guest receives the same character key and the current server title");
            var legacyGuest = new NetDataReader(packet);
            Check(legacyGuest.GetConfig().m_ServerName == "Kış Kampı" && legacyGuest.GetRules().m_PVP,
                "older guests retain their original character key and rules");
            Check(reopened.SaveToFile(), "save again after choosing another server name");
        }
        var saved = FilesManager.GetServerSavesList().Single();
        Check(saved.Save.GetWorldName(saved.Seed) == "Kış Kampı" && saved.Save.ServerName == "Bravo",
            "the save picker keeps the world name and suggests the last lobby name");

        // Existing saves had only ServerName. Changing it on first load must
        // still find the same character on all later loads.
        using (var old = new Server(new ServerConfig { m_Seed = -42, m_ServerName = "Old Camp" }))
        {
            var legacy = old.Save();
            legacy.WorldName = null;
            Check(FilesManager.SaveServerToFile(legacy, old), "write legacy world");
            var packet = new NetDataWriter();
            packet.Put(old.m_Config);
            packet.Put(new GameRules());
            Check(new NetDataReader(packet).GetSession().Config.CharacterLabel(-42) == "Old Camp_-42",
                "new guests can read an old host packet without a lobby title");
        }
        foreach (string title in new[] { "New lobby", "Another lobby" })
        {
            using var host = new Server(new ServerConfig { m_Seed = -42, m_ServerName = title });
            Check(host.m_Config.CharacterLabel(-42) == "Old Camp_-42" &&
                host.m_Config.m_ServerName == title && host.SaveToFile(), "legacy character survives " + title);
        }
    }

}

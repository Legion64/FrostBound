using System.Net;
using System.Runtime.InteropServices;
using FrostBound;
using FrostBoundServer;
using LiteNetLib;
using LiteNetLib.Utils;

static class RoomCheck
{
    public static void Invites(Action<bool,string> check)
    {
        const ulong lobby = 0x018600000000002A;
        string command = SteamInvite.Connect(lobby, 1);
        check(command == $"+connect_lobby {lobby}", "publish only the lobby ID");
        check(SteamInvite.Connect(0, 1) == "" && SteamInvite.Connect(lobby, RoomTransport.Capacity) == "",
            "clear join information outside a joinable room");
        check(SteamInvite.Parse($"tld.exe -flag {command}".Split(' ')) == lobby, "launch from invite");
        check(SteamInvite.Parse(new[] { "tld.exe", command }) == lobby, "launcher passed a quoted invite");
        foreach (string invalid in new[] { "+connect_lobby", "+connect_lobby 0", "+connect_lobby 76561198000000001",
                     "+connect_lobby -1", "+connect_lobby 18446744073709551616", $"+connect {lobby}" })
            check(SteamInvite.Parse(invalid.Split(' ')) == 0, "reject " + invalid);

        byte[] payload = new byte[264];
        BitConverter.GetBytes(lobby).CopyTo(payload, 0);
        System.Text.Encoding.UTF8.GetBytes(command).CopyTo(payload, 8);
        var pin = System.Runtime.InteropServices.GCHandle.Alloc(payload, System.Runtime.InteropServices.GCHandleType.Pinned);
        try
        {
            var data = pin.AddrOfPinnedObject();
            check(SteamInvite.Read(333, data, 16) == lobby, "accepted Steam lobby invite");
            check(SteamInvite.Read(337, data, 264) == lobby, "accepted Steam rich presence invite");
            check(SteamInvite.Read(503, data, 16) == 0 && SteamInvite.Read(333, data, 8) == 0 &&
                SteamInvite.Read(337, data, 16) == 0, "ignore unsolicited or incomplete callbacks");

            var inbox = new SteamInvite.Inbox();
            inbox.Accept(SteamInvite.Parse(command.Split(' ')));
            check(inbox.Take(false, false) == 0 && inbox.Pending == lobby, "keep launch invite through disclaimer");
            check(inbox.Take(true, true) == 0 && inbox.Pending == lobby, "profile or modal blocks join");
            check(inbox.Take(true, false) == lobby && inbox.Take(true, false) == 0, "one join after startup");

            var message = Marshal.AllocHGlobal(24);
            try
            {
                Marshal.WriteInt32(message, 4, 337);
                Marshal.WriteIntPtr(message, 8, data);
                Marshal.WriteInt32(message, 16, 264);
                inbox.Observe(message);
                inbox.Observe(message);
                check(inbox.Take(false, true) == 0 && inbox.Pending == lobby, "never interrupt an active game");
                check(inbox.Take(true, false) == lobby && inbox.Pending == 0, "one join on return to menu");
                inbox.Accept(lobby);
                Marshal.WriteInt32(message, 4, 333);
                Marshal.WriteInt32(message, 16, 16);
                Marshal.WriteInt64(data, (long)lobby + 1);
                inbox.Observe(message);
                inbox.Discard(lobby);
                check(inbox.Take(true, false) == lobby + 1, "ignore stale duplicate without losing newer invite");
                Marshal.WriteInt32(message, 4, 1014);
                inbox.Observe(message);
                check(inbox.LaunchChanged() && !inbox.LaunchChanged(), "read updated Steam launch arguments once");
            }
            finally { Marshal.FreeHGlobal(message); }
        }
        finally { pin.Free(); }
    }

    public static void InviteResolution(Action<bool,string> check)
    {
        const ulong id = 0x018600000000002A;
        var locked = new RoomTransport.Lobby("ABCDEFGHJK", 1, true, "Lake", id, 42);
        var other = locked with { Id = id + 1, Locked = false };
        check(SteamInvite.SelectLobby(id, new[] { other, locked }) == locked, "match invite by ID despite identical codes");
        check(SteamInvite.SelectLobby(id, new[] { other }) == null, "expired invite cannot switch rooms");
        check(SteamInvite.SelectLobby(id, new[] { locked with { Players = RoomTransport.Capacity } }) == null,
            "room filled after invite");
        check(SteamInvite.SelectLobby(id, Array.Empty<RoomTransport.Lobby>()) == null, "closed invite");

        var data = Marshal.AllocHGlobal(24);
        try
        {
            Marshal.WriteInt64(data, (long)id);
            Marshal.WriteInt64(data, 8, (long)id);
            Marshal.WriteByte(data, 16, 1);
            check(SteamInvite.LobbyUpdate(id, 505, data, 24) == true, "invited lobby data ready");
            check(SteamInvite.LobbyUpdate(id + 1, 505, data, 24) == null, "ignore other lobby updates");
            check(SteamInvite.LobbyUpdate(id, 505, data, 16) == null &&
                SteamInvite.LobbyUpdate(id, 504, data, 24) == null &&
                SteamInvite.LobbyUpdate(id, 505, IntPtr.Zero, 24) == null, "ignore incomplete or unrelated events");
            Marshal.WriteByte(data, 16, 0);
            check(SteamInvite.LobbyUpdate(id, 505, data, 24) == false, "failed lookup terminates request");
            Marshal.WriteInt64(data, 8, 42);
            check(SteamInvite.LobbyUpdate(id, 505, data, 24) == null, "ignore member updates");
        }
        finally { Marshal.FreeHGlobal(data); }
    }

    public static void Run(Action<bool,string> check)
    {
        using var s = new Server(new DataStr.ServerConfig{m_Seed=41,m_ServerName="RoomTest",m_GameMode="Sandbox"});
        s.StartServer(0,maxPlayers:RoomTransport.Capacity,loopbackMtu:RoomTransport.Mtu);
        check(s.m_Instance.LocalPort>0 && !s.m_Instance.IPv6Enabled,"local game endpoint");
        var managers = new List<NetManager>();
        var ready = new HashSet<string>();
        var replies = new Dictionary<string,string>();
        void Command(NetPeer sender, string command)
        {
            var packet = new NetDataWriter();
            packet.Put((int)Packet.Type.ClientChatMessage);
            packet.Put(command);
            sender.Send(packet, DeliveryMethod.ReliableOrdered);
        }
        var ids = new HashSet<int>();
        var outfits = new Dictionary<string,string>();
        NetManager Player(string name)
        {
            var listener = new EventBasedNetListener();
            var client = new NetManager(listener){IPv6Enabled=false,MtuOverride=RoomTransport.Mtu};
            listener.NetworkReceiveEvent += (peer,r,c,d)=>{
                var type = (Packet.Type)r.GetInt();
                if (type == Packet.Type.ClientClothing)
                {
                    var outfit = r.GetClothingData();
                    if (d != DeliveryMethod.ReliableOrdered) throw new Exception("unreliable clothing");
                    outfits[name] = $"{r.GetInt()}:{outfit.m_Body}:{outfit.m_Pants}";
                }
                if (type==Packet.Type.Welcome)
                {
                    ids.Add(r.GetInt());
                    var w=new NetDataWriter();
                    w.Put((int)Packet.Type.Welcome); w.Put(name);
                    peer.Send(w,DeliveryMethod.ReliableOrdered);
                }
                if (type==Packet.Type.CFG)
                {
                    if (r.GetConfig().m_Seed!=41 || r.GetRules()==null) throw new Exception("bad config");
                    ready.Add(name);
                }
                if (type==Packet.Type.ClientChatMessage)
                {
                    if (r.GetInt()==-1) replies[name] = r.GetString();
                    else
                    {
                        if (r.GetString()!=new string('a',4000)) throw new Exception("chat mismatch");
                        ready.Add("chat-"+name);
                    }
                }
                r.Recycle();
            };
            if (!client.Start(IPAddress.Loopback,IPAddress.IPv6Loopback,0)) throw new Exception("bind");
            managers.Add(client);
            return client;
        }
        void Wait(Func<bool> done, string label, int millis=8500)
        {
            var until = Environment.TickCount64+millis;
            while(!done() && Environment.TickCount64<until)
            {
                foreach(var client in managers) client.PollEvents();
                s.m_Instance.PollEvents();
                Thread.Sleep(3);
            }
            check(done(),label);
        }

        try
        {
            var me=Player("Owner");
            s.ExpectRoomOwner(me.LocalPort);
            var owner=me.Connect("127.0.0.1",s.m_Instance.LocalPort,s.SessionKey);
            Wait(()=>ready.Contains("Owner"),"local host login + game config");
            var password = Guid.NewGuid().ToString("N");
            using var voiceHost = new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback,0));
            using var voiceGuest = new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback,0));
            int Port(System.Net.Sockets.UdpClient udp) => ((IPEndPoint)udp.Client.LocalEndPoint!).Port;
            using var host=new RoomTransport(new SimulatedSteam(),s.m_Instance.LocalPort,password:password,lobbyName:"Çamlık",voicePort:Port(voiceHost),sessionKey:s.SessionKey);
            s.RemoveRoomGuest=host.RemoveGuest;
            using var open=new RoomTransport(new SimulatedSteam(),s.m_Instance.LocalPort,lobbyName:"Valley",sessionKey:Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            Wait(()=>open.Online,"public host registration");
            Wait(()=>host.Online,"authenticated host registration");
            using var search = new RoomTransport(new SimulatedSteam(),0);
            Wait(()=>search.Results?.Length==2,"list both lobbies");
            check(search.Results!.Any(x=>x.Name=="Çamlık" && x.Locked && x.Players==1) &&
                  search.Results.Any(x=>x.Name=="Valley" && !x.Locked),"list access and occupancy");
            RoomTransport.Lobby FromInvite(RoomTransport source)
            {
                var command = SteamInvite.Connect(source.LobbyId, source.Players);
                var id = SteamInvite.Parse(command.Split(' '));
                return SteamInvite.SelectLobby(id, search.Results) ?? throw new Exception("Invite did not resolve");
            }
            var locked = FromInvite(host);
            var unlocked = FromInvite(open);
            check(locked.Locked && !unlocked.Locked && locked.Id != unlocked.Id, "invited rooms preserve access mode");
            using var guest = new RoomTransport(new SimulatedSteam(),me.LocalPort,unlocked);
            Wait(()=>guest.RelayCount==1,"open lobby SDR");
            check(guest.SessionKey == open.SessionKey && guest.SessionKey != host.SessionKey,"distinct keys for separate rooms");
            guest.Dispose();
            open.Dispose();
            using var denied = new RoomTransport(new SimulatedSteam(),me.LocalPort,locked,password:"wrong-password");
            Wait(()=>denied.Error.Contains("Password") && denied.LocalPort==0 && denied.SessionKey==null,"wrong password rejected");
            using var filtered = new RoomTransport(new SimulatedSteam(),0,filter:host.Code);
            Wait(()=>filtered.Results?.Length==1 && filtered.Results[0].Id==locked.Id,"exact code lookup");
            var code=host.Code.ToLowerInvariant().Insert(5,"-");
            check(RoomTransport.Normalize(code)==host.Code,"code normalization");
            var one=Player("First");
            var route = new SimulatedSteam();
            using var first=new RoomTransport(route,one.LocalPort,locked,password:password);
            Wait(()=>first.LocalPort>0 && first.RelayCount==1 && host.RelayCount==1,"SDR probe/response");
            var peer=one.Connect("127.0.0.1",first.LocalPort,first.SessionKey);
            Wait(()=>ready.Contains("First"),"relay game welcome and config");
            var two=Player("Second");
            var secondRoute=new SimulatedSteam();
            using var second=new RoomTransport(secondRoute,two.LocalPort,locked,password);
            Wait(()=>second.LocalPort>0 && second.RelayCount==1 && host.RelayCount==2,"two simultaneous SDR links");
            var other=two.Connect("127.0.0.1",second.LocalPort,second.SessionKey);
            Wait(()=>ready.Contains("Second"),"second guest game welcome and config");
            check(ids.Count==3 && s.m_Instance.ConnectedPeersCount==3, "distinct LiteNetLib IDs");
            Command(peer,"/ban Second");
            Wait(()=>replies.GetValueOrDefault("First")?.Contains("Only the room owner")==true,"guest cannot ban");
            Command(owner,"/kick Owner");
            Wait(()=>replies.GetValueOrDefault("Owner")?.Contains("yourself")==true,"cannot kick owner");
            var players = ids.Select(id => s.m_PlayersData.GetPlayer(id)).ToList();
            var firstGuest = players.Single(p => p.m_PlayerName == "First");
            var secondGuest = players.Single(p => p.m_PlayerName == "Second");
            check(!s.m_PlayersData.PlayerCanBeTrusted(firstGuest) && !s.m_PlayersData.PlayerCanBeTrusted(secondGuest)
                && s.m_PlayersData.PlayerCanBeTrusted(players.Single(p=>p.m_PlayerName=="Owner")),"only local host has admin rights");
            firstGuest.m_Scene = secondGuest.m_Scene = "CoastalRegion";
            var clothes = new NetDataWriter();
            clothes.Put((int)Packet.Type.ClientClothing);
            clothes.Put(new DataStr.ClothingData { m_Body="GEAR_WoolSweater", m_Pants="GEAR_Jeans" });
            peer.Send(clothes,DeliveryMethod.ReliableOrdered);
            Wait(()=>firstGuest.m_VisualData.m_ClothingData.m_Pants=="GEAR_Jeans","retain clothes during loading");
            firstGuest.SetGameplayState(DataStr.PlayerData.GamePlayState.Alive,s);
            Wait(()=>outfits.GetValueOrDefault("Second")==$"{firstGuest.m_PlayerID}:GEAR_WoolSweater:GEAR_Jeans","show clothes on scene entry");
            check(!outfits.ContainsKey("Owner"),"clothes stay in scene");
            var w=new NetDataWriter();
            w.Put((int)Packet.Type.ClientChatMessage);w.Put(new string('a',4000));
            peer.Send(w,DeliveryMethod.ReliableOrdered);
            Wait(()=>ready.Contains("chat-Second") && ready.Contains("chat-First"),"fragmented chat to second guest");
            ready.Remove("chat-First");
            other.Send(w,DeliveryMethod.ReliableOrdered);
            Wait(()=>ready.Contains("chat-First"),"fragmented chat from second guest");
            var voiceEndpoint = new IPEndPoint(IPAddress.Loopback, first.AttachVoice(Port(voiceGuest)));
            byte[] audioFrame = { 9,8,7,6 };
            voiceGuest.Send(audioFrame,audioFrame.Length,voiceEndpoint);
            Wait(()=>voiceHost.Available>0,"voice uplink");
            IPEndPoint? source = null;
            check(voiceHost.Receive(ref source).SequenceEqual(audioFrame) && IPAddress.IsLoopback(source!.Address),"voice on loopback");
            voiceHost.Send(audioFrame,audioFrame.Length,source!);
            Wait(()=>voiceGuest.Available>0,"voice downlink");
            check(voiceGuest.Receive(ref source).SequenceEqual(audioFrame),"voice separated from gameplay");
            using var occupied = new RoomTransport(new SimulatedSteam(),0);
            Wait(()=>occupied.Results?.Single().Players==3,"room occupancy");
            check(host.Group.Length == 24 && host.Group == first.Group && first.Group == second.Group &&
                !host.Group.Contains(host.Code) && host.Group != open.Group,"shared opaque Steam group");
            check(host.Players == 3 && first.Players == 3 && second.Players == 3,"presence includes all peers");
            var presence = Presence.Describe(first.Group,first.Players,true,"Mystery Lake");
            check(presence.Text == "FrostBound • Mystery Lake • 3/8" && presence.Size == "3" &&
                presence.Group == host.Group, "Steam region and occupancy");
            check(Presence.Describe(host.Group,1,false,"Old region").Text == "FrostBound • Lobby • 1/8",
                "lobby clears previous region");
            check(Presence.Describe(second.Group,2,true,"Gizemli Göl").Text == "FrostBound • Gizemli Göl • 2/8",
                "localized Steam region");
            check(Presence.Describe("",0,false,"Old region") == new Presence("FrostBound • Main Menu","",""),
                "menu clears Steam group and region");
            check(Presence.Describe("",0,true,"Private region") == new Presence("FrostBound","",""),
                "solo game keeps location private");
            route.Direct = true;
            Wait(()=>host.Players==2 && second.Players==2,"remaining guest sees lower presence count");
            Wait(()=>first.RelayCount==0 && host.RelayCount==1,"lost SDR link leaves other peer online");
            ready.Remove("chat-First");
            other.Send(w,DeliveryMethod.ReliableOrdered);
            Wait(()=>one.ConnectedPeersCount==0,"disconnected when SDR stays unavailable", 16000);
            check(!ready.Contains("chat-First") && second.RelayCount==1,"no alternate game path");
            var oldConnection=s.GetClient(secondGuest.m_PlayerID);
            Command(owner,"/kick second");
            Wait(()=>second.Error=="Kick" && host.RelayCount==0,"kick closes guest relay");
            second.Dispose();
            var renamed=Player("New Name");
            using var back=new RoomTransport(secondRoute,renamed.LocalPort,locked,password);
            Wait(()=>back.LocalPort>0,"kicked Steam account can rejoin");
            renamed.Connect("127.0.0.1",back.LocalPort,back.SessionKey);
            Wait(()=>ready.Contains("New Name"),"rejoin with changed name");
            replies.Remove("Owner");
            s.ModerateGuest(oldConnection,true);
            Wait(()=>replies.GetValueOrDefault("Owner")=="Player connection unavailable." && host.RelayCount==1,
                "stale Tab confirmation cannot ban a reconnected player");
            Command(owner,"/ban New Name");
            Wait(()=>back.Error=="Ban" && host.RelayCount==0,"ban closes guest relay");
            back.Dispose();
            using var blocked=new RoomTransport(secondRoute,one.LocalPort,locked,password);
            Wait(()=>blocked.Error=="Ban" && blocked.LocalPort==0,"same Steam account blocked before login");
            using var bad=new RoomTransport(new SimulatedSteam(),one.LocalPort,locked with { Owner = 0 });
            Wait(()=>bad.Error.Contains("not found") && bad.LocalPort==0,"wrong owner rejected");
            host.Dispose();
            using var closed=new RoomTransport(new SimulatedSteam(),one.LocalPort,locked,password:password);
            Wait(()=>closed.Error.Contains("not found") && closed.LocalPort==0,"closed room rejected");
        }
        finally { foreach(var m in managers) m.Stop(); }
    }
}

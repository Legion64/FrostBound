using System.Net;
using System.Numerics;
using FrostBoundServer;
using LiteNetLib;
using LiteNetLib.Utils;
using static Assertions;
using FrostBound;

sealed class VirtualPlayer : IDisposable
{
    readonly TestWorld world;
    readonly string name;
    readonly NetManager client;
    NetPeer peer;
    int id = -1;
    bool ready;
    int arrivals;
    public int Arrivals => arrivals;
    public int Teleports { get; private set; }
    public string Origin { get; private set; }
    public (string Scene, Vector3 Position)? OutdoorReturn { get; private set; }
    public Vector3 SpawnPosition { get; private set; }
    public Dictionary<int, HeldGear> ObservedGear { get; } = new();
    public Dictionary<int, float> ObservedTilt { get; } = new();
    public Dictionary<int, string> OpenStoves { get; } = new();
    public List<string> Broken { get; } = new();
    bool? interactionGranted;
    HeldGear held = HeldGear.Empty;
    public NetworkSimulator Network { get; } = new();
    public DataStr.PlayerData State => world.Server.m_PlayersData.GetPlayer(id);
    public int Roster { get; private set; }
    public int RosterReplies { get; private set; }
    public bool Pvp { get; private set; }
    public string Error { get; private set; }
    public string Destination { get; private set; }
    public Vector3 Location { get; private set; }
    public int PickupReplies { get; private set; }
    public string Token { get; private set; }
    public string Gear { get; private set; }
    public string Guid { get; private set; }

    public VirtualPlayer(TestWorld world, string name)
    {
        this.world = world;
        this.name = name;
        var listener = new EventBasedNetListener();
        client = new NetManager(listener) { IPv6Enabled = false, MtuOverride = 1120 };
        listener.NetworkReceiveEvent += (_, reader, _, delivery) =>
        {
            try { Receive(reader, delivery); }
            finally { reader.Recycle(); }
        };
    }

    public void Join()
    {
        if (!client.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0))
            throw new IOException("Cannot bind virtual player");
        peer = client.Connect("127.0.0.1", Network.Port, world.Server.SessionKey);
        world.Wait(() => ready, name + " handshake");
        EnterScene(TestWorld.Lake);
    }

    public void EnterScene(string scene, (string Scene, Vector3 Position)? outdoor = null)
    {
        int previous = arrivals;
        Send(Packet.Type.ClientLoadedScene, w =>
        {
            w.Put(scene);
            if (outdoor is { } exit)
            {
                w.Put(exit.Scene);
                w.Put(exit.Position);
            }
        });
        world.Wait(() => arrivals > previous && State.m_Scene == scene &&
            State.m_GamePlayState == DataStr.PlayerData.GamePlayState.Alive, name + " entering " + scene);
    }

    public void Poll()
    {
        Network.Poll(world.Server.m_Instance.LocalPort, client.LocalPort);
        client.PollEvents();
    }

    public void Disconnect()
    {
        peer.Disconnect();
        world.Wait(() => world.Server.GetClient(id) == null, name + " disconnect");
    }

    public void Send(Packet.Type type, Action<NetDataWriter> payload = null)
    {
        var writer = new NetDataWriter();
        writer.Put((int)type);
        payload?.Invoke(writer);
        peer.Send(writer, DeliveryMethod.ReliableOrdered);
    }

    public void Chat(string text)
    {
        Error = Destination = null;
        Send(Packet.Type.ClientChatMessage, w => w.Put(text));
    }

    public void RequestPickup(string guid) => Send(Packet.Type.ClientPickUpGear, w => w.Put(guid));
    public bool TryInteract(string guid)
    {
        interactionGranted = null;
        Send(Packet.Type.ClientTryInteract, w => { w.Put(guid); w.Put(true); });
        world.Wait(() => interactionGranted.HasValue, name + " interaction result");
        return interactionGranted.Value;
    }
    public void Confirm(string token) => Send(Packet.Type.PickupResult, w => { w.Put(token); w.Put(true); });
    public void Sleep(bool sleeping) => Send(Packet.Type.ClientAction, w => w.Put(sleeping ? 7 : 0));

    public bool Hold(string item, bool burning = false, bool highBeam = false,
        BowPose bow = BowPose.Empty, bool hardened = false)
    {
        if (!HeldGear.Update(ref held, item, burning, highBeam, bow, hardened)) return false;
        Send(Packet.Type.ClientHoldigGear, w => { w.Put(held.Name); w.Put(held.Variant); });
        return true;
    }

    void Receive(NetDataReader reader, DeliveryMethod delivery)
    {
        var type = (Packet.Type)reader.GetInt();
        switch (type)
        {
            case Packet.Type.Welcome:
                id = reader.GetInt();
                Send(Packet.Type.Welcome, w => w.Put(name));
                break;
            case Packet.Type.CFG:
            case Packet.Type.ServerConfigUpdated:
                var (config, rules) = reader.GetSession();
                Check(config.m_Seed == 23 && config.m_ServerName == "Test" &&
                    config.CharacterLabel(config.m_Seed) == "Camp_23", name + " sandbox config");
                Pvp = rules.m_PVP;
                if (type == Packet.Type.CFG) ready = true;
                break;
            case Packet.Type.ClientRequestRespawn:
                SpawnPosition = reader.GetVector3();
                reader.GetQuaternion();
                reader.GetBool();
                arrivals++;
                FrostBoundClient.SceneTransition.ConfirmSpawn(SpawnPosition,
                    reviver => Send(Packet.Type.ClientRevived, w => w.Put(reviver)),
                    position => Send(Packet.Type.ClientPosition, w => w.Put(position)));
                break;
            case Packet.Type.Roster:
                Check(delivery == DeliveryMethod.ReliableOrdered, "reliable ordered roster reply");
                RosterReplies++;
                Roster = reader.GetInt();
                for (int i = 0; i < Roster; i++)
                {
                    reader.GetInt(); reader.GetString(); reader.GetString(); reader.GetInt();
                }
                Check(reader.AvailableBytes == Roster * sizeof(int), "one ping per Tab roster row");
                for (int i = 0; i < Roster; i++) Check(reader.GetInt() >= 0, "nonnegative round-trip milliseconds");
                break;
            case Packet.Type.Teleport:
                Teleports++;
                Origin = reader.GetString();
                Destination = reader.GetString();
                Location = reader.GetVector3();
                OutdoorReturn = reader.AvailableBytes == 0 ? null : (reader.GetString(), reader.GetVector3());
                break;
            case Packet.Type.ClientHoldigGear:
                Check(delivery == DeliveryMethod.ReliableOrdered, "gear changes must arrive in order");
                int sender = reader.GetInt();
                ObservedGear[sender] = new HeldGear(reader.GetString(), reader.GetInt());
                break;
            case Packet.Type.ClientTilt:
                int tilted = reader.GetInt();
                ObservedTilt[tilted] = reader.GetFloat();
                break;
            case Packet.Type.ClientAction:
                Check(delivery == DeliveryMethod.ReliableOrdered, "action changes must arrive in order");
                int actor = reader.GetInt();
                reader.GetInt();
                if (reader.AvailableBytes > 0) OpenStoves[actor] = reader.GetString(64);
                else OpenStoves.Remove(actor);
                break;
            case Packet.Type.ClientScene:
                int player = reader.GetInt();
                if (!reader.GetBool()) OpenStoves.Remove(player);
                break;
            case Packet.Type.ClientBreakDown:
                Broken.Add(reader.GetString());
                break;
            case Packet.Type.ClientTryInteract:
                interactionGranted = reader.GetBool();
                break;
            case Packet.Type.ClientChatMessage:
                if (reader.GetInt() == -1) Error = reader.GetString();
                break;
            case Packet.Type.ClientPickUpGear:
                PickupReplies++;
                Token = Guid = Gear = null;
                if (!reader.GetBool()) break;
                Gear = reader.GetString();
                reader.GetString(); reader.GetBool(); reader.GetFloat();
                reader.GetString(); reader.GetFloat(); reader.GetInt();
                Guid = reader.GetString();
                Token = reader.GetString();
                Check(!string.IsNullOrEmpty(Token) && reader.AvailableBytes == 0, "pickup packet layout");
                break;
        }
    }

    public void Dispose()
    {
        client.Stop();
        Network.Dispose();
    }
}

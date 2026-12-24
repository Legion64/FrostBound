using Il2Cpp;
using LiteNetLib;
using LiteNetLib.Utils;
using FrostBoundClient;
using FrostBoundServer;

namespace FrostBound
{
    public class Client : IDisposable
    {
        public static int m_ConnectPort = 37855;
        public static int m_LocalPort = 37856;
        public static int m_Protocol = 1;

        public class DelayedPackage
        {
            public int m_PackID = 0;
            public NetDataReader m_Reader = null;

            public DelayedPackage(int PackID, NetDataReader Reader)
            {
                m_PackID = PackID;
                m_Reader = Reader;
            }
        }

        public delegate void PacketHandler(NetDataReader Reader);
        public static Dictionary<int, PacketHandler> s_packetHandlers = new Dictionary<int, PacketHandler>()
        {
            { (int)Packet.Type.Welcome, ClientHandle.Welcome },
            { (int)Packet.Type.CFG, ClientHandle.ServerConfig },
            { (int)Packet.Type.ClientPosition, ClientHandle.ClientPosition },
            { (int)Packet.Type.ClientRotation, ClientHandle.ClientRotation },
            { (int)Packet.Type.ClientScene, ClientHandle.ClientSceneNotification },
            { (int)Packet.Type.ClientHoldigGear, ClientHandle.ClientHoldingGear },
            { (int)Packet.Type.ClientCrouch, ClientHandle.ClientCrouch },
            { (int)Packet.Type.ClientAction, ClientHandle.ClientAction },
            { (int)Packet.Type.ClientFire, ClientHandle.ClientFire },
            { (int)Packet.Type.ClientDamageOtherClient, ClientHandle.ClientDamagesMe },
            { (int)Packet.Type.ClientProjectile, ClientHandle.ClientProjectile },
            { (int)Packet.Type.KillFeedMessage, ClientHandle.KillFeedMessage },
            { (int)Packet.Type.ClientProjectileThrow, ClientHandle.ClientProjectileThrow },
            { (int)Packet.Type.ClientName, ClientHandle.ClientName },
            { (int)Packet.Type.ClientRequestRespawn, ClientHandle.ClientRequestRespawn },
            { (int)Packet.Type.ClientInjectedItem, ClientHandle.ClientInjectedItem },
            { (int)Packet.Type.ClientRemoveInjectedItem, ClientHandle.ClientRemoveInjectedItem },
            { (int)Packet.Type.ClientGettingDamage, ClientHandle.ClientGettingDamage },
            { (int)Packet.Type.ClientSendGear, ClientHandle.ClientSendGear },
            { (int)Packet.Type.ClientPickUpGear, ClientHandle.ClientPickUpGear },
            { (int)Packet.Type.ClientRemoveGear, ClientHandle.ClientRemoveGear },
            { (int)Packet.Type.ClientOpenableInteraction, ClientHandle.ClientOpenableInteraction },
            { (int)Packet.Type.ClientClothing, ClientHandle.ClientClothing },
            { (int)Packet.Type.ClientZoneUpdated, ClientHandle.ClientZoneUpdated },
            { (int)Packet.Type.ClientGameModeTimer, ClientHandle.ClientGameModeTimer },
            { (int)Packet.Type.ClientHUDSideBar, ClientHandle.ClientHUDSideBar },
            { (int)Packet.Type.ClientHUDSideBarUpdate, ClientHandle.ClientHUDSideBarUpdate },
            { (int)Packet.Type.ClientFreeze, ClientHandle.ClientFreeze },
            { (int)Packet.Type.ServerConfigUpdated, ClientHandle.ServerConfigUpdated },
            { (int)Packet.Type.ServerChangesMap, ClientHandle.ServerChangesMap },
            { (int)Packet.Type.ServerLeaders, ClientHandle.ServerLeaders },
            { (int)Packet.Type.ClientTryInteract, ClientHandle.ClientTryInteract },
            { (int)Packet.Type.ClientInVehicle, ClientHandle.ClientInVehicle },
            { (int)Packet.Type.ClientStatusMessage, ClientHandle.ClientStatusMessage },
            { (int)Packet.Type.ClientDeathPackAdded, ClientHandle.ClientDeathPackAdded },
            { (int)Packet.Type.ClientDeathPackRemoved, ClientHandle.ClientDeathPackRemoved },
            { (int)Packet.Type.ClientContainerOpen, ClientHandle.ClientContainerOpen },
            { (int)Packet.Type.ServerContainerDataArrived, ClientHandle.ServerContainerDataArrived },
            { (int)Packet.Type.ClientContainerStateUpdated, ClientHandle.ClientContainerStateUpdated },
            { (int)Packet.Type.ClientHUDTimerPrefix, ClientHandle.ClientHUDTimerPrefix },
            { (int)Packet.Type.ClientRespawnAsSpectator, ClientHandle.ClientRespawnAsSpectator },
            { (int)Packet.Type.ClientSpawnProp, ClientHandle.ClientSpawnProp },
            { (int)Packet.Type.ClientRemoveProp, ClientHandle.ClientRemoveProp },
            { (int)Packet.Type.ClientCardJoinGame, ClientHandle.ClientJoinGame },
            { (int)Packet.Type.ClientCardGameTurn, ClientHandle.ClientCardGameTurn },
            { (int)Packet.Type.ClientCardGamePokerUpdate, ClientHandle.ClientCardGamePokerUpdate },
            { (int)Packet.Type.ClientFishTalk, ClientHandle.ClientFishTalk },
            { (int)Packet.Type.ClientGetTier, ClientHandle.ClientGetTier },
            { (int)Packet.Type.ClientAssignSquad, ClientHandle.ClientAssignSquad },
            { (int)Packet.Type.ClientSquadHealth, ClientHandle.ClientSquadHealth },
            { (int)Packet.Type.ServerRequestSquadHealth, ClientHandle.ServerRequestSquadHealth },
            { (int)Packet.Type.ClientTilt, ClientHandle.ClientTilt },
            { (int)Packet.Type.ServerSquadEliminated, ClientHandle.ServerSquadEliminated },
            { (int)Packet.Type.ServerGearSpawnerMarker, ClientHandle.ServerGearSpawnerMarker },
            { (int)Packet.Type.ServerSquadMemberLeft, ClientHandle.ServerSquadMemberLeft },
            { (int)Packet.Type.ServerSquadResponce, ClientHandle.ServerSquadResponce },
            { (int)Packet.Type.ServerSquadCreated, ClientHandle.ServerSquadCreated },
            { (int)Packet.Type.ClientInviteToSquad, ClientHandle.ClientInviteToSquad },
            { (int)Packet.Type.ClientMoveProp, ClientHandle.ClientMoveProp },
            { (int)Packet.Type.ClientBloodLosses, ClientHandle.ClientBloodLosses },
            { (int)Packet.Type.ClientReviveRequest, ClientHandle.ClientReviveRequest },
            { (int)Packet.Type.Roster, PlayerPanel.Receive },
            { (int)Packet.Type.Teleport, PlayerPanel.Teleport },
            { (int)Packet.Type.ClientChatMessage, ClientHandle.ClientChatMessage },
            { (int)Packet.Type.ServerUpdateInGameTime, ClientHandle.ServerUpdateInGameTime },
            { (int)Packet.Type.ClientStartFire, ClientHandle.ClientStartFire },
            { (int)Packet.Type.ClientAddFuel, ClientHandle.ClientAddFuel },
            { (int)Packet.Type.ClientTakeTorch, ClientHandle.ClientTakeTorch },
            { (int)Packet.Type.ClientDismantleCampfire, ClientHandle.ClientDismantleCampfire },
            { (int)Packet.Type.ClientCharcoalCollect, ClientHandle.ClientCharcoalCollect },
            { (int)Packet.Type.ClientRequestFreeCookingSlot, ClientHandle.ClientRequestFreeCookingSlot },
            { (int)Packet.Type.ClientGearCookingInteration, ClientHandle.ClientGearCookingInteration },
            { (int)Packet.Type.ServerGearBeingCookedProgress, ClientHandle.ServerGearBeingCookedProgress },
            { (int)Packet.Type.ServerWaterRefund, ClientHandle.ServerWaterRefund },
            { (int)Packet.Type.ServerWeather, ClientHandle.ServerWeather },
            { (int)Packet.Type.ClientHarvest, ClientHandle.ClientHarvest },
            { (int)Packet.Type.ClientBreakDown, ClientHandle.ClientBreakDown },
            { (int)Packet.Type.ClientWaterSourceInteraction, ClientHandle.ClientWaterSourceInteraction },
            { (int)Packet.Type.ServerAnimalControlRequest, ClientHandle.ServerAnimalControlRequest },
            { (int)Packet.Type.ClientAnimalControlReply, ClientHandle.ClientAnimalControlReply },
            { (int)Packet.Type.ServerAnimalRemoved, ClientHandle.ServerAnimalRemoved },
            { (int)Packet.Type.ClientAnimalDamage, ClientHandle.ClientAnimalDamage },
            { (int)Packet.Type.ClientAnimalAddArrow, ClientHandle.ClientAnimalAddArrow },
            { (int)Packet.Type.ClientAnimalCorpse, ClientHandle.ClientAnimalCorpse },
        };

        public static void ExecutePacketEvent(int PacketID, NetDataReader Reader)
        {
            PacketHandler Handle;

            if (s_packetHandlers.TryGetValue(PacketID, out Handle))
            {
                Handle(Reader);
            }
        }

        public NetPacketProcessor m_PacketProcessor = new NetPacketProcessor();
        public EventBasedNetListener m_Listener;
        public NetManager m_Instance;
        public NetPeer m_HostEndPoint;
        public NetPeer m_MyEndPoint;
        int delayedBytes;
        public List<DelayedPackage> m_DelayedPackage = new List<DelayedPackage> { };
        public DataStr.ServerConfig m_Config = new DataStr.ServerConfig();
        public DataStr.GameRules m_Rules = new DataStr.GameRules();
        public float m_LastServerTime = 0;

        public bool m_IsReady = false;
        public int GetMyId()
        {
            if (m_MyEndPoint == null)
            {
                return -1;
            }
            return m_MyEndPoint.RemoteId;
        }


        public Client()
        {
            m_Listener = new EventBasedNetListener();
            m_Instance = new NetManager(m_Listener);
            m_Config = new DataStr.ServerConfig();

            m_Listener.NetworkErrorEvent += (fromPeer, error) =>
            {
                Logger.Log(ConsoleColor.Red, "Connection failed: " + error);
                RoomMenu.StopGuest();
                MenuHook.RemovePleaseWait();
                MenuHook.DoOKMessage("Connection failed", error.ToString());
                m_IsReady = false;
                m_Instance.Stop();
                PlayersManager.DestoryPlayers();
            };
            m_Listener.NetworkLatencyUpdateEvent += (peer, ping) =>
            {
                //Logger.Log(ConsoleColor.Cyan, "Ping to host: " + ping);
            };

            m_Listener.PeerDisconnectedEvent += (peer, message) =>
            {
                Logger.Log(ConsoleColor.Red, "Disconnected: " + message.Reason);

                string Message = "Unknown reason";

                if (message.Reason == DisconnectReason.RemoteConnectionClose)
                {
                    if(message.AdditionalData.RawData.Length > 0)
                    {
                        Message = message.AdditionalData.GetString();
                    }
                    else
                    {
                        Message = "Server closed";
                    }
                }
                else
                {
                    switch (message.Reason)
                    {
                        case DisconnectReason.ConnectionFailed:
                            Message = "Wasn't able to connect to the server.";
                            break;
                        case DisconnectReason.Timeout:
                            Message = "Disconnected doe timeout.";
                            break;
                        case DisconnectReason.HostUnreachable:
                            Message = "Server is unreachable.";
                            break;
                        case DisconnectReason.NetworkUnreachable:
                            Message = "Network is unreachable.";
                            break;
                        case DisconnectReason.RemoteConnectionClose:
                            break;
                        case DisconnectReason.DisconnectPeerCalled:
                            Message = "Disconnected by my request.";
                            break;
                        case DisconnectReason.ConnectionRejected:
                            break;
                        case DisconnectReason.InvalidProtocol:
                            Message = "Invalid connection protocol.";
                            break;
                        case DisconnectReason.UnknownHost:
                            Message = "Unknown host.";
                            break;
                        case DisconnectReason.Reconnect:
                            Message = "Reconnect";
                            break;
                        case DisconnectReason.PeerToPeerConnection:
                            Message = "Peer to Peer Connection";
                            break;
                        case DisconnectReason.PeerNotFound:
                            Message = "Peer not found.";
                            break;
                        default:
                            break;
                    }
                }
                m_IsReady = false;
                PlayersManager.DestoryPlayers();
                MenuHook.CancelExit();
                if (ModMain.ClientVoice != null)
                {
                    ModMain.ClientVoice.m_Instance.DisconnectAll();
                    ModMain.ClientVoice.Dispose();
                    ModMain.ClientVoice = null;
                }
                Dispose();
                ModMain.Client = new Client();
                MenuHook.RemovePleaseWait();
                MenuHook.OnDisconnected(Message);
                if (uConsole.m_Instance == null)
                {
                    DebugConsole.ReimplementConsole();
                }
            };

            m_Listener.NetworkReceiveEvent += (fromPeer, dataReader, channel, deliveryMethod) =>
            {
                m_HostEndPoint = fromPeer;
                bool queued = false;
                try
                {
                    if (dataReader.AvailableBytes < sizeof(int)) { fromPeer.Disconnect(); return; }
                    int id = dataReader.GetInt();
                    if (m_IsReady || id == 0 || id == 1) ExecutePacketEvent(id, dataReader);
                    else if (s_packetHandlers.ContainsKey(id))
                    {
                        int size = dataReader.AvailableBytes;
                        if (m_DelayedPackage.Count >= 256 || size > 1024 * 1024 - delayedBytes)
                        {
                            fromPeer.Disconnect();
                            return;
                        }
                        delayedBytes += size;
                        m_DelayedPackage.Add(new DelayedPackage(id, dataReader));
                        queued = true;
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is IndexOutOfRangeException ||
                                           ex is OverflowException || ex is System.IO.EndOfStreamException)
                {
                    fromPeer.Disconnect();
                }
                finally
                {
                    if (!queued) dataReader.Recycle();
                }
            };
        }

        public void Dispose()
        {
            RoomMenu.StopGuest();
            ClearDelayedPackages();
            GearsSync.s_GearQueue.Clear();
            m_IsReady = false;

            if(m_Instance != null)
            {
                m_Instance.Stop();
            }
        }

        public string GetServerAddress()
        {
            if (m_IsReady)
            {
                return m_HostEndPoint.Address.ToString();
            }
            return "";
        }

        public void ProcessAllDelayedPackages()
        {
            try
            {
                foreach (var pack in m_DelayedPackage)
                    ExecutePacketEvent(pack.m_PackID, pack.m_Reader);
            }
            finally { ClearDelayedPackages(); }
        }

        void ClearDelayedPackages()
        {
            foreach (var pack in m_DelayedPackage)
                if (pack.m_Reader is NetPacketReader reader) reader.Recycle();
            delayedBytes = 0;
            m_DelayedPackage.Clear();
        }

        public void SendToHost(NetDataWriter writer)
        {
            if (m_Instance != null && m_HostEndPoint != null)
            {
                m_HostEndPoint.Send(writer, DeliveryMethod.ReliableOrdered);
            }
        }

        internal int BindRoomClient()
        {
            m_Instance.IPv6Enabled = false;
            m_Instance.MtuOverride = RoomTransport.Mtu;
            if (!m_Instance.Start(System.Net.IPAddress.Loopback, System.Net.IPAddress.IPv6Loopback, 0))
                throw new InvalidOperationException("Cannot bind local client");
            return m_Instance.LocalPort;
        }

        internal void ConnectRoom(int port)
        {
            MenuHook.RemovePleaseWait();
            MenuHook.DoPleaseWait("FrostBound", "Connecting to the game...");
            m_MyEndPoint = m_Instance.Connect("127.0.0.1", port, RoomMenu.SessionKey);
        }

        public void ConnectToServerVoice()
        {
            ModMain.ClientVoice = new FrostBoundClient.ClientVoice();
            ModMain.ClientVoice.Connect();
        }
    }
}

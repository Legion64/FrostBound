using LiteNetLib;
using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using static FrostBoundServer.DataStr;

namespace FrostBoundServer
{
    public class PlayersDataManager
    {
        public List<DataStr.PlayerData> m_Players = new List<DataStr.PlayerData>();


        public bool m_RecursiveDebug = false;

        private Server s_Server;

        public PlayersDataManager(Server ServerInstance) 
        {
            s_Server = ServerInstance;
        }

        public void InitilizePlayers(int MaxPlayers)
        {
            m_Players.Clear(); // Clear instead of creating new.
            for (int i = 0; i < MaxPlayers; i++)
            {
                m_Players.Add(new DataStr.PlayerData(i));
            }
        }

        public DataStr.PlayerData GetPlayer(int Index)
        {
            if(Index < 0)
            {
                return null;
            }
            if(Index > m_Players.Count - 1)
            {
                return null;
            }
            
            return m_Players[Index];
        }

        public bool NameIsFree(string PlayerName)
        {
            foreach (PlayerData Player in m_Players)
            {
                if(Player != null)
                {
                    if(Player.m_PlayerName == PlayerName)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public bool SetPlayerName(int Index, string Name)
        {
            DataStr.PlayerData Player = m_Players[Index];
            if (Player != null)
            {
                if (NameIsFree(Name))
                {
                    Player.m_PlayerName = Name;
                }
                else
                {
                    FrostBoundServer.Logger.Log(ConsoleColor.Red,$"Client {Index} trying to log in as {Name}, but name is already busy");

                    int Num = 2;
                    while (!NameIsFree($"{Name} ({Num})"))
                    {
                        Num++;

                        if(Num > 100)
                        {
                            Name = "Ilegal name";
                            s_Server.DisconnectPlayer(Index, "Bad nickname!");
                            return false;
                        }
                    }
                    Player.m_PlayerName = $"{Name} ({Num})";
                    FrostBoundServer.Logger.Log(ConsoleColor.Yellow, $"Client {Index} renamed to {Name}");
                }
            }
            return true;
        }

        public List<DataStr.PlayerData> GetPlayersOnScene(string Scene)
        {
            List<DataStr.PlayerData> ScenePlayers = new List<DataStr.PlayerData>();
            if (Scene == "Empty" || Scene == "" || Scene == "Boot" || Scene.StartsWith("MainMenu"))
            {
                return ScenePlayers;
            }

            if(s_Server != null)
            {
                List<NetPeer> peers = new List<NetPeer>();
                s_Server.m_Instance.GetConnectedPeers(peers);
                foreach (NetPeer Peer in peers.ToArray())
                {
                    DataStr.PlayerData Data = s_Server.GetPlayerDataByNetPeer(Peer);
                    if (Data != null && Data.m_Scene == Scene)
                    {
                        ScenePlayers.Add(Data);
                    }
                }
            }
            return ScenePlayers;
        }

        public void PlayerMoved(int Index, Vector3 Position, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if(Player != null )
            {
                if(Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                Player.m_Position = Position;

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        List<DataStr.PlayerData> Players = GetPlayersOnScene(Player.m_Scene);

                        foreach (DataStr.PlayerData OnScenePlayer in Players)
                        {
                            if(OnScenePlayer.m_PlayerID != Player.m_PlayerID || m_RecursiveDebug)
                            {
                                NetPeer Client = s_Server.GetClient(OnScenePlayer.m_PlayerID);

                                if (Client != null)
                                {
                                    ServerSend.SendPosition(Client, Position, Player.m_PlayerID);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void PlayerRotated(int Index, Quaternion Rotation, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_Rotation = Rotation;

                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        List<DataStr.PlayerData> Players = GetPlayersOnScene(Player.m_Scene);

                        foreach (DataStr.PlayerData OnScenePlayer in Players)
                        {
                            if (OnScenePlayer.m_PlayerID != Player.m_PlayerID || m_RecursiveDebug)
                            {
                                NetPeer Client = s_Server.GetClient(OnScenePlayer.m_PlayerID);

                                if(Client != null)
                                {
                                    ServerSend.SendRotation(Client, Rotation, Player.m_PlayerID);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void PlayerTilted(int Index, float Tilt, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_Tilt = Tilt;

                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        List<DataStr.PlayerData> Players = GetPlayersOnScene(Player.m_Scene);

                        foreach (DataStr.PlayerData OnScenePlayer in Players)
                        {
                            if (OnScenePlayer.m_PlayerID != Player.m_PlayerID || m_RecursiveDebug)
                            {
                                NetPeer Client = s_Server.GetClient(OnScenePlayer.m_PlayerID);

                                if(Client != null)
                                {
                                    ServerSend.SendTilt(Client, Tilt, Player.m_PlayerID);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void PlayerChangeGear(int Index, string GearName, int GearVariant, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_VisualData.m_GearInHands = GearName;
                Player.m_VisualData.m_GearVariant = GearVariant;

                if(GearName != "" && Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if (OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);

                                if(OtherPlayer.m_Scene == Player.m_Scene)
                                {
                                    NetPeer Client = s_Server.GetClient(OtherPlayerID);

                                    if(Client != null)
                                    {
                                        ServerSend.SendPlayerChangeGear(s_Server.GetClient(OtherPlayerID), GearName, GearVariant, Index);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public void SendAllPlayersOnScene(NetPeer Client, string SceneName)
        {
            if (s_Server != null)
            {
                foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                {
                    if (Client != null && OtherPlayerID != Client.Id || m_RecursiveDebug)
                    {
                        DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);
                        if (OtherPlayer != null && OtherPlayer.m_GamePlayState == PlayerData.GamePlayState.Alive)
                        {
                            ServerSend.SendPlayerSceneNotification(Client, OtherPlayer.m_Scene == SceneName, OtherPlayerID);
                        }
                    }
                }
            }
        }
        public void SetGameplayState(int Index, DataStr.PlayerData.GamePlayState State)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.SetGameplayState(State, s_Server);
            }
        }

        public void PlayerChangeScene(int Index, string Scene, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_Scene = Scene;
                Player.m_VisualData.m_StoveGuid = "";
                Player.m_InteractionGUID = "";
                SetPlayerCarSeatGUID(Player, "");
                Player.m_IsWorking = false;

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if(OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);
                                ServerSend.SendPlayerSceneNotification(s_Server.GetClient(OtherPlayerID), OtherPlayer.m_Scene == Player.m_Scene, Index);
                            }
                        }
                    }
                }
            }
        }
        public void PlayerChangeCrouch(int Index, bool CrouchState, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_VisualData.m_Crouch = CrouchState;

                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if (OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);

                                if (OtherPlayer.m_Scene == Player.m_Scene)
                                {
                                    ServerSend.SendPlayerCrouch(s_Server.GetClient(OtherPlayerID), CrouchState, Index);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void PlayerChangeVehicleState(int Index, bool InVehicle, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_VisualData.m_InVehicle = InVehicle;

                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if (OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);

                                if (OtherPlayer.m_Scene == Player.m_Scene)
                                {
                                    ServerSend.SendPlayerInVehicle(s_Server.GetClient(OtherPlayerID), InVehicle, Index);
                                }
                            }
                        }
                    }
                }
            }
        }

        public PlayerHearing PlayerCanHearOtherPlayer(int SpeakerID, int ListenerID)
        {
            if(SpeakerID == ListenerID)
            {
                return m_RecursiveDebug ? PlayerHearing.Proximity : PlayerHearing.None;
            }
            
            DataStr.PlayerData Speaker = GetPlayer(SpeakerID);
            DataStr.PlayerData Listener = GetPlayer(ListenerID);
            if (Speaker != null && Listener != null)
            {
                if((Speaker.m_GamePlayState == PlayerData.GamePlayState.Unassigned || Speaker.m_GamePlayState == PlayerData.GamePlayState.Spectator) && 
                    Listener.m_GamePlayState == PlayerData.GamePlayState.Unassigned || Listener.m_GamePlayState == PlayerData.GamePlayState.Spectator)
                {
                    return PlayerHearing.Global;
                }

                if (Speaker.m_Scene == Listener.m_Scene)
                {
                    if(Vector3.Distance(Speaker.m_Position, Listener.m_Position) < ServerVoice.c_MaxProximityChatDistance)
                    {
                        return PlayerHearing.Proximity;
                    }
                }
            }

            return PlayerHearing.None;
        }
        public void PlayerChangeAction(int Index, int Action, bool Broadcast = true, string stoveGuid = "")
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                Player.m_VisualData.m_LastAction = Action;

                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                Player.m_VisualData.m_StoveGuid = stoveGuid;
                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if (OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);

                                if (OtherPlayer.m_Scene == Player.m_Scene)
                                {
                                    ServerSend.SendPlayerAction(s_Server.GetClient(OtherPlayerID), Action, Index, stoveGuid);
                                }
                            }
                        }
                    }
                }
            }
        }
        public void PlayerFire(int Index, bool Broadcast = true)
        {
            DataStr.PlayerData Player = GetPlayer(Index);
            if (Player != null)
            {
                if (Player.m_GamePlayState != PlayerData.GamePlayState.Alive)
                {
                    return;
                }

                if (Broadcast)
                {
                    if (s_Server != null)
                    {
                        foreach (int OtherPlayerID in s_Server.GetClientsIndexs())
                        {
                            if (OtherPlayerID != Index || m_RecursiveDebug)
                            {
                                DataStr.PlayerData OtherPlayer = GetPlayer(OtherPlayerID);

                                if (OtherPlayer.m_Scene == Player.m_Scene)
                                {
                                    ServerSend.SendPlayerFire(s_Server.GetClient(OtherPlayerID), Index);
                                }
                            }
                        }
                    }
                }
            }
        }

        public void OnPlayerDisconnect(int PlayerID)
        {
            m_Players[PlayerID] = new PlayerData(PlayerID);

            List<NetPeer> peers = new List<NetPeer>();
            s_Server.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (Peer.Id != PlayerID)
                {
                    ServerSend.SendPlayerSceneNotification(Peer, false, PlayerID);
                }
            }

            ServerSend.SendClientStatus(PlayerID, 0, s_Server);
        }

        public void SetPlayerInteractionGUID(int PlayerID, string GUID)
        {
            DataStr.PlayerData Player = GetPlayer(PlayerID);
            if (Player != null)
            {
                SetPlayerInteractionGUID(Player, GUID);
            }
        }

        public void SetPlayerInteractionGUID(DataStr.PlayerData Player, string GUID)
        {
            if (Player != null)
            {
                Player.m_InteractionGUID = GUID;
            }
        }

        public void SetPlayerCarSeatGUID(int PlayerID, string GUID)
        {
            DataStr.PlayerData Player = GetPlayer(PlayerID);
            if (Player != null)
            {
                SetPlayerCarSeatGUID(Player, GUID);
            }
        }

        public void SetPlayerCarSeatGUID(DataStr.PlayerData Player, string GUID)
        {
            if (Player != null)
            {
                Player.m_CarSeat = GUID;
                PlayerChangeVehicleState(Player.m_PlayerID, !string.IsNullOrEmpty(Player.m_CarSeat));
            }
        }

        public static List<string> GetServerNames()
        {
            return new List<string>()
            {
                "Alpha",
                "Bravo",
                "Charlie",
                "Delta",
                "Echo",
                "Foxtrot",
                "Golf",
                "Hotel",
                "India",
                "Juliet",
                "Kilo",
                "Lima",
                "Mike",
                "November",
                "Oscar",
                "Papa",
                "Quebec",
                "Romeo",
                "Sierra",
                "Tango",
                "Uniform",
                "Victor",
                "Whiskey",
                "X-ray",
                "Yankee",
                "Zulu",
                "Fijma",
                "Shpingalets",
                "Dogma",
                "Cinema",
                "Sintarians",
                "UwU",
            };
        }

        public bool PlayerCanBeTrusted(PlayerData Player)
        {
            var owner = s_Server.RoomOwner;
            return owner != null && Player != null && owner.Id == Player.m_PlayerID;
        }

        public static List<PlayerData> GetPlayersOnScene(string SceneName, Server ServerInstance, bool IncludeDead = false)
        {
            List<PlayerData> PlayerDatas = new List<PlayerData>();
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                PlayerData Data = ServerInstance.GetPlayerDataByNetPeer(Peer);
                if (Data != null)
                {
                    if (Data.m_Scene == SceneName)
                    {
                        if (!IncludeDead && (Data.m_GamePlayState == PlayerData.GamePlayState.Dead || Data.m_GamePlayState == PlayerData.GamePlayState.Spectator || Data.m_GamePlayState == PlayerData.GamePlayState.Unassigned))
                        {
                            continue;
                        }
                        PlayerDatas.Add(Data);
                    }
                }
            }
            return PlayerDatas;
        }

    }
}

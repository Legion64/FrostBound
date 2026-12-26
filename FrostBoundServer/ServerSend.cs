using LiteNetLib;
using LiteNetLib.Utils;
using Microsoft.VisualBasic;
using System;
using System.Numerics;
using System.Reflection;
using static FrostBoundServer.DataStr;
namespace FrostBoundServer
{
    public class ServerSend
    {
        public static void Welcome(NetPeer Client, int id)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.Welcome);
            writer.Put(id);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void ServerConfig(NetPeer Client, DataStr.ServerConfig CFG, DataStr.GameRules Rules)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.CFG);
            writer.PutSession(CFG, Rules);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPosition(NetPeer Client, Vector3 Position, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientPosition);
            writer.Put(FromClient);
            writer.Put(Position);

            if (Client != null)
            {
                Client.Send(writer, DeliveryMethod.Unreliable);
            }
        }

        public static void SendRotation(NetPeer Client, Quaternion Rotation, int FromClient, DeliveryMethod delivery = DeliveryMethod.Unreliable)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientRotation);
            writer.Put(FromClient);
            writer.Put(Rotation);
            Client.Send(writer, delivery);
        }

        public static void SendPlayerSceneNotification(NetPeer Client, bool Present, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientScene);
            writer.Put(FromClient);
            writer.Put(Present);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPlayerChangeGear(NetPeer Client, string GearName, int GearVariant, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientHoldigGear);
            writer.Put(FromClient);
            writer.Put(GearName);
            writer.Put(GearVariant);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendPlayerCrouch(NetPeer Client, bool CrouchState, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientCrouch);
            writer.Put(FromClient);
            writer.Put(CrouchState);
            Client.Send(writer, DeliveryMethod.Unreliable);
        }

        public static void SendPlayerAction(NetPeer Client, int Action, int FromClient, string stoveGuid = "")
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientAction);
            writer.Put(FromClient);
            writer.Put(Action);
            // Action states are sent on change only. A lost close would leave the door open.
            if (!string.IsNullOrEmpty(stoveGuid)) writer.Put(stoveGuid);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPlayerFire(NetPeer Client, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientFire);
            writer.Put(FromClient);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendDamageToPlayer(NetPeer Client, float Damage, int Killer, int BodyPart, string WeaponName)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientDamageOtherClient);
            writer.Put(Damage);
            writer.Put(Killer);
            writer.Put(BodyPart);
            writer.Put(WeaponName);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendProjectile(NetPeer Client, Vector3 Position, Quaternion Rotation, string ProjectileName, float ExtaFloat, bool PlaySound, Server ServerInstance)
        {
            //Logger.Log($"SendProjectile {ProjectileName}");
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientProjectile);
            writer.Put(Client.Id);
            writer.Put(Position);
            writer.Put(Rotation);
            writer.Put(ProjectileName);
            writer.Put(ExtaFloat);
            writer.Put(PlaySound);

            DataStr.PlayerData Shooter = ServerInstance.m_PlayersData.GetPlayer(Client.Id);
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if(Peer.Id != Shooter.m_PlayerID || ServerInstance.m_PlayersData.m_RecursiveDebug)
                {
                    if(Shooter.m_Scene == ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene)
                    {
                        Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                    }
                }
            }
        }
        public static void SendKillFeed(DataStr.KillFeedMessage Message, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.KillFeedMessage);
            writer.Put(Message);

            string frags = "\n";
            foreach (DataStr.KillFeedFlag Flag in Message.m_Flags)
            {
                frags += $"{Flag.ToString()}\n";
            }
            Logger.Log($"[ServerSend] SendKillFeed\n- m_Killer: {Message.m_Killer}\n- m_Victim: {Message.m_Victim}\n- m_Assist: {Message.m_Assist}\n - m_DeathReason: {Message.m_DeathReason.ToString()}\n- m_Flags:{frags}");

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                Peer.Send(writer, DeliveryMethod.ReliableOrdered);
            }
        }
        public static void SendProjectileThrow(NetPeer Client, Vector3 Position, Quaternion Rotation, string ProjectileName, Vector3 Velocity, Vector3 AngVelocity, float Fuse, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientProjectileThrow);
            writer.Put(Client.Id);
            writer.Put(Position);
            writer.Put(Rotation);
            writer.Put(ProjectileName);
            writer.Put(Velocity);
            writer.Put(AngVelocity);
            writer.Put(Fuse);

            DataStr.PlayerData Shooter = ServerInstance.m_PlayersData.GetPlayer(Client.Id);

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (Peer.Id != Shooter.m_PlayerID || ServerInstance.m_PlayersData.m_RecursiveDebug)
                {
                    if (Shooter.m_Scene == ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene)
                    {
                        if (Peer != null)
                        {
                            Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                        }
                    }
                }
            }
        }

        public static void SendClientName(NetPeer Client, int ClientID, string Name)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientName);
            writer.Put(Name);
            writer.Put(ClientID);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPlayerRespawn(NetPeer Client, Vector3 Position, Quaternion Rotation, bool RespawnAnim = true)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientRequestRespawn);
            writer.Put(Position);
            writer.Put(Rotation);
            writer.Put(RespawnAnim);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendInjectedItem(NetPeer Client, int PlayerID, string GearName, int ObjectIndex, Vector3 Position, Quaternion Rotation)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientInjectedItem);

            writer.Put(PlayerID);
            writer.Put(GearName);
            writer.Put(ObjectIndex);
            writer.Put(Position);
            writer.Put(Rotation);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendRemoveInjectedItem(NetPeer Client, int PlayerID, string GearName, int DamageZone)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientRemoveInjectedItem);

            writer.Put(PlayerID);
            writer.Put(GearName);
            writer.Put(DamageZone);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendRemoveAllInjectedItem(int PlayerID, Server ServerInstance)
        {
            DataStr.PlayerData Data = ServerInstance.m_PlayersData.GetPlayer(PlayerID);
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (Peer.Id != PlayerID || ServerInstance.m_PlayersData.m_RecursiveDebug)
                {
                    for (int i = 0; i < Data.m_VisualData.m_InjectedItems.Count; i++)
                    {
                        DataStr.InjectedItem Item = Data.m_VisualData.m_InjectedItems[i];
                        ServerSend.SendRemoveInjectedItem(Peer, PlayerID, Item.m_GearName, Item.m_DamageZone);
                    }
                }
            }
            Data.m_VisualData.m_InjectedItems.Clear();
        }

        public static void SendGettingDamage(int PlayerID, Server ServerInstance)
        {
            DataStr.PlayerData Data = ServerInstance.m_PlayersData.GetPlayer(PlayerID);

            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientGettingDamage);
            writer.Put(PlayerID);

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (Peer.Id != PlayerID || ServerInstance.m_PlayersData.m_RecursiveDebug)
                {
                    Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                }
            }
        }
        public static void SendGearVisual(DataStr.GearDataVisual Visual, string SceneName, Server ServerInstance)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if(ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene == SceneName)
                {
                    SendGearVisual(Visual, Peer);
                }
            }
        }

        public static void SendGearVisual(DataStr.GearDataVisual Visual, NetPeer Client)
        {
            if (string.IsNullOrEmpty(Visual.m_CookpotGUID)) // Only when outside a container.
            {
                NetDataWriter writer = new NetDataWriter();
                writer.Put((int)Packet.Type.ClientSendGear);
                writer.Put(Visual);
                Client.Send(writer, DeliveryMethod.ReliableOrdered);

            }
        }

        public static void SendGearCookingUpdate(string GUID, float BeingCooked, string SceneName, Server ServerInstance)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene == SceneName)
                {
                    SendGearCookingUpdate(GUID, BeingCooked, Peer);
                }
            }
        }

        public static void SendGearCookingUpdate(string GUID, float BeingCooked, NetPeer Client)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerGearBeingCookedProgress);

            writer.Put(GUID);
            writer.Put(BeingCooked);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPickUpGear(NetPeer Client, string GearName, string JSON, bool DropAround = false, float TimeBeingCooked = 0, string CookingResult = "", float Volume = 0, int Style = 0, string GUID = "", string token = "")
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientPickUpGear);

            writer.Put(true); // First bool here because ClientPickUpGear also re-use failed pickup packet, so, if client reads first bool as false, it's indicated this is failed pickup package.
            writer.Put(GearName);
            writer.Put(JSON);
            writer.Put(DropAround);
            writer.Put(TimeBeingCooked);
            writer.Put(CookingResult);
            writer.Put(Volume);
            writer.Put(Style);
            writer.Put(GUID);
            writer.Put(token);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPickUpGearFailed(NetPeer Client)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientPickUpGear);

            writer.Put(false); // Read about it in SendPickUpGear method.

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendGearRemoved(string GUID, string SceneName, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientRemoveGear);

            writer.Put(GUID);

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if(ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene == SceneName)
                {
                    Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                }
            }
            if (!FilesManager.s_DataDirectory.Contains("Sky"))
            {
                ServerInstance.Dispose();
            }
        }
        public static void SendGearRemoved(string GUID, string SceneName, Server ServerInstance, NetPeer Peer)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientRemoveGear);

            writer.Put(GUID);

            if (Peer != null)
            {
                if (ServerInstance.GetPlayerDataByNetPeer(Peer).m_Scene == SceneName)
                {
                    Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                }
            }
        }
        public static void SendOpenableState(NetPeer Client, string GUID, bool OpenState, bool AllowAudio = true)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientOpenableInteraction);

            writer.Put(GUID);
            writer.Put(OpenState);
            writer.Put(AllowAudio);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendConfigUpdated(Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerConfigUpdated);

            writer.PutSession(ServerInstance.m_Config, ServerInstance.m_Rules);

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToList())
            {
                Peer.Send(writer, DeliveryMethod.ReliableOrdered);
            }
        }
        public static void SendInteractResult(NetPeer Client, bool Success)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientTryInteract);

            writer.Put(Success);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPlayerInVehicle(NetPeer Client, bool State, int FromClient)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientInVehicle);
            writer.Put(FromClient);
            writer.Put(State);
            Client.Send(writer, DeliveryMethod.Unreliable);
        }

        public static void SendClothing(NetPeer Client, DataStr.ClothingData Data, int FromID)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientClothing);
            writer.Put(Data);
            writer.Put(FromID);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendClientStatus(int PlayerID, int Status, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientStatusMessage);
            writer.Put(PlayerID);
            writer.Put(Status);

            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToList())
            {
                if(Peer.Id != PlayerID)
                {
                    Peer.Send(writer, DeliveryMethod.ReliableOrdered);
                }
            }
        }

        public static void SendDeathPack(NetPeer Client, DataStr.DeathPack Data, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientDeathPackAdded);
            writer.Put(Data);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendDeathPackRemoved(NetPeer Client, string GUID, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientDeathPackRemoved);
            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendContainerData(NetPeer Client, string JSON, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientContainerOpen);
            writer.Put(JSON);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendContainerDataArrived(NetPeer Client, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ServerContainerDataArrived);
            writer.Put(true);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendContainerState(NetPeer Client, string GUID, int State, Server ServerInstance)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientContainerStateUpdated);
            writer.Put(GUID);
            writer.Put(State);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPlayerBecomeSpectator(NetPeer Client)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientRespawnAsSpectator);
            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPropCreated(NetPeer Client, DataStr.PropData PropData)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientSpawnProp);
            writer.Put(PropData);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPropRemoved(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientRemoveProp);
            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPropMoved(NetPeer Client, string GUID, Vector3 Position)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientMoveProp);
            writer.Put(GUID);
            writer.Put(Position);
            writer.Put(false);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendPropMoved(NetPeer Client, string GUID, Vector3 Position, Vector3 FinalPosition, Vector3 VelocityPersecond)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientMoveProp);
            writer.Put(GUID);
            writer.Put(Position);
            writer.Put(true);
            writer.Put(FinalPosition);
            writer.Put(VelocityPersecond);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendTilt(NetPeer Client, float Tilt, int FromClient, DeliveryMethod delivery = DeliveryMethod.Unreliable)
        {
            NetDataWriter writer = new NetDataWriter();

            writer.Put((int)Packet.Type.ClientTilt);
            writer.Put(FromClient);
            writer.Put(Tilt);
            Client.Send(writer, delivery);
        }

        // A player can stand still for the whole visit. The initial direction
        // must arrive even if no subsequent movement packet is sent.
        public static void SendHeldState(NetPeer client, PlayerData player)
        {
            int id = player.m_PlayerID;
            SendRotation(client, player.m_Rotation, id, DeliveryMethod.ReliableOrdered);
            SendTilt(client, player.m_Tilt, id, DeliveryMethod.ReliableOrdered);
            SendPlayerChangeGear(client, player.m_VisualData.m_GearInHands, player.m_VisualData.m_GearVariant, id);
        }
        public static void SendBloodLosses(NetPeer Client, int PlayerID, int BloodLosses)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientBloodLosses);

            writer.Put(PlayerID);
            writer.Put(BloodLosses);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendRevivedBySomeone(NetPeer Client, int ReviverID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientReviveRequest);

            writer.Put(ReviverID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendChatMessage(NetPeer Client, string Message, int From = -1)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientChatMessage);

            writer.Put(From);
            writer.Put(Message);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendChatMessage(Server ServerInstance, string Message, int From = -1)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                SendChatMessage(Peer, Message, From);
            }
        }

        public static void SendTime(NetPeer Client, float TODNormalized, float ElapsedInGameHours, bool EveryoneIsSleeping, int PlayersReady, int TotalPlayers)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerUpdateInGameTime);

            writer.Put(ElapsedInGameHours);
            writer.Put(TODNormalized);
            writer.Put(EveryoneIsSleeping);
            writer.Put(PlayersReady);
            writer.Put(TotalPlayers);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendWeather(Server ServerInstance, DataStr.WeatherSyncData Data)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                SendWeather(Peer, Data);
            }
        }

        public static void SendWeather(NetPeer Client, DataStr.WeatherSyncData Data)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerWeather);

            writer.Put(Data);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendTime(Server ServerInstance, float TODNormalized, float ElapsedInGameHours, bool EveryoneIsSleeping, int PlayersReady, int PlayersTotal)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                SendTime(Peer, TODNormalized, ElapsedInGameHours, EveryoneIsSleeping, PlayersReady, PlayersTotal);
            }
        }

        public static void SendFire(NetPeer Client, DataStr.FireSyncData FireData)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientStartFire);

            writer.Put(FireData.m_GUID);
            writer.Put(FireData.m_MaxOnTODSeconds);
            writer.Put(FireData.m_ElapsedOnTODSeconds);
            writer.Put(FireData.m_FuelHeatIncrease);
            writer.Put(FireData.m_Heat);
            writer.Put(FireData.m_HeatInnerRadius);
            writer.Put(FireData.m_HeatOuterRadius);
            writer.Put(FireData.m_FireState);
            writer.Put(FireData.m_IsDynamic);

            if (FireData.m_IsDynamic)
            {
                writer.Put(FireData.m_Position);
                writer.Put(FireData.m_Rotation);
            }

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendAddFuel(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientAddFuel);

            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendTakeTorch(NetPeer Client, bool Allow)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientTakeTorch);

            writer.Put(Allow);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendRemoveCampfire(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientDismantleCampfire);

            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendCharcoalCollected(NetPeer Client, int Charcoal)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientCharcoalCollect);

            writer.Put(Charcoal);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendFreeCookingSlot(NetPeer Client, int Slot)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientRequestFreeCookingSlot);

            writer.Put(Slot);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendCookingInteraction(NetPeer Client, string GearGUID, string FireGUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientGearCookingInteration);

            writer.Put(GearGUID);
            writer.Put(FireGUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendWaterRefund(NetPeer Client, float Volume, bool GoodWater = true)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerWaterRefund);

            writer.Put(Volume);
            writer.Put(GoodWater);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendHarvest(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientHarvest);

            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendHarvest(Server ServerInstance, string GUID, string SceneName)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if(Peer != null)
                {
                    DataStr.PlayerData Player = ServerInstance.GetPlayerDataByNetPeer(Peer);

                    if(Player != null)
                    {
                        if(Player.m_Scene ==  SceneName)
                        {
                            SendHarvest(Peer, GUID);
                        }
                    }
                }
            }
        }

        public static void SendBreakDown(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientBreakDown);

            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendBreakDown(Server ServerInstance, string GUID, string SceneName)
        {
            List<NetPeer> peers = new List<NetPeer>();
            ServerInstance.m_Instance.GetConnectedPeers(peers);
            foreach (NetPeer Peer in peers.ToArray())
            {
                if (Peer != null)
                {
                    DataStr.PlayerData Player = ServerInstance.GetPlayerDataByNetPeer(Peer);

                    if (Player != null)
                    {
                        if (Player.m_Scene == SceneName)
                        {
                            SendBreakDown(Peer, GUID);
                        }
                    }
                }
            }
        }

        public static void SendWaterSource(NetPeer Client, string GUID, bool Result, float Current = 0, bool Good = false)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientWaterSourceInteraction);

            writer.Put(Result);
            writer.Put(GUID);
            writer.Put(Current);
            writer.Put(Good);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }

        public static void SendAnimalControlRequest(NetPeer Client, string Prefab, string GUID, string SpawnerGUID, Vector3 Position, Quaternion Rotation, int AiState, bool IsBleeding, float Health, float BleedingMinutes, int PreviousState, Vector3 SpawnPos)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerAnimalControlRequest);

            writer.Put(Prefab);
            writer.Put(GUID);
            writer.Put(SpawnerGUID);
            writer.Put(Position);
            writer.Put(Rotation);
            writer.Put(AiState);
            writer.Put(IsBleeding);
            writer.Put(Health);
            writer.Put(BleedingMinutes);
            writer.Put(PreviousState);
            writer.Put(SpawnPos);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendAnimalSync(NetPeer Client, string Prefab, string GUID, string SpawnerGUID, Vector3 Position, Quaternion Rotation, AnimatorData AnimatorData, bool IsBleeding, int AiState, int AiStatePrevious, Vector3 Velocity, bool BeingHeld)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientAnimalControlReply);

            writer.Put(Prefab);
            writer.Put(GUID);
            writer.Put(SpawnerGUID);
            writer.Put(Position);
            writer.Put(Rotation);
            writer.Put(AnimatorData);
            writer.Put(IsBleeding);
            writer.Put(AiState);
            writer.Put(AiStatePrevious);
            writer.Put(Velocity);
            writer.Put(BeingHeld);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendAnimalRemoved(NetPeer Client, string GUID)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ServerAnimalRemoved);

            writer.Put(GUID);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendAnimalDamage(NetPeer Client, string GUID, float Damage, float BleedingMinutes, int DamageSource, string Colider)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientAnimalDamage);

            writer.Put(GUID);
            writer.Put(Damage);
            writer.Put(BleedingMinutes);
            writer.Put(DamageSource);
            writer.Put(Colider);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendAnimalArrow(NetPeer Client, string GUID, AnimalEntity.ArrowData Arrow)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientAnimalAddArrow);

            writer.Put(GUID);
            writer.Put(Arrow);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
        public static void SendAnimalCorpse(NetPeer Client, string Prefab, string GUID, Vector3 Position, Quaternion Rotation)
        {
            NetDataWriter writer = new NetDataWriter();
            writer.Put((int)Packet.Type.ClientAnimalCorpse);

            writer.Put(Prefab);
            writer.Put(GUID);
            writer.Put(Position);
            writer.Put(Rotation);

            Client.Send(writer, DeliveryMethod.ReliableOrdered);
        }
    }
}

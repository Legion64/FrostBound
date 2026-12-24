using LiteNetLib;
using LiteNetLib.Utils;
using System.Net;
using System.Numerics;
using FrostBoundServer;

static class NetworkCheck
{
    public static void Run(Server s, DataStr.SceneData map, Action<bool,string> check)
    {
        // Loopback only. Do not start the mod's NAT helper or bind to LAN.
        s.m_PlayersData.InitilizePlayers(2);
        s.m_Listener.ConnectionRequestEvent += req=>req.AcceptIfKey(s.SessionKey);
        s.m_Listener.NetworkReceiveEvent += (peer,r,c,d)=>{s.ExecutePacketEvent(r.GetInt(),peer,r); r.Recycle();};
        var listener=new EventBasedNetListener();
        var client=new NetManager(listener);
        string received=null, error=null, destination=null;
        int roster=0;
        Vector3 location=Vector3.Zero;
        var other=new NetManager(new EventBasedNetListener());
        listener.NetworkReceiveEvent += (peer,r,c,d)=>{
            var type=(Packet.Type)r.GetInt();
            if(type==Packet.Type.Roster)
            {
                roster=r.GetInt();
                for(int i=0;i<roster;i++)
                {
                    r.GetInt(); r.GetString(); r.GetString(); r.GetInt();
                }
                check(r.AvailableBytes==roster*sizeof(int),"one ping per Tab roster row");
                for(int i=0;i<roster;i++) check(r.GetInt()>=0,"nonnegative round-trip milliseconds");
            }
            if(type==Packet.Type.Teleport) { r.GetString(); destination=r.GetString(); location=r.GetVector3(); }
            if(type==Packet.Type.ClientChatMessage && r.GetInt()==-1) error=r.GetString();
            if (type==Packet.Type.ClientPickUpGear && r.GetBool())
            {
                string name=r.GetString();
                r.GetString();r.GetBool();r.GetFloat();r.GetString();r.GetFloat();r.GetInt();
                string guid=r.GetString(); received=r.GetString();
                check(name=="GEAR_Cloth" && map.m_Gears.ContainsKey(guid) && !string.IsNullOrEmpty(received),"packet layout and retained item");
            }
            r.Recycle();
        };
        void Pump(Func<bool> done){
            for(int i=0; i<1000 && !done(); i++){s.m_Instance.PollEvents(); client.PollEvents(); Thread.Sleep(3);}
            if(!done()) throw new Exception("loopback timeout");
        }
        try
        {
            if(!s.m_Instance.Start(IPAddress.Loopback,IPAddress.IPv6Loopback,0) || !client.Start(IPAddress.Loopback,IPAddress.IPv6Loopback,0))
                throw new Exception("loopback bind failed");
            var peer=client.Connect("127.0.0.1",s.m_Instance.LocalPort,s.SessionKey);
            Pump(()=>client.ConnectedPeersCount==1 && s.m_Instance.ConnectedPeersCount==1);
            var player=s.m_PlayersData.GetPlayer(0);
            player.m_GamePlayState=DataStr.PlayerData.GamePlayState.Alive;
            player.m_Scene=map.m_SceneName;
            string id=s.m_ScenesData.AddGear(map.m_SceneName,"GEAR_Cloth",Vector3.Zero,Quaternion.Identity,"{}",1,0,true).GUID;
            var w=new NetDataWriter();
            w.Put((int)Packet.Type.ClientPickUpGear);w.Put(id);
            peer.Send(w,DeliveryMethod.ReliableOrdered);
            Pump(()=>received!=null);
            w.Reset();w.Put((int)Packet.Type.PickupResult);w.Put(received);w.Put(true);
            peer.Send(w,DeliveryMethod.ReliableOrdered);
            Pump(()=>!map.m_Gears.ContainsKey(id));
            check(true,"loopback item removed after confirmation");
            if(!other.Start(IPAddress.Loopback,IPAddress.IPv6Loopback,0)) throw new Exception("bind");
            other.Connect("127.0.0.1",s.m_Instance.LocalPort,s.SessionKey);
            Pump(()=>s.m_Instance.ConnectedPeersCount==2);
            player.m_PlayerName="HostPlayer";
            var target=s.m_PlayersData.GetPlayer(1);
            target.m_PlayerName="Test User";
            target.m_GamePlayState=DataStr.PlayerData.GamePlayState.Alive;
            target.m_Scene=player.m_Scene;
            target.m_Position=new Vector3(5,4,3);
            w.Reset();w.Put((int)Packet.Type.Roster);peer.Send(w,DeliveryMethod.ReliableOrdered);
            Pump(()=>roster==2);
            check(true,"Tab roster includes both connections");
            void Chat(string text){
                w.Reset();w.Put((int)Packet.Type.ClientChatMessage);w.Put(text);
                peer.Send(w,DeliveryMethod.ReliableOrdered);
            }
            Chat("tp test user");
            Pump(()=>destination!=null);
            check(location==target.m_Position && destination==target.m_Scene,"TP case insensitive multi-word name");
            foreach(string cmd in new[]{"TP","TP HostPlayer","/tp Missing"}){
                error=null; Chat(cmd); Pump(()=>error!=null);
                check(error.Length>0,"private error "+cmd);
            }
            player.m_Scene="OtherScene";
            destination=null; Chat("/TP Test User"); Pump(()=>destination!=null);
            check(destination==target.m_Scene,"TP cross-scene request");
        }
        finally {other.Stop();client.Stop();s.m_Instance.Stop();}
    }
}

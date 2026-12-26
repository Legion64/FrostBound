using FrostBoundServer;
using static FrostBoundServer.DataStr;
using System.Numerics;

sealed class TestWorld : IDisposable
{
    public Server Server { get; } = new(Config());
    public const string Lake = "LakeRegion";
    public SceneData Map => Server.m_ScenesData.GetSceneData(Lake);
    readonly List<VirtualPlayer> players = new();

    static ServerConfig Config() => new() { m_Seed = 23, m_WorldName = "Camp", m_ServerName = "Test", m_GameMode = "Sandbox" };

    public static Server CreateServer() => new(Config()) { m_Rules = FilesManager.GetRules("Sandbox") };

    public TestWorld()
    {
        Server.StartServer(0, maxPlayers: 8);
    }

    public VirtualPlayer Connect(string name, bool owner = false)
    {
        var player = new VirtualPlayer(this, name);
        if (owner) Server.ExpectRoomOwner(player.Network.Port);
        players.Add(player);
        player.Join();
        return player;
    }

    public string Spawn(string gear, Vector3 at) =>
        Server.m_ScenesData.AddGear(Lake, gear, at, Quaternion.Identity, "{}", 1, 0, true).GUID;

    public void Wait(Func<bool> done, string operation)
    {
        long deadline = Environment.TickCount64 + 8000;
        while (!done())
        {
            if (Environment.TickCount64 >= deadline)
                throw new TimeoutException($"{operation}, peers={Server.m_Instance.ConnectedPeersCount}");
            foreach (var player in players) player.Poll();
            Server.m_Instance.PollEvents();
            Thread.Sleep(2);
        }
    }

    // Drive production timeline ticks without sleeping or advancing socket timeouts.
    public float AdvanceSeconds(int seconds)
    {
        var clock = Server.m_Timeline;
        float before = clock.m_ElapsedInGameHours;
        for (int i = 0; i < seconds; i++) clock.UpdateEverySecond();
        return clock.m_ElapsedInGameHours - before;
    }

    public void Dispose()
    {
        foreach (var player in players) player.Dispose();
        Server.Dispose();
    }
}

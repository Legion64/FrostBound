using Il2Cpp;
using LiteNetLib.Utils;
using FrostBoundClient;
using FrostBoundServer;
using UnityEngine;

namespace FrostBound;

internal static partial class PlayerPanel
{
    static readonly List<(string Name, string Scene, string State, int Ping, bool Self, LiteNetLib.NetPeer? Guest)> rows = new();
    static readonly List<string> names = new();
    internal static List<string> Suggestions(string prefix) =>
        names.Where(n => n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).OrderBy(n => n).ToList();
    static bool open;
    static (LiteNetLib.NetPeer Guest, string Name, bool Ban)? pending;
    internal static bool Interactive => open && RoomMenu.ActiveRoom?.IsHost == true;
    static bool cursorOwned, previousVisible;
    static CursorLockMode previousLock;

    internal static void UpdateCursor()
    {
        if (Interactive)
        {
            if (!cursorOwned)
            {
                previousLock = UnityEngine.Cursor.lockState;
                previousVisible = UnityEngine.Cursor.visible;
                cursorOwned = true;
            }
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }
        else if (cursorOwned)
        {
            UnityEngine.Cursor.lockState = previousLock;
            UnityEngine.Cursor.visible = previousVisible;
            cursorOwned = false;
        }
    }
    internal static long refresh;
    static int page;
    static int PageSize => Math.Max(1, (int)((Screen.height / Scale - Header - Footer - 24) / RowHeight));
    static int Pages => Math.Max(1, (rows.Count + PageSize - 1) / PageSize);

    internal static void Update()
    {
        if (ModMain.Client?.m_IsReady != true || !ModMain.IsGameplayScene() || Minimalizer.s_LoadingFlag)
        {
            open = false;
            pending = null;
            rows.Clear(); names.Clear();
            return;
        }
        if (!CanvasUI.m_ChatIsOpen && Input.GetKeyDown(KeyCode.Tab))
        {
            open = !open;
            page = 0;
            refresh = 0;
        }
        if (!Interactive || CanvasUI.m_ChatIsOpen) pending = null;
        if (!open && !CanvasUI.m_ChatIsOpen) return;
        if (!CanvasUI.m_ChatIsOpen && Pages > 1)
        {
            if (Input.GetKeyDown(KeyCode.PageDown)) page = (page + 1) % Pages;
            if (Input.GetKeyDown(KeyCode.PageUp)) page = (page + Pages - 1) % Pages;
        }
        if (Environment.TickCount64 < refresh) return;
        refresh = Environment.TickCount64 + 1500;
        var w = new NetDataWriter();
        w.Put((int)Packet.Type.Roster);
        ClientSend.SendToHost(w);
    }

    static string Plain(string value) => value.Replace('<', '‹').Replace('>', '›').Replace('\n',' ').Replace('\r',' ');

    internal static void Receive(NetDataReader r)
    {
        rows.Clear(); names.Clear();
        int count = r.GetInt();
        for (int i = 0; i < count; i++)
        {
            int id = r.GetInt();
            string raw = r.GetString();
            if (id != ModMain.Client.GetMyId()) names.Add(raw);
            string name = Plain(raw);
            string scene = Plain(r.GetString());
            string state = (DataStr.PlayerData.GamePlayState)r.GetInt() switch
            {
                DataStr.PlayerData.GamePlayState.Alive => "Alive",
                DataStr.PlayerData.GamePlayState.Dead => "Dead",
                DataStr.PlayerData.GamePlayState.Spectator => "Spectator",
                _ => "Loading"
            };
            var server = ModMain.Server;
            var guest = Interactive && id != ModMain.Client.GetMyId() ? server?.GetClient(id) : null;
            if (guest != null && server?.GetPlayerDataByNetPeer(guest)?.m_PlayerName != raw) guest = null;
            rows.Add((name,
                scene is "" or "Empty" ? "—" : scene, state, -1, id == ModMain.Client.GetMyId(), guest));
        }
        if (pending is { } action && !rows.Any(row => row.Guest == action.Guest && row.Name == action.Name))
            pending = null;
        if (r.AvailableBytes < rows.Count * sizeof(int)) return;
        for (int i = 0; i < rows.Count; i++)
        {
            int ms = r.GetInt();
            var row = rows[i];
            row.Ping = ms;
            rows[i] = row;
        }
    }

    internal static void Teleport(NetDataReader r)
    {
        string from = r.GetString(), scene = r.GetString();
        Vector3 position = r.GetVector3Unity();
        if (Minimalizer.s_LoadingFlag || from != ModMain.GetCurrentSceneName() ||
            !ModMain.IsGameplayScene(scene) || PlayersManager.s_Spectator ||
            !float.IsFinite(position.sqrMagnitude) || position == Vector3.zero) return;
        PlayersManager.ExitVehicleForced();
        if (scene != from)
        {
            ModMain.ChangeMap(scene);
            return;
        }
        GameManager.GetPlayerManagerComponent().TeleportPlayer(position, GameManager.GetPlayerTransform().rotation);
        ClientSend.SendPosition(position);
    }
}

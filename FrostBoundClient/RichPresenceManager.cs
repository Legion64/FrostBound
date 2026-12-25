using FrostBound;
using Il2Cpp;
using Il2CppSteamworks;

namespace FrostBoundClient;

internal static class RichPresenceManager
{
    static Presence? published;
    static string? publishedConnect;
    static long next;
    static bool warned;

    [HarmonyLib.HarmonyPatch(typeof(SteamRichPresenceProvider), "ChangePresence", null)]
    public class SteamRichPresenceProvider_Initialize
    {
        public static bool Prefix()
        {
            // Defer until the scene and Steam interfaces are ready on the main thread.
            published = null;
            next = 0;
            return false;
        }
    }

    static string? Region()
    {
        var scene = GameManager.m_ActiveSceneSet;
        if (scene && !string.IsNullOrWhiteSpace(scene.LocalizedRegionGroupName))
            return scene.LocalizedRegionGroupName;
        // Cabins and other interiors may only have a region on the outdoor scene.
        var outside = scene && scene.IsOutdoors ? scene : GameManager.m_LastOutdoorSceneSet;
        if (outside && !string.IsNullOrWhiteSpace(outside.LocalizedRegionGroupName))
            return outside.LocalizedRegionGroupName;
        if (outside && !string.IsNullOrWhiteSpace(outside.LocalizedName))
            return outside.LocalizedName;
        return GameManager.TryGetCurrentRegionName();
    }

    internal static void Update()
    {
        long now = Environment.TickCount64;
        if (!ModMain.s_MenuEverLoaded || now < next) return;
        next = now + 1000;
        try
        {
            var room = RoomMenu.ActiveRoom;
            bool gameplay = ModMain.IsGameplayScene();
            string? region = null;
            if (room != null && ModMain.Client?.m_IsReady == true && gameplay && !Minimalizer.s_LoadingFlag)
            {
                try { region = Region(); }
                catch (Exception) { /* The scene can unload between frames. Retry next tick. */ }
            }
            var current = Presence.Describe(room?.Group ?? "", room?.Players ?? 0, gameplay, region);
            string connect = room == null ? "" : SteamInvite.Connect(room.LobbyId, room.Players);
            if (published == current && publishedConnect == connect) return;

            // #Status is the game's existing localization token. Steam removes
            // group metadata when given empty strings on leaving a room.
            bool ok = SteamFriends.SetRichPresence("connect", connect);
            ok &= SteamFriends.SetRichPresence("status_value", current.Text);
            ok &= SteamFriends.SetRichPresence("status", current.Text);
            ok &= SteamFriends.SetRichPresence("steam_player_group", current.Group);
            ok &= SteamFriends.SetRichPresence("steam_player_group_size", current.Size);
            ok &= SteamFriends.SetRichPresence("steam_display", "#Status");
            if (ok)
            {
                published = current;
                publishedConnect = connect;
                warned = false;
                return;
            }
        }
        catch (Exception) { /* Steam can be unavailable while the game is starting. */ }
        // A partial update may have changed connect even when other keys failed.
        published = null;
        next = now + 10000;
        if (!warned) Logger.Log(ConsoleColor.Yellow, "Could not update Steam Rich Presence. Retrying.");
        warned = true;
    }
}

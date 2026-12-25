using Il2Cpp;
using UnityEngine;
using static FrostBound.PanelArt;
using Lobby = FrostBound.RoomTransport.Lobby;

namespace FrostBound;

internal static class ServerBrowser
{
    const int VisibleRows = 8, RowHeight = 51;
    static readonly string[] Filters = { "ALL", "OPEN", "PASSWORD" };
    static Lobby[] servers = Array.Empty<Lobby>(), rows = Array.Empty<Lobby>();
    static int filter, first, selected;
    static Vector2 lastMouse;
    static long nextPingUpdate;
    static int End => Math.Min(rows.Length, first + VisibleRows);
    internal static bool Visible { get; private set; }

    internal static void Open(Lobby[] results)
    {
        InterfaceManager.TrySetPanelEnabled<Panel_Sandbox>(false);
        servers = results.OrderBy(row => row.Players >= RoomTransport.Capacity)
            .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        ApplyFilter();
        Visible = true;
    }

    static void ApplyFilter()
    {
        rows = filter == 0 ? servers : servers.Where(row => row.Locked == (filter == 2)).ToArray();
        first = selected = 0;
        nextPingUpdate = 0;
    }

    internal static void Close()
    {
        Visible = false;
        servers = rows = Array.Empty<Lobby>();
        MenuHook.ShowJoinMenu();
        GameAudioManager.PlayGUIButtonClick();
    }

    static void ScrollTo(int start)
    {
        int offset = Math.Clamp(start, 0, Math.Max(0, rows.Length - VisibleRows));
        if (offset == first) return;
        first = offset;
        selected = Math.Clamp(selected, first, End - 1);
        nextPingUpdate = 0;
    }

    static void HandleScroll(Rect list, float scale)
    {
        var e = Event.current;
        if (e.type != EventType.ScrollWheel || !list.Contains(e.mousePosition) || e.delta.y == 0) return;
        ScrollTo(first + Math.Sign(e.delta.y));
        selected = Math.Min(End - 1, first + (int)((e.mousePosition.y - list.y) / (RowHeight * scale)));
        e.Use();
    }

    static void Join(Lobby row)
    {
        if (row.Players >= RoomTransport.Capacity) return;
        Close();
        MenuHook.JoinLobby(row);
    }

    internal static void Update()
    {
        if (!Visible) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { filter = 0; Close(); return; }
        if (Input.GetKeyDown(KeyCode.F5)) { Close(); RoomMenu.Browse(); return; }
        if (rows.Length == 0) return;
        if (Input.GetKeyDown(KeyCode.DownArrow)) selected = Math.Min(rows.Length - 1, selected + 1);
        if (Input.GetKeyDown(KeyCode.UpArrow)) selected = Math.Max(0, selected - 1);
        if (Input.GetKeyDown(KeyCode.Home)) selected = 0;
        if (Input.GetKeyDown(KeyCode.End)) selected = rows.Length - 1;
        if (selected < first) ScrollTo(selected);
        if (selected >= End) ScrollTo(selected - VisibleRows + 1);
        if (Environment.TickCount64 >= nextPingUpdate)
        {
            SteamRoom.EstimatePings(rows.AsSpan(first, End - first));
            nextPingUpdate = Environment.TickCount64 + 3000;
        }
        if (Input.GetKeyDown(KeyCode.Return)) Join(rows[selected]);
    }

    internal static void Draw()
    {
        if (!Visible) return;
        Prepare();
        var saved = GUI.color;
        var content = GUI.contentColor;
        try
        {
            GUI.contentColor = Color.white;
            DrawList();
        }
        finally
        {
            GUI.color = saved;
            GUI.contentColor = content;
        }
    }

    static Texture2D? distantSnow, nearSnow;
    const int TileSize = 768;

    static Texture2D SnowTile(int seed, int count, float radius)
    {
        var random = new System.Random(seed);
        var pixels = new byte[TileSize * TileSize];
        for (int i = 0; i < count; i++)
        {
            int x = random.Next(TileSize), y = random.Next(TileSize);
            float r = radius * (.5f + .5f * random.NextSingle());
            int extent = (int)Math.Ceiling(r);
            int brightness = random.Next(115, 256);
            for (int dy = -extent; dy <= extent; dy++)
            for (int dx = -extent; dx <= extent; dx++)
            {
                float intensity = 1 - (dx * dx + dy * dy) / (r * r);
                if (intensity <= 0) continue;
                int index = ((y + dy + TileSize) % TileSize) * TileSize + (x + dx + TileSize) % TileSize;
                pixels[index] = (byte)(brightness * intensity * intensity);
            }
        }
        return TintableMask(TileSize, TileSize, pixels, TextureWrapMode.Repeat);
    }

    static void DrawSnow(float scale)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!distantSnow) distantSnow = SnowTile(83, 215, 2.1f);
        if (!nearSnow) nearSnow = SnowTile(127, 78, 3.8f);
        float time = Time.unscaledTime;
        int width = Screen.width, height = Screen.height;
        // Tile whole textures. DrawTextureWithTexCoords crashes in the IL2CPP texture setter.
        void Layer(Texture2D tile, float size, float opacity, float drift, float speed)
        {
            float span = TileSize * scale * size;
            float left = (drift % TileSize) * scale * size - span;
            float top = height + (time * speed % TileSize) * scale * size;
            GUI.color = new Color(.84f, .93f, 1f, opacity);
            for (float y = top - span; y > -span; y -= span)
                for (float x = left; x < width; x += span)
                    GUI.DrawTexture(new Rect(x, y, span, span), tile);
        }
        Layer(distantSnow, 1f, .48f, 5 * time + 8 * MathF.Sin(.55f * time), 17);
        Layer(nearSnow, 1.14f, .68f, 11 * time + 15 * MathF.Sin(.72f * time), 34);
    }

    static void DrawList()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        bool empty = servers.Length == 0;
        int width = empty ? 740 : 1000;
        int footer = empty ? 314 : 210 + Math.Clamp(servers.Length, 3, VisibleRows) * RowHeight;
        int height = footer + 72;
        float scale = Math.Min(Screen.width / 1100f, Screen.height / 820f);
        float left = (Screen.width - width * scale) / 2, top = (Screen.height - height * scale) / 2;
        var mouse = Event.current.mousePosition;
        Rect Box(float x, float y, float w, float h) =>
            new(left + x * scale, top + y * scale, w * scale, h * scale);
        void Paint(Rect rect, Color color, Texture2D? mask = null)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, mask ?? Texture2D.whiteTexture);
        }
        void Label(Rect rect, string text, Color color, int size = 18, bool display = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            GUI.color = color;
            GUI.Label(rect, text, TextStyle(Mathf.RoundToInt(size * scale), display, align));
        }
        bool Button(Rect rect, string title, bool active = false)
        {
            bool lit = active || rect.Contains(mouse);
            if (lit) Paint(rect, Paper, brush);
            Label(rect, title, lit ? Charcoal : Paper, 19, true, TextAnchor.MiddleCenter);
            GUI.color = Color.white;
            return GUI.Button(rect, "", GUIStyle.none);
        }

        Paint(new Rect(0, 0, Screen.width, Screen.height), new Color(.03f,.06f,.10f,.52f));
        DrawSnow(scale);
        var slate = new Color(.105f,.155f,.20f);
        Paint(Box(0,0,width,102), slate, ridge);
        Paint(Box(0,100,width,height-100), slate);
        Label(Box(0,0,540,76), ModText.Get("SERVER BROWSER"), Paper, headline ? 50 : 38, true);

        void Footer()
        {
            Paint(Box(12,footer,width-24,2), new Color(.72f,.80f,.86f,.45f), brush);
            string count = filter == 0 || empty ? $"{servers.Length}" : $"{rows.Length} / {servers.Length}";
            Label(Box(width-320,footer+14,284,44), ModText.Get(servers.Length == 1 ? "SERVER" : "SERVERS") + "   " + count,
                Ash, 18, true, TextAnchor.MiddleRight);
            if (Button(Box(18,footer+14,165,44), ModText.Get("[ ESC ]   BACK"))) { filter = 0; Close(); }
        }
        if (empty)
        {
            Label(Box(0,128,width,48), ModText.Get("NO ACTIVE SERVERS"), Paper, 31, true, TextAnchor.MiddleCenter);
            Label(Box(0,178,width,34), ModText.Get("Search again or join a friend with a room code."), Ash, 18, false, TextAnchor.MiddleCenter);
            if (Button(Box(155,234,210,48), ModText.Get("REFRESH   [ F5 ]"), true)) { Close(); RoomMenu.Browse(); return; }
            if (Button(Box(375,234,210,48), ModText.Get("ENTER CODE"))) { Close(); MenuHook.JoinByCode(); return; }
            Footer();
            return;
        }
        for (int i = 0; i < Filters.Length; i++)
        {
            if (!Button(Box(20+i*146,112,146,44), ModText.Get(Filters[i]), filter == i)) continue;
            filter = i;
            ApplyFilter();
        }
        if (Button(Box(785,112,192,44), ModText.Get("REFRESH   [ F5 ]"))) { Close(); RoomMenu.Browse(); return; }

        void Heading(int x, string text) => Label(Box(x,164,160,38), text, Ash, 16, true);
        if (rows.Length == 0)
        {
            int middle = (footer + 164) / 2;
            Label(Box(0,middle-45,width,54), ModText.Get("NO MATCHING SERVERS"), Paper, 30, true, TextAnchor.MiddleCenter);
            Label(Box(0,middle+9,width,36), ModText.Get("Choose All to see every server."), Ash, 18, false, TextAnchor.MiddleCenter);
            Footer();
            return;
        }
        Heading(36,ModText.Get("SERVER")); Heading(345,ModText.Get("PLAYERS")); Heading(450,ModText.Get("EST. PING"));
        Heading(570,ModText.Get("ACCESS")); Heading(700,ModText.Get("ROOM CODE"));
        var list = Box(12,204,976,(End - first) * RowHeight);
        if (rows.Length > VisibleRows)
        {
            HandleScroll(list, scale);
            float unit = VisibleRows * RowHeight / (float)rows.Length;
            Paint(Box(982,204,4,VisibleRows * RowHeight), new Color(.88f,.85f,.75f,.16f));
            Paint(Box(982,204 + first * unit,4,VisibleRows * unit), Ash);
        }
        // A stationary pointer must not override keyboard navigation.
        if (mouse != lastMouse)
        {
            lastMouse = mouse;
            if (list.Contains(mouse))
            {
                int index = first + (int)((mouse.y - list.y) / (RowHeight * scale));
                if (index < rows.Length && rows[index].Players < RoomTransport.Capacity) selected = index;
            }
        }
        for (int i = first; i < End; i++)
        {
            var row = rows[i];
            int y = 204 + (i - first) * RowHeight;
            var strip = Box(12,y,964,RowHeight);
            bool full = row.Players >= RoomTransport.Capacity;
            bool highlighted = i == selected;
            if (highlighted) Paint(strip, Paper, brush);
            else Paint(Box(14,y,972,2), new Color(.88f,.85f,.75f,.19f), brush);
            Color ink = highlighted ? Charcoal : full ? Ash : Paper;
            Label(Box(36,y,296,51), string.IsNullOrWhiteSpace(row.Name) ? ModText.Get("Unnamed server") : row.Name, ink, 20);
            Label(Box(345,y,95,51), $"{row.Players} / {RoomTransport.Capacity}", ink);
            int ping = row.EstimatedPingMs;
            Label(Box(450,y,110,51), ping < 0 ? "—" : $"{ping} ms", ink);
            Label(Box(570,y,120,51), row.Locked ? ModText.Get("Password") : ModText.Get("Open"), ink);
            Label(Box(700,y,172,51), row.Code.Insert(5,"-"), ink, 16);
            Label(Box(876,y,92,51), full ? ModText.Get("FULL") : ModText.Get("JOIN"), full ? Rust : ink, 18, true, TextAnchor.MiddleCenter);
            GUI.color = Color.white;
            if (!full && GUI.Button(strip, "", GUIStyle.none)) { Join(row); return; }
        }
        Footer();
    }
}

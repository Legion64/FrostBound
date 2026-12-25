using FrostBoundClient;
using UnityEngine;
using static FrostBound.PanelArt;

namespace FrostBound;

internal static partial class PlayerPanel
{
    const int RowHeight = 51;
    const int Header = 138, Footer = 58;
    static float Scale => Math.Max(.1f, Math.Min((Screen.width - 24) / (Interactive ? 980f : 826f),
        Mathf.Clamp(Screen.height / 960f, .88f, 2.5f)));

    internal static void Draw()
    {
        if (!open) return;
        Prepare();
        var saved = GUI.color;
        var content = GUI.contentColor;
        try
        {
            GUI.contentColor = Color.white;
            DrawRoster();
        }
        finally
        {
            GUI.color = saved;
            GUI.contentColor = content;
        }
    }

    static void DrawRoster()
    {
        bool host = Interactive;
        float scale = Scale;
        page = Math.Min(page, Pages - 1);
        int start = page * PageSize, count = Math.Min(rows.Count - start, PageSize);
        float w = host ? 980 : 826, bottom = Header + Math.Max(1, count) * RowHeight, h = bottom + Footer;
        float left = Mathf.Round((Screen.width - w*scale)/2), top = Mathf.Round((Screen.height - h*scale)/2);
        var mouse = Event.current.mousePosition;
        Rect Box(float x, float y, float width, float height) =>
            new(left + Mathf.Round(x*scale), top + Mathf.Round(y*scale),
                Mathf.Round(width*scale), Math.Max(1, Mathf.Round(height*scale)));
        void Paint(Rect rect, Color color, Texture2D? mask = null)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, mask ?? Texture2D.whiteTexture);
        }
        void Label(Rect rect, string text, Color color, int size = 18, bool display = false,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            GUI.color = color;
            GUI.Label(rect, text, TextStyle(Mathf.RoundToInt(size*scale), display, align));
        }
        bool Button(Rect rect, string title, Color tint)
        {
            bool hover = rect.Contains(mouse);
            if (hover) Paint(rect,tint,brush);
            Label(rect,title,hover ? Charcoal : tint,19,true,TextAnchor.MiddleCenter);
            GUI.color = Color.white;
            return GUI.Button(rect,"",GUIStyle.none);
        }

        if (host && pending is { } action)
        {
            Paint(new Rect(0,0,Screen.width,Screen.height),new Color(.018f,.024f,.028f,.89f));
            float dx = (w-540)/2, dy = (h-234)/2;
            var accent = action.Ban ? Rust : Paper;
            Label(Box(dx,dy,540,55),action.Ban ? ModText.Get("BAN SURVIVOR?") : ModText.Get("KICK SURVIVOR?"),accent,38,true,TextAnchor.MiddleCenter);
            Paint(Box(dx,dy+62,540,48),Paper,brush);
            Label(Box(dx+35,dy+62,470,48),action.Name,Charcoal,21,false,TextAnchor.MiddleCenter);
            Label(Box(dx,dy+114,540,48),action.Ban ? ModText.Get("They cannot rejoin until this room closes.") :
                ModText.Get("They can rejoin the room after being removed."),Paper,18,false,TextAnchor.MiddleCenter);
            if (Button(Box(dx+100,dy+178,150,46),ModText.Get("CANCEL"),Paper)) pending = null;
            if (Button(Box(dx+290,dy+178,150,46),action.Ban ? ModText.Get("BAN PLAYER") : ModText.Get("KICK PLAYER"),accent))
            {
                pending = null;
                ModMain.Server?.ModerateGuest(action.Guest, action.Ban);
                refresh = 0;
            }
            return;
        }
        Paint(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.035f,.045f,.58f));
        Paint(Box(0,0,w,96),Charcoal,ridge);
        Paint(Box(0,95,w,bottom-92),new Color(.052f,.066f,.071f,.94f));
        Paint(Box(0,bottom-4,w,10),Charcoal,brush);
        Label(Box(32,3,w-196,76),ModText.Get("SURVIVORS"),Paper,headline ? 59 : 41,true);
        Label(Box(w-140,24,108,36),$"{rows.Count} / {RoomTransport.Capacity}",Ash,23,true,TextAnchor.MiddleRight);

        void Heading(int x, string text) => Label(Box(x,99,145,35),text,Ash,17,true);
        Heading(40,ModText.Get("NAME"));
        Heading(303,ModText.Get("REGION"));
        Heading(534,ModText.Get("STATUS"));
        Heading(679,ModText.Get("PING"));
        if (count == 0) Label(Box(40,Header,w-80,RowHeight),ModText.Get("Loading players…"),Ash);
        for (int i = 0; i < count; i++)
        {
            var row = rows[start+i];
            float y = Header+i*RowHeight;
            var strip = Box(4,y,w-8,RowHeight);
            bool hover = host && strip.Contains(mouse);
            if (row.Self) Paint(strip,Paper,brush);
            else if (hover) Paint(strip,new Color(.92f,.89f,.79f,.1f),brush);
            else if (i > 0 && !rows[start+i-1].Self)
                Paint(Box(16,y,w-32,2),new Color(.88f,.85f,.75f,.19f),brush);
            Color ink = row.Self ? Charcoal : Paper;
            Label(Box(40,y,row.Self ? 184 : 246,RowHeight),row.Name,ink,21);
            if (row.Self) Label(Box(233,y,65,RowHeight),host ? ModText.Get("HOST") : ModText.Get("YOU"),Charcoal,16,true);
            Label(Box(303,y,214,RowHeight),row.Scene,ink);
            Label(Box(534,y,139,RowHeight),ModText.Get(row.State),row.Self ? ink :
                row.State == "Dead" ? Rust : row.State == "Alive" ? Paper : Ash);
            Label(Box(679,y,102,RowHeight),row.Ping < 0 ? "—" : $"{row.Ping} ms",ink);
            if (!host || row.Guest == null || CanvasUI.m_ChatIsOpen) continue;
            if (Button(Box(785,y+6,80,39),ModText.Get("KICK"),Paper)) pending = (row.Guest,row.Name,false);
            if (Button(Box(865,y+6,80,39),ModText.Get("BAN"),Rust)) pending = (row.Guest,row.Name,true);
        }
        Label(Box(32,bottom+8,148,46),ModText.Get("[ TAB ]   CLOSE"),Paper,17,true);
        Label(Box(186,bottom+8,370,46),ModText.Get("Teleport in chat    /tp player name"),Paper,16);
        if (Pages > 1) Label(Box(w-270,bottom+8,236,46),$"PgUp   {page+1} / {Pages}   PgDn",Paper,16,false,TextAnchor.MiddleRight);

    }
}

using UnityEngine;

namespace FrostBound;

internal static class PanelArt
{
    internal static readonly Color Paper = new(.94f,.92f,.84f);
    internal static readonly Color Ash = new(.72f,.74f,.70f);
    internal static readonly Color Rust = new(.94f,.45f,.34f);
    internal static readonly Color Charcoal = new(.052f,.066f,.071f);
    static readonly Dictionary<(int, bool, TextAnchor), GUIStyle> styles = new();
    internal static Texture2D? brush, ridge;
    internal static Font? headline;
    static bool fontLoaded;

    // Build two small alpha masks once. Coordinates run from the bottom of the texture.
    static Texture2D Ink(bool forest)
    {
        const int width = 1024;
        int height = forest ? 128 : 64;
        var pixels = new byte[width * height];
        var random = new System.Random(forest ? 81 : 41);
        if (forest)
        {
            int Ground(int x) => (int)(9 + 5*Math.Sin(x*.013) + 3*Math.Sin(x*.042) +
                Math.Max(0,x-480)*.054);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < Ground(x)+random.Next(3); y++) pixels[y*width+x] = 255;
            // Sparse, wind-bent spruce silhouettes. Keep the title side clear.
            for (int x = 408; x < width-12; x += random.Next(5,23))
            {
                int root = Ground(x)-2;
                int tall = random.Next(10, 31 + (x-408)/10);
                double lean = random.NextDouble()*.13-.09;
                for (int j = 0; j < tall; j++)
                {
                    int trunk = x + (int)(lean*j);
                    double span = (tall-j) * (.07 + .07*random.NextDouble());
                    if (j < tall/7) span = 1;
                    for (int d = -(int)span; d <= (int)span; d++)
                    {
                        int y = root+j-Math.Abs(d)/2;
                        if (y >= 0 && y < height && trunk+d < width && (d == 0 || random.Next(10)>0))
                            pixels[y*width+trunk+d] = 255;
                    }
                }
            }
        }
        else
        {
            for (int y = 0; y < height; y++)
            {
                int end = Math.Abs(y-32);
                int l = random.Next(2,17) + end/3, r = width-random.Next(4,38)-end/2;
                int streak = random.Next(245,256);
                for (int x = l; x < r; x++)
                {
                    int edge = Math.Min(x-l,r-x);
                    double rough = end + Math.Sin(x*.02) + Math.Sin(x*.051+y*.12);
                    if (rough > 30 + random.Next(3) || edge < random.Next(15)) continue;
                    pixels[y*width+x] = (byte)(streak - random.Next(rough > 27 || edge < 30 ? 125 : 9));
                }
            }
        }
        return TintableMask(width, height, pixels, TextureWrapMode.Clamp);
    }

    // Alpha8 samples as black in the game's IMGUI shader. White RGB preserves GUI.color.
    internal static Texture2D TintableMask(int width, int height, byte[] alpha, TextureWrapMode wrap)
    {
        var rgba = new byte[alpha.Length * 4];
        Array.Fill(rgba, (byte)255);
        for (int i = 0; i < alpha.Length; i++) rgba[4 * i + 3] = alpha[i];
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.wrapMode = wrap;
        texture.LoadRawTextureData(rgba);
        texture.Apply(false,true);
        return texture;
    }

    internal static GUIStyle TextStyle(int size, bool display, TextAnchor align)
    {
        var key = (size, display, align);
        if (styles.TryGetValue(key, out var style)) return style;
        style = new GUIStyle
        {
            fontSize = size, alignment = align, clipping = TextClipping.Clip,
            wordWrap = false, richText = false
        };
        if (display && headline) style.font = headline;
        else if (display) style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.hover.textColor = Color.white;
        return styles[key] = style;
    }

    internal static void Prepare()
    {
        if (!brush) brush = Ink(false);
        if (!ridge) ridge = Ink(true);
        if (!fontLoaded)
        {
            fontLoaded = true;
            try
            {
                headline = Font.CreateDynamicFontFromOSFont("Impact", 48);
                if (headline) headline.hideFlags = HideFlags.HideAndDontSave;
            }
            catch (Exception) { headline = null; } // Fall back to Unity's bold face.
        }
    }
}

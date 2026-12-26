using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FrostBound.VisualChecks;

// Only the fixed 960x640 observer camera has stable regions. Snow, lighting,
// idle animations and the two backgrounds change, so compare lit/unlit pairs.
internal static class Frames
{
    const int Width = 960;
    const int Height = 640;

    internal record Counts(int UpperRed, int Core, int LowerRed, int TorchTip, int LowerOrange, int MatchFlame, int Brightened);

    static byte[] Read(string file, int height)
    {
        if (!File.Exists(file)) throw new FileNotFoundException("Missing frame: " + file);
        using var bitmap = new Bitmap(file);
        if (bitmap.Width != Width || bitmap.Height != height) throw new InvalidDataException($"Expected {Width}x{height}: {file}");
        var bits = bitmap.LockBits(new Rectangle(0, 0, Width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var bytes = new byte[Width * height * 3];
        try
        {
            if (bits.Stride != Width * 3) throw new InvalidDataException("Unexpected bitmap stride");
            Marshal.Copy(bits.Scan0, bytes, 0, bytes.Length);
        }
        finally { bitmap.UnlockBits(bits); }

        int low = 255, high = 0, jacket = 0, playerFlare = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < Width; x++)
        {
            int i = (y * Width + x) * 3;
            int r = bytes[i + 2], g = bytes[i + 1], b = bytes[i];
            int value = (r + g + b) / 3;
            low = Math.Min(low, value);
            high = Math.Max(high, value);
            if (x is >= 400 and < 508 && y is > 185 and < 418 && r > g + 12 && r > b + 5) jacket++;
            if (x is >= 385 and < 575 && y is >= 95 and < 475 && r > 120 && r - g > 44 && r - b > 44) playerFlare++;
        }
        if (high - low < 15) throw new InvalidDataException("Blank frame: " + file);
        if (height == Height && jacket < 3000) throw new InvalidDataException("Missing test avatar: " + file);
        if (Path.GetFileName(file) == "player-flare-on.png" && playerFlare < 1000)
            throw new InvalidDataException("Missing illuminated player in the game camera: " + file);
        return bytes;
    }

    static Counts Compare(byte[] off, byte[] on)
    {
        int upper = 0, lower = 0, core = 0, torch = 0, orange = 0, match = 0, bright = 0;
        for (int y = 0; y < Height; y++)
        for (int x = 380; x < 770; x++)
        {
            int i = (y * Width + x) * 3;
            int r = on[i + 2], g = on[i + 1], b = on[i];
            int dr = r - off[i + 2], dg = g - off[i + 1], db = b - off[i];
            if (r >= 150 && dr >= 80 && r - g >= 38 && r - b >= 38)
            {
                if (y is >= 25 and < 300 && x < 700) upper++;
                if (y is >= 415 and < 620) lower++;
            }
            // A red face alone is insufficient. Find the hot white core above the grip.
            if (x is >= 510 and < 605 && y is >= 60 and < 221 && r > 222 && g > 150 && b > 150 && dr > 50 && dg > 50) core++;
            if (x is > 493 and < 635 && y is > 21 and < 192 && dr > 40 && r > 145 && r - b > 55) torch++;
            if (x is >= 390 and < 584 && y is >= 415 and < 620 && dr >= 25 && r > g + 17 && r > b + 30 && r > 68) orange++;
            if (x is > 499 and < 595 && y is > 137 and < 297 && dr > 65 && r > 210 && g > 140 && r - b > 45) match++;
            if (x is > 400 and < 670 && y is > 64 and < 391 && dr + dg + db > 120) bright++;
        }
        return new Counts(upper, core, lower, torch, orange, match, bright);
    }

    static string? Failure(string item, Counts counts) => item switch
    {
        "flare" when counts.UpperRed < 1000 || counts.Core < 500 => "missing flare at the hand",
        "flare" when counts.LowerRed >= 1000 => "flare particles below the hand",
        "torch" when counts.TorchTip < 180 => "missing torch glow at the tip",
        "torch" when counts.LowerOrange >= 700 => "torch particles below the hand",
        "match" when counts.MatchFlame < 12 => "missing match flame",
        "lantern" when counts.Brightened < 900 => "missing lantern illumination",
        _ => null
    };

    internal static void Verify(string folder, string role, Report report)
    {
        byte[]? off = null;
        foreach (var pose in Pose.Steps)
        {
            var image = Read(Path.Combine(folder, pose.Label + ".png"), Height);
            if (pose.PlayerView) Read(Path.Combine(folder, $"player-{pose.Label}.png"), 540);
            if (pose.Variant == 0) off = image;
            if (pose.Variant != 1 || pose.Gear == "GEAR_Flashlight") continue;
            string item = pose.Label.Split('-')[0];
            var counts = Compare(off!, image);
            report.Pixels[$"{role}/{item}"] = counts;
            if (Failure(item, counts) is { } problem) report.Errors.Add($"{role}: {problem} ({counts})");
        }
    }

    internal static void SelfTest()
    {
        var off = new byte[Width * Height * 3];
        var lit = new byte[off.Length];
        void Paint(int x, int y, int width, int height, byte g, byte b)
        {
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
            {
                int i = (row * Width + col) * 3;
                lit[i + 2] = 255;
                lit[i + 1] = g;
                lit[i] = b;
            }
        }
        void Expect(string item, bool passes)
        {
            if ((Failure(item, Compare(off, lit)) == null) != passes)
                throw new InvalidOperationException($"Unexpected {item} classification, expected pass={passes}");
        }
        foreach (var item in new[] { "flare", "torch", "match", "lantern" }) Expect(item, false);
        Paint(430, 130, 50, 50, 20, 20);
        Expect("flare", false);
        Paint(520, 130, 35, 30, 230, 225);
        Expect("flare", true);
        Paint(535, 150, 25, 25, 170, 65);
        foreach (var item in new[] { "torch", "match", "lantern" }) Expect(item, true);
        Paint(450, 440, 45, 40, 65, 20);
        Expect("flare", false);
        Expect("torch", false);
    }
}

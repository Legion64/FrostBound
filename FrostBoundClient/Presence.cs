namespace FrostBound;

internal readonly record struct Presence(string Text, string Group, string Size)
{
    internal static Presence Describe(string group, int players, bool gameplay, string? region)
    {
        if (string.IsNullOrEmpty(group))
            return new Presence(gameplay ? "FrostBound" : "FrostBound • Main Menu", "", "");

        int count = Math.Clamp(players, 1, RoomTransport.Capacity);
        string location = gameplay ? RoomTransport.Title(region) : "";
        if (location.Length == 0) location = "Lobby";
        return new Presence($"FrostBound • {location} • {count}/{RoomTransport.Capacity}", group,
            count.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}

namespace FrostBoundClient;

internal static class BreakdownIdentity
{
    internal const string Prefix = "breakdown:";

    // Furniture without a PDID is saved by position. Quantize to centimetres
    // to tolerate small transform differences between clients in the same scene.
    internal static string At(string name, float x, float y, float z) =>
        FormattableString.Invariant($"{Prefix}{(int)MathF.Round(x * 100)}:{(int)MathF.Round(y * 100)}:{(int)MathF.Round(z * 100)}:{name}");
}

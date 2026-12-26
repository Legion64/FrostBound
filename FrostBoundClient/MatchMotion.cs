namespace FrostBound;

// Time in real seconds. Only an observed unlit -> lit edge should replay the strike.
internal sealed class MatchMotion
{
    bool holding, lit;
    float elapsed;
    internal float Weight { get; private set; }
    internal float Strike { get; private set; }
    internal float Shield { get; private set; }
    internal bool Flame => lit && elapsed >= .09f;
    internal bool Box => holding && !Flame;

    static float Smooth(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    internal void Advance(HeldGear gear, bool available, float dt)
    {
        if (!available || gear.Light != HandLight.Match)
        {
            holding = lit = false;
            Weight = !available || gear.Name != "" ? 0 : Math.Max(0, Weight - dt / .32f);
            return;
        }

        if (!holding || lit != gear.Lit)
            elapsed = !holding && gear.Lit ? 1f : 0f;
        holding = true;
        lit = gear.Lit;
        elapsed += dt;
        Weight = Math.Min(1, Weight + dt / .28f);
        Strike = lit ? Smooth(elapsed / .08f) - Smooth((elapsed - .08f) / .14f) : 0;
        Shield = lit ? Smooth((elapsed - .13f) / .36f) : 0;
    }

    // The elbow lies on a circle perpendicular to the shoulder-to-wrist vector.
    internal static (float Along, float Outward) Elbow(float upper, float lower, float distance)
    {
        distance = Math.Clamp(distance, Math.Abs(upper - lower) + .001f, upper + lower - .001f);
        float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
        return (along, MathF.Sqrt(MathF.Max(0, upper * upper - along * along)));
    }
}

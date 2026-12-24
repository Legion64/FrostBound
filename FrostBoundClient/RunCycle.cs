using System;

namespace FrostBoundClient;

internal sealed class RunCycle
{
    internal float Weight { get; private set; }
    internal float Speed { get; private set; }

    internal void Reset() => Weight = Speed = 0;
    internal static int Contact(float phase) => (int)MathF.Floor((phase - .29f) * 2);

    internal void Advance(float speed, float forward, bool allowed, float dt)
    {
        if (dt <= 0) return;
        Speed += (speed - Speed) * (1 - MathF.Exp(-dt / .12f));
        if (!allowed)
        {
            Weight = 0;
            return;
        }
        float target = Smooth((Speed - 3.6f) / 1.5f) * Smooth((forward - .25f) / .55f);
        Weight += (target - Weight) * (1 - MathF.Exp(-dt / .105f));
    }

    static float Smooth(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    // Walk.anim is 35 frames at 30 fps. Keep the same phase clock through both gaits.
    internal float Playback => (35f / 30f) * ((1 - Weight) * Math.Clamp(Speed / 2.35f, .45f, 1.48f)
        + Weight * Math.Clamp(Speed / 3.45f, 1.35f, 1.95f));

    // Sagittal angles in degrees from vertical, positive towards travel.
    // Contact, compression, push-off, flight, heel recovery, knee drive and reach.
    internal readonly record struct Pose(float Thigh, float Shin, float ToeDown, float Arm, float Forearm);
    static readonly Pose[] Keys =
    {
        new(32,  10, -6, -36,  32),
        new(25, -16,  0, -29,  41),
        new( 5, -34,  6,  -9,  68),
        new(-19,-48, 37,  16,  95),
        new(-22,-78, 58,  28, 113),
        new( 3,-106, 65,  23, 108),
        new(39, -75, 42,   5,  81),
        new(54, -25, 12, -19,  52),
        new(44,   7, -8, -34,  33)
    };

    internal static Pose Sample(float phase)
    {
        // The left foot of Walk.anim lands near 29% of the clip.
        phase -= .29f;
        float frame = (phase - MathF.Floor(phase)) * Keys.Length;
        int i = (int)frame;
        float t = frame - i;
        Pose a = Keys[(i + Keys.Length - 1) % Keys.Length], b = Keys[i % Keys.Length],
             c = Keys[(i + 1) % Keys.Length], d = Keys[(i + 2) % Keys.Length];
        float Curve(float p, float q, float r, float s) =>
            q + .5f * t * (r - p + t * (2*p - 5*q + 4*r - s + t * (3*(q-r) + s-p)));
        return new(Curve(a.Thigh,b.Thigh,c.Thigh,d.Thigh), Curve(a.Shin,b.Shin,c.Shin,d.Shin),
            Curve(a.ToeDown,b.ToeDown,c.ToeDown,d.ToeDown), Curve(a.Arm,b.Arm,c.Arm,d.Arm),
            Curve(a.Forearm,b.Forearm,c.Forearm,d.Forearm));
    }
}
